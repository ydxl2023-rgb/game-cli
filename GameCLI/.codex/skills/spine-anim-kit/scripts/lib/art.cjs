const fs=require('node:fs');
const path=require('node:path');
const {parseArgs}=require('node:util');
const {PNG}=require('pngjs');
const {read,hash,inside,exists,save}=require('./library.cjs');
const {reference,number}=require('./art-reference.cjs');
const {inspect}=require('./art-image.cjs');
const {board}=require('./art-board.cjs');

function metadata(input,ref) {
  if (input===undefined) return {};
  const meta=input==='-' ? JSON.parse(fs.readFileSync(0,'utf8').replace(/^\uFEFF/,'')) : read(input);
  if (!meta || Array.isArray(meta) || typeof meta!=='object' ||
      Object.keys(meta).some(k=>!['generation','points'].includes(k))) throw Error('输入只支持 generation 和 points');
  if ('generation' in meta) {
    const gen=meta.generation;
    if (typeof gen?.prompt!=='string'|| !gen.prompt.trim() || !Array.isArray(gen.images) || !gen.images.length) {
      throw Error('请提供实际提交的 generation.prompt 和 generation.images');
    }
    gen.images=gen.images.map(file=>{
      if (typeof file!=='string'||!file.trim()) throw Error('参考图路径无效');
      return {file:path.resolve(file),sha256:hash(fs.readFileSync(file))};
    });
    if (!gen.images.some(i=>i.sha256===ref.sha256)) throw Error('实际输入缺少当前主参考，请核对取景参数');
  }
  return meta;
}

function review(files,previous,opt,context) {
  if (!previous || (opt.status!=='rejected' && previous.context!==context)) throw Error('缺少同版对照图，请重新执行 art compare');
  if (!['approved','rejected'].includes(opt.status) || !opt.notes?.trim()) throw Error('请指定 approved 或 rejected 并提供 --notes');
  for (const [file,expected] of [[files.original,previous.originalSHA256],[files.compare,previous.compareSHA256]]) {
    if (hash(fs.readFileSync(file))!==expected) throw Error('原画或对照图已变化，请重新对照');
  }
  previous.review={status:opt.status,notes:opt.notes};
  if (previous.context!==context) previous.review.contextChanged=true;
  save(files.json,JSON.stringify(previous,null,2)+'\n');
  return {...files,review:previous.review};
}

async function run([cmd,...args]) {
  const common=cmd==='show'?['project']:['project','action','time','size','padding'];
  const rest=cmd==='reference'?['role']:cmd==='compare'?['image','height','input','status','notes']:cmd==='show'?[]:null;
  if (!rest) throw Error('请使用 art reference 或 art compare');
  const options=Object.fromEntries([...common,...rest].map(name=>[name,{type:'string'}]));
  const {values:opt}=parseArgs({args,options});
  if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(opt.project||'')) throw Error('请指定有效的 --project');
  const root=inside('.', 'output/spine-anim-kit/'+opt.project);
  const project=read(inside(root,'project.json'));
  const report=read(inside(root,'reference/reference.json'));
  if (project.id!==opt.project || report.project!==project.id) throw Error('项目与参考不一致');
  if (cmd==='reference') return reference(report,opt);

  const files={original:inside(root,'art/original.png'),compare:inside(root,'art/compare.png'),json:inside(root,'art/art.json')};

  const previous=exists(files.json)?read(files.json):null;
  const context=require('./project.cjs').artContext(project,report,previous?.context);
  if(cmd==='show'){
    if(previous?.context!==context||previous.project!==project.id||
      hash(fs.readFileSync(files.original))!==previous.originalSHA256||
      hash(fs.readFileSync(files.compare))!==previous.compareSHA256)throw Error('请先用 art compare 生成同版原画对照');
    return {path:files.compare,mode:previous.mode,metrics:previous.metrics,review:previous.review};
  }
  if ('status' in opt || 'notes' in opt) {
    if (Object.keys(opt).some(k=>!['project','status','notes'].includes(k))) throw Error('请先查看对照图，再单独记录验收');
    return review(files,previous,opt,context);
  }
  if (previous?.review.status==='approved') throw Error('已验收原画受保护，返修前请先记录 rejected 及原因');
  for (const [file,expected] of [[files.original,previous?.originalSHA256],[files.compare,previous?.compareSHA256]]) {
    if (exists(file) && hash(fs.readFileSync(file))!==expected) throw Error('保留未登记或已修改文件 '+file);
  }
  if (!opt.image) throw Error('请指定 --image');
  const ref=reference(report,opt);
  const meta=metadata(opt.input,ref);
  const art=await inspect(opt.image);
  if (previous?.generation && previous.source.SHA256===art.info.SHA256 && !meta.generation) {
    if (previous.reference.sha256!==ref.sha256) throw Error('同稿更换参考，请核实原始生图记录');
    meta.generation=previous.generation;
  }
  const height=opt.height??report.references.find(r=>r.role==='main').displayHeight;
  const display=height==null?null:number(height,1,1024,'--height');
  const result=await board(await inspect(ref.file),art,meta.points,display);
  const original=art.image.format==='png'?art.bytes:PNG.sync.write(art.image);
  const record={
    project:project.id,context,reference:ref,source:{file:path.resolve(opt.image),...art.info},
    mode:meta.generation?'generated':'existing',...meta,displayHeight:display,
    alignment:meta.points?'body':'bounds',metrics:result.metrics,
    originalSHA256:hash(original),compareSHA256:hash(result.png),review:{status:'pending'}
  };
  save(files.original,original);
  save(files.compare,result.png);
  save(files.json,JSON.stringify(record,null,2)+'\n');
  return {...files,mode:record.mode,review:record.review,metrics:record.metrics,warnings:art.info.提示};
}
module.exports={run};
