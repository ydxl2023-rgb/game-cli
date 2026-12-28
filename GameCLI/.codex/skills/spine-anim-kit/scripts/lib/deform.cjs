const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {save,hash,read}=require('./library.cjs');
const {load}=require('./runtime42.cjs');
const {compile}=require('./deform-model.cjs');
const {audit}=require('./deform-audit.cjs');
const {preview,board}=require('./deform-view.cjs');

async function run([cmd,...args]){
  const review=cmd==='compare'||cmd==='load',options={project:{type:'string'}};
  if(!review)options.input={type:'string'};
  const {values:{project,input}}=parseArgs({args,options});
  assert(project,'请指定项目');
  const ctx=await require('./bind.cjs').run(['load','--project',project]);
  const {file}=ctx.source;
  const json=file('deform/character.json'),map=file('deform/character.atlas');
  const player=file('deform/preview.html'),path=file('deform/compare.png');
  let config={};
  if(review){
    const match=fs.readFileSync(player,'utf8').match(/<!--deform:([a-zA-Z0-9+/=]+)-->$/);
    assert(match,'缺少试动记录，请重跑 deform');
    config=JSON.parse(Buffer.from(match[1],'base64').toString('utf8'));
  }else if(input)config=input==='-'?JSON.parse(fs.readFileSync(0,'utf8').replace(/^\uFEFF/,'')):read(input);
  const plan=compile(ctx,config);
  const {pages,atlas}=ctx.summary;
  for(const src of [atlas,...pages]){
    const dest=file('deform/'+require('node:path').basename(src)),bytes=fs.readFileSync(src);
    if(review)assert(hash(bytes)===hash(fs.readFileSync(dest)),'形变图集与 09 不一致');
    else save(dest,bytes);
  }
  if(review)assert.deepEqual(read(json),JSON.parse(JSON.stringify(plan.rig)),'形变骨架与输入不一致，请重跑 deform');
  else save(json,JSON.stringify(plan.rig,null,2)+'\n');
  const runtime=load(json,map);
  if(cmd==='load')return {ctx,plan,runtime};
  const report=audit(ctx,plan,runtime);
  report.activated=plan.activated;
  const summary={meshes:plan.meshes.map(m=>m.key),activated:plan.activated,lock:plan.lock,targets:plan.rig.transform?.map(t=>t.name)??[],
    frames:report.frameData.length,static:report.stat,review:report.review,maxContactError:report.maxContactError,
    warnings:ctx.summary.warnings};
  if(review){
    save(path,board(ctx,runtime,report));
    return {path,...summary,checks:report.checks,peaks:report.peaks};
  }
  const tag='deform:'+Buffer.from(JSON.stringify(config)).toString('base64');
  save(player,preview(ctx,runtime,report,tag));
  return {json,preview:player,...summary};
}
module.exports={run};
