const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {loadImage}=require('@napi-rs/canvas');
const {approved}=require('./design.cjs');
const {validate}=require('./design-model.cjs');
const {hash,read,save,exists}=require('./library.cjs');
const {fit}=require('./assembly-model.cjs');
const {draw,structure,compare}=require('./assembly-view.cjs');

function merge(previous,patch,cut){
  const obj=v=>v!==null&&typeof v==='object'&&!Array.isArray(v);
  assert(obj(patch)&&Object.keys(patch).every(k=>['parts','drivers'].includes(k)),'输入仅支持 parts、drivers');
  for(const k of Object.keys(patch))assert(obj(patch[k]),k+' 应为对象');
  const parts=new Map(Object.entries(previous?.config.parts??{}));
  for(const [id,value] of Object.entries(patch.parts??{})){
    assert(cut.parts.some(c=>c.id===id),'未知零件 '+id);
    if(value===null)parts.delete(id);
    else{
      assert(obj(value),'零件校正应为对象 '+id);
      parts.set(id,value);
    }
  }
  for(const id of parts.keys()){
    if(Object.hasOwn(patch.parts??{},id))continue;
    const current=cut.parts.find(c=>c.id===id),old=previous.parts.find(c=>c.id===id);
    assert(current&&current.sha256===old?.sha256,'换件后需重测或清空校正 '+id);
  }
  return {parts:Object.fromEntries(parts),drivers:{...previous?.config.drivers,...patch.drivers}};
}
function write(path,data){
  if(!exists(path)||!fs.readFileSync(path).equals(data))save(path,data);
}
async function run([cmd,...args]){
  const review=cmd==='compare'||cmd==='load';
  const options={project:{type:'string'}};
  if(!review)options.input={type:'string'};
  const {values:opt}=parseArgs({args,options});
  const {file,bytes,w,h,source}=await approved(opt.project);
  const design=read(file('design/design.json')),cut=read(file('cut/parts.json'));
  assert(Object.keys(source).every(k=>source[k]===design.source[k]),'原画与设计不一致');
  validate(design,w,h);
  const designSHA256=hash(JSON.stringify(design)),cutSHA256=hash(JSON.stringify(cut));
  assert(cut.designSHA256===designSHA256,'切件与设计不同版，请重做 06');
  for(const p of cut.pages){
    const [v,n]=p.page.split('/');
    assert(/^(current|\d{3,})$/.test(v)&&/^generated(?:-[12])?\.png$/.test(n),'未知切件来源');
    const root=v==='current'?'layout/':'layout/history/'+v+'/';
    const layout=read(file(root+'layout.json'));
    assert(layout.designSHA256===designSHA256&&layout.generation?.[p.request]?.sha256===p.sha256&&
      hash(fs.readFileSync(file(root+n)))===p.sha256,'生成来源已变化，请重做 06');
  }
  const images=new Map();
  for(const c of cut.parts){
    assert(c.file&&c.box,'缺少实际附件 '+c.id);
    const buf=fs.readFileSync(file('cut/'+c.file));
    assert(hash(buf)===c.sha256,'附件被修改 '+c.id);
    const img=await loadImage(buf);
    assert(c.box[2]===img.width&&c.box[3]===img.height,'附件大小不符 '+c.id);
    images.set(c.id,img);
  }
  const json=file('assemble/assembly.json'),old=exists(json)?read(json):null;
  const assembled=file('assemble/assembled.png'),structurePath=file('assemble/structure.png');
  const previous=old?.designSHA256===designSHA256?old:null;
  if(review)assert(previous?.cutSHA256===cutSHA256,'先对当前选件执行 assemble');
  if(old&&!previous&&!opt.input)throw Error('设计已变化，请复核后用 --input 提交新校正，空对象表示重新初拼');
  const patch=opt.input==='-'?JSON.parse(fs.readFileSync(0,'utf8').replace(/^\uFEFF/,'')):opt.input?read(opt.input):{};
  const config=merge(previous,patch,cut);
  const model=fit(design,cut,config);
  const current=draw(design,model,images),png=current.toBuffer('image/png');
  const data={designSHA256,cutSHA256,config,...model,assembledSHA256:hash(png)};
  const warnings=[...(cut.problems??[]),...cut.parts.filter(c=>c.review).map(c=>'复查切件 '+c.id)];
  if(review){
    assert(JSON.stringify(old)===JSON.stringify(data)&&hash(fs.readFileSync(assembled))===data.assembledSHA256,'拼装无法复现，请核对记录和图片');
    if(cmd==='load')return {file,bytes,design,images,model:data,warnings};
    const initial=draw(design,model,images,'initial');
    const {stats,png:board}=await compare(design,model,bytes,initial,current);
    const path=file('assemble/compare.png');
    write(path,board);
    return {path,review:stats.review,warnings,...stats};
  }
  if(exists(assembled))assert(hash(fs.readFileSync(assembled))===old?.assembledSHA256,'保留已修改的拼装图');
  const skeleton=structure(design,model,current);
  write(assembled,png);write(structurePath,skeleton);
  write(json,Buffer.from(JSON.stringify(data,null,2)+'\n'));
  return {json,assembled,structure:structurePath,layers:model.order.length,variants:model.parts.length-model.order.length,
    calibrated:Object.keys(config.parts),warnings,gaps:model.parts.flatMap(r=>r.links.filter(l=>l.error>.01).map(l=>[r.id,l.joint,l.error]))};
}
module.exports={run,merge};
