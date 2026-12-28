const assert=require('node:assert/strict');
const {sp}=require('./runtime42.cjs');
const {pose}=require('./render.cjs');

function locked(rig){
  return new Set([...(rig.ik??[]).filter(k=>k.mix===1),...(rig.transform??[]).filter(k=>k.mixRotate===1)].flatMap(k=>k.bones));
}

// 通用压力样例只承诺覆盖这些组合。目标动作由 Agent 按参考和骨名指定。
function defaults(axes,names,rig){
  const skip=locked(rig),poses=['展开','收臂','前倾'].map((name,i)=>({name,frame:12+17*i,angles:{}}));
  for(const a of axes){
    if(!a.peak||skip.has(names.get(a.name)))continue;
    const left=/左|left|L$/.test(a.id),side=left?1:-1;
    let angles;
    if(!a.parent)angles=[-6,-11,14];
    else if(/前臂|小臂|forearm|lowerarm/i.test(a.id))angles=[side*8,side*40,side*18];
    else if(/上臂|upperarm|upper_arm/i.test(a.id))angles=[side*40,-side*8,side*26];
    else if(/腕|手|hand|wrist/i.test(a.id))angles=[-side*8,-side*10,side*12];
    else angles=[a.peak*.7,a.peak*-.8,a.peak];
    poses.forEach((p,i)=>p.angles[a.id]=+angles[i].toFixed(3));
  }
  return poses;
}

function clip(rig,axes,names,poses){
  assert(Array.isArray(poses)&&poses.length,'请指定组合姿势');
  const map=new Map(axes.map(a=>[a.id,names.get(a.name)])),skip=locked(rig);
  const keys=[{frame:0,angles:{}}],ids=new Set();
  for(const p of poses){
    assert(typeof p?.name==='string'&&p.name.trim()&&Number.isInteger(p.frame)&&p.frame>keys.at(-1).frame&&p.frame<59,'姿势须按 1–58 帧递增');
    assert(p.angles&&typeof p.angles==='object'&&!Array.isArray(p.angles),'缺少角度表');
    for(const [id,v] of Object.entries(p.angles)){
      assert(map.has(id)&&!skip.has(map.get(id)),'骨段未知或受约束 '+id);
      assert(Number.isFinite(v)&&Math.abs(v)<=180,'无效角度 '+id);
      if(v)ids.add(id);
    }
    keys.push(p);
  }
  assert(ids.size,'未指定任何活动骨段');
  keys.push({frame:59,angles:{}});
  const bones=Object.create(null);
  for(const id of ids){
    const rotate=[];
    for(let f=0;f<=60;f++){
      const j=keys.findIndex(k=>k.frame>=Math.min(f,59));
      const a=keys[Math.max(0,j-1)],b=keys[j],u=j?(Math.min(f,59)-a.frame)/(b.frame-a.frame):0;
      const start=a.angles[id]??0,end=b.angles[id]??0;
      rotate.push({time:f/30,value:-(start+(end-start)*u*u*(3-2*u))});
    }
    bones[map.get(id)]={rotate};
  }
  return {bones,slots:structuredClone(rig.animations.bind_check.slots)};
}
function sample(ctx,plan,runtime,poses){
  const {trial}=ctx.source,{names,origin:[ox,oy]}=ctx.binding;
  const animation=clip(plan.rig,trial.axes,names,poses);
  const rig={...plan.rig,animations:{test:animation}};
  const data=new sp.SkeletonJson(new sp.AtlasAttachmentLoader(runtime.atlas)).readSkeletonData(rig);
  const extrema=Object.create(null),samples=[];
  let left=Infinity,right=-Infinity,top=Infinity,bottom=-Infinity;
  const setup=pose(data,-1,0);
  for(let n=0;n<=60;n++){
    const sk=pose(data,0,Math.fround(n/trial.fps)),r=sk.getBoundsRect();
    left=Math.min(left,ox+r.x);right=Math.max(right,ox+r.x+r.width);
    top=Math.min(top,oy-r.y-r.height);bottom=Math.max(bottom,oy-r.y);
    for(const a of trial.axes){
      const name=names.get(a.name),b=sk.findBone(name),ref=setup.findBone(name);
      const angle=q=>Math.atan2(q.c,q.a)*180/Math.PI;
      const value=((angle(ref)-angle(ref.parent)-angle(b)+angle(b.parent)+900)%360)-180;
      const e=extrema[name]??={min:0,max:0,minFrame:0,maxFrame:0};
      if(value<e.min){e.min=value;e.minFrame=n}
      if(value>e.max){e.max=value;e.maxFrame=n}
      if(n===60)assert(Math.hypot(b.worldX-ref.worldX,b.worldY-ref.worldY)<.01&&Math.abs(value)<.01,'未恢复骨骼 '+name);
    }
    if(n===60)assert.deepEqual(sk.slots.map(s=>s.getAttachment()?.name),setup.slots.map(s=>s.getAttachment()?.name),'换件未恢复');
    else samples.push(sk);
  }
  const box=[Math.floor(left)-12,Math.floor(top)-12,Math.ceil(right-left)+26,Math.ceil(bottom-top)+26];
  assert(box.every(Number.isFinite)&&box[2]*box[3]<64000000,'极限姿势范围无效');
  return {runtime:{...runtime,data},samples,box,extrema,animation};
}
module.exports={clip,defaults,sample};
