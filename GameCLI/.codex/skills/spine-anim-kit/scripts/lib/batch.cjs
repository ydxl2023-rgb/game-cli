const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {inside,read,hash,exists}=require('./library.cjs');
const {targets}=require('./project.cjs');
const stages=[
  ['analyze','action','analyze',['analysis.json','overview.png','preview.html']],
  ['build','motion','build',['13/motion.json','13/animation.json']],
  ['13','motion','compare',['13/preview.html','13/compare.png']],
  ['14','review','compare',['14/review.json','14/compare.png']]
];
const digest=f=>hash(fs.readFileSync(f));
function progress(action,file,source){
  const row={action,analysis:'待分析',motion:'待制作',review:'未检查'};
  const path=name=>file('actions/'+action+'/'+name);
  const count=stages.map(s=>s[3].filter(k=>exists(path(k))).length);
  const stop=reason=>({...row,review:count[3]?'需复核':row.review,blocked:reason});
  const missing=count.findIndex((n,j)=>n!==stages[j][3].length);
  if(missing>=0&&count.slice(missing).some(Boolean))return stop('产物不完整，请单独复核 '+stages[missing][0]);
  if(source?.error)return stop(source.error);
  if(source&&!source.names.has(action))return stop('主参考缺少动作');
  if(!count[0])return {...row,next:'analyze'};
  const a=read(path('analysis.json'));
  if(!source||a.action!==action||a.mappingKey!==source.key||JSON.stringify(a.binding)!==source.binding)return stop('分析来源变化，复核 12');
  row.analysis=a.config.phases?.length&&a.config.notes?.trim()?'已记录':'待复核';
  if(!a.mapping?.[source.root])return stop('先在 12 确认主体映射');
  if(!count[1])return {...row,next:'build'};
  const m=read(path('13/motion.json'));
  row.motion='需复核';
  if(m.action!==action||m.source!==digest(path('analysis.json')))return stop('分析变化，单动作复核制作参数');
  if(m.animationSHA256&&m.animationSHA256!==digest(path('13/animation.json')))return stop('动画内容已变，复核 13');
  row.motion=Object.keys(m.config.bones).length||Object.keys(m.config.slots).length||m.config.order.length?'已调整':'初版';
  if(!count[2])return {...row,next:'13'};
  if(m.animationSHA256&&!fs.readFileSync(path('13/preview.html'),'utf8').endsWith('<!--motion:'+digest(path('13/motion.json'))+'-->'))
    return stop('预览过期，单独运行 compare 13');
  if(!count[3])return {...row,next:'14'};
  const {source:signature,review,...data}=read(path('14/review.json'));
  if((data.layerSource||source.explicit)&&data.layerSource!==source.layerSource)return stop('参考层序配置变化，请复核 13、14');
  if(data.action!==action||signature!==hash(JSON.stringify(data)+digest(path('14/compare.png')))||
    ['motion.json','animation.json','preview.html'].some(k=>data.hashes?.[k]!==digest(path('13/'+k))))
    return stop('验收已失效，单独复核 13、14');
  assert(['approved','rejected','pending'].includes(review.status),'验收状态无效');
  if(review.status!=='pending')assert(review.notes?.trim(),'缺少目检结论');
  row.review={approved:'通过',pending:'待目检',rejected:'需返修'}[review.status];
  return {...row,status:review.status};
}
async function run(command,args){
  const status=command==='status';
  const {values:{project,all}}=parseArgs({args,options:{project:{type:'string'},...status?{}:{all:{type:'boolean'}}}});
  assert(/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(project||'')&&(status||all),'需要 --project ID');
  const stage=stages.find(s=>s[0]===command);
  assert(status||stage,'批量仅支持 action analyze、build 和 compare 13、14');
  const root=inside('.','output/spine-anim-kit/'+project),file=f=>inside(root,f);
  const cfg=read(file('project.json'));assert(cfg.id===project,'项目标识不一致');
  const names=targets(cfg.animations);
  if(cfg.animations.scope==='reference-all'){
    const ref=read(file('reference/reference.json')).references.find(r=>r.role==='main');
    assert(names.length===Object.keys(ref.animations).length&&names.every(n=>Object.hasOwn(ref.animations,n)),'全动作清单不完整，请 inspect --scope reference-all');
  }
  if(!status)assert(names.length,'请先明确 animations.required，候选动作不参与批量');
  let source;
  if(names.length&&(exists(file('test/test.json'))||!status||fs.existsSync(file('actions')))){
    try{
      const {ctx,id,scene,version,test,data}=await require('./action.cjs').context(project);
      if(cfg.animations.scope==='reference-all')assert(data.animations.length===names.length&&data.animations.every(a=>names.includes(a.name)),'主参考动作清单已变化');
      source={key:hash(JSON.stringify([{id,scene,version},test.source])),
        explicit:!!cfg.layers?.reference,layerSource:hash(JSON.stringify(cfg.layers?.reference??{})),
        binding:JSON.stringify({status:test.status,review:test.review,poses:test.poses}),root:ctx.source.trial.axes.find(a=>!a.parent).id,
        names:new Set(data.animations.map(a=>a.name))};
    }catch(e){source={error:'上游待复核 '+e.message}}
  }
  const rows=[];
  for(const action of names){
    try{
      const row=progress(action,file,source);
      if(status){rows.push(row);continue}
      if(row.blocked){rows.push({...row,result:'blocked'});continue}
      if(row.next!==command){
        const early=row.next&&stages.findIndex(s=>s[0]===row.next)<stages.indexOf(stage);
        rows.push({...row,result:early?'blocked':'skipped'});continue;
      }
      // 批量只补缺失的整组产物，不接收覆盖参数、重置或人工结论。
      await require('./'+stage[1]+'.cjs').run([stage[2],'--project',project,'--action',action]);
      rows.push({...progress(action,file,source),result:'created'});
    }catch(e){rows.push({action,result:'blocked',blocked:e.message})}
  }
  const approved=rows.filter(r=>r.status==='approved').length;
  const blocked=rows.filter(r=>r.blocked||r.result==='blocked').length;
  if(!status&&blocked)process.exitCode=1;
  return {project,total:names.length,approved,blocked,complete:!!names.length&&approved===names.length,rows};
}
module.exports={run,progress};
