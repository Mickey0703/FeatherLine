const $=id=>document.getElementById(id), form=$('editor'), f=form.elements
const types={png:'菜单图片 · PNG',wav:'触发音效 · WAV',mesh:'场馆模型 · JSON'}
let files={},url
const statusText=t=>$('status').textContent=t
async function call(path,body){
  const r=await fetch('/admin/'+path,{headers:{Authorization:'Bearer '+$('token').value.trim()},...(body?{method:'POST',body:body instanceof File?body:JSON.stringify(body)}:{})})
  const result=await r.json()
  if(!r.ok)throw Error(result.error)
  return result
}
function preview(){
  $('headline').textContent=f.title.value||'活动标题'
  $('copy').textContent=f.message.value
  $('when').textContent=[f.start.value,f.end.value].join(' — ').replaceAll('T',' ')
  $('prize').textContent=f.reward.value?'限定称号　'+f.reward.value:''
  $('preview').style.borderColor=f.color.value
  URL.revokeObjectURL(url)
  url=$('png').files[0]?URL.createObjectURL($('png').files[0]):''
  $('cover').hidden=!url&&!files.png
  if(!$('cover').hidden)$('cover').src=url||'/media/'+files.png
}
for(const [k,label] of Object.entries(types)){
  const row=document.createElement('section')
  row.innerHTML='<label>'+label+'<input type="file" id="'+k+'" accept=".'+(k==='mesh'?'json':k)+'"></label><button type="button">清除</button>'
  row.lastChild.onclick=()=>{files[k]='';$(k).value='';row.lastChild.textContent='清除';preview()}
  $('media').append(row)
}
const indexes=['kit','level']
function edit(e={}){
  form.reset();files={}
  for(const k in types){
    files[k]=e[k]||''
    $(k).parentElement.nextSibling.textContent=files[k]?'移除已有素材':'清除'
  }
  for(const [k,v] of Object.entries(e)){
    if(k==='revision'||k in types)continue
    if(k==='mode')f.mode.value=v>=3?'3':v>0?'1':'0'
    else if(indexes.includes(k)||k==='win')f[k].selectedIndex=Number(v)
    else if(k==='start'||k==='end'){
      const d=new Date(v*1000)
      f[k].value=new Date(+d-d.getTimezoneOffset()*60000).toISOString().slice(0,16)
    }else f[k].value=v
  }
  preview()
}
function list(events){
  $('list').replaceChildren()
  for(const e of events.sort((a,b)=>a.start-b.start)){
    const b=document.createElement('button'), t=Date.now()/1000
    b.textContent=(t<e.start?'待开始':t<e.end?'进行中':'已结束')+'　'+e.title
    b.onclick=()=>edit(e)
    $('list').append(b)
  }
  statusText((location.hostname==='127.0.0.1'?'本地临时环境':'已连接')+' · '+events.length+' 个档期')
}
function run(fn){return async event=>{event.preventDefault();try{await fn()}catch(e){statusText(e.message)}}}
$('connect').onclick=run(async()=>list(await call('events')))
$('reset').onclick=()=>edit()
$('remove').onclick=run(async()=>{
  if(f.id.value&&confirm('确认下架 '+f.id.value+'？')){list(await call('remove',{id:f.id.value}));edit()}
})
form.oninput=preview
form.onsubmit=run(async()=>{
  const data=Object.fromEntries(new FormData(form))
  for(const k of indexes)data[k]=f[k].selectedIndex
  data.mode=Number(f.mode.value)
  data.win=!!f.win.selectedIndex
  data.goal=Number(data.goal)
  for(const k of ['start','end'])data[k]=new Date(data[k]).getTime()/1000
  if(!confirm('确认向 '+location.host+' 发布 '+data.title+'？'))return
  for(const k in types){
    const file=$(k).files[0]
    data[k]=file?(await call('upload/'+k,file)).name:files[k]
  }
  list(await call('save',data));edit(data)
})
edit()