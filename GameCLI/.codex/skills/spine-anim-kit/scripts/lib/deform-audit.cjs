const {createCanvas}=require('@napi-rs/canvas');
const {pose,raster}=require('./render.cjs');
const {delta}=require('./bind-view.cjs');
const {weights}=require('./deform-model.cjs');
const assert=require('node:assert/strict');

function geometry(slot){
  const a=slot.getAttachment(),v=[];
  a.computeWorldVertices(slot,0,a.worldVerticesLength,v,0,2);
  assert(v.every(Number.isFinite),'无效顶点 '+a.name);
  return v;
}
function strain(base,v,triangles){
  let min=1,max=1,area=1,flips=0,worst=0,index=0;
  function det(p,a,b,c){return (p[b]-p[a])*(p[c+1]-p[a+1])-(p[b+1]-p[a+1])*(p[c]-p[a])}
  function length(p,a,b){return Math.hypot(p[a]-p[b],p[a+1]-p[b+1])}
  for(let i=0;i<triangles.length;i+=3){
    const a=2*triangles[i],b=2*triangles[i+1],c=2*triangles[i+2];
    const ratio=det(v,a,b,c)/det(base,a,b,c);
    assert(Number.isFinite(ratio),'设置姿势三角形退化');
    if(ratio<=0)flips++;
    area=Math.min(area,ratio);
    let score=ratio<=0?100:1/Math.sqrt(ratio);
    for(const [x,y] of [[a,b],[b,c],[c,a]]){
      const r=length(v,x,y)/length(base,x,y);
      min=Math.min(min,r);max=Math.max(max,r);score=Math.max(score,r,1/Math.max(r,.001));
    }
    if(score>worst){worst=score;index=a}
  }
  return {min,max,area,flips,worst,point:[v[index],v[index+1]]};
}

function contact(sk,groups,q,x,y){
  const w=2*q.radius,mask=new Uint8Array(w*w);
  // 只记录像素覆盖，三角形光栅化不写画布。
  const g=createCanvas(1,1).getContext('2d');
  let bit=1;
  const paint=raster(g,{width:w,height:w,scale:1,cx:x,cy:y},false,i=>{mask[i]|=bit});
  for(const id of q.ids){
    paint({color:sk.color,drawOrder:groups.get(id)});
    bit*=2;
  }
  let n=0;
  for(const value of mask)if(value===3)n++;
  return n;
}

function snapshot(runtime,frame,trial,origin,scale=1){
  const [x,y,w,h]=trial.box,width=Math.ceil(w*scale),height=Math.ceil(h*scale);
  const ctx=createCanvas(width,height).getContext('2d');
  const camera={width,height,scale,cx:x+w/2-origin[0],cy:origin[1]-y-h/2,linear:true};
  const rgba=raster(ctx,camera,runtime.pma)(pose(runtime.data,frame<0?-1:0,Math.fround(Math.max(0,frame)/trial.fps)));
  return {canvas:ctx.canvas,rgba};
}

function audit(input,plan,runtime){
  const {source:{trial,model},binding:{origin,rows,names}}=input;
  const setup=pose(runtime.data,-1,0),base=new Map(),peaks=new Map(),review=new Map();
  const checks=trial.checks.map(q=>({joint:q.joint,ids:q.ids,min:Infinity}));
  const frameData=[],topology={};
  const point=([x,y])=>[x+origin[0],origin[1]-y];
  const lines=sk=>trial.axes.map(a=>{
    const b=sk.findBone(names.get(a.name));
    return [...point([b.worldX,b.worldY]),...point([b.worldX+b.a*b.data.length,b.worldY+b.c*b.data.length])];
  });
  const issue=(id,reason,frame,xy,score)=>{
    const key=id+' '+reason;
    if(!(review.get(key)?.score>=score))review.set(key,{id,reason,frame,xy,score});
  };
  for(const m of plan.meshes){
    const mesh=plan.rig.skins[0].attachments[m.slot][m.key];
    const slot=setup.findSlot(m.slot),old=slot.getAttachment();
    slot.setAttachment(setup.getAttachment(slot.data.index,m.key));
    base.set(m.key,geometry(slot));slot.setAttachment(old);
    topology[m.key]={triangles:mesh.triangles,weights:weights(mesh,plan.rig.bones.length)};
  }
  const before=snapshot(input.runtime,-1,trial,origin),after=snapshot(runtime,-1,trial,origin);
  const stat=delta(before.rgba,after.rgba,before.canvas.width,before.canvas.height);
  if(stat.iou<.999||stat.mae>.5)issue('设置姿势','静态差异',-1,[stat.center[0]+trial.box[0],stat.center[1]+trial.box[1]],1);
  let maxContactError=0;
  for(let n=0;n<trial.frames.length;n++){
    const sk=pose(runtime.data,0,Math.fround(n/trial.fps)),axes=lines(sk);
    const groups=new Map(model.order.map(id=>[id,[]])),meshes=[];
    for(const [i,s] of sk.drawOrder.entries()){
      const row=rows[i],p=trial.frames[n].parts[row.index],a=s.getAttachment();
      if(row.extra){assert(!a);continue}
      assert.equal(a?.name,p.image+row.side,'附件切换异常 F'+n);
      groups.get(p.id).push(s);
      if(!base.has(a.name))continue;
      const v=geometry(s),r=strain(base.get(a.name),v,a.triangles);
      if(!(peaks.get(a.name)?.worst>=r.worst))peaks.set(a.name,{...r,id:a.name,frame:n,xy:point(r.point)});
      for(const [bad,reason] of [[r.flips,'翻转'],[r.min<.55||r.max>1.55,'边长异常'],[r.area<.35,'面积压缩']])
        if(bad)issue(a.name,reason,n,point(r.point),r.worst);
      meshes.push({id:a.name,points:v.map((z,j)=>j%2?origin[1]-z:z+origin[0])});
    }
    for(const [i,q] of trial.checks.entries()){
      const [x,y]=axes[q.index],pixels=contact(sk,groups,q,x-origin[0],origin[1]-y);
      const c=checks[i];
      if(!n)c.start=pixels;
      if(pixels<c.min)Object.assign(c,{min:pixels,frame:n});
      if(pixels<4||pixels<c.start*.2)issue(q.joint,'搭接不足',n,[x,y],c.start/(1+pixels));
    }
    for(const ik of sk.ikConstraints){
      const b=ik.bones.at(-1),t=ik.target;
      const err=Math.hypot(b.worldX+b.a*b.data.length-t.worldX,b.worldY+b.c*b.data.length-t.worldY);
      maxContactError=Math.max(maxContactError,err);
      if(err>1)issue(ik.data.name,'锁定偏移',n,point([t.worldX,t.worldY]),err);
    }
    frameData.push({lines:axes,meshes,parts:trial.frames[n].parts});
  }
  return {stat,checks,peaks:[...peaks.values()],review:[...review.values()],maxContactError,frameData,topology};
}
module.exports={audit,snapshot,strain,geometry,contact};
