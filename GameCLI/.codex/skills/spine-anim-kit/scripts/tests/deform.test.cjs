const test=require('node:test');
const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {PNG}=require('pngjs');
const {sp}=require('../lib/runtime42.cjs');
const {pose}=require('../lib/render.cjs');
const {fit}=require('../lib/assembly-model.cjs');
const {build,inspect}=require('../lib/trial-model.cjs');
const {bounds}=require('../lib/trial-view.cjs');
const {compile:bind,pack}=require('../lib/binding.cjs');
const {compile,weights}=require('../lib/deform-model.cjs');
const {strain,audit}=require('../lib/deform-audit.cjs');

function data(merged=false){
  const design={source:{width:80,height:80},
    joints:{A:{position:[22,10]},B:{position:[22,30]},C:{position:[31,51]}},
    segments:{upper:{start:'A',end:'B',parent:null},lower:{start:'B',end:'C',parent:'upper'}},
    parts:merged?[{id:'cloth',name:'裙',segments:['upper','lower'],motion:'下摆贴地'}]:
      [{id:'a',name:'上袖',segments:['upper']},{id:'b',name:'前袖',segments:['lower']}]};
  const cut={parts:design.parts.map(({id})=>({id,file:id+'.png',sha256:id,box:[0,0,52,62],
    restore:[1,1],originalBox:[0,0,52,62]}))};
  const model=fit(design,cut,merged?{}:{parts:{b:{opening:{under:'a',polygon:[[0,0],[30,0],[30,60],[0,60]]}}}});
  const img=createCanvas(52,62);
  img.getContext('2d').fillRect(4,4,44,54);
  const images=new Map(model.parts.map(p=>[p.id,img]));
  const trial={fps:30,...build(model)};
  trial.box=bounds(trial.frames,images);trial.checks=inspect(model,trial,images);
  const source={model,images,trial},binding=bind(source);
  const out=pack(binding.tiles),atlas=new sp.TextureAtlas(out.atlas);
  atlas.pages[0].setTexture(new sp.CanvasTexture(PNG.sync.read(out.pages[0].png)));
  function runtime(rig){
    return {data:new sp.SkeletonJson(new sp.AtlasAttachmentLoader(atlas)).readSkeletonData(JSON.stringify(rig)),pma:false};
  }
  return {input:{design,source,binding,runtime:runtime(binding.rig)},runtime};
}

test('10 同源前后片完全同步，权重归一，刚性覆盖和持物不变',()=>{
  const {input}=data(),plan=compile(input);
  const skin=plan.rig.skins[0].attachments,mesh=skin.b_back.b_back;
  assert.deepEqual(mesh,skin.b_front.b_front);
  assert.equal(mesh.type,'mesh');
  assert.ok(weights(mesh,plan.rig.bones.length).some(row=>row.length===2));
  mesh.vertices[4]=.12;
  assert.throws(()=>weights(mesh,plan.rig.bones.length),/权重/);
  assert.equal(compile(input,{rigid:['b']}).meshes.length,0);
  input.design.parts[1].grip='B';
  assert.equal(compile(input).meshes.length,0);
  assert.throws(()=>compile(input,{lock:['upper']}),/两骨/);
});
test('10 两骨 IK 目标可达，末端稳定，设置姿势与 09 一致',()=>{
  const {input,runtime}=data();
  const plan=compile(input,{lock:['lower']});
  const report=audit(input,plan,runtime(plan.rig));
  assert.ok(report.maxContactError<.01);
  assert.equal(report.stat.iou,1);
  assert.throws(()=>compile(input,{lock:['lower','lower']}),/两骨/);
});
test('10 合绘下段可独立驱动，贴地保持高度与方向，运动轨保留',()=>{
  const {input,runtime}=data(true),plan=compile(input);
  const sk=runtime(plan.rig).data;
  const a=pose(sk,-1,0).findBone('lower'),b=pose(sk,0,.5).findBone('lower');
  assert.equal(plan.rig.transform.length,1);
  assert.ok(Math.abs(a.worldY-b.worldY)<.001&&Math.abs(a.c-b.c)<.001);
  assert.ok(Math.abs(a.worldX-b.worldX)>.1);
  input.design.parts[0].motion='摆动';
  assert.ok(compile(input).rig.animations.bind_check.bones.lower.rotate.some(k=>k.value));
});
test('10 识别单帧三角形翻转、压缩与拉伸',()=>{
  const base=[0,0,10,0,0,10],t=[0,1,2];
  assert.equal(strain(base,base,t).flips,0);
  const bad=strain(base,[0,0,20,0,0,-2],t);
  assert.equal(bad.flips,1);
  assert.equal(bad.min,.2);assert.equal(bad.max,2);
});
