const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {raster,cameraFor}=require('./render.cjs');
const {dist}=require('./action-data.cjs');

// 从可见附件的实际影响骨找候选。按待机画面归一位置、方向、父子关系和运动信息排序。
function candidates(ref,ctx,angles){
  const {trial}=ctx.source;
  const {width,height}=ctx.design.source;
  const box=ref.bounds;
  const normalized=([x,y])=>[(x-box.x)/box.width,1-(y-box.y)/box.height];
  const rows=ref.bones.map(b=>{
    const slots=ref.parts.filter(p=>p.drivers.includes(b.name)).map(p=>p.slot);
    return {...b,slots,xy:normalized(b.start)};
  }).filter(b=>dist(b.start,b.end)>.0001);
  const result=Object.create(null);
  const hands=ref.parts.filter(p=>/手|arm|hand/i.test(p.slot)&&p.drivers.length>=3);
  const target=ctx.design.parts;
  for(const a of trial.axes){
    const xy=[a.start[0]/width,a.start[1]/height],part=target.find(p=>p.id===a.driver);
    const role=/前臂|小臂|forearm/i.test(a.id)?1:/上臂|upperarm/i.test(a.id)?0:/手|hand/i.test(a.id)?2:-1;
    const rank=rows.map(b=>{
      const list=b.slots.join(' '),s=angles[b.name];
      const dir=Math.atan2(b.end[1]-b.start[1],b.end[0]-b.start[0])+a.theta*Math.PI/180;
      let score=-dist(xy,b.xy)*4+.35*Math.cos(dir)+(b.slots.length ? .15 : 0);
      if(s&&s.max.value-s.min.value>1)score+=.08;
      if(result[a.parent]?.[0]?.bone===b.parent)score+=.36;
      if(role>=0&&hands.some(p=>p.drivers[role]===b.name))score+=2;
      if(part?.grip&&/杖|武器|weapon|staff/i.test(list))score+=4;
      if(/头$|head/i.test(a.id)&&/脸|face/i.test(list))score+=2;
      if(/发|hair/i.test(a.id)&&/发|hair/i.test(list))score+=1;
      if(!a.parent&&/身|body/i.test(list))score+=1;
      return {bone:b.name,slots:b.slots,score:+score.toFixed(3)};
    });
    result[a.id]=rank.sort((a,b)=>b.score-a.score).slice(0,3);
  }
  return result;
}

// 持物长轴两端以实色投影的末端 3% 质心估算，避开附件外框留白。
function tips(sk,slot,b){
  const camera=cameraFor([sk]),image=createCanvas(256,256),pixels=new Set();
  raster(image.getContext('2d'),camera,false,i=>pixels.add(i))({color:sk.color,drawOrder:[slot]});
  if(!pixels.size)return [];
  const pts=Array.from(pixels,i=>b.worldToLocal({x:camera.cx+(i%256+.5-128)/camera.scale,
    y:camera.cy-(Math.floor(i/256)+.5-128)/camera.scale})).sort((a,b)=>a.x-b.x);
  const span=pts.at(-1).x-pts[0].x;
  return [pts.at(-1),pts[0]].map(end=>{
    const band=pts.filter(p=>Math.abs(p.x-end.x)<=span*.03);
    return ['x','y'].map(k=>band.reduce((v,p)=>v+p[k],0)/band.length);
  });
}
function tracks(sk,ctx,map,custom){
  const out=[];
  function add(name,bone,local){
    const b=sk.findBone(bone);
    assert(b&&Array.isArray(local)&&local.length===2&&local.every(Number.isFinite)&&typeof name==='string'&&name.trim(),'无效轨迹点 '+name);
    out.push({name,bone,local});
  }
  if(custom){
    assert(Array.isArray(custom)&&custom.length&&custom.length<=12,'需要 1–12 条轨迹');
    for(const p of custom)add(p.name,p.bone,p.local??[0,0]);
    return out;
  }
  const axes=ctx.source.trial.axes;
  const main=axes.find(a=>!a.parent);
  if(map[main.id])add('躯干基点',map[main.id],[0,0]);
  for(const a of axes){
    const bone=map[a.id];
    if(!bone)continue;
    if(/^(头|head)$/i.test(a.id))add('头部',bone,[0,0]);
    if(/手$|hand$/i.test(a.id))add(a.id,bone,[0,0]);
  }
  const prop=ctx.design.parts.find(p=>p.grip);
  if(prop){
    const bone=map[prop.segments[0]],b=bone&&sk.findBone(bone);
    const slot=sk.slots.find(s=>s.bone===b&&s.attachment&&/杖|武器|weapon|staff/i.test(s.data.name));
    if(slot)tips(sk,slot,b).forEach((local,i)=>add(i?'持物尾':'持物端',bone,local));
  }
  return out;
}
module.exports={candidates,tracks};
