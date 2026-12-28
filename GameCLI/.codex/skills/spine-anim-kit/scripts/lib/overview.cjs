const path = require('node:path');
const { createCanvas } = require('@napi-rs/canvas');
const { model, library } = require('./library.cjs');
const { source } = require('./preview.cjs');
const { pose, cameraFor, raster } = require('./render.cjs');
const { sp } = require('./runtime42.cjs');
const { samples } = require('./samples.cjs');

const W = 1600;
const round = n => Math.round(n * 10000) / 10000;
const point = (x,y) => [round(x),round(y)];
function bonesOf(sk) {
  return sk.bones.filter(b => b.active).map(b => ({
    name: b.data.name, parent: b.parent?.data.name ?? null,
    start: point(b.worldX,b.worldY),
    end: point(b.worldX+b.a*b.data.length,b.worldY+b.c*b.data.length)
  }));
}

// 比较同一骨骼两端在世界坐标中的位移，保留实际采样时刻。
function motion(data, name) {
  const index = data.animations.findIndex(a => a.name === name);
  const anim = data.animations[index];
  const times = samples(anim, 30);
  const first = bonesOf(pose(data,index,0));
  const ranges = new Map(first.map(b => [b.name, {bone:b.name, distance:0, time:0}]));
  let peak = { score:-1 };
  for (const {秒:time} of times) {
    const sk = pose(data,index,time);
    const current = bonesOf(sk);
    let score = 0;
    for (const [i,b] of current.entries()) {
      const a = first[i];
      const d = Math.max(...['start','end'].map(k => Math.hypot(b[k][0]-a[k][0],b[k][1]-a[k][1])));
      const range = ranges.get(b.name);
      if (d > range.distance) Object.assign(range,{distance:round(d),time});
      score += d;
    }
    if (score > peak.score) peak = {score, time, sk};
  }
  return { sk:peak.sk, info:{ name, duration:anim.duration, time:peak.time, samples:times.length,
    largestDisplacements:[...ranges.values()].sort((a,b)=>b.distance-a.distance).slice(0,5) } };
}

// Spine 的加权顶点按「影响骨数，骨索引…」逐顶点排列。
function drivers(slot, sk) {
  const indices = slot.attachment.bones;
  if (!indices?.length) return [slot.bone.data.name];
  const names = new Set();
  for (let i=0;i<indices.length;) {
    const count = indices[i++];
    for (let j=0;j<count;j++) names.add(sk.bones[indices[i++]].data.name);
  }
  return [...names];
}
// 待机以外的隐藏件和共用资源也要在拆件前可查。仅列出当前场景真实存在的图块。
function inventory(data,sk){
  return data.slots.flatMap(s=>Object.entries(data.defaultSkin?.attachments[s.index]??{}).flatMap(([key,a])=>{
    if(!a.region)return [];
    const events={};
    for(const action of data.animations){
      const tracks=action.timelines.filter(t=>t.slotIndex===s.index&&(!t.attachment||t.attachment===a));
      if(tracks.length)events[action.name]=tracks.map(t=>t.constructor.name.replace(/Timeline$/,''));
    }
    return [{slot:s.name,bone:s.boneData.name,attachment:key,region:a.region.name,setup:s.attachmentName===key,
      drivers:drivers({attachment:a,bone:sk.bones[s.boneData.index]},sk),events}];
  }));
}
function analyze(hero, scene, height, index, priority) {
  const {data,pma,dir} = source(hero,scene);
  const names = data.animations.map(a => a.name);
  if (!names.includes('idle')) throw Error(model(hero)+' 缺少 idle');
  const idle = pose(data,names.indexOf('idle'),0);
  const slots = idle.drawOrder.filter(s => s.bone.active &&
    (s.attachment instanceof sp.RegionAttachment || s.attachment instanceof sp.MeshAttachment));
  const actions = [...new Set([...priority,'battle_idle','run','attack','skill','hit','death',...names])]
    .filter(n => n !== 'idle' && names.includes(n)).slice(0,6).map(n => motion(data,n));
  const info = {
    role:index ? 'aux' : 'main', id:model(hero), name:hero.名称, profession:hero.职业,
    scene:path.basename(dir), source:path.relative(library,dir).split(path.sep).join('/'),
    version:hero.资源版本, spine:data.version, pose:{name:'idle',time:0}, displayHeight:height,
    bounds:idle.getBoundsRect(), bones:bonesOf(idle),
    parts:slots.map(s => ({slot:s.data.name,attachment:s.attachment.name,bone:s.bone.data.name,drivers:drivers(s,idle),
      kind:s.attachment instanceof sp.MeshAttachment ? 'mesh' : 'region'})),
    inventory:inventory(data,idle),capabilities:require('./capabilities.cjs').analyze(data,drivers),
    animations:Object.fromEntries(data.animations.map(a => [a.name,a.duration])),
    motion:actions.map(a => a.info)
  };
  return { info, slots, idle, pma, actions, size:Math.max(560,410+Math.min(height || 112,240),Math.ceil(slots.length/6)*132+38)+408 };
}

function label(g,s,x,y,w,size=18,color='#ebf3fb') {
  g.fillStyle=color;
  g.font=size+'px "Microsoft YaHei", sans-serif';
  g.fillText(s,x,y,w);
}
function tile(g,sk,pma,x,y,w,h,cam=cameraFor([sk])) {
  const c = createCanvas(w,h);
  const camera = {...cam,width:w,height:h,scale:cam.scale*Math.min(w,h)/256,linear:true};
  raster(c.getContext('2d'),camera,pma)(sk);
  g.fillStyle='#dce7f0';
  g.fillRect(x,y,w,h);
  g.drawImage(c,x,y);
  return camera;
}
function overlay(g,bones,c,x,y) {
  const xy = ([u,v]) => [x+c.width/2+(u-c.cx)*c.scale,y+c.height/2-(v-c.cy)*c.scale];
  const map = new Map(bones.map(b=>[b.name,b]));
  g.save();
  g.beginPath(); g.rect(x,y,c.width,c.height); g.clip();
  function line(a,b,color,width) {
    g.beginPath(); g.moveTo(...xy(a)); g.lineTo(...xy(b));
    g.strokeStyle=color; g.lineWidth=width; g.stroke();
  }
  for (const b of bones) {
    const parent = map.get(b.parent);
    if (parent) line(parent.start,b.start,'#08466872',1.3);
  }
  for (const b of bones) {
    line(b.start,b.end,'#06293e',5);
    line(b.start,b.end,'#24e2ef',2.4);
    g.beginPath(); g.arc(...xy(b.start),3.3,0,Math.PI*2);
    g.fillStyle='#ffdc68'; g.fill(); g.lineWidth=1.4; g.strokeStyle='#06293e'; g.stroke();
  }
  g.restore();
}

function panel(g,{info,slots,idle,pma,actions,size}) {
  label(g,(info.role==='main'?'主参考':'辅助参考')+'    '+info.id+'    '+info.name,24,40,700,26);
  label(g,info.scene+'    /    Spine '+info.spine+'    /    idle  0 s',868,40,700,19,'#97d5e5');
  label(g,'01    整身与缩略对照',24,84,400);
  label(g,'02    待机驱动骨段    ·    全骨架 '+info.bones.length+' 骨',446,84,410);
  label(g,'03    待机附件    ·    从后到前，独立缩放',868,84,700);
  tile(g,idle,pma,24,102,408,408);
  const camera = tile(g,idle,pma,446,102,408,408);
  const visible = new Set();
  for (const name of info.parts.flatMap(p=>p.drivers)) {
    for (let b=idle.findBone(name);b;b=b.parent) visible.add(b.data.name);
  }
  overlay(g,info.bones.filter(b=>visible.has(b.name)),camera,446,102);
  const height = info.displayHeight;
  const h = height || 112;
  const w = Math.ceil(h*info.bounds.width/info.bounds.height);
  if (h<=240 && w<=360) {
    const cam = cameraFor([idle]);
    cam.scale=h/info.bounds.height*256/Math.min(w+6,h+6);
    tile(g,idle,pma,24,522,w+6,h+6,cam);
    label(g,height ? h+' px 高度对照' : '112 px 缩略示意',w+42,552,Math.max(40,398-w),15);
  } else label(g,'目标高度 '+height+' px，超出缩略格',24,552,390);
  label(g,'青线为骨段，黄点为骨骼原点，细线为父子关系',446,550,405,16,'#a9c7db');
  slots.forEach((s,i) => {
    const x=868+i%6*118,y=102+Math.floor(i/6)*132;
    const view=Object.assign(Object.create(idle),{drawOrder:[s]});
    tile(g,view,pma,x,y,110,104);
    label(g,(i+1)+'  '+s.data.name,x,y+123,109,14);
  });
  const top=size-288;
  label(g,'04    代表动作    /    各动作相对首帧骨段总位移最大的采样姿势，统一比例',24,top-18,1510,19);
  if (!actions.length) return;
  const cam=cameraFor(actions.map(a=>a.sk));
  actions.forEach(({sk,info:a},i)=>{
    const x=24+i*260;
    tile(g,sk,pma,x,top,250,238,cam);
    label(g,a.name+'    '+round(a.time)+' s',x,top+262,248,17);
  });
}
function build(heroes, scenes, height, priority=[]) {
  const panels=heroes.map((h,i)=>analyze(h,scenes[i],height,i,priority));
  const canvas=createCanvas(W,panels.reduce((n,p)=>n+p.size,0));
  const g=canvas.getContext('2d');
  for (const p of panels) {
    g.fillStyle=p.info.role==='main'?'#142638':'#20364a';
    g.fillRect(0,0,W,p.size);
    panel(g,p);
    g.translate(0,p.size);
  }
  return {png:canvas.toBuffer('image/png'),references:panels.map(p=>p.info)};
}
module.exports={drivers,build};

