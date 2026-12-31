import {api} from '../../LiveOps/api.mjs'
import {createServer} from 'node:http'
const values=new Map(),db={get:k=>values.get(k),put:(k,v)=>values.set(k,v)}
const token=crypto.randomUUID()
async function post(path,data){
 const body=JSON.stringify(data)
 const r=await api(new Request('http://127.0.0.1:8789/admin/'+path,{method:'POST',headers:{authorization:'Bearer '+token,'content-length':String(Buffer.byteLength(body))},body}),db,token)
 if(!r.ok)throw Error(await r.text())
 return r.json()
}
const {name}=await post('upload/mesh',{vertices:[0,0,0,1,0,0,0,1,0],triangles:[0,1,2],yaw:[0,10,20,10]})
const t=Math.floor(Date.now()/1000)
await post('save',{id:'probe',title:'球场挑战',message:'这是仅供本机验证的限时活动。',start:t-1,end:t+3600,trigger:'home',goal:3,
 color:'#76efd2',kit:3,mode:1,level:3,effect:'snow',motion:'spin',win:false,reward:'验证称号',rule:'power',png:'',wav:'',mesh:name})
createServer(async(req,res)=>{
 const r=await api(new Request('http://127.0.0.1:8789'+req.url,{method:req.method,headers:req.headers,...(req.method==='POST'?{body:req,duplex:'half'}:{})}),db,token)
 res.writeHead(r.status,Object.fromEntries(r.headers));res.end(Buffer.from(await r.arrayBuffer()))
}).listen(8789,'127.0.0.1')
setTimeout(()=>process.exit(),60000)
