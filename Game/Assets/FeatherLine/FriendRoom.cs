using System;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Collections.Generic;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        MatchLink link;
        static string MatchEndpoint=>Array.IndexOf(Environment.GetCommandLineArgs(),"--local-relay")>=0?
            "ws://127.0.0.1:8787/v1/":RoomRelay.Endpoint;
        bool localRoom,typingCode;
        string digits="";
        bool ViaRelay=>link is RoomRelay relay && !relay.Direct && !relay.P2P;
        readonly List<IPAddress> addresses=new List<IPAddress>();
        int adapter;
        bool backgroundBefore,holdInput,peerSeen;
        float exitUntil,nextPacket,lastGuestInput;
        readonly float[] lastSeatInput=new float[4],nextSeatState=new float[4];
        float ReplaySilence(){
            if(!Pairs)return NowUI-lastGuestInput;
            float longest=0;
            for(int i=1;i<4;i++){
                float gap=NowUI-lastSeatInput[i];
                if(gap<6)longest=Mathf.Max(longest,gap);
            }
            return longest;
        }
        Shot? guestShot,pendingStroke;
        Practice predictedHit;
        Flight previewSource;
        float previewAt;
        // Only render a short speculative follow-through. A private copy owns the
        // provisional stroke, so rejected inputs cannot affect energy, replay or score.
        void PredictReturn(){
            if(practice.Path!=previewSource || duel.State!=RallyState.Play || practice.Phase!=Stage.Incoming){
                predictedHit=null;previewSource=null;
            }
            if(duel.State!=RallyState.Play || practice.Phase!=Stage.Incoming)return;
            if(previewSource==null && practice.Armed.HasValue && practice.Reached){
                var copy=practice.Snapshot();
                if(!copy.TryContact())return;
                copy.Path=copy.ReturnFlight();copy.Phase=Stage.Returning;
                predictedHit=copy;previewSource=practice.Path;previewAt=NowUI;
            }
            if(predictedHit==null)return;
            double t=(NowUI-previewAt)*LiveRate;
            if(t>.105){predictedHit=null;return;}
            predictedHit.Time=predictedHit.Swing=t;
            predictedHit.X=practice.X;predictedHit.Z=practice.Z;predictedHit.Height=practice.Height;
        }
        int strokeSequence,jumpSequence;
        double pendingJump,remotePoseAge,lastFlightSample;
        Vector2 pendingAim,lastDirection;
        bool lastSprint,lastHold;
        float nextProbe,nextEdge;
        MatchLink Transport=>link is RoomRelay r?r.Transport:link;
        string roomNote="";
        void ShowRoom(){
            backgroundBefore=Application.runInBackground;
            addresses.Clear();
            foreach(var card in NetworkInterface.GetAllNetworkInterfaces()){
                if(card.OperationalStatus!=OperationalStatus.Up)continue;
                foreach(var u in card.GetIPProperties().UnicastAddresses){
                    var ip=u.Address;
                    if(ip.AddressFamily==AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip) && !addresses.Contains(ip))addresses.Add(ip);
                }
            }
            addresses.Add(IPAddress.Loopback);
            fourRoom=false;adapter=0;roomNote="";typingCode=localRoom=false;Open(Page.Room);
        }
        void LeaveRoom(string reason){
            ClearScene();pendingFilm=0;viewing=highlightOnly=false;
            CloseLink();
            ClearFriend();
            predictedHit=null;previewSource=null;link=null;discipline=Discipline.Standard;registeredCard=false;pendingCall=0;typingCode=false;guestShot=null;exitUntil=0;paused=false;
            Application.runInBackground=backgroundBefore;
            roomNote=reason;
            DressForPlay();
            if(duel.Friends)Rematch(Environment.TickCount);
            Open(reason==""?Page.Home:Page.Room);
            Lobby();
        }
        void CloseLink(){
            StopVoice();
            var closing=link;link=null;
            try{if(closing is RoomRelay room)room.ReleasePeer();}
            finally{closing?.Dispose();}
        }
        void OnDestroy(){ClearLive(false);if(!shuttingDown)CloseLink();if(lineMaterial!=null)Destroy(lineMaterial);}
        Rect RoomRow(int i){
            if(Squad!=null)return new Rect(canvasW/2-310,canvasH/2+8+i*41,620,37);
            if(link==null && !typingCode && !localRoom)return new Rect(canvasW/2-310,canvasH/2-119+i*53,620,48);
            return new Rect(canvasW/2-310,canvasH/2-96+i*62,620,55);}
        void RoomPanel(){
            float x=canvasW/2-352,y=canvasH/2-258;
            Fill(0,0,canvasW,canvasH,new Color(0,.015f,.04f,.59f));
            Fill(x,y,704,516,Solid);Glow(x,y,104,Wire,.56f);
            Words(x+42,y+24,450,"好友对战",35,Color.white,face:chineseTitle);
            Type(x+464,y+34,198,36,link!=null && !link.Host?"跟随房主":professional?"建房模式  /  专业":"建房模式  /  标准",18,ui,Cyan,TextAnchor.MiddleRight);
            RoomVoiceHelp(x,y);
            if(Squad!=null){SquadPanel(x,y);if(Squad.Roster!=null)VoiceHud(canvasW);return;}
            var relay=link as RoomRelay;
            string heading=typingCode?(fourRoom?"四人双打    /    输入六位房间码":"好友单打    /    输入六位房间码"):localRoom?"请让两台电脑连接到同一局域网。": "创建房间后，把六位房间码发给好友。";
            if(link!=null)heading=link.Host?(relay!=null && !relay.Registered?"正在创建房间":"已创建房间，等待好友加入"):"正在连接房主";
            if(relay!=null && relay.Negotiating)heading="正在连接   /   P2P";
            Words(x+42,y+96,620,heading,19,Frost);
            string[] options=link==null?(typingCode?new[]{RoomCode(digits.PadRight(6,'_')),"加入房间","返回"}:
                localRoom?new[]{"创建直连房间","从剪贴板加入","切换本机地址     "+addresses[adapter],"返回"}:
                new[]{fourRoom?"创建双打房间":"创建单打房间","输入房间码","局域网直连   /   单打","联机姓名与球衣",fourRoom?"比赛模式      ‹    四人双打    ›":"比赛模式      ‹    双人单打    ›","返回"}):
                link.Host?new[]{relay==null?"复制邀请":"复制房间码","取消房间"}:new[]{"取消连接"};
            for(int i=0;i<options.Length;i++){
                var r=RoomRow(i);
                bool active=selected==i;
                Edge(r.x,r.y,r.width,r.height,active);
                Type(r.x+24,r.y,568,r.height,options[i],22,typingCode && i==0?roomCodeFont:menuFont,active?Ice:Color.white);
            }
            if(link!=null && link.Host){
                if(relay==null){
                    Words(x+42,y+329,616,"请把邀请发给好友。好友复制后，选择“从剪贴板加入”。",18,Frost);
                    Type(x+42,y+380,620,36,addresses[adapter]+"   /   TCP 45860",20,numberFont,Cyan);
                }else if(relay.Registered){
                    Type(x+42,y+317,620,90,RoomCode(relay.Invite),68,roomCodeFont,Ice,TextAnchor.MiddleCenter);
                    Words(x+42,y+413,620,"房间码仅发给好友，十分钟内有效",17,Frost,TextAnchor.MiddleCenter);
                }
            }
            KeyWords(x+42,y+468,620,roomNote,17,Cyan);
        }
        void RoomSelect(){
            if(Squad!=null){SquadSelect();return;}
            try{
                if(link==null){
                    if(typingCode){
                        if(selected==2){typingCode=false;selected=1;roomNote="";return;}
                        if(digits.Length!=6){roomNote="请输入六位数字";return;}
                        link=new RoomRelay(digits,addresses[adapter],MatchEndpoint,four:fourRoom){PreferDirect=media[13]!=0};typingCode=false;
                    }else if(!localRoom){
                        if(selected==4){fourRoom=!fourRoom;roomNote="建房和加入时请选相同模式";return;}
                        if(selected==5){LeaveRoom("");return;}
                        if(selected==3){Open(Page.Settings);SwitchTab(6);selected=2;return;}
                        if(selected==2){localRoom=true;selected=0;roomNote="";return;}
                        if(selected==1){typingCode=true;digits="";selected=0;roomNote="可按 Ctrl + V 粘贴，按 Enter 加入";return;}
                        link=new RoomRelay(null,addresses[adapter],MatchEndpoint,four:fourRoom){PreferDirect=media[13]!=0};
                    }else if(selected==2){adapter=(adapter+1)%addresses.Count;roomNote="";return;}
                    else if(selected==3){localRoom=false;selected=0;roomNote="";return;}
                    else if(selected==0){
                        link=new CourtLink(addresses[adapter],CourtLink.Port);
                        roomNote="点击复制邀请，只发给可信好友";
                    }else{
                        link=new CourtLink(GUIUtility.systemCopyBuffer);
                        roomNote="";
                    }
                    selected=0;if(link is RoomRelay)roomNote="";Application.runInBackground=true;
                }else if(link.Host && selected==0){
                    if(link is RoomRelay waiting && !waiting.Registered)return;
                    GUIUtility.systemCopyBuffer=link.Invite;
                    roomNote="邀请已复制";
                }else LeaveRoom("连接已取消");
            }catch(FormatException){roomNote="请先复制完整的好友邀请";}
            catch(SocketException){roomNote="无法创建房间，请切换本机地址或检查端口";}
        }
        void RoomUpdate(){
            try{
                if(link is RoomRelay route){
                    route.TickPeer();
                    if(route.Four && route.Registered && !registeredCard){
                        var p=PlayerLook(true,link.Host);
                        route.Send(KitPacket.Encode(p.tag,p.hand,p.build,p.kit,p.bat,p.line,p.tension,p.style,true));
                        registeredCard=true;
                    }
                }
                if(link!=null && link.Closed){
                    if(link is RoomRelay lost)Debug.LogWarning("Room transport "+lost.Failure);
                    LeaveRoom(page==Page.Room?"连接失败，请检查网络和房间码，或使用局域网直连":"连接已断开，请重新邀请");return;
                }
                if(page==Page.Room){
                    Lobby();
                    if(Squad?.Roster!=null && !Squad.Ready){
                        StartRoomVoice();
                        byte[] packet;
                        while((packet=link.Receive())!=null)ReceiveVoice(packet);
                        VoiceTick();
                    }
                    if(link!=null && link.Ready){
                        if(probeRoom)Debug.Log("ROOM_PATH "+(link is RoomRelay rv && rv.P2P?"P2P":ViaRelay?"relay":"LAN"));
                        if(Squad!=null)LoadTeam();
                        Begin(true);duel.FriendMatch(1);nextPacket=nextProbe=nextEdge=0;peerSeen=false;
                        for(int i=1;i<4;i++){lastSeatInput[i]=NowUI;nextSeatState[i]=0;}
                        pendingStroke=null;jumpSequence=0;lastDirection=Vector2.zero;lastSprint=lastHold=false;
                        if(Pairs){DressTeam();ClearTalkers();}else{requestedKit=Look.kit;SendCard();}
                        StartRoomVoice();
                        if(link.Host)SendState();
                        return;
                    }
                    if(Input.GetKeyDown(KeyCode.Escape)){
                        if(link==null && (typingCode || localRoom)){typingCode=localRoom=false;selected=0;roomNote="";return;}
                        LeaveRoom("");return;
                    }
                    if(typingCode){
                        bool paste=(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)||
                            Input.GetKey(KeyCode.LeftCommand)||Input.GetKey(KeyCode.RightCommand)) && Input.GetKeyDown(KeyCode.V);
                        if(paste)digits="";
                        string input=paste?GUIUtility.systemCopyBuffer:Input.inputString;
                        foreach(char c in input){
                            if(c>='0' && c<='9' && digits.Length<6)digits+=c;
                            if(c=='\b' && digits.Length>0)digits=digits.Substring(0,digits.Length-1);
                        }
                    }
                    int n=link==null?(typingCode?3:localRoom?4:6):Squad!=null?4:link.Host?2:1;
                    selected=(selected+n+MenuStep())%n;
                    Vector3 p=Input.mousePosition;
                    bool click=Input.GetMouseButtonDown(0);
                    if(click || (p-lastMouse).sqrMagnitude>1){
                        lastMouse=p;
                        for(int i=0;i<n;i++)if(RoomRow(i).Contains(new Vector2(p.x/unit,(Screen.height-p.y)/unit))){
                            selected=i;if(click){RoomSelect();return;}
                        }
                    }
                    if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))RoomSelect();
                    return;
                }
                if(!viewing && Input.GetKeyDown(KeyCode.Escape)){
                    if(NowUI<exitUntil){LeaveRoom("");return;}
                    exitUntil=NowUI+2;
                }
                VoiceTick();PlayFriends();
            }catch(Exception ex){
                Debug.LogWarning("Friend room: "+ex.GetType().Name);
                LeaveRoom("连接异常，已返回房间");
            }
        }
        void PlayFriends(){
            bool host=link.Host;
            var before=duel.State;
            bool choosing=duel.Toss!=TossPhase.Done;
            var previous=practice.Path;
            bool urgent=false;
            byte[] packet;bool received=false;
            double oldX=practice.X,oldZ=practice.Z,priorFlightTime=practice.Time;
            bool priorReady=duel.ReadyAway;
            while((packet=link.Receive())!=null){
                if(ReceiveVoice(packet))continue;
                if(!Pairs && packet.Length==9 && packet[0]==4){ReceiveCard(packet);continue;}
                received=true;
                if(host){
                    if(probeRoom && duel.Points==0 && duel.Rally==1 && !duel.Away.Armed.HasValue)
                        Debug.Log("FIRST_INPUT "+duel.Timer.ToString("F3"));
                    if(Pairs){
                        if(packet.Length!=52 || packet[0]<1 || packet[0]>3)continue;
                        var body=new byte[51];Buffer.BlockCopy(packet,1,body,0,51);
                        duel.AcceptControls(body,packet[0]);
                        lastSeatInput[packet[0]]=NowUI;
                        urgent|=body[22]!=0 || body[24]!=255 || body[50]!=0;
                    }else duel.AcceptControls(packet);
                    lastGuestInput=NowUI;
                }
                else {
                    int previousRound=duel.Round;
                    duel.Mirror(packet);
                    if(previousRound!=duel.Round){
                        basePlan=closePlan=0;pendingStroke=guestShot=null;
                        jumpSequence=pendingCall=0;remotePoseAge=lag=0;ResetAim();
                    }
                }
            }
            if(!Pairs && !kitConfirmed && kitAttempts<8 && NowUI>=retryKitAt)SendCard();
            if(!peerSeen){
                if(!received)return;
                peerSeen=true;
                if(probeRoom)Debug.Log("FRIEND_READY ms="+Mathf.RoundToInt(1000*(NowUI-opened)));
            }
            if(!Pairs && duel.FastPeer && NowUI>=nextProbe){
                if(probeRoom)Debug.Log("PEER_RTT "+Transport.Rtt);
                if(!(link is RoomRelay r) || r.Direct)Transport.Probe();
                nextProbe=NowUI+.5f;
            }
            if(!host && practice.Path!=previous && duel.State==RallyState.Play){
                if(duel.Service)speaker.PlayOneShot(launch,.72f);
                else CourtSound(duel.Hitter,duel.LastA?1:.72f);
            }
            if(duel.Show!=Segment.Live){
                if(!host && NowUI>=nextPacket){
                    link.Send(duel.Controls(0,0,false,false,false,null,0,0));nextPacket=NowUI+.08f;
                }
                // Guest sends inputs every 80 ms even during replay. If its main
                // thread stalls, hold the wipe while WebRTC attempts relay recovery.
                float silence=ReplaySilence();
                bool holdReplay=host && duel.Show==Segment.Replay && duel.PointSettled &&
                    silence>.5f && silence<6f && !Input.GetKeyDown(KeyCode.Space) && !Input.GetKeyDown(KeyCode.Return);
                DirectShow(host && !holdReplay);
                if(host && (NowUI>=nextPacket || duel.Show==Segment.Live)){
                    SendState();nextPacket=NowUI+(holdReplay?.1f:1f/30);
                }
                return;
            }
            if(paintedSegment!=Segment.Live){ClearScene();Present(true);}
            if(duel.State!=RallyState.Final && viewing){viewing=highlightOnly=false;Present(true);}
            if(choosing || duel.Toss!=TossPhase.Done){
                var choice=duel.Toss==TossPhase.Done?(TossChoice?)null:ReadToss();
                if(host && choice.HasValue)duel.Choose(true,choice.Value);
                if(choice.HasValue || choosing!=(duel.Toss!=TossPhase.Done) || NowUI>=nextPacket){
                    if(host)SendState();else link.Send(duel.Controls(0,0,false,false,false,null,0,0,choice));
                    nextPacket=NowUI+.06f;
                }
                Present(true);return;
            }
            CycleStats();
            if(duel.BreakSeconds>0)ChangePlan();
            if(duel.State==RallyState.Final && !duel.ReadyHome && !probeRoom && FilmInput()){
                if(NowUI>=nextPacket){
                    if(host)SendState();else link.Send(duel.Controls(0,0,false,false,false,null,0,0));
                    nextPacket=NowUI+.08f;
                }
                return;
            }
            if(duel.State!=RallyState.Final && Input.GetKeyDown(KeyCode.Tab)){broadcast=!broadcast;SetCamera(true);}
            if(Input.GetKeyDown(KeyCode.H))assists=!assists;
            bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
            if(probeRoom){
                if(host && duel.Round==1 && duel.Points==1 && duel.State==RallyState.Serve){
                    // Inject a late-rally winner to exercise the real replay transport.
                    duel.Film.Begin();duel.Rally=8;duel.Away.Stroke=Shot.Smash;
                    duel.Away.Contact=new V3(.5,2.66,-3.1);
                    duel.StartFlight(false,Flight.Guided(duel.Away.Contact,Shot.Smash,2.25,4.25));
                }
                if(duel.Round==1 && duel.State==RallyState.Serve && duel.Score.AServes && NowUI>=nextPacket)Hit(Shot.Clear);
                if(duel.BreakSeconds>0 || duel.State==RallyState.Final)enter=true;
            }
            bool jump=!probeRoom && Input.GetKeyDown(KeyCode.Space) && (duel.State==RallyState.Play || duel.Serving);
            if(enter && (duel.BreakSeconds>0 || duel.State==RallyState.Final))duel.ReadyHome=true;
            if(enter && duel.State==RallyState.Serve && duel.Score.AServes)Hit(Shot.Clear);
            ReadCall();
            if(!probeRoom && (duel.State==RallyState.Play || duel.State==RallyState.Serve))ReadStroke();
            float h=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float v=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            bool sprint=ShiftHeld;
            double dt=duel.BreakSeconds>0?Time.unscaledDeltaTime:Math.Min(.05,Time.deltaTime)*.85;
            if(probeRoom){
                h=v=0;sprint=false;
                if(!host && duel.Round==1 && duel.Points==0 && practice.Phase==Stage.Incoming){
                    // Brake before reaching the marker so delayed observations do not cause oscillation.
                    h=Mathf.Clamp((float)(practice.Landing.X-practice.X)*.8f,-1,1);
                    v=Mathf.Clamp((float)(practice.Landing.Z-practice.Z)*.8f,-1,1);
                    sprint=false;aim=new Vector2(1.25f,2.15f);if(NowUI>=nextPacket)guestShot=Shot.Drop;
                }
            }
            bool activePoint=duel.State==RallyState.Play || duel.State==RallyState.Serve;
            // End-of-game tables and heat maps are immutable. Send a heartbeat once
            // settled, while preserving immediate transitions, votes and replay events.
            bool table=Pairs && (duel.BreakSeconds>0 || duel.State==RallyState.Final) && duel.PointSettled && duel.Timer>.85;
            float cadence=table?.15f:Pairs?(activePoint?1f/60:1f/30):ViaRelay?(activePoint?1f/30:.12f):1f/60;
            // Send key edges promptly. Tiny analog changes use the normal cadence.
            var direction=new Vector2(Mathf.Round(h),Mathf.Round(v));
            bool changed=(duel.State==RallyState.Play || duel.State==RallyState.Serve) && NowUI>=nextEdge &&
                (direction!=lastDirection || sprint!=lastSprint || holdInput!=lastHold);
            if(changed){
                lastDirection=direction;lastSprint=sprint;lastHold=holdInput;
                nextEdge=NowUI+1f/60;
            }
            if(host){
                if(Pairs)for(int i=1;i<4;i++){
                    float limit=Mathf.Clamp(.24f+.0015f*Squad.RoundTrip(i),.32f,.8f);
                    if(NowUI-lastSeatInput[i]>limit)duel.StopMovement(i);
                }
                if(probeRoom && duel.Points>0)dt=.18;
                if(jump){if(duel.Serving)duel.ConfirmServer(true);else practice.Leap();}
                if(duel.ReadyHome && duel.ReadyAway){
                    if(duel.State==RallyState.Final){
                        int round=duel.Round+1;
                        Rematch(Environment.TickCount);duel.FriendMatch(round);if(Pairs)DressTeam();else duel.Away.LeftHanded=remoteCard?.hand==1;Entrance();
                    }else duel.SkipBreak();
                }
                if(before==RallyState.Serve && duel.State==RallyState.Play)speaker.PlayOneShot(launch,.72f);
                UpdateRally(dt,h,v,sprint);
                bool transition=priorReady!=duel.ReadyAway || before!=duel.State || previous!=practice.Path;
                if(urgent || enter || transition || changed || jump || NowUI>=nextPacket){
                    duel.SyncChances=Pairs || gotKit;
                    bool edge=urgent || transition || changed || jump || enter;
                    int bytes=SendState(edge);nextPacket=NowUI+cadence;
                    if(probeRoom && previous!=practice.Path && practice.Path!=null && duel.Points==0)
                        Debug.Log("FLIGHT_BYTES "+bytes+" samples="+practice.Path.Path.Count);
                }
            }else{
                if(before!=RallyState.Play || duel.State!=RallyState.Play || previous!=practice.Path){
                    pendingStroke=null;jumpSequence=0;
                }
                if(pendingCall!=0 || guestShot.HasValue || jump || changed || (enter && !probeRoom) || NowUI>=nextPacket){
                    link.Send(duel.Controls(h,v,sprint,jump,holdInput,guestShot,aim.x,aim.y,null,pendingCall));pendingCall=0;
                    if(duel.FastPeer && guestShot.HasValue && practice.Phase==Stage.Incoming){
                        pendingStroke=guestShot;pendingAim=aim;strokeSequence=duel.InputSequence;
                    }
                    if(duel.FastPeer && jump && duel.State==RallyState.Play && practice.Jump>.72){
                        pendingJump=0;jumpSequence=duel.InputSequence;
                    }
                    guestShot=null;nextPacket=NowUI+(table?cadence:Pairs?(direction!=Vector2.zero || holdInput?.04f:.075f):cadence);
                }
                // Preview the local windup until the host acknowledges this input.
                // Contact, flight, stamina and score are always reconciled to the host.
                if(duel.Acknowledged>=strokeSequence)pendingStroke=null;
                if(pendingStroke.HasValue)practice.Request(pendingStroke.Value,pendingAim.x,pendingAim.y);
                if(duel.Acknowledged>=jumpSequence)jumpSequence=0;
                if(duel.State==RallyState.Play){
                    if(jumpSequence!=0){
                        practice.Jump=pendingJump;pendingJump+=dt;
                    }
                    if(before==RallyState.Play && Math.Abs(oldX-practice.X)+Math.Abs(oldZ-practice.Z)<.8){
                        practice.X+=(oldX-practice.X)*.67;practice.Z+=(oldZ-practice.Z)*.67;
                    }
                    // Move also advances the shuttle clock. Reconcile jitter on the same
                    // flight only, never carry predicted time through a change of striker.
                    double hostTime=practice.Time;
                    lag+=dt;
                    while(lag>=Practice.Tick){practice.Move(h,v,sprint);lag-=Practice.Tick;}
                    if(Pairs){
                        if(received)lastFlightSample=hostTime;
                        if(previous==practice.Path && received){
                            double drift=priorFlightTime-hostTime;
                            if(Math.Abs(drift)<.075)practice.Time=hostTime+dt+.68*drift;
                        }
                        practice.Time=Math.Min(practice.Time,lastFlightSample+.075);
                    }
                }
                else if(!received && duel.State!=RallyState.Serve){
                    // Interpolate visual clocks only. State changes always come from the host.
                    duel.Timer+=dt;
                    if(duel.BreakSeconds>0)duel.Timer=Math.Min(duel.Timer,Singles.BreakIntro+duel.BreakSeconds-.001);
                }
                // The local player advances every tick. Bridge only the other three
                // poses between host snapshots and stop predicting if packets stall.
                remotePoseAge=received || duel.State!=RallyState.Play?0:Math.Min(.04,remotePoseAge+dt);
                PredictReturn();
                Present(before!=duel.State && duel.State==RallyState.Serve);
            }
        }
    }
}
