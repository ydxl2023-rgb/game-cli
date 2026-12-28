const fs=require('node:fs'),assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {read,save,exists,hash}=require('./library.cjs');
const {pose}=require('./render.cjs');
const {scan,motion,select}=require('./action-data.cjs');
const {tracks,candidates}=require('./action-map.cjs');
const {load}=require('./runtime42.cjs');
const {targets}=require('./project.cjs');
const shared=require('./shared.cjs');
const digest=x=>hash(JSON.stringify(x)),bytes=f=>hash(fs.readFileSync(f));
const write=(f,x)=>save(f,JSON.stringify(x,null,2)+'\n');
async function open(project){
  const x=await require('./action.cjs').context(project);
  const {ctx,file,test,data,id,scene,version,rest,runtime}=x,cfg=read(file('project.json'));
  const names=targets(cfg.animations);
  assert(names.length&&names.every(n=>!Object.hasOwn(Object.prototype,n)&&data.findAnimation(n)&&!['trial','bind_check'].includes(n)),'检查目标清单');
  if(cfg.animations.scope==='reference-all')assert(names.length===data.animations.length,'需重新 inspect --scope reference-all');
  const axes=ctx.source.trial.axes.map(a=>({...a,name:ctx.binding.names.get(a.name)}));
  const out=f=>file('animation/'+f),ref={id,scene,version,...rest};
  const bases=[data,runtime.data].map(d=>pose(d,-1,0));
  const heights=bases.map(s=>s.getBoundsRect().height);
  const source=digest([ref,test,cfg,axes,heights]);
  return {...x,project,names,axes,bases,heights,ref,source,out};
}
// 默认隐藏的换件可能由多骨和 deform 共同驱动。用运动路程最长的真实网格顶点定位复核帧。
function equipmentPaths(poses){
  const paths=[];
  for(const [i,s] of poses[0].slots.entries()){
    if(s.data.attachmentName||!s.attachment?.region||!poses.every(p=>p.slots[i].attachment===s.attachment))continue;
    const frames=poses.map(p=>shared.vertices(p.slots[i]));
    let length=0,index=0;
    for(let j=0;j<frames[0].length;j+=2){
      let d=0;
      for(let k=1;k<frames.length;k++)d+=Math.hypot(frames[k][j]-frames[k-1][j],frames[k][j+1]-frames[k-1][j+1]);
      if(d>length){length=d;index=j/2}
    }
    if(length>0)paths.push({name:s.data.name+' #'+index,slot:s.data.name,index,length,positions:frames.map(v=>v.slice(index*2,index*2+2))});
  }
  return paths.sort((a,b)=>b.length-a.length).slice(0,4);
}
function analyze(x){
  const {names,out,source,ref,data,ctx,axes,pma,heights}=x;
  const actions={},slots=data.slots.map(s=>({slot:s.name,bone:s.boneData.name,setup:s.attachmentName,
    attachments:Object.keys(data.defaultSkin.attachments[s.index]??{})}));
  const choices=candidates(ref,ctx,{});
  const tentative=Object.fromEntries(axes.map(a=>[a.id,choices[a.id]?.[0]?.bone??null]));
  for(const name of names){
    const index=data.animations.findIndex(a=>a.name===name);
    const {frames,poses,timelines}=scan(data,index);
    const points=[...tracks(poses[0],ctx,tentative),...equipmentPaths(poses)];
    const {paths,angles}=motion(frames,poses,points),selected=select(frames,paths,angles);
    const duration=data.animations[index].duration;
    const report={reference:ref,action:name,duration,frames,paths,selected,config:{phases:[]}};
    save(out('reference/'+name+'.png'),require('./action-view.cjs').views(report,poses,pma,true).png);
    actions[name]={duration,selected,angles,paths,active:slots.filter((_,i)=>poses.some(s=>s.slots[i].bone.active&&s.slots[i].attachment?.region&&s.slots[i].color.a>0)).map(s=>s.slot),
      changes:frames.filter(f=>f.changes.length).map(f=>[f.time,f.changes]),timelines:timelines.filter(t=>t.slot||t.type==='Event'||t.type==='DrawOrder'),
      samples:frames.map(f=>[f.time,Object.fromEntries(Object.entries(f.bones).map(([b,v])=>[b,[...v.start,v.relative]]))])};
  }
  const json=out('reference.json');
  save(json,JSON.stringify({source,heights,axes,slots,choices,tentative,actions}));
  if(!exists(out('poses.json')))write(out('poses.json'),{mapping:{},shared:[],actions:Object.fromEntries(names.map(n=>[n,{bones:{}}]))});
  return {json,names,poses:out('poses.json'),heights,tentative};
}
function compile(x,plan){
  const {out,file,data,axes,heights,names}=x;
  assert(!Object.hasOwn(plan,'migrate'),'请把旧迁移轨道改为显式键');
  const rig=structuredClone(x.plan.rig);rig.animations=Object.create(null);
  const layers={};
  const mount=shared.mount(rig,plan.shared??[],data,heights[1]/heights[0],x.bases);
  assert(Object.keys(plan.actions).length===names.length,'目标清单与动作源不一致');
  for(const name of names){
    assert(Object.hasOwn(plan.actions,name),'动作源缺少 '+name);
    assert(!Object.hasOwn(plan.actions[name],'migrate'),'请把旧迁移轨道改为显式键 '+name);
    const {loop,phases,trackPoints,mapping,feet,...cfg}=plan.actions[name];
    const index=data.animations.findIndex(a=>a.name===name),duration=data.animations[index].duration;
    const mapped={...plan.mapping,...mapping};
    require('./action.cjs').validate({mapping:mapped,phases:phases??[],notes:''},Object.fromEntries(axes.map(a=>[a.id,1])),data,duration);
    assert(mapped[axes.find(a=>!a.parent).id]&&typeof loop==='boolean','请确认主体映射与 loop '+name);
    const animation=require('./motion-keys.cjs').build(rig,axes,{slots:{},order:[],bones:{},...cfg},duration);
    assert(Object.keys(animation.bones).length||Object.keys(animation.slots).length,'尚未制作 '+name);
    if(plan.shared?.length||!cfg.order?.length){
      const {frames,poses}=scan(data,index);
      if(plan.shared?.length)mount.apply(animation,poses,frames.map(f=>f.time));
      if(!cfg.order?.length)layers[name]=require('./auto-order.cjs').apply(x,rig,plan,mapped,animation,frames,poses);
    }
    rig.animations[name]=animation;
  }
  const {atlas,png}=mount.finish();
  let text=fs.readFileSync(file('deform/character.atlas'),'utf8');
  if(png){save(out('shared.png'),png);text=text.trimEnd()+'\n\n'+atlas}
  for(const page of x.runtime.atlas.pages)save(out(page.name),fs.readFileSync(file('deform/'+page.name)));
  save(out('character.atlas'),text);
  const {sp,parse,loadAtlas}=require('./runtime42.cjs');
  const {atlas:packed}=loadAtlas(out('character.atlas'));
  const reduction=require('./compact.cjs').compact(rig,packed);
  write(out('character.json'),rig);
  const runtime={atlas:packed,data:parse(out('character.json'),new sp.AtlasAttachmentLoader(packed))};
  const files=['character.json','character.atlas',...runtime.atlas.pages.map(p=>p.name)];
  for(const [i,a] of runtime.data.animations.entries()){
    assert(a.timelines.length&&Math.abs(a.duration-data.findAnimation(a.name).duration)<1e-5,'需保留末帧 '+a.name);
    for(const {秒:t} of require('./samples.cjs').samples(a,60))
      assert(pose(runtime.data,i,t).bones.every(b=>[b.a,b.b,b.c,b.d,b.worldX,b.worldY].every(Number.isFinite)),'无效姿势 '+a.name);
  }
  const hashes=Object.fromEntries(files.map(f=>[f,bytes(out(f))]));
  write(out('build.json'),{source:x.source,poses:bytes(out('poses.json')),hashes});
  return {json:out('character.json'),names,files,reduction,layers};
}
function current(x){
  const {out,source}=x,b=read(out('build.json'));
  assert(source===b.source&&b.poses===bytes(out('poses.json'))&&Object.entries(b.hashes).every(([f,h])=>bytes(out(f))===h),'动作源或资源变化，请重跑 action build');
  const rig=read(out('character.json')),plan=read(out('poses.json'));
  const runtime=load(out('character.json'),out('character.atlas'));
  const ctx=shared.rows(x.ctx,rig);
  const signature=digest(['gait-v1',source,b.hashes,b.poses]);
  return {...x,ctx,rig,plan,runtime,signature};
}
function review(x,decisions){
  const {out,signature,names}=x,record=out('review.json'),r=read(record);
  const {source,rows,html}=r;
  assert(source===signature&&html===bytes(out('compare.html'))&&rows.length===names.length,'对照过期，请重跑 compare 14');
  if(decisions)assert(Object.keys(decisions).every(n=>names.includes(n)),'未知动作');
  for(const [i,row] of rows.entries()){
    const {review,stamp,...data}=row;
    assert(row.action===names[i]&&stamp===digest(data)&&row.boardHash===bytes(out('check/'+row.action+'.png'))&&row.picture===bytes(out('compare/'+row.action+'.png')),'证据已变化 '+row.action);
    if(decisions&&Object.hasOwn(decisions,row.action)){
      const {status,notes}=decisions[row.action];
      assert(status&&notes,"缺少状态或目检说明 "+row.action);
      row.review=require('./review.cjs').decide({source:stamp},stamp,status,notes);
      if(status==='approved')assert(!row.errors.length,'先修复 '+row.action+' '+row.errors);
    }
  }
  if(decisions)write(record,r);
  const complete=rows.every(r=>r.review.status==='approved'&&r.review.notes?.trim()&&!r.errors.length);
  return {rows,complete,record,html:out('compare.html')};
}
// 复用 compare 14 的实际像素遮挡，避免 build 再渲染一遍。握持手及同一参考肢体允许压柄。
function heldOcclusions(x,row){
  const {map,differences}=row.layers;
  const held=new Map();
  for(const {slot,bone} of x.plan.shared??[]){
    if(!bone)continue;
    const hands=x.rig.slots.filter(s=>s.bone===bone&&map[s.name]&&!s.name.startsWith('shared_'));
    const refs=hands.map(s=>map[s.name]).filter(ref=>x.rig.slots.some(t=>t.bone!==bone&&map[t.name]===ref&&
      x.rig.bones.find(b=>b.name===bone)?.parent===t.bone));
    if(refs.length)held.set('shared_'+slot,new Set(refs));
  }
  for(const p of x.ctx.design.parts)if(p.grip&&p.contact)held.set(p.id,new Set([map[p.contact.front],map[p.contact.back]].filter(Boolean)));
  return differences.filter(d=>d.pixels&&held.has(d.back)&&!held.get(d.back).has(map[d.front])&&!held.has(d.front))
    .map(d=>({front:d.front,back:d.back,time:row.times[d.i],pixels:d.pixels}));
}
async function run([cmd,...args]){
  const {values:{project,input}}=parseArgs({args,options:{project:{type:'string'},input:{type:'string'}}});
  assert(project&&(!input||cmd==='14'),'只在 compare 14 使用 --input');
  const x=await open(project),{out}=x;
  if(cmd==='analyze')return analyze(x);
  if(cmd==='status'&&!exists(out('review.json')))return {names:x.names,complete:false,next:!exists(out('reference.json'))?'analyze':!exists(out('build.json'))?'build':'compare 14'};
  assert(read(out('reference.json')).source===x.source,'绑定或参考变化，请重新 analyze');
  if(cmd==='build')return compile(x,read(out('poses.json')));
  const live=current(x);
  let cache,verified;
  if(['13','14'].includes(cmd)&&!input){
    // 完整命中只校验现有报告和文件，避免反序列化并重写整套播放器的帧数据。
    if(exists(out('review.json'))){
      try{verified=review(live)}
      catch(e){if(e.code!=='ERR_ASSERTION'&&e.code!=='ENOENT')throw e}
    }
    cache=verified?{reused:live.names,checked:[]}:await require('./suite-check.cjs').compare(live);
  }
  const {rows,...rest}=verified??review(live,input?read(input==='-'?0:input):null);
  return {...rest,cache,rows:rows.map(r=>({name:r.action,issues:r.issues.length,gait:r.gait?.reason??r.gait?.warnings,heldOcclusions:heldOcclusions(live,r),errors:r.errors,status:r.review.status}))};
}
module.exports={equipmentPaths,run,open,current,review,compile,digest,bytes};
