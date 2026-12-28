const {sp}=require('./runtime42.cjs');
const {samples}=require('./samples.cjs');
const {pose}=require('./render.cjs');

// 单轨的运行时贝塞尔采样点位于参数 .3 和 .7，解二元方程恢复控制点。
function controls(a,b,p,q){
  const m=.441,n=.189,d=m*m-n*n;
  const u=p-.343*a-.027*b,v=q-.027*a-.343*b;
  return [(m*u-n*v)/d,(m*v-n*u)/d];
}
function sparse(times,values,tracks=[],eps=1e-9){
  if(!Number.isFinite(eps)||eps<0||times.length!==values.length||
    !times.every((t,i)=>Number.isFinite(t)&&(!i||t>times[i-1])&&values[i].length===values[0].length&&values[i].every(Number.isFinite)))
    throw Error('检查精简采样时间、通道或误差');
  if(times.length<2)return times.map((t,i)=>[t,...values[i]]);
  const ids=new Map(times.map((x,i)=>[x,i])),keep=new Set([0,times.length-1]);
  for(const t of tracks)for(const k of t.keys){if(!ids.has(k.time))throw Error("采样缺少原键");keep.add(ids.get(k.time))}
  const fields=values[0].length,keys=[];
  function fit(i,j){
    const a=times[i],b=times[j],v=values[i],w=values[j];
    const key=[a,...v],src=tracks.length===1?tracks[0].keys:null;
    const n=src?.findIndex(k=>k.time===a),k=src?.[n];
    if(k&&src[n+1]?.time===b&&k.curve==='stepped'&&values.slice(i,j).every(x=>x.every((y,c)=>Math.abs(y-v[c])<eps))){
      keys.push([...key,'stepped']);return;
    }
    if(fields===1&&k?.samples?.length===1&&src[n+1]?.time===b){
      const s=k.samples[0],delta=src[n+1].values[0]-k.values[0];
      if(Math.abs(delta)>.0001){
        const [x,y]=controls(a,b,s[2][0],s[6][0]).map(t=>Math.min(b,Math.max(a,t)));
        const [u,z]=controls(k.values[0],src[n+1].values[0],s[2][1],s[6][1]).map(t=>v[0]+(w[0]-v[0])*(t-k.values[0])/delta);
        if(x<=y&&Math.abs(Math.abs(w[0]-v[0])-Math.abs(delta))<.001){keys.push([...key,[x,u,y,z]]);return}
      }
    }
    let worst=eps,at;
    for(let h=i+1;h<j;h++)for(let c=0;c<fields;c++){
      const err=Math.abs(values[h][c]-v[c]-(w[c]-v[c])*(times[h]-a)/(b-a));
      if(err>worst){worst=err;at=h}
    }
    if(at!==undefined){fit(i,at);fit(at,j)}else keys.push(key);
  }
  const sorted=[...keep].sort((a,b)=>a-b);
  for(let i=1;i<sorted.length;i++)fit(sorted[i-1],sorted[i]);
  return [...keys,[times.at(-1),...values.at(-1)]];
}

// 只精简线性骨轨。时间轴边界、插值曲线、插槽、层序及附件变形原样保留。
function simplify(animation,constantOnly=false){
  const bones=Object.create(null);
  let before=0,after=0;
  for(const [name,tracks] of Object.entries(animation.bones??{})){
    const dst=bones[name]={};
    for(const [type,keys] of Object.entries(tracks)){
      before+=keys.length;
      let result=keys;
      if(keys.length>2&&!keys.some(k=>k.curve!=null)){
        const fields=type==='rotate'?['value']:['x','y'];
        const values=keys.map(k=>fields.map(f=>k[f]));
        if(values.every(v=>v.every(Number.isFinite))){
          const times=keys.map(k=>k.time);
          const keep=constantOnly?null:new Set(sparse(times,values).map(k=>k[0]));
          result=keys.filter((k,i)=>!constantOnly?keep.has(k.time):
            !i||i===keys.length-1||fields.some(f=>k[f]!==keys[i-1][f]||k[f]!==keys[i+1][f]));
        }
      }
      after+=result.length;dst[type]=result;
    }
  }
  return {before,after,animation:{...animation,bones}};
}
function compact(rig,atlas){
  const parse=r=>new sp.SkeletonJson(new sp.AtlasAttachmentLoader(atlas)).readSkeletonData(r);
  const stats={before:0,after:0,checked:0,constantOnly:[],fallback:[]},animations=Object.create(null);
  const reports=new Map();
  for(const [name,clip] of Object.entries(rig.animations)){
    const s=simplify(clip);reports.set(name,s);
    stats.before+=s.before;stats.after+=s.after;animations[name]=s.animation;
  }
  if(stats.before===stats.after)return stats;
  const dense=parse(rig),thin=parse({...rig,animations});
  const {difference}=require('./delivery-check.cjs');
  let safe;
  function equivalent(a,i,candidate){
    const times=samples(a,60).map(v=>v.秒);
    let valid=a.duration===candidate.animations[i].duration;
    for(const [j,t] of times.entries()){
      for(const sec of j?[t,(times[j-1]+t)/2]:[t]){
        const delta=difference(pose(dense,i,sec),pose(candidate,i,sec));
        stats.checked++;
        if(delta.max>1e-5||delta.slots.length){valid=false;break}
      }
      if(!valid)break;
    }
    return valid;
  }
  const original={...rig.animations};
  for(const [i,a] of dense.animations.entries()){
    const r=reports.get(a.name);
    if(r.before===r.after)continue;
    if(equivalent(a,i,thin)){rig.animations[a.name]=r.animation;continue}
    safe??=parse({...rig,animations:Object.fromEntries(Object.entries(original).map(([name,clip])=>[name,simplify(clip,true).animation]))});
    const s=simplify(original[a.name],true);
    if(s.after<s.before&&equivalent(a,i,safe)){
      rig.animations[a.name]=s.animation;stats.after+=s.after-r.after;stats.constantOnly.push(a.name);
    }else{stats.after+=r.before-r.after;stats.fallback.push(a.name)}
  }
  return stats;
}
module.exports={sparse,controls,simplify,compact};
