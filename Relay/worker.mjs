import { DurableObject } from "cloudflare:workers";

export default {
  async fetch(request, env) {
    const route = /^\/v([1234])\/(host|join)\/([0-9]{6})$/.exec(new URL(request.url).pathname);
    if (!route || request.headers.get("Upgrade")?.toLowerCase() !== "websocket")
      return new Response("FeatherLine", { status: 404 });
    const ip = request.headers.get("CF-Connecting-IP") || "local";
    if (!(await env.ENTRIES.limit({key: ip})).success) return new Response(null,{status:429});
    return env.COURT.get(env.COURT.idFromName((route[1]==="4"?"rank-":route[1]==="3"?"star-":route[1]==="2"?"pairs-":"")+route[3])).fetch(request);
  }
};

export class Court extends DurableObject {
  fetch(request) {
    if(/^\/v[234]\//.test(new URL(request.url).pathname))return this.joinPair(request);
    const host = new URL(request.url).pathname.startsWith("/v1/host/");
    const peers = this.ctx.getWebSockets();
    if (host ? peers.length !== 0 : peers.length !== 1 || !this.ctx.getWebSockets("host").length)
      return new Response(null, {status:409});
    const pair = new WebSocketPair();
    const socket = pair[1];
    this.ctx.acceptWebSocket(socket,[host ? "host" : "guest"]);
    const ip=request.headers.get("CF-Connecting-IP") || "local";
    const now=Date.now();
    if (host) {
      socket.serializeAttachment({ip,until:now+600000,phase:"waiting"});
      socket.send("WAIT");
    } else {
      const first=peers[0], info=first.deserializeAttachment();
      if (info.until<now) {
        first.close(1000,"Expired"); socket.close(1000,"Expired");
      } else {
        const state={until:now+7200000,phase:"play"};
        socket.serializeAttachment(state); first.serializeAttachment(state);
        first.send(ip===info.ip ? "OFFER" : "RELAY");
        if(ip!==info.ip)socket.send("RELAY");
      }
    }
    return new Response(null,{status:101,webSocket:pair[0]});
  }
  joinPair(request) {
    const peers=this.ctx.getWebSockets(), host=new URL(request.url).pathname.includes("/host/");
    const first=this.ctx.getWebSockets("host")[0]?.deserializeAttachment();
    if(host ? peers.length : !first || first.phase!=="lobby" || first.until<Date.now() || peers.length>=4)
      return new Response(null,{status:409});
    const pair=new WebSocketPair(), ws=pair[1];
    this.ctx.acceptWebSocket(ws,[host?"host":"guest"]);
    const used=peers.map(p=>p.deserializeAttachment().id);
    const id=[0,1,2,3].find(i=>!used.includes(i));
    ws.serializeAttachment({rank:new URL(request.url).pathname.startsWith("/v4/"),id,team:id<2?0:1,ready:false,phase:"lobby",until:first?.until??Date.now()+600000,mode:3});
    ws.send("PAIR");
    return new Response(null,{status:101,webSocket:pair[0]});
  }
  lineup(peers) {
    const rows=peers.map(ws=>({ws,s:ws.deserializeAttachment()})).sort((a,b)=>a.s.id-b.s.id);
    const first=rows[0].s;
    const team=rows.filter(r=>r.s.team===first.team);
    const start=team.length===2 && rows.length===4 && rows.every(r=>r.s.ready && r.s.card);
    const survey=start && first.rank && first.phase==="lobby";
    // A missing measurement is worse than a slow one. Prefer the creator on close ties.
    const cost=({s})=>{
      const times=rows.filter(r=>r.s.id!==s.id).map(({s:p})=>
        Math.max(s.times?.[p.id]||2000,p.times?.[s.id]||2000));
      return Math.max(...times)*2+times.reduce((a,b)=>a+b,0);
    };
    let order=start?team.concat(rows.filter(r=>r.s.team!==first.team)):rows;
    if(start && first.rank && !survey){
      let best=rows[0];
      for(const r of rows)if(cost(r)+35<cost(best))best=r;
      order=[best,...rows.filter(r=>r!==best && r.s.team===best.s.team),
        ...rows.filter(r=>r.s.team!==best.s.team)];
    }
    if(survey)order=rows;
    const packet=new Uint8Array(48);
    packet[0]=survey?13:start?12:11;packet[2]=first.mode;packet[3]=rows.length;
    order.forEach(({s,ws},i)=>{
      const pos=4+i*11;
      packet[pos]=s.id;packet[pos+1]=s.team+(s.ready?2:0);
      if(s.card)packet.set(s.card,pos+2);
      if(start){
        s.seat=i;s.phase=survey?"survey":"four";if(survey)s.deadline=Date.now()+8500;s.until=Date.now()+7200000;ws.serializeAttachment(s);
      }
    });
    order.forEach(({ws,s},i)=>{packet[1]=start?i:s.id;ws.send(packet.slice().buffer);});
  }
  pairMessage(ws,msg,state,now) {
    const lobby=state.phase==="lobby";
    if(now>state.until || typeof msg==="string" || !msg.byteLength || msg.byteLength>60016)
      return ws.close(1008,"Invalid");
    const data=new Uint8Array(msg), peers=this.ctx.getWebSockets();
    if(!state.start || now-state.start>=1000){state.start=now;state.count=0;}
    if(++state.count>(lobby?95:state.seat===0?400:180))return ws.close(1008,"Rate");
    ws.serializeAttachment(state);
    if(lobby || state.phase==="survey"){
      if(data.length===9 && data[0]===1){data[0]=2;return ws.send(msg);}
      if(data.length===166 && data[0]===250 && data[1]===76){
        if(!state.card || data[2]>1)return;
        data[3]=state.id;
        for(const p of peers)if(p!==ws){
          const other=p.deserializeAttachment();
          if(other.card && (data[2]===1 || other.team===state.team))p.send(msg);
        }
        return;
      }
    }
    if(state.phase==="survey"){
      if(data[0]===244 && data.length>=8 && data.length<=4104 && data[1]!==state.id){
        const dest=data[1];data[1]=state.id;
        peers.find(p=>p.deserializeAttachment().id===dest)?.send(msg);
      }else if(data[0]===245 && data.length===9){
        const view=new DataView(msg);
        state.times=[0,1,2,3].map(i=>view.getUint16(1+i*2,true));
        ws.serializeAttachment(state);
      }
      if(peers.length===4 && (now>=state.deadline || peers.every(p=>p.deserializeAttachment().times)))this.lineup(peers);
      return;
    }
    if(lobby){
      if(data.length===9 && data[0]===4)state.card=Array.from(data);
      else if(data.length===1 && data[0]===5){state.team^=1;state.ready=false;}
      else if(data.length===1 && data[0]===6)state.ready=!state.ready;
      else if(data.length===1 && data[0]===7 && !state.id){
        state.mode=state.mode===5?3:state.mode+1;state.ready=false;
        for(const p of peers)if(p!==ws){
          const s=p.deserializeAttachment();s.ready=false;p.serializeAttachment(s);
        }
      } else return;
      ws.serializeAttachment(state);
      return this.lineup(peers);
    }
    // Star frames: destination on upload, authenticated sender on delivery.
    // Relay probe packets travel to the other client, never echo at the edge.
    if(data[0]===243 && data.length>=3){
      const dest=data[1];
      if(state.seat===0 ? dest<1 || dest>3 : dest!==0)return;
      if(data[2]===3 ? data.length>4104 : state.seat!==0 && data.length>62)return;
      data[1]=state.seat;
      peers.find(p=>p.deserializeAttachment().seat===dest)?.send(msg);
      return;
    }
    if(data.length===9 && data[0]===1){data[0]=2;return ws.send(msg);}
    if((data.length===516 || data.length===324 || data.length===56 || data.length===166) && data[0]===250 && data[1]===76){
      data[3]=state.seat;
      for(const p of peers)if(p!==ws && (data[2]===1 || p.deserializeAttachment().team===state.team))p.send(msg);
      return;
    }
    if(state.rank)return;
    if(state.seat===0){
      const dest=peers.find(p=>p.deserializeAttachment().seat===data[0]);
      if(dest && dest!==ws && data.length>64)dest.send(msg.slice(1));
    }else if(data.length===51){
      const input=new Uint8Array(52);input[0]=state.seat;input.set(data,1);
      this.ctx.getWebSockets("host")[0]?.send(input.buffer);
    }
  }
  webSocketMessage(ws,msg) {
    const peer=this.ctx.getWebSockets().find(s=>s!==ws);
    const state=ws.deserializeAttachment();
    const host=this.ctx.getTags(ws).includes("host");
    const now=Date.now();
    if(state.phase==="survey" || state.phase==="lobby" || state.phase==="four")return this.pairMessage(ws,msg,state,now);
    if(now>state.until || !peer || state.phase!=="play")return ws.close(1008,"Expired");
    if(typeof msg==="string"){
      if(host && /^FL6\/[0-9.]{7,15}\/45860\/[0-9a-f]{32}$/.test(msg))return peer.send(msg);
      if(msg==="RELAY" || (!host && msg==="DIRECT")){
        peer.send(msg);ws.send(msg);return;
      }
      return ws.close(1008,"Control");
    }
    if(msg.byteLength<1 || msg.byteLength>(host?60000:64) && !((msg.byteLength===516 || msg.byteLength===324 || msg.byteLength===56 || msg.byteLength===166) && new Uint8Array(msg)[0]===250))return ws.close(1009,"Size");
    if(!state.start || now-state.start>=1000){state.start=now;state.count=0;}
    if(++state.count>160)return ws.close(1008,"Rate");
    ws.serializeAttachment(state);
    peer.send(msg);
  }
  webSocketClose(ws) {
    const state=ws.deserializeAttachment();
    if(state?.phase==="lobby" && state.id!==0){
      const rest=this.ctx.getWebSockets().filter(p=>p!==ws);
      if(rest.length && rest.some(p=>p.deserializeAttachment().id===0))this.lineup(rest);
      return;
    }
    for(const peer of this.ctx.getWebSockets())if(peer!==ws)peer.close(1000,"Left");
  }
  webSocketError(ws) { this.webSocketClose(ws); }
}
