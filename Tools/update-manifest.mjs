// Generate alongside the complete ZIPs. This script does not upload or publish anything.
import { createHash } from 'node:crypto';
import { createReadStream } from 'node:fs';
import { stat, writeFile } from 'node:fs/promises';
import { join } from 'node:path';

const [tag, dir='Builds', dest=dir]=process.argv.slice(2);
if(!/^v\d+\.\d+(?:\.[1-9]\d*)?$/.test(tag)) throw Error("Expected a stable tag such as v1.1 or v1.1.1");
const assets=[];
for(const platform of ['Windows-x64','macOS-Universal']){
  const name='FeatherLine-'+tag+'-'+platform+'.zip';
  const source=join(dir,name);
  const hash=createHash('sha256');
  for await (const chunk of createReadStream(source)) hash.update(chunk);
  assets.push({name,state:'uploaded',size:(await stat(source)).size,digest:'sha256:'+hash.digest('hex'),
    browser_download_url:'https://github.com/Mickey0703/FeatherLine/releases/download/'+tag+'/'+name});
}
await writeFile(join(dest,'FeatherLine-update.json'),JSON.stringify({tag_name:tag,assets},null,2)+'\n');
console.log(tag,assets.map(a=>a.name+' '+a.digest).join('\n'));
