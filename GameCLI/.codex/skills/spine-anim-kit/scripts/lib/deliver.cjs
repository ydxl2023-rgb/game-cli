const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {read,exists,hash,save}=require('./library.cjs');
const {load,sp}=require('./runtime42.cjs');
const {pose,cameraFor}=require('./render.cjs');
const {samples}=require('./samples.cjs');
const {view}=require('./delivery-view.cjs');
const encode=x=>JSON.stringify(x,null,2)+'\n';

function combine(rig,clips){
  assert(clips.length&&new Set(clips.map(c=>c.name)).size===clips.length,'缺少动作或名称重复');
  const animations=Object.create(null);
  for(const {name,animation} of clips){
    assert(!['bind_check','trial','__proto__','constructor','prototype'].includes(name),'保留动作名 '+name);
    animations[name]=animation;
  }
  return {...rig,animations};
}
async function run([cmd,...args]){
  const compare=cmd==='compare';
  const {values:{project,status,notes}}=parseArgs({args,options:{project:{type:'string'},...compare?{status:{type:'string'},notes:{type:'string'}}:{}}});
  assert(project,'请指定项目');
  const suite=require('./suite.cjs'),x=await suite.open(project);
  const {file}=x,cfg=read(file('project.json')),out=f=>file('delivery/'+f);
  let live,ctx=x.ctx,runtime=x.runtime,clips,rig,folder='deform/';
  if(exists(x.out('poses.json'))){
    live=suite.current(x);
    const accepted=suite.review(live);
    assert(accepted.complete,'先复核整套动作');
    ({ctx,runtime,rig}=live);folder='animation/';
    clips=accepted.rows.map(report=>({name:report.action,loop:report.loop,source:report.stamp,duration:report.duration,animation:rig.animations[report.action],report}));
  }else{
    const progress=await require('./batch.cjs').run('status',['--project',project]);
    assert(progress.complete,'目标动作未全部通过，请复核旧项目');
    clips=progress.rows.map(({action:name})=>{
      const f=k=>file('actions/'+name+'/'+k),review=read(f('14/review.json'));
      return {name,loop:review.loop,source:review.source,duration:review.duration,animation:read(f('13/animation.json'))};
    });
    rig=combine(x.plan.rig,clips);
  }
  const json=out('character.json'),atlas=out('character.atlas'),html=out('preview.html');
  const files=new Map([['character.json',Buffer.from(encode(rig))],['character.atlas',fs.readFileSync(file(folder+'character.atlas'))]]);
  const pages=Object.create(null);
  for(const page of runtime.atlas.pages){
    const bytes=fs.readFileSync(file(folder+page.name));
    files.set(page.name,bytes);pages[page.name]='data:image/png;base64,'+bytes.toString('base64');
  }
  const data=new sp.SkeletonJson(new sp.AtlasAttachmentLoader(runtime.atlas)).readSkeletonData(rig);
  const actions=clips.map(({name,loop,duration})=>({name,loop,duration}));
  const poses=[],cameras=Object.create(null);
  for(const [i,anim] of data.animations.entries()){
    const clip=clips.find(c=>c.name===anim.name);
    assert(clip&&Math.abs(clip.duration-anim.duration)<1e-5,'动作时长不符 '+anim.name);
    const frames=samples(anim,60).map(({秒:t})=>pose(data,i,t));
    poses.push(...frames);
    const local=cameraFor(frames);
    local.scale*=640/256;
    cameras[anim.name]=local;
  }
  const camera=cameraFor(poses);
  Object.assign(camera,{width:640,height:640,scale:camera.scale*640/256,displayOnly:true,linear:true});
  const page=view({rig,atlas:files.get('character.atlas').toString(),pages,camera,cameras,actions,title:cfg.character.name});
  files.set('preview.html',Buffer.from(page));
  const hashes={};
  for(const [name,bytes] of files){
    const target=out(name);hashes[name]=hash(bytes);
    if(!compare)save(target,bytes);
    assert(exists(target)&&hash(fs.readFileSync(target))===hashes[name],'交付资源已变化，请重跑 deliver '+name);
  }
  const output=load(json,atlas);
  assert.deepEqual(output.data.animations.map(a=>a.name).sort(),actions.map(a=>a.name).sort(),'动作清单不一致');
  const summary={json,atlas,pages:Object.keys(pages),html,actions};
  if(!compare)return summary;
  const record=file('15/review.json'),board=file('15/compare.png');
  const old=exists(record)?read(record):null;
  const inputs={auditVersion:3,project,hashes,actions,accepted:clips.map(c=>c.source)};
  let result,png,reused=0,workers=0;
  const {review:previous,source:signature,...saved}=old??{};
  const intact=old&&exists(board)&&signature===hash(JSON.stringify(saved)+hash(fs.readFileSync(board)));
  const same=intact&&Object.keys(inputs).every(k=>JSON.stringify(saved[k])===JSON.stringify(inputs[k]));
  if(status)assert(same,'交付或验收依据变化，请重跑 compare 15 后再目检');
  if(same){
    result=saved;png=fs.readFileSync(board);reused=saved.tests.length;
  }else{
    const cache=intact&&saved.auditVersion===inputs.auditVersion&&folder==='animation/'?saved.tests:[];
    const checker=require('./delivery-check.cjs');
    result=live?await checker.parallel(live,output,clips,cache):checker.audit(ctx,output,clips,rig,cache);
    workers=result.workers??1;delete result.workers;
    reused=result.reused;delete result.reused;
    png=result.png;delete result.png;
  }
  const report={...inputs,...result};
  const source=hash(JSON.stringify(report)+hash(png));
  const review=require('./review.cjs').decide(old,source,status,notes);
  if(review.status==='approved')assert(!result.errors.length,'存在状态残留或回读错误，不能通过');
  save(board,png);save(record,encode({...report,source,review}));
  return {record,board,html,actions,pairs:result.pairs,runs:result.tests.length,workers,reused,detailed:result.tests.filter(t=>t.detail.length).length,seams:result.seams,errors:result.errors,
    warnings:result.tests.filter(t=>t.alerts.length).map(t=>[t.from,t.to,t.mix,t.alerts.length]),review};
}
module.exports={run,combine};
