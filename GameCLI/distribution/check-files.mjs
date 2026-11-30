import {readFile} from 'node:fs/promises';
import {resolve,join,relative,isAbsolute} from 'node:path';
import {createHash} from 'node:crypto';
const root=resolve(process.argv[2]||'.'), manifest=JSON.parse(await readFile(join(root,'release.json'),'utf8'));
if(manifest.format!=='gamecli-distribution/1'||process.platform!=='win32'||process.arch!=='x64')throw Error('仅支持 Windows x64 安装包');
if(process.version!==manifest.node)throw Error('Node 版本与发行包不一致');
for(const file of manifest.files) {
  const path=resolve(root,file.path), rel=relative(root,path);
  if(rel.startsWith('..')||isAbsolute(rel))throw Error('Invalid manifest path');
  const bytes=await readFile(path);
  if(bytes.length!==file.size||createHash('sha256').update(bytes).digest('hex')!==file.sha256)throw Error('文件损坏或版本不一致: '+file.path);
}
console.log(JSON.stringify({passed:true,files:manifest.files.length,commit:manifest.commit,node:process.version}));
