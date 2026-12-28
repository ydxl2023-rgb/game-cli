const assert=require('node:assert/strict');
const {sp}=require('./runtime42.cjs');
const {pose}=require('./render.cjs');
const {project}=require('./assembly-fit.cjs');
const {distance,inverse}=require('./assembly-model.cjs');
const {createCanvas}=require('@napi-rs/canvas');
const rad=Math.PI/180;
const rotate=([x,y],a)=>[x*Math.cos(a*rad)-y*Math.sin(a*rad),x*Math.sin(a*rad)+y*Math.cos(a*rad)];
const sub=([x,y],[u,v])=>[x-u,y-v];
const add=([x,y],[u,v])=>[x+u,y+v];

// [局部角度, 首个峰值帧]。相邻关节依次到达峰值，保留各自单独活动的时段。
function profile(name,parent){
  if(/杖|武器|weapon|staff|sword|shield/i.test(name))return [0,15];
  if(!parent)return [5,15];
  if(/前臂|小臂|肘|forearm|lower.arm|lowerarm|elbow/i.test(name))return [-38,15];
  if(/腕|手|hand|wrist/i.test(name))return [16,21];
  if(/上臂|肩|arm|shoulder/i.test(name))return [26,9];
  if(/小腿|shin/i.test(name))return [-28,15];
  if(/大腿|thigh/i.test(name))return [18,9];
  if(/发|hair/i.test(name))return [5,21];
  if(/颈|neck/i.test(name))return [4,9];
  if(/头|head/i.test(name))return [12,15];
  if(/裙|披风|skirt|cape/i.test(name))return [-9,21];
  return [9,parent.peakFrame===15?21:15];
}

function pulse(i,center){
  const d=Math.abs(i%30-center);
  return d>=9?0:(i<30?1:-1)*(1+Math.cos(Math.PI*d/9))/2;
}

// 沿用 segment-motion 的父坐标转换和 Spine 4.2 运行时采样。画布 y 轴向下。
function build(model,angles={},designParts=[]){
  const {bones,joints,parts,order}=model;
  assert(angles&&typeof angles==='object'&&!Array.isArray(angles),'需要骨段角度表');
  for(const [id,v] of Object.entries(angles))
    assert(Object.hasOwn(bones,id)&&Number.isFinite(v)&&Math.abs(v)<=180,'无效骨段或角度 '+id);
  const list=[{name:'root'}],motion={},axes=new Map(),owners=new Map(),rigid=[];
  const sorted=new Map();
  function visit(id){
    if(sorted.has(id))return;
    if(bones[id].parent)visit(bones[id].parent);
    sorted.set(id,bones[id]);
  }
  Object.keys(bones).forEach(visit);
  for(const [id,b] of sorted){
    const parent=axes.get(b.parent),start=joints[b.start],end=joints[b.end];
    const [dx,dy]=sub(end,start),theta=Math.atan2(dy,dx)/rad;
    const [x,y]=rotate(sub(start,parent?.start??[0,0]),-(parent?.theta??0));
    const name='b'+axes.size,owner=owners.get(b.driver);
    if(owner){
      assert((owner.parent===b.parent&&distance(owner.start,start)<.001)||parent?.driver===b.driver,'合绘件跨独立骨链 '+id);
      assert(!angles[id],'合绘段无法独立转动 '+id);
      rigid.push(id);
    }
    const held=designParts.some(p=>p.id===b.driver&&p.grip);
    const [angle,center]=profile(id,parent);
    const peak=owner?(parent?.driver===b.driver?0:owner.peak):(angles[id]??(held?0:angle));
    const peakFrame=owner?.peakFrame??center;
    const axis={...b,id,start,theta,name,peak,peakFrame};
    axes.set(id,axis);
    if(!owner)owners.set(b.driver,axis);
    list.push({name,parent:parent?.name??'root',x,y:-y,rotation:(parent?.theta??0)-theta,length:b.length});
    motion[name]={rotate:Array.from({length:61},(_,i)=>({time:i/30,value:-peak*pulse(i,peakFrame)}))};
  }
  assert([...axes.values()].some(a=>a.peak),'至少需要一个活动骨段');
  const skeleton={skeleton:{spine:'4.2.121'},bones:list,animations:{trial:{bones:motion}}};
  const data=new sp.SkeletonJson(null).readSkeletonData(skeleton);
  const hosts=new Map(parts.map(p=>[p.id,p])),swaps=new Map();
  for(const p of parts.filter(p=>p.variant)){
    if(!swaps.has(p.host))swaps.set(p.host,[]);
    swaps.get(p.host).push(p.id);
  }
  const groups=Math.max(1,...Array.from(swaps.values(),v=>v.length));
  assert(groups<=59,'单件替换数量超过试绑帧数');
  const frames=[];
  for(let i=0;i<60;i++){
    const sk=pose(data,0,i/30),lines=[],transforms=new Map();
    for(const a of axes.values()){
      const b=sk.findBone(a.name),o=[b.worldX,-b.worldY];
      const end=[o[0]+b.a*a.length,o[1]-b.c*a.length];
      const delta=Math.atan2(-b.c,b.a)/rad-a.theta;
      if(!i)assert(distance(o,a.start)<.001&&distance(end,joints[a.end])<.001,'首帧偏移 '+a.id);
      lines.push([...o,...end]);
      transforms.set(a.id,p=>[...add(o,rotate(sub(p,a.start),delta)),p[2],p[3]+delta]);
    }
    const slot=Math.floor((i-1)*groups/59),duration=Math.min(4,Math.floor(59/groups));
    const rows=order.map(id=>{
      const alt=i&&i>Math.ceil((slot+1)*59/groups)-duration?swaps.get(id)?.[slot]:null;
      const host=hosts.get(id),p=hosts.get(alt||id);
      const axis=owners.get(id)?.id??host.segments[0];
      return {id,image:p.id,pose:i?transforms.get(axis)(p.pose):p.pose,opening:host.opening};
    });
    frames.push({lines,parts:rows,order});
  }
  return {skeleton,axes:[...axes.values()],rigid,frames};
}

function alpha(img){
  const g=createCanvas(img.width,img.height).getContext('2d');
  g.drawImage(img,0,0);
  return g.getImageData(0,0,img.width,img.height);
}
// 两个附件的投影只在关节邻域取交集，避免远端交叉掩盖脱节。
function contact({width,height,data},row){
  const [x,y,k,a]=row.pose,c=Math.cos(a*rad)/k,s=Math.sin(a*rad)/k;
  return (u,v)=>{
    const i=Math.floor((u-x)*c+(v-y)*s+width/2);
    const j=Math.floor((v-y)*c-(u-x)*s+height/2);
    return i>=0&&j>=0&&i<width&&j<height&&data[4*(i+j*width)+3]>=128;
  };
}
function inspect(model,trial,images){
  const masks=new Map(Array.from(images,([id,img])=>[id,alpha(img)]));
  const parts=new Map(model.parts.map(p=>[p.id,p])),checks=[];
  const {axes,frames}=trial;
  for(const [index,a] of axes.entries()){
    const parent=model.bones[a.parent];
    if(!parent||parent.driver===a.driver)continue;
    const joint=model.bones[a.id].start,ids=[parent.driver,a.driver];
    if(checks.some(q=>q.joint===joint&&q.ids.join('/')===ids.join('/')))continue;
    const radius=Math.max(6,Math.min(72,Math.ceil(Math.min(a.length,parent.length)*.55)));
    const samples=frames.map(f=>{
      const [x,y]=f.lines[index],rows=ids.map(id=>f.parts.find(p=>p.id===id));
      const [left,right]=rows.map(p=>contact(masks.get(p.image),p));
      let pixels=0;
      for(let j=Math.floor(y)-radius;j<Math.floor(y)+radius;j++)
        for(let i=Math.floor(x)-radius;i<Math.floor(x)+radius;i++)
          if(left(i+.5,j+.5)&&right(i+.5,j+.5))pixels++;
      const gap=Math.max(...rows.map(r=>{
        const p=parts.get(r.image);
        const local=p.local[joint]??inverse(p.pose,p.size,model.joints[joint]);
        return distance(project(r.pose,p.size,local),[x,y]);
      }));
      return {pixels,gap:+gap.toFixed(3)};
    });
    const min=Math.min(...samples.map(s=>s.pixels)),maxGap=Math.max(...samples.map(s=>s.gap));
    const reasons=[];
    if(!min)reasons.push('局部无搭接');
    else if(min<4||min<samples[0].pixels*.2)reasons.push('搭接偏低');
    if(maxGap>2)reasons.push('接口偏移');
    checks.push({joint,ids,index,radius,samples,min,maxGap,reasons,
      minFrame:samples.findIndex(s=>s.pixels===min),gapFrame:samples.findIndex(s=>s.gap===maxGap)});
  }
  return checks;
}
module.exports={build,inspect};
