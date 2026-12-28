const fs=require('node:fs'),assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {read,save,hash,exists}=require('./library.cjs');
const {catalog,select}=require('./reference.cjs');
const {sp}=require('./runtime42.cjs');
const {pose}=require('./render.cjs');
const {at,dist}=require('./action-data.cjs');
const {geometry,strain,contact}=require('./deform-audit.cjs');
const {merge,build}=require('./motion-keys.cjs');
const encode=v=>JSON.stringify(v,null,2)+'\n';
function check(ctx,base,poses,axes){
  const props=new Set(ctx.design.parts.filter(p=>p.grip).map(p=>p.id));
  const {trial}=ctx.source,meshes=new Map(),checks=trial.checks.map(q=>({joint:q.joint,min:Infinity})),alerts=new Map();
  function warn(id,i,reason,value){
    const key=id+reason;
    if(!alerts.has(key)||alerts.get(key).value<value)alerts.set(key,{id,i,reason,value});
  }
  for(const [i,sk] of poses.entries()){
    const groups=new Map(ctx.source.model.order.map(id=>[id,[]]));
    for(const [j,s] of sk.slots.entries()){
      const a=s.attachment;if(!a)continue;
      if(!ctx.binding.rows[j])continue;
      groups.get(trial.frames[0].parts[ctx.binding.rows[j].index].id).push(s);
      if(!a.triangles)continue;
      if(!meshes.has(a.name)){
        const slot=base.slots[j],old=slot.attachment;
        slot.setAttachment(base.getAttachment(j,a.name));meshes.set(a.name,geometry(slot));slot.setAttachment(old);
      }
      const r=strain(meshes.get(a.name),geometry(s),a.triangles);
      if(r.flips)warn(a.name,i,'网格翻转',r.flips);
      if(r.min<.55||r.max>1.55||r.area<.35)warn(a.name,i,'形变异常',r.worst);
    }
    for(const [j,q] of trial.checks.entries()){
      if(q.ids.some(id=>props.has(id)&&!groups.get(id).length))continue;
      const b=sk.findBone(axes[q.index].name),v=contact(sk,groups,q,b.worldX,b.worldY),c=checks[j];
      c.start??=v;
      if(v<c.min)Object.assign(c,{min:v,i});
      if(v<4||v<c.start*.2)warn(q.joint,i,'搭接不足',1/(1+v));
    }
  }
  return {checks:checks.filter(c=>Number.isFinite(c.min)),alerts:[...alerts.values()]};
}
function pathsFor(report,axes,ctx,pairs,anchors){
  const prop=ctx.design.parts.find(p=>p.grip);
  const paths=[];
  for(const track of report.paths){
    const tip=['持物端','持物尾'].indexOf(track.name);
    const id=tip>=0?prop?.segments[tip]:Object.keys(report.mapping).find(k=>report.mapping[k]===track.bone);
    const a=axes.find(a=>a.id===id);
    if(!a||report.mapping[id]!==track.bone)continue;
    const coords=pairs.map(([left,right])=>{
      const b=right.findBone(a.name),r=left.findBone(track.bone);
      const scale=b.data.length/(r.data.length||1);
      const p=[at(r,...track.local),tip>=0?at(b,b.data.length):at(b,...track.local.map(x=>x*scale))];
      return p.map(([x,y],j)=>[(x-anchors[j].x)/anchors[j].h,(y-anchors[j].y)/anchors[j].h]);
    });
    const errors=coords.map(p=>dist(...p.map(([x,y],j)=>[x-coords[0][j][0],y-coords[0][j][1]])));
    const error=Math.max(...errors);
    paths.push({name:track.name,target:id,tip:tip>=0,coords,error,i:errors.indexOf(error)});
  }
  return paths;
}
async function run([cmd,...args]){
  const comparison=cmd==='compare'||cmd==='review';
  const {values:{project,action,input}}=parseArgs({args,options:{project:{type:'string'},action:{type:'string'},...comparison?{}:{input:{type:'string'}}}});
  assert(project&&action&&/^[\p{L}\p{N}_-][\p{L}\p{N}_.-]*$/u.test(action)&&!action.endsWith('.'),'请指定 --project ID --action 动作名');
  const {ctx,plan,runtime}=await require('./deform.cjs').run(['load','--project',project]);
  const {file,trial,model}=ctx.source,rig=plan.rig;
  const dir='actions/'+action+'/',out=f=>file(dir+'13/'+f);
  const source=file(dir+'analysis.json'),report=read(source),{reference,duration,mapping}=report;
  const ref=read(file('reference/reference.json')).references.find(r=>r.role==='main');
  const h=select(catalog(),ref.id),test=read(file('test/test.json'));
  assert(action===report.action&&ref.id===reference.id&&ref.scene===reference.scene&&h.资源版本===reference.version&&
    test.source===hash(JSON.stringify([rig,model.assembledSHA256,ctx.design.source]))&&
    report.mappingKey===hash(JSON.stringify([reference,test.source])),'绑定或参考已变化，请复核 11、12');
  const axes=trial.axes.map(a=>({...a,name:ctx.binding.names.get(a.name)})),main=axes.find(a=>!a.parent);
  assert(mapping[main.id],'请先在 12 确认躯干映射');
  const refRuntime=require('./preview.cjs').source(h,ref.scene),data=refRuntime.data;
  const index=data.animations.findIndex(a=>a.name===action);
  assert(index>=0&&duration===data.animations[index].duration,'动作时间不一致');
  const refBase=pose(data,-1,0),base=pose(runtime.data,-1,0);
  const anchors=[refBase,base].map((s,j)=>{
    const bone=s.findBone(j?main.name:mapping[main.id]);
    return {x:bone.worldX,y:bone.worldY,h:s.getBoundsRect().height};
  });
  const json=out('motion.json'),clip=out('animation.json'),key=hash(fs.readFileSync(source));
  const old=exists(json)?read(json):null;
  const patch=input?read(input==='-'?0:input):{};
  assert(patch&&typeof patch==='object'&&!Array.isArray(patch),'请提供制作参数对象');
  assert(!old||old.source===key||(!comparison&&patch.reset===true),'第 12 步已更新，请核实后用 reset 重建');
  // 历史项目可能只保存了增量。首次修改时从已校验的成品取回所有骨轨。
  const legacy=old&&!old.explicit&&!patch.reset;
  let prior=old?.config;
  if(legacy){
    assert(exists(clip)&&old.animationSHA256===hash(fs.readFileSync(clip)),'旧动画缺少可靠快照，请用 reset 和完整显式键重建');
    const ids=new Map(axes.map(a=>[a.name,a.id])),bones=Object.create(null);
    for(const [name,tracks] of Object.entries(read(clip).bones??{})){
      const b=bones[ids.get(name)??name]={};
      for(const [type,keys] of Object.entries(tracks))b[type]=keys.map(k=>[
        k.time??0,...type==='rotate'?[k.value]:[k.x,k.y],...k.curve==null?[]:[k.curve]]);
    }
    prior={...prior,bones};
  }
  const config=merge(!patch.reset&&old?prior:{bones:{},slots:{},order:[]},patch);
  delete config.reset;
  const animation=build(rig,axes,config,duration);
  if(comparison)assert(old&&fs.readFileSync(clip,'utf8')===encode(animation),'动画与参数不符，请重跑 action build');
  const parsed=new sp.SkeletonJson(new sp.AtlasAttachmentLoader(runtime.atlas)).readSkeletonData({...rig,animations:{[action]:comparison?read(clip):animation}});
  const anim=parsed.animations[0];
  assert(anim.timelines.length&&Math.abs(anim.duration-duration)<1e-5,'末帧须保留动作时长');
  const summary={duration,tracks:anim.timelines.length,keys:anim.timelines.reduce((n,t)=>n+t.getFrameCount(),0)};
  if(!comparison){
    for(const f of report.frames)assert(pose(parsed,0,f.time).bones.every(b=>[b.a,b.b,b.c,b.d,b.worldX,b.worldY].every(Number.isFinite)),'无效姿势');
    const bytes=encode(animation),record={source:key,action,config,explicit:true,animationSHA256:hash(bytes)};
    save(clip,bytes);save(json,encode(record));
    return {...summary,json,clip};
  }
  const times=report.frames.map(f=>f.time);
  for(const t of anim.timelines)for(let j=0;j<t.frames.length;j+=t.getFrameEntries()){
    const sec=t.frames[j],i=times.findIndex(s=>Math.abs(s-sec)<1e-6);
    if(i<0)times.push(sec);else times[i]=Math.max(times[i],sec);
  }
  times.sort((a,b)=>a-b);
  const pairs=times.map(t=>[pose(data,index,t),pose(parsed,0,Math.fround(t))]);
  const paths=pathsFor(report,axes,ctx,pairs,anchors);
  const {alerts,checks}=check(ctx,base,pairs.map(p=>p[1]),axes);
  const {mapSlots,checkLayers}=require('./layer-check.cjs');
  const layers=checkLayers(pairs,mapSlots(ctx,report,ref,pairs[0]));
  alerts.unshift(...layers.alerts);
  const {page,png}=require('./motion-view.cjs').views({pairs,anchors,axes,report,times,paths,alerts,pma:[refRuntime.pma,runtime.pma]});
  const html=out('preview.html'),path=out('compare.png');
  const preview=old.animationSHA256?page+'<!--motion:'+hash(fs.readFileSync(json))+'-->':page;
  if(cmd==='review'){
    assert(exists(html)&&hash(fs.readFileSync(html))===hash(preview),'播放器与正式动画不一致，请重跑 compare 13');
    return {ctx,axes,report,anchors,paths,alerts,checks,layers,times,pairs,animation,pma:runtime.pma,html,summary,clip,json};
  }
  save(html,preview);save(path,png);
  return {...summary,frames:times.length,html,path,layers,alerts:alerts.map(a=>({...a,time:times[a.i]})),checks,
    peaks:paths.map(({name,i,error})=>({name,i,time:times[i],percentHeight:+(100*error).toFixed(2)}))};
}
module.exports={run,check,pathsFor};
