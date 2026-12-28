const fs=require('node:fs');
const {parseArgs}=require('node:util');
const {inside,read,hash,save,exists}=require('./library.cjs');
const {inspect}=require('./art-image.cjs');
const {point,measure,validate}=require('./design-model.cjs');
const {overview,detail,coverage}=require('./design-view.cjs');

function numbers(s,count) {
  const tokens=s.split(',');
  if (tokens.length!==count || tokens.some(t=>!t.trim() || !Number.isFinite(+t))) throw Error('请用逗号分隔 '+count+' 个数值');
  return tokens.map(Number);
}

async function approved(id) {
  if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(id||'')) throw Error('请指定有效的 --project');
  const root=inside('.','output/spine-anim-kit/'+id);
  const file=name=>inside(root,name);
  const project=read(file('project.json'));
  const ref=read(file('reference/reference.json'));
  const art=read(file('art/art.json'));
  if (project.id!==id || ref.project!==project.id || art.project!==project.id ||
      art.context!==require('./project.cjs').artContext(project,ref,art.context) || art.review?.status!=='approved') {
    throw Error('需要第 03 步同项目同版已通过的原画');
  }
  const original=file('art/original.png'), reference=file('reference/overview.png');
  const {info,bytes}=await inspect(original);
  if (info.SHA256!==art.originalSHA256 || hash(fs.readFileSync(reference))!==ref.overviewSHA256 ||
      hash(fs.readFileSync(file('art/compare.png')))!==art.compareSHA256) throw Error('原画或参考、对照图片已变化，请重新验收');
  const w=info.像素宽,h=info.像素高;
  const source={project:project.id,context:art.context,originalSHA256:info.SHA256,width:w,height:h};
  return {file,project,ref,art,original,reference,info,bytes,w,h,source};
}

async function run([cmd,...args]) {
  if (!['analyze','build','compare'].includes(cmd)) throw Error('请使用 design analyze、build 或 compare');
  const names=cmd==='analyze'?['project','region','measure']:cmd==='build'?['project','input']:['project'];
  const options=Object.fromEntries(names.map(name=>[name,{type:'string'}]));
  const {values:opt}=parseArgs({args,options});
  const {file,project,ref,art,original,reference,info,bytes,w,h,source}=await approved(opt.project);
  if (cmd==='analyze') {
    const result={source,original,reference,visibleMargins:info.可见边距,marks:art.points?.art,
      character:project.character,animations:project.animations,features:project.features,
      review:art.review.notes,referenceNotes:ref.review,
      references:ref.references.map(r=>({id:r.id,role:r.role,slots:r.parts.map(p=>p.slot),actions:Object.keys(r.animations)}))};
    if (opt.measure!==undefined) {
      const coords=numbers(opt.measure,4),a=coords.slice(0,2),b=coords.slice(2);
      point(a,w,h,'起点'); point(b,w,h,'终点');
      result.measure={a,b,...measure(a,b)};
    }
    if (opt.region!==undefined) {
      const box=numbers(opt.region,4),[x,y,bw,bh]=box;
      if (!box.every(Number.isInteger)||x<0||y<0||bw<1||bh<1||x+bw>w||y+bh>h) throw Error('局部框越界或尺寸无效');
      const key=hash(JSON.stringify([1,source.originalSHA256,box]));
      const png=inside('.','output/spine-anim-kit/.cache/detail-'+key+'.png');
      if (!exists(png)) save(png,await detail(bytes,box));
      result.detail={box,png};
    }
    return result;
  }
  const json=file('design/design.json'),png=file('design/overview.png');
  if (!opt.input && !exists(json)) throw Error('首次设计请用 --input 文件或 --input - 传入方案');
  const plan=opt.input==='-'?JSON.parse(fs.readFileSync(0,'utf8').replace(/^\uFEFF/,'')):read(opt.input||json);
  if (plan?.source?.originalSHA256!==source.originalSHA256 ||
      ['project','context','width','height'].some(k=>k in plan.source && plan.source[k]!==source[k])) {
    throw Error('设计来源与当前原画不符，请核对 analyze 返回的 source');
  }
  validate(plan,w,h);
  const data={...plan,source};
  const {png:board,...metrics}=await coverage(bytes,data);
  const path=file('design/compare.png');
  if(!exists(path)||!fs.readFileSync(path).equals(board))save(path,board);
  const comparison={path,...metrics};
  if(cmd==='compare')return comparison;
  const image=await overview(bytes,data);
  const content=JSON.stringify(data,null,2)+'\n';
  if (!exists(json)||fs.readFileSync(json,'utf8')!==content) save(json,content);
  if (!exists(png)||!fs.readFileSync(png).equals(image)) save(png,image);
  return {json,png,comparison,parts:plan.parts.length,segments:Object.keys(plan.segments).length,
    joints:Object.keys(plan.joints).length,estimated:Object.keys(plan.joints).filter(k=>plan.joints[k].source==='estimated')};
}
module.exports={run,approved};
