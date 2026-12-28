const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {loadImage}=require('@napi-rs/canvas');
const {read,hash,save,exists,inside}=require('./library.cjs');
const {approved}=require('./design.cjs');
const {validate}=require('./design-model.cjs');
const {geometry,render}=require('./layout-guide.cjs');
const {planSheets}=require('./layout-plan.cjs');

function integer(n,min,max,key) {
  assert(Number.isInteger(+n) && +n>=min && +n<=max,key+' 范围 '+min+'–'+max);
  return +n;
}
function settings(opt,previous,h) {
  const defaults=[[1536,1536],[1280,1792],[1792,1280]];
  let canvases=previous?.canvases??defaults;
  if(opt.canvas==='auto')canvases=defaults;
  else if(opt.canvas!==undefined){
    assert(/^\d+x\d+$/.test(opt.canvas),'--canvas 格式为 1536x1536');
    canvases=[opt.canvas.split('x').map(n=>integer(n,256,4096,'画布边长'))];
  }
  assert(Array.isArray(canvases)&&canvases.length>0&&canvases.length<=3&&canvases.every(c=>
    Array.isArray(c)&&c.length===2&&c.every(n=>Number.isInteger(n)&&n>=256&&n<=4096)),'无效的画布设置');
  return {canvases,gap:integer(opt.gap??previous?.gap??24,4,128,'间距'),
    minDetail:integer(opt['min-detail']??previous?.minDetail??96,16,512,'细节尺寸'),
    minScale:Math.min(1,900/h)};
}

// 仅迁移本工具登记且内容未改动的交付物，保留原始请求及哈希。
function revise(file,old,files,content){
  const current=name=>file('layout/'+name);
  const entries=new Map();
  for(const [i,sheet] of old.sheets.entries()){
    const suffix=old.sheets.length===1?'':'-'+(i+1);
    assert(sheet.guide==='guide'+suffix+'.png','旧引导图文件名异常');
    entries.set(sheet.guide,sheet.sha256);
    const {key,...request}=old.requests[i];
    assert(hash(JSON.stringify(request))===key,'旧请求已修改');
    const result=old.generation[key];
    if(!result)continue;
    assert(result.name==='generated'+suffix+'.png','旧生成图文件名异常');
    entries.set(result.name,result.sha256);
  }
  for(const name of fs.readdirSync(file('layout'))){
    if(/^(?:generated|guide)(?:-[12])?\.png$/i.test(name))assert(entries.has(name),'保留未登记的旧图 '+name);
  }
  for(const [name,digest] of entries){
    assert(hash(fs.readFileSync(current(name)))===digest,'保留已修改的旧图 '+name);
  }
  assert(JSON.stringify(read(current('layout.json')))===JSON.stringify(old),'返修期间布局记录已变化');
  const root=current('history');
  fs.mkdirSync(root,{recursive:true});
  const next=fs.readdirSync(root).reduce((n,s)=>/^\d+$/.test(s)?Math.max(n,Number(s)):n,0)+1;
  const dir=current('history/'+String(next).padStart(3,'0'));
  fs.mkdirSync(dir);
  const moved=[],written=[];
  try{
    for(const name of [...entries.keys(),'layout.json']){
      const src=current(name),dest=inside(dir,name);
      fs.renameSync(src,dest);
      moved.push([src,dest]);
    }
    for(const [dest,data] of [...files,[current('layout.json'),content]]){
      const fd=fs.openSync(dest,'wx');
      written.push(dest);
      try{fs.writeFileSync(fd,data);}finally{fs.closeSync(fd);}
    }
  }catch(error){
    for(const dest of written)fs.unlinkSync(dest);
    for(const [src,dest] of moved.reverse())fs.renameSync(dest,src);
    fs.rmdirSync(dir);
    throw error;
  }
  return dir;
}

async function run([cmd,...args]){
  assert(['build','prepare','compare'].includes(cmd),'请使用 layout build、prepare 或 compare');
  const options=Object.fromEntries(['project','input','canvas','min-detail','gap','result','request','notes'].map(k=>[k,{type:'string'}]));
  options.revise={type:'boolean'};
  const {values:opt}=parseArgs({args,options});
  if(opt.revise)assert(cmd==='prepare' && !opt.result && !opt.request && !opt.notes,'--revise 仅用于重新准备生图请求');
  const {file,source,bytes,w,h}=await approved(opt.project);
  const design=read(file('design/design.json'));
  for(const [k,v] of Object.entries(source))assert(design.source[k]===v,'原画与拆件方案不一致，请重新核对 04');
  validate(design,w,h);
  const designSHA256=hash(JSON.stringify(design));
  const json=file('layout/layout.json');
  const old=exists(json)?read(json):null;
  if(opt.revise)assert(old?.requests?.some(r=>old.generation?.[r.key]),'没有已归档结果，直接 prepare 即可');
  if(cmd==='compare' || opt.result || opt.request || opt.notes){
    const preview=cmd==='compare';
    if(preview){
      assert(!opt.notes && !opt.input && !opt.canvas && !opt.gap && !opt['min-detail'],'对照只接受项目、请求与结果');
      if(!opt.request && old?.requests?.length===1)opt.request=old.requests[0].key;
      assert(opt.request,'请先 prepare，多版请指定 --request');
    }else assert(cmd==='prepare' && opt.result && opt.request && opt.notes?.trim(),'归档需要 --result、--request 和 --notes');
    assert(old?.designSHA256===designSHA256,'排版来源已变化');
    const i=old.requests?.findIndex(r=>r.key===opt.request);
    assert(i>=0,'未找到对应的完整生图请求');
    const {key,...req}=old.requests[i];
    assert(hash(JSON.stringify(req))===key,'已登记提示词或输入已变化');
    for(const f of req.images)assert(hash(fs.readFileSync(f.file))===f.sha256,'参考图片已变化 '+f.file);
    const entryName=old.requests.length===1?'generated.png':'generated-'+(i+1)+'.png';
    const archived=old.generation?.[key];
    assert(opt.result || (preview && archived?.name===entryName),'尚未归档，请提供 --result');
    const buf=fs.readFileSync(opt.result??file('layout/'+entryName));
    const digest=hash(buf);
    if(!opt.result)assert(archived.sha256===digest,'已登记结果被改动');
    assert(!req.images.some(f=>f.sha256===digest),'不能把参考图用作生成结果');
    const png=require('pngjs').PNG.sync.read(buf);
    assert(png.data.some((v,k)=>k%4===3&&v>1)&&png.data.some((v,k)=>k%4===3&&v===0),'需要带透明背景的非空 PNG');
    if(preview){
      const sheet=old.sheets[i],items=geometry(design,old.guides);
      const guide=fs.readFileSync(req.images[0].file);
      assert(hash(render(sheet,items,await loadImage(bytes),old.config.gap))===req.images[0].sha256,'布局与请求中的参考图不一致');
      const {png:board,...stats}=await require('./layout-compare.cjs').compare(sheet,items,old.config.gap,guide,buf);
      const path=inside('.','output/spine-anim-kit/.cache/compare-'+hash(board)+'.png');
      if(!exists(path))save(path,board);
      return {path,legend:'青色仅底稿，红色仅生成。按框内轮廓交并比升序复查，不自动判定。',...stats};
    }
    const name=entryName;
    const dest=file('layout/'+name);
    assert(!exists(dest)&&!old.generation?.[key],'已有结果，避免覆盖');

    const entry={name,sha256:digest,size:[png.width,png.height],notes:opt.notes};
    (old.generation??={})[key]=entry;
    save(dest,buf); save(json,JSON.stringify(old,null,2)+'\n');
    return entry;
  }
  const input=opt.input==='-'?JSON.parse(fs.readFileSync(0,'utf8').replace(/^\uFEFF/,'')):
    opt.input?read(opt.input):old;
  if(opt.revise && old.designSHA256!==designSHA256){
    assert(opt.input && input?.designSHA256===designSHA256 && input.guides && input.brief,
      '设计变化，请复核受影响的轮廓和逐件扩写，提交完整 guides、brief 和 designSHA256 '+designSHA256);
  }
  if(input?.designSHA256 || input?.guides)assert(input.designSHA256===designSHA256,'设计已变化，请复核后带新 designSHA256 提交 guides。当前 '+designSHA256);
  const guides=input?.guides??old?.guides??{};
  if(old && !input?.guides)assert(old.designSHA256===designSHA256,"设计变化，请重新核实轮廓");
  assert(typeof guides==='object'&&!Array.isArray(guides),'guides 应为按零件编号索引的对象');
  const config=settings(opt,old?.config,h);
  const items=geometry(design,guides);
  const result=planSheets(items,config);
  const image=await loadImage(bytes);
  const files=[];
  for(const [i,sheet] of result.sheets.entries()){
    sheet.guide=result.sheets.length===1?'guide.png':'guide-'+(i+1)+'.png';
    const png=render(sheet,items,image,config.gap);
    sheet.sha256=hash(png);
    files.push([file('layout/'+sheet.guide),png]);
  }
  const report={source,designSHA256,config,guides,
    items:items.map(({outline,visible,occluders,fill,...meta})=>meta),...result};
  const brief=input?.brief??old?.brief;
  if(cmd==='prepare'||brief){
    report.brief=brief;
    report.requests=require('./layout-prompt.cjs').requests(report,design,brief,image,file,files);
  }
  if(old?.generation&&!opt.revise) report.generation=old.generation;
  const content=JSON.stringify(report,null,2)+'\n';
  const summary={json,designSHA256,requests:report.requests?.map(({key,prompt,images})=>({key,characters:prompt.length,images:images.map(f=>f.file)})),count:items.length,meetsTarget:result.meetsTarget,
    review:items.filter(p=>p.method!=='specified').map(p=>p.id),
    sheets:result.sheets.map(({placements,...data})=>({...data,count:placements.length}))};
  if(opt.revise)return {...summary,history:revise(file,old,files,content)};
  if(old && fs.readFileSync(json,'utf8')!==content){
    assert(!old.generation && !fs.readdirSync(file('layout')).some(f=>/^generated.*\.png$/i.test(f)),
      '已有生成记录，使用 layout prepare --revise 返修');
  }
  for(const [dest,png] of files){
    if(!exists(dest)||fs.readFileSync(dest).equals(png))continue;
    assert(old?.sheets?.some(s=>file('layout/'+s.guide)===dest && s.sha256===hash(fs.readFileSync(dest))),
      '保留未登记或已修改的布局图 '+dest);
  }
  // 切换单版/双版时，仅归档本工具登记且内容未变的旧图。
  const stale=[];
  for(const sheet of old?.sheets??[]){
    if(!/^guide(?:-[12])?\.png$/.test(sheet.guide))continue;
    const prev=file('layout/'+sheet.guide);
    if(!exists(prev)||files.some(([dest])=>dest===prev))continue;
    assert(hash(fs.readFileSync(prev))===sheet.sha256,'保留已修改的旧布局图 '+prev);
    const cache=inside('.','output/spine-anim-kit/.cache/guide-'+sheet.sha256+'-'+require('node:crypto').randomUUID()+'.png');
    stale.push([prev,cache]);
  }
  for(const [dest,png] of files) if(!exists(dest)||!fs.readFileSync(dest).equals(png))save(dest,png);
  if(!exists(json)||fs.readFileSync(json,'utf8')!==content)save(json,content);
  for(const [prev,cache] of stale){
    fs.mkdirSync(require('node:path').dirname(cache),{recursive:true});
    fs.renameSync(prev,cache);
  }
  return summary;
}
module.exports={run};
