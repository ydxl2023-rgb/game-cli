const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {read,save,hash,exists}=require('./library.cjs');
const {catalog,select:hero}=require('./reference.cjs');
const {scan,motion,select}=require('./action-data.cjs');
const {candidates,tracks}=require('./action-map.cjs');
const {views}=require('./action-view.cjs');

function inherited(reports,key){
  const pairs=new Map();
  for(const r of reports)if(r.mappingKey===key){
    for(const [id,bone] of Object.entries(r.config.mapping)){
      if(!pairs.has(id))pairs.set(id,new Set());
      pairs.get(id).add(bone);
    }
  }
  return Object.fromEntries([...pairs].filter(([,s])=>s.size===1).map(([k,s])=>[k,[...s][0]]));
}
function validate(config,options,data,duration){
  const {mapping,notes,phases}=config;
  assert(Object.keys(config).every(k=>['mapping','notes','phases','tracks'].includes(k)),'未知分析字段');
  assert(mapping&&typeof mapping==='object'&&!Array.isArray(mapping),'mapping 应为对象');
  for(const [id,b] of Object.entries(mapping))
    assert(Object.hasOwn(options,id)&&(b===null||data.findBone(b)),'无效映射 '+id+' / '+b);
  assert(typeof notes==='string'&&Array.isArray(phases),'检查 notes 和 phases');
  let last=-1;
  for(const {time,label} of phases){
    assert(Number.isFinite(time)&&time>=0&&time<=duration&&time>last&&typeof label==='string'&&label.trim(),'阶段需要递增的动作内秒数和名称');
    last=time;
  }
}
async function context(project){
  const {ctx,plan,runtime}=await require('./deform.cjs').run(['load','--project',project]);
  const {file,model}=ctx.source,test=read(file('test/test.json'));
  assert(test.source===hash(JSON.stringify([plan.rig,model.assembledSHA256,ctx.design.source]))&&
    test.previewSHA256===hash(fs.readFileSync(file('test/preview.html'))),'绑定或预览已变更，请复查第 11 步');
  const {id,scene,version,...rest}=read(file('reference/reference.json')).references.find(r=>r.role==='main');
  const h=hero(catalog(),id);
  assert(h.资源版本===version,'主参考版本已变更');
  const {data,pma}=require('./preview.cjs').source(h,scene);
  return {ctx,plan,runtime,file,test,id,scene,version,rest,data,pma};
}
async function run([cmd,...args]){
  const {values:{project,action,input}}=parseArgs({args,options:{project:{type:'string'},action:{type:'string'},input:{type:'string'}}});
  assert(cmd==='analyze'&&project&&action&&/^[\p{L}\p{N}_-][\p{L}\p{N}_.-]*$/u.test(action)&&!action.endsWith('.'),'使用 action analyze --project ID --action 动作名');
  const {ctx,file,test,id,scene,version,rest,data,pma}=await context(project);
  const index=data.animations.findIndex(a=>a.name===action);
  assert(index>=0,'主参考可选动作 '+data.animations.map(a=>a.name).join(', '));
  const {duration}=data.animations[index],reference={id,scene,version};
  const {frames,poses,timelines,initial}=scan(data,index);
  const {angles}=motion(frames,poses,[]);
  const options=candidates({id,scene,version,...rest},ctx,angles);
  const mappingKey=hash(JSON.stringify([reference,test.source]));
  const root=file('actions'),out=name=>file('actions/'+action+'/'+name);
  const json=out('analysis.json'),png=out('overview.png'),html=out('preview.html');
  const others=[];
  if(fs.existsSync(root))for(const ent of fs.readdirSync(root,{withFileTypes:true})){
    if(!ent.isDirectory()||ent.name===action)continue;
    const f=file('actions/'+ent.name+'/analysis.json');
    if(exists(f))others.push(read(f));
  }
  const old=exists(json)?read(json):null;
  const saved=old?.mappingKey===mappingKey?old.config:{};
  const patch=input?read(input==='-'?0:input):{};
  assert(patch&&typeof patch==='object'&&!Array.isArray(patch),'输入应为对象');
  const reused=inherited(others,mappingKey);
  const config={notes:'',phases:[],...saved,...patch,mapping:patch.mapping??saved.mapping??{}};
  validate(config,options,data,duration);
  const mapping={...reused,...config.mapping};
  const tentative=Object.fromEntries(Object.entries(options).filter(([id,v])=>v.length&&!Object.hasOwn(mapping,id)).map(([id,v])=>[id,v[0].bone]));
  const points=tracks(poses[0],ctx,{...tentative,...mapping},config.tracks);
  const {paths}=motion(frames,poses,points),selected=select(frames,paths,angles);
  const binding={status:test.status,review:test.review,poses:test.poses};
  const report={reference,action,duration,hz:60,binding,mappingKey,config,mapping,tentative,candidates:options,
    selected,paths,angles,timelines,initial,frames};
  const view=views(report,poses,pma);
  save(png,view.png);save(html,view.page);save(json,JSON.stringify(report,null,2)+'\n');
  return {reference,action,duration,binding:test.status,frames:frames.length,timelines:timelines.length,
    mapping,tentative,phases:config.phases,peaks:paths.map(p=>[p.name,p.peak&&frames[p.peak.i].time,p.peak?.value]),json,png,html};
}
module.exports={run,inherited,validate,context};
