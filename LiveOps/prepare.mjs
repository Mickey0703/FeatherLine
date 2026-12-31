import {readFileSync} from 'node:fs'
import {resolve,dirname} from 'node:path'
import {createHash} from 'node:crypto'
import {validate,validateMedia} from './api.mjs'

const source=process.argv[2]
const event=JSON.parse(readFileSync(source,'utf8').replace(/^\uFEFF/,''))
const files={}
for(const key of ['start','end']){
  if(typeof event[key]==='string'){
    if(!/(Z|[+-]\d\d:\d\d)$/.test(event[key]))throw Error('Timestamp needs an explicit time zone')
    event[key]=Date.parse(event[key])/1000
  }
}
for(const kind of ['png','wav','mesh']){
  const path=event[kind]
  if(!path||/^[a-f0-9]{64}\.(png|wav|mesh)$/.test(path))continue
  files[kind]=resolve(dirname(source),path)
  const buf=readFileSync(files[kind])
  if(buf.length>2097152)throw Error('File too large')
  validateMedia(kind,buf)
  event[kind]=createHash('sha256').update(buf).digest('hex')+'.'+kind
}
validate(event)
console.log(JSON.stringify({event,files}))