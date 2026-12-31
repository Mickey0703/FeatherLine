import test from 'node:test'
import assert from 'node:assert/strict'
import {api} from './api.mjs'
const token='x'.repeat(40)
const event={id:'probe',title:'验证',message:'局内提示',start:100,end:200,trigger:'home',goal:3,
 color:'#ffeeaa',kit:2,mode:1,level:3,effect:'burst',motion:'spin',win:true,reward:'冠军',rule:'power',png:'',wav:'',mesh:''}
function fixture(){
  const store=new Map()
  return async(path,body,now=100,auth=token)=>{
    const bytes=body instanceof Uint8Array?body:body?Buffer.from(JSON.stringify(body)):null
    const req=new Request('https://test.invalid/'+path,{method:bytes?'POST':'GET',body:bytes,
      headers:{authorization:'Bearer '+auth,'content-length':String(bytes?.length||0)}})
    const r=await api(req,{get:k=>store.get(k),put:(k,v)=>store.set(k,v)},token,now)
    return [r.status,r.ok&&path.startsWith('media/')?Buffer.from(await r.arrayBuffer()):await r.json()]
  }
}
test('管理鉴权、空列表、起止边界、冲突、撤回',async()=>{
  const call=fixture()
  assert.equal((await call('admin/save',event,100,''))[0],401)
  assert.deepEqual((await call('live'))[1].events,[])
  assert.equal((await call('admin/save',event))[0],200)
  assert.equal((await call('admin/save',{...event,id:'other'}))[0],400)
  for(const t of [99,100,199,200])assert.equal((await call('live',null,t))[1].events.length,Number(t>=100&&t<200))
  assert.equal((await call('admin/save',{...event,id:'later',start:200,end:300}))[0],200)
  await call('admin/remove',{id:event.id})
  assert.deepEqual((await call('live'))[1].events,[])
})
test('领奖验证、重复提交、过期和旧版本',async()=>{
  const call=fixture()
  const [, [e]]=await call('admin/save',event)
  const body={profile:'a'.repeat(32),revision:e.revision,id:e.id,won:false}
  assert.equal((await call('claim',body))[0],403)
  body.won=true
  for(let i=0;i<2;i++)assert.deepEqual(await call('claim',body),[200,{id:e.id,reward:e.reward}])
  assert.equal((await call('claim',body,200))[0],403)
  await call('admin/save',event)
  assert.equal((await call('claim',body))[0],403)
})
test('素材上传、读取、校验和拒绝非法规则',async()=>{
  const call=fixture()
  const mesh=Buffer.from(JSON.stringify({vertices:[0,0,0,1,0,0,0,1,0],triangles:[0,1,2]}))
  const [,file]=await call('admin/upload/mesh',mesh)
  assert.deepEqual(await call('media/'+file.name),[200,mesh])
  assert.equal((await call('admin/save',{...event,mesh:file.name}))[0],200)
  for(const k of ['png','wav','mesh','js'])assert.equal((await call('admin/upload/'+k,Buffer.from('invalid')))[0],400)
  for(const change of [{rule:'script'},{title:'<b>'},{kit:9},{level:-1},{mode:0},{mesh:'../file'},{trigger:'score'},{png:'a'.repeat(64)+'.png'}])
    assert.equal((await call('admin/save',{...event,...change}))[0],400)
})
test('隐藏彩蛋与触发领奖',async()=>{
  const call=fixture()
  for(const trigger of ['secret','score','rally']){
    const [status,[e]]=await call('admin/save',{...event,trigger,mode:0,win:false,rule:'standard'})
    assert.equal(status,200)
    assert.equal((await call('claim',{id:e.id,revision:e.revision,profile:'f'.repeat(32)}))[0],200)
  }
})