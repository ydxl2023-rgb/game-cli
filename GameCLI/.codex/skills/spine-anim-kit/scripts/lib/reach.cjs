const assert = require('node:assert/strict')

function armRange(x,y,upper,lower){
  assert([x,y,upper,lower].every(Number.isFinite) && upper > 0 && lower > 0, 'Invalid chain')
  const required=Math.hypot(x,y),minimum=Math.abs(upper-lower),maximum=upper+lower
  const excess=Math.max(0,required-maximum,minimum-required)
  return {required,minimum,maximum,excess,reachable:required>0&&excess===0}
}

// In the chain parent's coordinates, +X is the rest direction. Return degrees.
function solveTwoBone(x, y, upper, lower, bend = 1) {
  assert(bend === 1 || bend === -1, 'Choose bend 1 or -1')
  const {required:distance,reachable}=armRange(x,y,upper,lower)
  if (!reachable)
    throw new RangeError('Ambiguous or unreachable target at distance ' + distance)
  const cosine = (distance*distance-upper*upper-lower*lower)/(2*upper*lower)
  const joint = bend * Math.acos(Math.max(-1, Math.min(1, cosine)))
  const root = Math.atan2(y,x) - Math.atan2(lower*Math.sin(joint), upper+lower*Math.cos(joint))
  return {root:root*180/Math.PI, joint:joint*180/Math.PI}
}

// Invert the complete parent transform including reflection and nonuniform scale.
function toLocal({a,b,c,d,worldX,worldY}, x, y) {
  const det = a*d-b*c
  assert(Number.isFinite(det) && Math.abs(det)>1e-12, 'Singular parent transform')
  x-=worldX
  y-=worldY
  return {x:(d*x-b*y)/det, y:(a*y-c*x)/det}
}
// Anchor and target are in the same parent space. Angle uses Spine degrees.
function offset([x,y],[u,v],degrees=0){
  const r=degrees*Math.PI/180,c=Math.cos(r),s=Math.sin(r)
  return [x+c*u-s*v,y+s*u+c*v]
}
// Rigid tool and shoulders in the same parent space. Only include hands in contact.
function gripReach({position,rotation=0},hands){
  assert(hands&&Object.keys(hands).length,'Expected gripping hands')
  return Object.fromEntries(Object.entries(hands).map(([side,hand])=>{
    const {shoulder,upper,lower,grip,palm=[0,0],handAngle=0}=hand
    for(const point of [position,shoulder,grip,palm])
      assert(Array.isArray(point)&&point.length===2&&point.every(Number.isFinite),'Invalid grip point: '+side)
    assert(Number.isFinite(rotation)&&Number.isFinite(handAngle),'Invalid grip angle: '+side)
    const [gx,gy]=offset(position,grip,rotation)
    const [px,py]=offset([0,0],palm,handAngle)
    const x=gx-px-shoulder[0],y=gy-py-shoulder[1]
    return [side,{x,y,...armRange(x,y,upper,lower)}]
  }))
}
function reach([x,y],[u,v],length,rest=0){
  const distance=Math.hypot(u-x,v-y)
  assert(distance>0&&length>0,'Invalid one-bone reach')
  return {angle:Math.atan2(v-y,u-x)*180/Math.PI-rest,scaleX:distance/length}
}
const {unwrap}=require('./action-data.cjs');
const degrees=(x,y)=>Math.atan2(y,x)*180/Math.PI;
const worldAngle=b=>degrees(b.a,b.c);
function worldPoint(b,[x=0,y=0]=[]){
  return [b.worldX+b.a*x+b.b*y,b.worldY+b.c*x+b.d*y];
}
// 将源世界点相对设置姿势锚点的位移，按身高比放到目标世界。
function align([x,y],from,to,[sourceHeight,targetHeight]){
  assert([x,y,sourceHeight,targetHeight].every(Number.isFinite)&&sourceHeight>0&&targetHeight>0,'坐标或高度无效');
  const ratio=targetHeight/sourceHeight;
  return [to.worldX+(x-from.worldX)*ratio,to.worldY+(y-from.worldY)*ratio];
}
// 目标骨的父级必须已经更新。返回相对设置姿势的写键值。
function localKeys(b,point,angle){
  assert(!b.inherit,'仅支持正常继承的骨骼');
  const p=b.parent,out={};
  if(point){
    const [u,v]=point;
    const {x,y}=p?toLocal(p,u,v):{x:(u-b.skeleton.x)/b.skeleton.scaleX,y:(v-b.skeleton.y)/b.skeleton.scaleY};
    out.translate=[x-b.data.x,y-b.data.y];
  }
  if(angle!=null){
    assert(Number.isFinite(angle)&&b.scaleX!==0,'无效朝向');
    const [u,v]=offset([0,0],[1,0],angle);
    const {x,y}=p?toLocal(p,p.worldX+u,p.worldY+v):{x:u/b.skeleton.scaleX,y:v/b.skeleton.scaleY};
    out.rotate=unwrap(degrees(x,y)-b.data.rotation-b.shearX-(b.scaleX<0?180:0),0);
  }
  return out;
}
// 用设置姿势下的实际关节位置量长度，容许子骨起点偏离父骨轴。
function chainSetup(upper,lower,end){
  assert(lower.parent===upper&&(!end||Array.isArray(end)||end.parent===lower),'需要连续的两段骨和末端');
  const point=(b,local)=>{
    const [x,y]=worldPoint(b,local);
    if(!upper.parent)return [x,y];
    const q=toLocal(upper.parent,x,y);
    return [q.x,q.y];
  };
  const s=point(upper),e=point(lower);
  const w=end&&!Array.isArray(end)?point(end):point(lower,end??[lower.data.length,0]);
  const length=(p,q)=>Math.hypot(q[0]-p[0],q[1]-p[1]);
  const angle=(p,q)=>degrees(q[0]-p[0],q[1]-p[1]);
  const root=angle(s,e);
  const a=length(s,e),b=length(e,w);
  assert(a>0&&b>0,'骨段长度必须为正');
  return {origin:s,upper:a,lower:b,root,joint:unwrap(angle(e,w)-root,0)};
}
function armSetup(...args){
  const {origin,...rest}=chainSetup(...args);
  return {shoulder:origin,...rest};
}
// 输入坐标统一在上臂父空间。指定弯角，或按弯曲方向选择接近目标的弯角。
function solveChain({origin,target,upper,lower,bend=1,angle,limits=[-180,180],stretch=[1,1]}){
  const [lo,hi]=limits,[min,max]=stretch;
  const x=target[0]-origin[0],y=target[1]-origin[1];
  const {required}=armRange(x,y,upper,lower);
  assert([lo,hi,min,max].every(Number.isFinite)&&lo>=-180&&lo<=hi&&hi<=180&&min>0&&min<=max&&
    required>0&&[1,-1].includes(bend)&&(angle===undefined||Number.isFinite(angle)),'检查关节角、伸缩或目标方向');
  const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
  const cosine=(required*required-upper*upper-lower*lower)/(2*upper*lower);
  const joint=clamp(angle??bend*Math.acos(clamp(cosine,-1,1))*180/Math.PI,lo,hi);
  const [u,v]=offset([upper,0],[lower,0],joint),length=Math.hypot(u,v);
  assert(length>1e-9,'折叠导致骨段方向不确定');
  const scale=clamp(required/length,min,max);
  const root=degrees(x,y)-degrees(u,v);
  const error=Math.abs(length*scale-required);
  return {root,joint,scale,endScale:1/scale,error};
}
function solveArm({shoulder,elbow,...opts}){
  const {endScale,...rest}=solveChain({...opts,origin:shoulder,angle:elbow});
  return {...rest,handScale:endScale};
}
// 仅在支撑期传入地面高度。保留水平位移，避免把原地步行的支撑脚冻结在画布上。
function solveLeg({setup,hip,target,ground,knee,bend,limits,stretch}){
  const origin=hip??setup.origin;
  const goal=ground==null?target:[target[0],ground];
  const q=solveChain({origin,target:goal,upper:setup.upper,lower:setup.lower,
    bend:bend??(setup.joint<0?-1:1),angle:knee,limits,stretch});
  return {...q,thigh:unwrap(q.root-setup.root,0),shin:unwrap(q.joint-setup.joint,0)};
}
module.exports={chainSetup,solveChain,solveLeg,solveTwoBone,toLocal,offset,gripReach,reach,worldAngle,worldPoint,align,localKeys,armSetup,solveArm,unwrap};
