const test=require('node:test'),assert=require('node:assert/strict');
const {sp}=require('../lib/runtime42.cjs');
const {pose}=require('../lib/render.cjs');
const {worldPoint,worldAngle,align,localKeys,solveArm,offset,unwrap}=require('../lib/reach.cjs');
const {anchor}=require('../lib/shared.cjs');
const {compact}=require('../lib/compact.cjs');
const near=(a,b)=>assert(Math.abs(a-b)<1e-5,a+' != '+b);
test('父级旋转、反向非均匀缩放和剪切下的坐标和角度回写',()=>{
  const d=new sp.SkeletonJson(null).readSkeletonData({bones:[{name:'root',rotation:42,scaleX:-2,scaleY:.7},
    {name:'child',parent:'root',x:13,y:-9,rotation:-32,shearX:8}]});
  const sk=pose(d,-1,0),b=sk.findBone('child');
  const goal=align([7,4],{worldX:2,worldY:3},{worldX:4,worldY:1},[20,40]);
  assert.deepEqual(goal,[14,3]);
  const out=localKeys(b,goal,76);
  b.x+=out.translate[0];b.y+=out.translate[1];b.rotation+=out.rotate;
  sk.updateWorldTransform(sp.Physics.update);
  worldPoint(b).forEach((x,i)=>near(x,goal[i]));near(unwrap(worldAngle(b),76),76);
});
test('两侧手臂可选弯向、限幅、手掌缩放抵消及不可达余量',()=>{
  for(const bend of [1,-1]){
    const {root,joint,scale,handScale,error}=solveArm({shoulder:[1,2],target:[4,6],upper:4,lower:3,bend});
    near(joint,90*bend);near(scale*handScale,1);near(error,0);
    const p=offset(offset([1,2],[4,0],root),[3,0],root+joint);
    near(p[0],4);near(p[1],6);
  }
  const r=solveArm({shoulder:[0,0],target:[10,0],upper:2,lower:2,elbow:85,limits:[0,60],stretch:[.8,1.2]});
  near(r.joint,60);near(r.scale,1.2);near(r.error,10-Math.sqrt(12)*1.2);
});
test('动态锚点使用变形后的顶点并归一权重，隐藏时返回空',()=>{
  const s={getAttachment(){return this.attachment},bone:{active:true},attachment:{triangles:[0,1,2],worldVerticesLength:6,
    computeWorldVertices(slot,start,count,v){v.push(0,1,2,3,slot.x,8)}},x:10};
  const sk={findSlot:()=>s};
  assert.deepEqual(anchor(sk,'rod',[[0,1],[2,3]]),[7.5,6.25]);
  s.x=12;assert.deepEqual(anchor(sk,'rod',2),[12,8]);
  assert.throws(()=>anchor(sk,'rod',[[0,0]]));assert.throws(()=>anchor(sk,'rod',3));
  s.attachment=null;assert.equal(anchor(sk,'rod',0),null);
});
test('精简保留边界、折点、阶梯键与曲线，回读检查原键和中点',()=>{
  const r={bones:[{name:'root'}],animations:{move:{bones:{root:{
    rotate:[0,1,2,1,1,1].map((value,time)=>({time,value})),
    scale:[0,1,2].map(time=>({time,x:1,y:1,...time===0?{curve:'stepped'}:{}})),
    translate:[0,1,2].map(time=>({time,x:1,y:1,...time===0?{curve:[.1,1,.8,1,.1,1,.8,1]}:{}}))
  }}}}};
  const stats=compact(r,null),t=r.animations.move.bones.root;
  assert.deepEqual(t.rotate.map(k=>k.time),[0,2,3,5]);
  assert.equal(t.scale.length,3);assert.equal(t.translate.length,3);
  assert.equal(stats.checked,601);assert.deepEqual(stats.fallback,[]);
});
test('按相邻关节量实际臂长，忽略骨骼显示长度和父级缩放',()=>{
  const {armSetup}=require('../lib/reach.cjs');
  const d=new sp.SkeletonJson(null).readSkeletonData({bones:[
    {name:'root',scaleX:.2,scaleY:.6,rotation:-24},
    {name:'upper',parent:'root',length:99,x:4,y:7,rotation:30},
    {name:'lower',parent:'upper',x:3,y:4,rotation:20},
    {name:'hand',parent:'lower',x:8}
  ]});
  const q=armSetup(...pose(d,-1,0).bones.slice(1));
  near(q.shoulder[0],4);near(q.shoulder[1],7);near(q.upper,5);near(q.lower,8);near(q.root+q.joint,50);
});
