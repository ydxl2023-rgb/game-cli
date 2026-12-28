const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {raster}=require('./render.cjs');
const {vertices}=require('./shared.cjs');

const footName=/脚|靴|鞋|足|boot|foot|shoe/i;
function identify(pair,ref,axes,mapping){
  const feet=ref.parts.filter(s=>footName.test(s.slot));
  if(feet.length!==2)return [];
  return feet.map(f=>{
    const names=axes.filter(a=>f.drivers.includes(mapping[a.id])).map(a=>a.name);
    const candidates=pair[1].slots.filter(s=>s.attachment&&names.includes(s.bone.data.name));
    const likely=candidates.filter(s=>footName.test(s.data.name));
    return [f.slot,(likely.length===1?likely:candidates.length===1?candidates:[])[0]?.data.name];
  });
}
// 在各脚自身的小画布取实色横向重心与最低点，不让服装、武器和地影改变采样。
function sole(sk,name,h,g){
  const slot=sk.findSlot(name);
  if(!slot?.bone.active||!slot.attachment?.region||slot.color.a<=0)return null;
  const v=vertices(slot),xs=v.filter((_,i)=>!(i%2)),ys=v.filter((_,i)=>i%2);
  const cx=(Math.min(...xs)+Math.max(...xs))/2,cy=(Math.min(...ys)+Math.max(...ys))/2;
  const scale=Math.min(1000/h,380/Math.max(Math.max(...xs)-Math.min(...xs),Math.max(...ys)-Math.min(...ys)));
  const seen=new Uint8Array(384*384);
  let sum=0,count=0,low=0;
  raster(g,{width:384,height:384,cx,cy,scale},false,k=>{
    if(seen[k])return;
    seen[k]=1;sum+=k%384;count++;low=Math.max(low,Math.floor(k/384));
  })({color:sk.color,drawOrder:[slot]});
  return count?[cx+(sum/count-191.5)/scale,cy-(low-191.5)/scale]:null;
}
const span=v=>Math.max(...v)-Math.min(...v);
function summarize(frames,times,loop){
  const feet=[0,1].map(j=>{
    const x=frames.map(p=>p[j][0]),y=frames.map(p=>p[j][1]);
    const lift=span(y),peak=y.indexOf(Math.max(...y)),ground=Math.min(...y);
    const support=y.map(v=>v<=ground+Math.max(.003,lift*.15));
    const landing=times.filter((_,i)=>support[i]&&((i>0&&!support[i-1])||(i===0&&loop&&!support.at(-2))));
    return {stride:span(x),lift,peak,peakAt:times[peak],landing,support:times.filter((_,i)=>support[i])};
  });
  const separation=frames.map(p=>p[0][0]-p[1][0]);
  return {feet,alternate:Math.min(...separation)<-.01&&Math.max(...separation)>.01};
}
function flags(a,b,duration,loop){
  const out=[];
  if(a.alternate&&!b.alternate)out.push([0,'双脚未交替跨步']);
  for(const [j,f] of a.feet.entries()){
    const q=b.feet[j],dt=Math.abs(q.peakAt-f.peakAt);
    if(f.stride>.04&&(q.stride<f.stride*.7||q.stride>f.stride*1.4))out.push([j,'步幅偏差']);
    if(f.lift>.012&&q.lift<f.lift*.5)out.push([j,'抬脚不足']);
    if(f.lift>.012&&(loop?Math.min(dt,duration-dt):dt)>duration*.1)out.push([j,'抬脚峰值错拍']);
  }
  return out;
}
function compare({pairs,ref,axes,mapping,anchors,times,root,cfg,action,feet}){
  if(!feet&&!/^(walk|run|runaway)(_|$)/i.test(action))return;
  if(feet)assert(Array.isArray(feet)&&feet.length===2&&feet.every(p=>Array.isArray(p)&&p.length===2&&
    p.every((s,j)=>typeof s==='string'&&pairs[0][j].findSlot(s))),'feet 应为两组 [参考槽,目标槽]');
  const slots=feet??identify(pairs[0],ref,axes,mapping);
  const unavailable=reason=>({report:{slots,reason},paths:[],alerts:[]});
  if(slots.length!==2||[0,1].some(j=>!slots.every(s=>s[j])||slots[0][j]===slots[1][j]))
    return unavailable('无法唯一配对独立脚槽，核实 feet 或目检');
  const g=createCanvas(1,1).getContext('2d'),frames=[[],[]],coords=[[],[]];
  for(const pair of pairs){
    const points=slots.map(s=>s.map((name,j)=>sole(pair[j],name,anchors[j].h,g)));
    if(points.some(p=>p.includes(null)))return unavailable('脚部隐藏或无实色，需目检');
    for(const [j,sk] of pair.entries()){
      const a=anchors[j],hip=sk.findBone(j?root.name:mapping[root.id]);
      frames[j].push(points.map(p=>[(p[j][0]-hip.worldX)/a.h,(p[j][1]-a.y)/a.h]));
    }
    points.forEach((p,k)=>coords[k].push(p.map(([x,y],j)=>[(x-anchors[j].x)/anchors[j].h,(y-anchors[j].y)/anchors[j].h])));
  }
  const paths=coords.map((points,k)=>{
    const errors=points.map(([a,b])=>Math.hypot(...a.map((v,i)=>v-points[0][0][i]-b[i]+points[0][1][i])));
    const error=Math.max(...errors);
    return {name:'足底 '+slots[k][1],coords:points,error,i:errors.indexOf(error)};
  });
  const [reference,target]=frames.map(f=>summarize(f,times,cfg.loop));
  const alerts=flags(reference,target,times.at(-1),cfg.loop).map(([k,reason])=>{
    const i=reason==='抬脚峰值错拍'?reference.feet[k].peak:paths[k].i;
    return {id:paths[k].name,reason,i,xy:coords[k][i][1].map((v,j)=>v*anchors[1].h+(j?anchors[1].y:anchors[1].x))};
  });
  return {paths,alerts,report:{slots,reference,target,warnings:alerts.map(a=>a.id+' '+a.reason)}};
}
module.exports={compare,summarize,flags,identify};
