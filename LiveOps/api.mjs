const json=(data,status=200)=>Response.json(data,{status,headers:{'Cache-Control':'no-store'}})
const kinds=['png','wav','mesh']
const ref=/^[a-f0-9]{64}\.(png|wav|mesh)$/
const id=/^[a-z0-9_-]{1,48}$/
function check(ok,error='参数无效'){if(!ok)throw new Error(error)}
const range=(n,min,max)=>Number.isInteger(n)&&n>=min&&n<=max
export function validate(e){
  check(id.test(e.id)&&typeof e.id==='string','编号仅允许小写英文、数字、下划线和短横线')
  for(const [k,n] of Object.entries({title:22,message:52,reward:12}))
    check(typeof e[k]==='string'&&e[k].length<=n&&!/[<>\u0000-\u001f]/.test(e[k]),'请检查文案长度和特殊符号')
  check(e.title.trim()&&range(e.start,1,4102444800)&&range(e.end,e.start+1,4102444800),'请检查标题和起止时间')
  check(['home','score','rally','secret'].includes(e.trigger)&&range(e.goal,1,99))
  check(/^#[0-9a-f]{6}$/i.test(e.color)&&range(e.kit,0,4)&&[0,1,3].includes(e.mode)&&range(e.level,0,4))
  check(['none','snow','burst'].includes(e.effect)&&['none','spin','bob'].includes(e.motion))
  check(['standard','power','stamina'].includes(e.rule))
  check(e.mode!==0||e.rule==='standard','自定义规则需要开启挑战')
  check(typeof e.win==='boolean'&&(!e.win||e.mode>0)&&(!e.mode||e.trigger==='home'),'挑战需要主菜单入口，胜场奖励需要启用挑战')
  for(const k of kinds) check(e[k]===''||(ref.test(e[k])&&e[k].endsWith('.'+k)))
  check(Object.keys(e).length===19,'字段不匹配')
}
export function validateMedia(k,b){
  const v=new DataView(b.buffer,b.byteOffset,b.length)
  if(k==='png')check(b.length>=33&&v.getUint32(0)===0x89504e47&&v.getUint32(4)===0xd0a1a0a&&range(v.getUint32(16),1,2048)&&range(v.getUint32(20),1,2048),'PNG 最大 2048 × 2048')
  else if(k==='wav'){
    check(b.length>=46&&v.getUint32(0)===0x52494646&&v.getUint32(8)===0x57415645&&v.getUint32(12)===0x666d7420&&v.getUint32(16,true)===16&&v.getUint16(20,true)===1&&v.getUint16(22,true)===1&&range(v.getUint32(24,true),8000,48000)&&v.getUint16(34,true)===16&&v.getUint32(36)===0x64617461&&v.getUint32(40,true)===b.length-44&&b.length%2===0,'需要标准 44 字节头的单声道 PCM16 WAV')
  }else{
    check(k==='mesh'&&b.length<=256000)
    const {vertices,triangles,yaw}=JSON.parse(new TextDecoder().decode(b))
    if(yaw!==undefined)check(Array.isArray(yaw)&&range(yaw.length,2,720)&&yaw.every(n=>Number.isFinite(n)&&Math.abs(n)<=360),'旋转动画参数无效')
    check(Array.isArray(vertices)&&Array.isArray(triangles)&&vertices.length>=9&&vertices.length<=18000&&vertices.length%3===0&&vertices.every(x=>Number.isFinite(x)&&Math.abs(x)<=2)&&triangles.length>=3&&triangles.length<=36000&&triangles.length%3===0&&triangles.every(x=>range(x,0,vertices.length/3-1)),'模型顶点或面索引无效')
  }
}
export async function api(req,db,token,now=Math.floor(Date.now()/1000)){
  const path=new URL(req.url).pathname, method=req.method
  try{
    if(path.startsWith('/admin/')&&(!token||token.length<32||req.headers.get('authorization')!=='Bearer '+token))return json({error:'管理密钥无效'},401)
    if(path.startsWith('/media/')&&method==='GET'){
      const name=path.slice(7)
      check(ref.test(name))
      const count=await db.get(name)
      if(!count)return json({},404)
      const parts=[]
      for(let i=0;i<count;i++)parts.push(await db.get(name+':'+i))
      return new Response(new Blob(parts),{headers:{'Content-Type':'application/octet-stream','Cache-Control':'public,max-age=31536000,immutable','X-Content-Type-Options':'nosniff'}})
    }
    if(path.startsWith('/admin/upload/')&&method==='POST'){
      const k=path.slice(14)
      check(range(Number(req.headers.get('content-length')),1,2097152),'文件上限 2 MiB')
      const b=new Uint8Array(await req.arrayBuffer())
      check(b.length<=2097152)
      validateMedia(k,b)
      const name=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('')+'.'+k
      let i=0
      for(let p=0;p<b.length;p+=96000)await db.put(name+':'+i++,b.slice(p,p+96000))
      await db.put(name,i)
      return json({name})
    }
    const events=await db.get('events')||[]
    const active=events.filter(e=>e.start<=now&&now<e.end)
    if(path==='/live'&&method==='GET')return json({now,events:active})
    if(path==='/admin/events'&&method==='GET')return json(events)
    if(method!=='POST'||!['/claim','/admin/save','/admin/remove'].includes(path))return json({},404)
    check(range(Number(req.headers.get('content-length')),1,8192))
    const data=await req.json()
    if(path==='/claim'){
      const e=active.find(x=>x.id===data.id)
      if(!e?.reward||typeof data.profile!=='string'||data.revision!==e.revision||!(/^[a-f0-9]{32}$/.test(data.profile))||(e.win&&data.won!==true))return json({},403)
      const key='claim:'+data.profile+':'+e.id
      const existing=await db.get(key)
      if(existing)return json(existing)
      const grant={id:e.id,reward:e.reward}
      await db.put(key,grant)
      return json(grant)
    }
    check(typeof data.id==='string'&&id.test(data.id))
    const next=events.filter(e=>e.id!==data.id)
    if(path==='/admin/save'){
      validate(data)
      check(next.length<64&&!next.some(e=>e.start<data.end&&data.start<e.end),'档期冲突或活动数超过 64')
      for(const k of kinds)if(data[k])check(await db.get(data[k]),'素材不存在')
      next.push({...data,revision:crypto.randomUUID()})
    }
    await db.put('events',next)
    return json(next)
  }catch(error){return json({error:error.message},400)}
}
