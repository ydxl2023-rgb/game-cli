const test=require('node:test');
const assert=require('node:assert/strict');
const {combine}=require('../lib/deliver.cjs');
const {sp}=require('../lib/runtime42.cjs');
const {pose}=require('../lib/render.cjs');
const {machine}=require('../lib/delivery-view.cjs');
const {scenarios,difference}=require('../lib/delivery-check.cjs');
const rig={bones:[{name:'root'},{name:'arm',parent:'root',length:10}],
  slots:[{name:'palm',bone:'arm'},{name:'item',bone:'arm'}],animations:{bind_check:{}}};
const clips=[{name:'idle',duration:1,loop:true,animation:{bones:{root:{translate:[{x:0,y:0},{time:1,x:0,y:5}]}}}},
  {name:'swing',duration:.5,loop:false,animation:{bones:{arm:{rotate:[{value:0},{time:.25,value:75},{time:.5,value:0}]}},
    drawOrder:[{time:.1,offsets:[{slot:'palm',offset:1}]}]}},
  {name:'cast',duration:.5,loop:false,animation:{bones:{arm:{rotate:[{value:45},{time:.5,value:20}]}}}}];
const data=new sp.SkeletonJson(null).readSkeletonData(combine(rig,clips));
test('仅交付目标动作，保留绑定且不污染上游',()=>{
  const output=combine(rig,clips);
  assert.deepEqual(Object.keys(output.animations),['idle','swing','cast']);
  assert.deepEqual(rig.animations,{bind_check:{}});
  assert.throws(()=>combine(rig,[]));
  assert.throws(()=>combine(rig,[clips[0],clips[0]]));
  assert.throws(()=>combine(rig,[{name:'bind_check'}]));
});
test('覆盖有向直切、混合、自动回待机，以及单动作重播',()=>{
  const all=scenarios(clips);
  assert.equal(all.length,14);
  for(const mix of [0,.12])assert.equal(new Set(all.filter(t=>t.mode==='打断'&&t.mix===mix).map(t=>t.from+'-'+t.to)).size,6);
  assert.equal(all.filter(t=>t.mode==='回待机').length,2);
  assert.deepEqual(scenarios([clips[1]]).map(t=>t.mode),['重播']);
});
test('运行时中断含层序变化的动作后恢复至同秒待机，混合时保留中间姿势',()=>{
  for(const mix of [0,.12]){
    const r=machine(sp,data);
    r.play('swing',false,0);r.step(.25);
    assert.equal(r.sk.drawOrder[0].data.name,'item');
    const entry=r.play('idle',true,mix);
    r.step(.06);
    const angle=r.sk.findBone('arm').rotation;
    if(mix)assert(angle>0&&angle<75);else assert.equal(angle,0);
    for(let i=0;i<8;i++)r.step(1/60);
    const d=difference(r.sk,pose(data,0,entry.getAnimationTime()));
    assert(d.max<.0001);assert.deepEqual(d.slots,[]);
  }
});
test('残留检查能识别层序、变形、矩阵及非有限值',()=>{
  const a=pose(data,1,.25),b=pose(data,0,.25),r=difference(a,b);
  assert(r.max>1&&r.slots.includes('palm'));
  b.slots[0].deform.push(.3);
  assert.deepEqual(difference(b,pose(data,0,.25)).slots,['palm']);
  b.bones[0].worldX=NaN;assert.throws(()=>difference(a,b));
});
test('切换复用取决于两端和切点，混合换件、极端姿势与抽检覆盖',()=>{
  const {transitionKey,detailFrames}=require('../lib/delivery-check.cjs');
  const a={source:'A'},b={source:'B'},t={mode:'打断',mix:.12,cut:1,key:'000001'};
  const k=transitionKey(t,a,b);
  for(const z of [transitionKey(t,b,b),transitionKey(t,a,a),transitionKey({...t,cut:2},a,b)])assert.notEqual(z,k);
  const p=Array.from({length:13},()=>({drawOrder:[],slots:[{attachment:null,color:{a:1}}]}));
  assert.deepEqual(detailFrames(t,p,[]),[]);
  assert.ok(detailFrames({...t,key:'000000'},p,[]).length);
  p[3].slots[0].attachment={};
  assert.ok(detailFrames(t,p,[]).includes(3));
  assert.equal(detailFrames(t,p,[{reason:'网格翻转',i:4}]).length,13);
});
