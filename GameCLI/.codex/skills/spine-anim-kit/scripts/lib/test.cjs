const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {read,save,hash}=require('./library.cjs');
const {sample,defaults}=require('./test-motion.cjs');
const {visibility}=require('./test-visibility.cjs');
const {audit}=require('./deform-audit.cjs');
const {preview}=require('./deform-view.cjs');
const {staticView,board}=require('./test-view.cjs');

async function run([cmd,...args]){
  const compare=cmd==='compare',options={project:{type:'string'}};
  if(!compare)options.input={type:'string'};
  const {values:{project,input}}=parseArgs({args,options});
  assert(project,'请指定项目');
  const {ctx,plan,runtime}=await require('./deform.cjs').run(['load','--project',project]);
  const {file,trial}=ctx.source;
  const json=file('test/test.json'),player=file('test/preview.html'),path=file('test/compare.png');
  const old=compare?read(json):null;
  const config=compare?old.config:input==='-'?JSON.parse(fs.readFileSync(0,'utf8').replace(/^\uFEFF/,'')):input?read(input):{};
  assert(config&&typeof config==='object'&&!Array.isArray(config)&&Object.keys(config).every(k=>k==='poses'),'只支持 poses');
  const poses=config.poses??defaults(trial.axes,ctx.binding.names,plan.rig);
  assert(poses.length<=16,'单次组合最多 16 个关键姿势');
  const test=sample(ctx,plan,runtime,poses);
  trial.box=test.box;
  const report=audit(ctx,plan,test.runtime);
  const masks=visibility(ctx,test.samples);
  const {imgs,stats}=await staticView(ctx,runtime);
  const {iou,mae,center}=stats.assemblyToRig;
  if(iou<.995||mae>2)report.review.push({id:'07–10',reason:'静态差异',frame:0,xy:center});
  report.review.push(...masks.review);
  const result={config,mode:config.poses?'custom':'generic',poses,animation:test.animation,
    source:hash(JSON.stringify([plan.rig,ctx.source.model.assembledSHA256,ctx.design.source])),
    static:stats,extrema:test.extrema,checks:report.checks,peaks:report.peaks,minimum:masks.minimum,
    maxContactError:report.maxContactError,review:report.review,warnings:ctx.summary.warnings,
    status:report.review.length||ctx.summary.warnings.length?'需逐项复核':'自动检查未发现异常，待目检'};
  const summary={mode:result.mode,frames:test.samples.length,static:stats,status:result.status,review:result.review,warnings:result.warnings};
  if(compare){
    assert(JSON.stringify({...result,previewSHA256:hash(fs.readFileSync(player))})===JSON.stringify(old),'记录、输入或播放器已变化，请重跑 test');
    save(path,board(ctx,test.runtime,imgs,poses,result.review));
    return {path,...summary};
  }
  const page=preview(ctx,test.runtime,report,'test',{title:'11 · 绑定验收',custom:true,marks:poses.map(p=>[p.name,p.frame])});
  save(player,page);save(json,JSON.stringify({...result,previewSHA256:hash(page)},null,2)+'\n');
  return {json,preview:player,...summary};
}
module.exports={run};
