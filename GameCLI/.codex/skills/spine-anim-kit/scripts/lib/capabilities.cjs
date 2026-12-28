const {pose}=require('./render.cjs');
const {samples}=require('./samples.cjs');
const {unwrap}=require('./action-data.cjs');
const round=x=>Math.round(x*1000)/1000;

// 用运行时已求解的骨轴计算相邻段角差，剔除父级整体旋转。只记录实际出现的多骨附件。
function analyze(data,drivers){
  const weighted=new Map(),joints=[];
  for(const [index,anim] of data.animations.entries()){
    const ranges=new Map(),seen=new Set();
    for(const {秒:t} of samples(anim,30)){
      const sk=pose(data,index,t);
      for(const s of sk.slots){
        const a=s.attachment;
        if(!s.bone.active||!a?.bones||!a.region||s.color.a*a.color.a<=0||seen.has(a))continue;
        seen.add(a);
        const bones=drivers(s,sk);
        if(bones.length<2)continue;
        const key=JSON.stringify([s.data.name,a.name,bones]);
        if(!weighted.has(key))weighted.set(key,{slot:s.data.name,attachment:a.name,bones,actions:[]});
        weighted.get(key).actions.push(anim.name);
      }
      for(const b of sk.bones){
        const p=b.parent;
        if(!p||!b.active)continue;
        const name=b.data.name;
        const angle=Math.atan2(p.a*b.c-p.c*b.a,p.a*b.a+p.c*b.c)*180/Math.PI;
        const length=Math.hypot(b.a,b.c);
        if(!ranges.has(name))ranges.set(name,{bone:name,parent:p.data.name,last:angle,min:angle,max:angle,
          minAt:t,maxAt:t,short:length,long:length});
        const r=ranges.get(name),v=unwrap(angle,r.last);
        r.last=v;
        if(v<r.min){r.min=v;r.minAt=t}
        if(v>r.max){r.max=v;r.maxAt=t}
        r.short=Math.min(r.short,length);r.long=Math.max(r.long,length);
      }
    }
    for(const r of ranges.values())joints.push({action:anim.name,bone:r.bone,parent:r.parent,
      bend:round(r.max-r.min),minAt:r.minAt,maxAt:r.maxAt,axisScale:[round(r.short),round(r.long)]});
  }
  return {weighted:[...weighted.values()],joints:joints.sort((a,b)=>b.bend-a.bend)};
}
module.exports={analyze};
