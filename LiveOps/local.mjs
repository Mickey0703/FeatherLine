import {createServer} from 'node:http'
import {readFile} from 'node:fs/promises'
import {randomBytes} from 'node:crypto'
import {api} from './api.mjs'
const secret=randomBytes(24).toString('hex'), values=new Map()
const db={get:k=>values.get(k),put:(k,v)=>values.set(k,v)}
createServer(async(req,res)=>{
  try{
    if(['/','/app.js'].includes(req.url)){
      res.setHeader('Content-Type',req.url==='/'?'text/html; charset=utf-8':'text/javascript')
      return res.end(await readFile(new URL('./public/'+(req.url==='/'?'index.html':'app.js'),import.meta.url)))
    }
    const request=new Request('http://127.0.0.1:8789'+req.url,{method:req.method,headers:req.headers,...(req.method==='POST'?{body:req,duplex:'half'}:{})})
    const response=await api(request,db,secret)
    res.writeHead(response.status,Object.fromEntries(response.headers))
    res.end(Buffer.from(await response.arrayBuffer()))
  }catch{res.writeHead(400);res.end()}
}).listen(8789,'127.0.0.1',()=>console.log('本地预览 http://127.0.0.1:8789  临时密钥',secret))
