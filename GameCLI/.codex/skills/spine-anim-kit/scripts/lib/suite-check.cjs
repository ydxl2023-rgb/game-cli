const assert=require('node:assert/strict');
const {read,exists,save,hash}=require('./library.cjs');
const {pose}=require('./render.cjs');
const {scan,motion,select,dist}=require('./action-data.cjs');
const {tracks}=require('./action-map.cjs');
const {anchor}=require('./shared.cjs');
const {pathsFor,check}=require('./motion.cjs');
const {checkLayers,mapSlots}=require('./layer-check.cjs');
const {evaluate}=require('./review.cjs');
const {digest}=require('./suite.cjs');
const view=require('./motion-view.cjs');
function extremes(coords,times){
  const absolute=coords.map(p=>dist(...p)),max=Math.max(...absolute);
  const ranges=[0,1].map(j=>[0,1].map(k=>{
    const v=coords.map(p=>p[j][k]),lo=Math.min(...v),hi=Math.max(...v);
    return {lo,hi,span:hi-lo,start:v[0],end:v.at(-1),minAt:times[v.indexOf(lo)],maxAt:times[v.indexOf(hi)]};
  }));
  return {max,time:times[absolute.indexOf(max)],ranges};
}
function pointPath(spec,pairs,anchors){
  const {name,slot,target='shared_'+slot,index,to=index}=spec;
  const coords=pairs.map(pair=>pair.map((s,j)=>{
    const p=anchor(s,j?target:slot,j?to:index),a=anchors[j];
    return p?[(p[0]-a.x)/a.h,(p[1]-a.y)/a.h]:null;
  }));
  if(coords.some(p=>p.includes(null)))return null;
  const errors=coords.map(p=>dist(...p.map((v,j)=>v.map((x,k)=>x-coords[0][j][k]))));
  const error=Math.max(...errors);
  return {name,target,coords,error,i:errors.indexOf(error)};
}
function inspect(x,name){
  const {data,runtime,axes,ctx,ref,plan,bases,heights,out}=x;
  const cfg=plan.actions[name],mapping={...plan.mapping,...cfg.mapping};
  const index=data.animations.findIndex(a=>a.name===name);
  const {frames,poses}=scan(data,index);
  const {paths:refPaths,angles}=motion(frames,poses,tracks(poses[0],ctx,mapping));
  const n=runtime.data.animations.findIndex(a=>a.name===name),anim=runtime.data.animations[n];
  const report={action:name,mapping,frames,paths:refPaths,selected:select(frames,refPaths,angles),duration:anim.duration,config:{phases:cfg.phases??[]}};
  const times=frames.map(f=>f.time);
  for(const t of anim.timelines)for(let j=0;j<t.frames.length;j+=t.getFrameEntries()){
    const sec=t.frames[j],i=times.findIndex(s=>Math.abs(s-sec)<1e-6);
    if(i<0)times.push(sec);else times[i]=Math.max(times[i],sec);
  }
  times.sort((a,b)=>a-b);
  const pairs=times.map(t=>[pose(data,index,Math.fround(t)),pose(runtime.data,n,Math.fround(t))]);
  const root=axes.find(a=>!a.parent);
  const anchors=bases.map((s,j)=>{
    const b=s.findBone(j?root.name:mapping[root.id]);
    return {x:b.worldX,y:b.worldY,h:heights[j]};
  });
  const paths=pathsFor(report,axes,ctx,pairs,anchors),errors=[],resources=[];
  const map=mapSlots(ctx,report,ref,pairs[0]);
  for(const {slot} of plan.shared??[]){
    const target='shared_'+slot;
    map[target]=slot;
    let active=0,mismatch=0;
    for(const [left,right] of pairs){
      const a=left.findSlot(slot),b=right.findSlot(target);
      if(a.attachment)active++;
      if(!!a.attachment!==!!b.attachment||a.attachment&&Math.abs(a.color.a-b.color.a)>.01)mismatch++;
    }
    if(mismatch)errors.push(slot+' 显隐或透明度不符 '+mismatch);
    if(active)resources.push({slot,active,mismatch});
  }
  for(const spec of cfg.trackPoints??[]){
    const path=pointPath(spec,pairs,anchors);
    if(path)paths.push(path);else errors.push('轨迹槽未全程激活 '+spec.name);
  }
  const {alerts,checks}=check(ctx,pose(runtime.data,-1,0),pairs.map(p=>p[1]),axes);
  const gait=require('./gait.cjs').compare({pairs,ref,axes,mapping,anchors,times,root,cfg,action:name,feet:cfg.feet??plan.feet});
  if(gait){paths.push(...gait.paths);alerts.push(...gait.alerts)}
  const layers=checkLayers(pairs,map);
  alerts.unshift(...layers.alerts);
  for(const a of alerts)if(a.reason==='网格翻转')errors.push(a.id+' 网格翻转');
  const summary={duration:anim.duration,tracks:anim.timelines.length,keys:anim.timelines.reduce((n,t)=>n+t.getFrameCount(),0)};
  const input={ctx,report,axes,anchors,times,pairs,paths,alerts,checks,layers,summary};
  const {data:result,png}=evaluate({...input,pma:runtime.pma},cfg.loop);
  const v=view.views({...input,pma:[x.pma,runtime.pma]});
  save(out('check/'+name+'.png'),png);
  save(out('compare/'+name+'.png'),v.png);
  const metrics=paths.map(p=>({name:p.name,relative:p.error,...extremes(p.coords,times)}));
  const row={...result,gait:gait?.report,metrics,resources,errors,boardHash:hash(png),picture:hash(v.png),framesHash:digest(v.payload)};
  return {row,payload:v.payload};
}
// 公共槽的顺序和默认附件影响所有动作。无默认附件且本动作未使用的挂点可以独立失效。
function dependencies(rig,shared=[]){
  const names=new Set(shared.map(s=>'shared_'+s.slot));
  const isolated=new Set(rig.slots.filter(s=>names.has(s.name)&&!s.attachment).map(s=>s.name));
  const subset=(obj,keep)=>Object.fromEntries(Object.entries(obj).filter(([k])=>keep(k)));
  const core={...rig,slots:rig.slots.map(s=>isolated.has(s.name)?{name:s.name}:s),
    skins:rig.skins.map(s=>({...s,attachments:subset(s.attachments,k=>!isolated.has(k))}))};
  return {core,used(anim){
    const active=k=>isolated.has(k)&&!!(anim.slots?.[k]||Object.values(anim.attachments??{}).some(s=>s[k]));
    return [shared.filter(s=>!isolated.has('shared_'+s.slot)||active('shared_'+s.slot)),
      rig.slots.filter(s=>active(s.name)),rig.skins.map(s=>subset(s.attachments,active))];
  }};
}
async function compare(x){
  const {out,names,signature}=x,record=out('review.json');
  const pending=[];
  const last=exists(record)?read(record):null,rows=[],clips=[];
  const {animations,...rig}=x.rig;
  const deps=dependencies(rig,x.plan.shared),stats={reused:[],checked:[]};
  const base=digest(['gait-v1',x.source,deps.core,x.plan.mapping,x.plan.feet,require('./suite.cjs').bytes(out('character.atlas')),
    x.runtime.atlas.pages.map(p=>hash(p.texture.getImage().data))]);
  // 只从已经校验的播放器读取 JSON 数据，不执行页面脚本。
  const oldPage=last?.base===base&&exists(out('compare.html'))?require('node:fs').readFileSync(out('compare.html'),'utf8'):'';
  const cache=new Map(oldPage&&hash(oldPage)===last.html?
    JSON.parse(oldPage.split('const clips=')[1].split(',list=document.getElementById')[0]):[]);
  for(const name of names){
    const input=digest([base,animations[name],x.plan.actions[name],deps.used(animations[name])]);
    const old=last?.rows.find(r=>r.action===name),cached=cache.get(name);
    if(cached&&old?.input===input){
      const {stamp,review,...data}=old;
      const intact=(dir,h)=>exists(out(dir+'/'+name+'.png'))&&require('./suite.cjs').bytes(out(dir+'/'+name+'.png'))===h;
      if(stamp===digest(data)&&digest(cached)===old.framesHash&&intact('check',old.boardHash)&&intact('compare',old.picture)){
        stats.reused.push(name);rows.push(old);clips.push([name,cached]);continue;
      }
    }
    stats.checked.push(name);
    pending.push({name,input,old});
  }
  const {workers,results}=await require('./parallel.cjs').run({stage:14,project:x.project,signature},
    stats.checked,name=>inspect(x,name));
  stats.workers=workers;
  for(const [i,{name,input,old}] of pending.entries()){
    const {row,payload}=results[i];
    row.input=input;row.clip=input;
    const stamp=digest(row);
    rows.push({...row,stamp,review:old?.stamp===stamp?old.review:{status:'pending'}});
    clips.push([name,payload]);
  }
  rows.sort((a,b)=>names.indexOf(a.action)-names.indexOf(b.action));
  clips.sort((a,b)=>names.indexOf(a[0])-names.indexOf(b[0]));
  const page=view.page(clips);
  save(out('compare.html'),page);
  save(record,JSON.stringify({source:signature,base,html:hash(page),rows},null,2));
  return stats;
}
module.exports={inspect,dependencies,compare,extremes,pointPath};
