const fs = require('node:fs')
const path = require('node:path')
const crypto = require('node:crypto')

const library = path.resolve(__dirname,'../../libraries/miniwow')
const read = file => JSON.parse(fs.readFileSync(file,'utf8').replace(/^\uFEFF/,''))
const hash = bytes => crypto.createHash('sha256').update(bytes).digest('hex')
const model = h => h.战斗模型.split('/').pop().replace(/^hero_/,'')
const exists = file => !!fs.statSync(file,{throwIfNoEntry:false})?.isFile()

function inside(root, name) {
  root=path.resolve(root)
  const file = path.resolve(root,name)
  const rel = path.relative(root,file)
  if (!rel || rel.startsWith('..') || path.isAbsolute(rel)) throw Error('路径超出目录 '+name)
  for (let dir=file;path.relative(root,dir)!=='';dir=path.dirname(dir)){
    if(path.dirname(dir)===dir)throw Error('无法定位工作区 '+root)
    if (fs.lstatSync(dir,{throwIfNoEntry:false})?.isSymbolicLink()) throw Error('跳过链接 '+dir)
  }
  return file
}
function save(file, data) {
  fs.mkdirSync(path.dirname(file),{recursive:true})
  const temp = file+'.'+crypto.randomUUID()+'.tmp'
  fs.writeFileSync(temp,data,{flag:'wx'})
  fs.renameSync(temp,file)
}
module.exports={library,read,hash,model,exists,inside,save}
