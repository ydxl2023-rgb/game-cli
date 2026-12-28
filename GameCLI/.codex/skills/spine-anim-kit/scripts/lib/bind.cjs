const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {save,read,hash}=require('./library.cjs');
const {compile,pack,reorder}=require('./binding.cjs');
const {load}=require('./runtime42.cjs');

async function run([cmd,...args]){
  const {values:{project}}=parseArgs({args,options:{project:{type:'string'}}});
  assert(project,'请指定项目');
  const source=await require('./trial.cjs').run(['load','--project',project]);
  const {file,trial,warnings,risks}=source;
  const binding=compile(source),design=read(file('design/design.json')),layers=read(file('project.json')).layers??{};
  reorder(binding,layers.slots,design);
  await require('./equipment.cjs').attach(binding,read(file('project.json')).equipment,file);
  const {rig,tiles,origin,groundEstimated}=binding;
  const atlas=pack(tiles);
  const json=file('bind/character.json'),map=file('bind/character.atlas');
  const pages=atlas.pages.map(p=>file('bind/'+p.name));
  const summary={json,atlas:map,pages,origin,bones:rig.bones.length,slots:rig.slots.length,attachments:tiles.size,
    warnings:groundEstimated?[...warnings,'未识别落地点，沿用主段起点']:warnings,trialRisks:risks};
  if(cmd==='bind'){
    for(const [i,p] of atlas.pages.entries())save(pages[i],p.png);
    save(map,atlas.atlas);
    save(json,JSON.stringify(rig,null,2)+'\n');
    return summary;
  }
  assert.deepEqual(read(json),JSON.parse(JSON.stringify(rig)),'骨架与当前试绑不一致，请重跑 bind');
  assert(fs.readFileSync(map,'utf8')===atlas.atlas,'图集与当前选件不一致');
  for(const [i,p] of atlas.pages.entries())
    assert(hash(fs.readFileSync(pages[i]))===hash(p.png),'图集纹理不一致 '+p.name);
  const runtime=load(json,map);
  if(cmd==='load')return {source,binding,runtime,summary,design,layers};
  const {png,...stats}=require('./bind-view.cjs').verify(source,binding,runtime);
  const path=file('bind/compare.png');
  save(path,png);
  return {path,...summary,frames:trial.frames.length,...stats};
}
module.exports={run};
