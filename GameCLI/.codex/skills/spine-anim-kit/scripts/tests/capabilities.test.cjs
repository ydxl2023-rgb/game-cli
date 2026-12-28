const test=require('node:test'),assert=require('node:assert/strict');
const {solveLeg,solveChain,chainSetup,offset}=require('../lib/reach.cjs');
const {sp}=require('../lib/runtime42.cjs'),{pose}=require('../lib/render.cjs');
const {summarize,flags}=require('../lib/gait.cjs');
test('两段链端点与反向膝角、支撑地面和伸缩限幅',()=>{
  const data=new sp.SkeletonJson(null).readSkeletonData({bones:[
    {name:'hip'},{name:'leg',parent:'hip',length:4},{name:'shin',parent:'leg',x:4,length:3}]});
  const setup=chainSetup(...pose(data,-1,0).bones.slice(1));
  for(const bend of [-1,1]){
    const r=solveLeg({setup,target:[3,10],ground:-4,bend});
    const end=offset(offset([0,0],[4,0],r.root),[3,0],r.root+r.joint);
    assert.ok(Math.hypot(end[0]-3,end[1]+4)<1e-8);
    assert.equal(Math.sign(r.shin),bend);
  }
  const far=solveChain({...setup,target:[14,0],stretch:[1,1.1]});
  assert.equal(far.scale,1.1);assert.ok(far.error>6);
  assert.throws(()=>solveLeg({setup,knee:NaN,target:[2,3]}));
});
test('检测步幅、脚序和抬脚时机，首尾按循环时差计算',()=>{
  const times=[0,.25,.5,.75,1];
  const frames=times.map((t,i)=>[[.1*Math.cos(t*2*Math.PI),i===1?.04:0],[-.1*Math.cos(t*2*Math.PI),i===3?.03:0]]);
  const a=summarize(frames,times,true);
  assert.equal(a.alternate,true);
  assert.deepEqual(a.feet[0].landing,[.5]);
  assert.deepEqual(flags(a,a,1,true),[]);
  const b=summarize(frames.map(([l,r])=>[[-.1+l[0]*.4,r[1]],[.1+r[0]*.4,l[1]]]),times,true);
  assert.deepEqual(new Set(flags(a,b,1,true).map(q=>q[1])),new Set(['双脚未交替跨步','步幅偏差','抬脚峰值错拍']));
  const c=structuredClone(a);
  c.feet[0].peakAt=.01;a.feet[0].peakAt=.99;
  assert.deepEqual(flags(a,c,1,true),[]);
});
test('参考分析剔除整体旋转，测量子段真实弯角',()=>{
  const data=new sp.SkeletonJson(null).readSkeletonData({bones:[{name:'body'},{name:'chest',parent:'body'}],
    animations:{bow:{bones:{body:{rotate:[{value:0},{time:1,value:70}]},chest:{rotate:[{value:0},{time:1,value:24}]}}}}});
  const {joints}=require('../lib/capabilities.cjs').analyze(data);
  assert.ok(Math.abs(joints[0].bend-24)<.01);assert.equal(joints[0].maxAt,1);
});
