const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {read,save,hash}=require('./library.cjs');
const {build,inspect}=require('./trial-model.cjs');
const {bounds,html,board}=require('./trial-view.cjs');
const {draw}=require('./assembly-view.cjs');

async function run([cmd,...args]){
  const review=cmd==='compare'||cmd==='load',options={project:{type:'string'}};
  if(!review)options.input={type:'string'};
  const {values:{project,input}}=parseArgs({args,options});
  assert(project,'请指定项目');
  const {file,model,images,design,bytes,warnings}=await require('./assemble.cjs').run(['load','--project',project]);
  const json=file('trial/trial.json'),preview=file('trial/preview.html'),path=file('trial/compare.png');
  const old=review?read(json):null;
  const angles=review?old.angles:input==='-'?JSON.parse(fs.readFileSync(0,'utf8').replace(/^\uFEFF/,'')):input?read(input):{};
  const trial={assemblySHA256:hash(JSON.stringify(model)),angles,fps:30,...build(model,angles,design.parts)};
  assert(hash(draw(design,trial.frames[0],images).toBuffer('image/png'))===model.assembledSHA256,'试绑首帧与 07 不一致');
  trial.box=bounds(trial.frames,images);
  trial.checks=inspect(model,trial,images);
  const sprites=read(file('cut/parts.json')).parts.map(p=>[p.id,'data:image/png;base64,'+fs.readFileSync(file('cut/'+p.file)).toString('base64')]);
  const page=html(trial,sprites);
  trial.previewSHA256=hash(page);
  const risks=trial.checks.filter(q=>q.reasons.length).map(({samples,...q})=>q);
  const summary={warnings,review:risks,rigid:trial.rigid,frames:trial.frames.length,checks:trial.checks.length};
  if(review){
    assert(JSON.stringify(trial)===JSON.stringify(old)&&hash(fs.readFileSync(preview))===trial.previewSHA256,'试绑版本不一致，请重新执行 trial');
    if(cmd==='load')return {file,model,trial,images,warnings,risks};
    save(path,await board(trial,images,bytes));
    return {path,...summary};
  }
  save(preview,page);save(json,JSON.stringify(trial)+'\n');
  return {json,preview,...summary};
}
module.exports={run};
