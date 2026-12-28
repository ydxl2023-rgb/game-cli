const fs=require('node:fs');
const assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {PNG}=require('pngjs');
const {read,hash,save,exists,inside}=require('./library.cjs');
const {approved}=require('./design.cjs');
const {calibrate,cutComponents}=require('./cut-pixels.cjs');
const {overview,restore,stack}=require('./cut-view.cjs');

function scaled([x,y,w,h],sx,sy){
  const l=Math.round(x*sx),t=Math.round(y*sy);
  return [l,t,Math.round((x+w)*sx)-l,Math.round((y+h)*sy)-t];
}
function pick(scan,select,source,digest){
  const claimed=new Set();
  for(const p of scan.plan.parts){
    const choice=Object.hasOwn(select,p.name)?select[p.name]:undefined;
    if((choice?.source??'current')!==source)continue;
    if(choice?.components===undefined)continue;
    assert(choice.sha256===digest&&(choice.threshold??42)===scan.plan.calibration.threshold,'修正色块需匹配该页 sha256 和 threshold '+p.name);
    assert(Array.isArray(choice.components),'components 应为编号数组');
    for(const id of choice.components){
      assert(Number.isInteger(id)&&scan.report.regions[id-1]&&!claimed.has(id),'色块编号无效或重复 '+id);
      claimed.add(id);
    }
  }
  const skipped=new Set();
  for(const p of scan.plan.parts){
    const choice=Object.hasOwn(select,p.name)?select[p.name]:undefined;
    const auto=p.components.filter(n=>!claimed.has(n));
    if((choice?.source??'current')!==source){
      auto.forEach(n=>skipped.add(n));p.components=[];
    }else p.components=choice?.components??auto;
  }
  return skipped;
}

async function run([cmd,...args]){
  const compare=cmd==='compare';
  const options=Object.fromEntries((compare?['project']:['project','input','threshold','border']).map(k=>[k,{type:'string'}]));
  const {values:opt}=parseArgs({args,options});
  const {file,source,bytes}=await approved(opt.project);
  const design=read(file('design/design.json')),designSHA256=hash(JSON.stringify(design));
  assert(Object.keys(source).every(k=>design.source[k]===source[k]),'设计与原画不一致');
  const json=file('cut/parts.json'),old=exists(json)?read(json):null;
  if(compare)assert(old,'先执行 cut');
  const current=read(file('layout/layout.json'));
  assert(current.designSHA256===designSHA256,'排版与设计不同版');
  const same=old?.designSHA256===designSHA256;
  const input=opt.input==='-'?JSON.parse(fs.readFileSync(0,'utf8').replace(/^\uFEFF/,'')):
    opt.input?read(opt.input):same?old?.config??{}:{};
  const threshold=Number(opt.threshold??input.threshold??42),border=Number(opt.border??input.border??3);
  assert(Number.isInteger(threshold)&&threshold>=0&&threshold<=254&&Number.isInteger(border)&&border>=0&&border<=64,'threshold 0–254，border 0–64');
  const select=input.select??{};
  assert(typeof select==='object'&&!Array.isArray(select),'select 应按零件编号填写');
  const ids=design.parts.flatMap(p=>[p.id,...(p.variants??[]).map(v=>v.id)]);
  const sources=new Set(['current']);
  for(const [id,choice] of Object.entries(select)){
    assert(ids.includes(id)&&choice&&typeof choice==='object'&&!Array.isArray(choice),'未知选件 '+id);
    const key=choice.source??'current';
    assert(typeof key==='string'&&/^(current|\d{3,})$/.test(key),'来源应为 current 或历史目录编号');
    sources.add(key);
  }
  const discard=input.discard??[];
  assert(Array.isArray(discard),'discard 应为数组');
  const config={threshold,border,select,discard};
  const rows=[],pages=[],checks=[],boards=[],problems=[];
  const modified=[];
  for(const version of sources){
    const base=version==='current'?'layout/':'layout/history/'+version+'/';
    const layout=version==='current'?current:read(file(base+'layout.json'));
    assert(layout.designSHA256===designSHA256&&layout.generation,'需要同一设计的已归档生成结果 '+version);
    for(const [i,sheet] of layout.sheets.entries()){
      const chosen=id=>(select[id]?.source??'current')===version;
      if(!sheet.placements.some(p=>chosen(p.id)))continue;
      const {key,...request}=layout.requests[i],entry=layout.generation[key];
      assert(hash(JSON.stringify(request))===key&&entry,'生成请求缺失或已变化 '+version+' 第'+(i+1)+'页');
      const name=layout.sheets.length===1?'generated.png':'generated-'+(i+1)+'.png';
      assert(entry.name===name,'生成图名称不符');
      const raw=fs.readFileSync(file(base+name)),digest=hash(raw);
      assert(digest===entry.sha256,'生成图已变化 '+base+name);
      const image=PNG.sync.read(raw),{width,height}=image;
      const sx=width/sheet.canvas[0],sy=height/sheet.canvas[1];
      const scan=calibrate({width,height,parts:sheet.placements.map(p=>({name:p.id,box:scaled(p.target,sx,sy)}))},image,config);
      const skipped=pick(scan,select,version,digest);
      const result=cutComponents(scan,image);
      const selected=new Set(),pageRows=[];
      const page=version+'/'+name;
      const rejected=new Set();
      for(const rule of discard.filter(r=>r.page===page)){
        assert(rule.sha256===digest&&(rule.threshold??42)===threshold&&rule.reason?.trim()&&Array.isArray(rule.components),'落选记录缺少依据或版本不符');
        for(const n of rule.components){
          assert(result.unassigned.includes(n)&&!skipped.has(n)&&!rejected.has(n),'只能剔除未分配的色块 '+n);
          rejected.add(n);
        }
      }
      const unassigned=result.unassigned.filter(n=>!skipped.has(n)&&!rejected.has(n));
      const warnings=scan.report.review.filter(chosen);
      if(unassigned.length)problems.push(page+' 有未归属色块 '+unassigned.join(','));
      if(Math.abs(sx/sy-1)>.01)problems.push(page+' 宽高比变化，请复查');
      const report={page,sha256:digest,request:key,size:[width,height],unassigned,warnings,
        components:scan.report.regions.map(({number,box,pixels})=>({number,box,pixels}))};
      pages.push(report);
      for(const [j,p] of sheet.placements.entries()){
        const id=p.id;
        if(!chosen(id))continue;
        const item=layout.items.find(a=>a.id===id),components=scan.plan.parts[j].components;
        components.forEach(n=>selected.add(n));
        const part=result.parts[id],touching=result.touching.includes(id);
        if(!part||touching)problems.push(id+(part?' 主体触边':' 缺件'));
        const row={id,name:item.name,source:version,page,frame:j+1,components,box:result.boxes[id]??null,
          originalBox:item.box,restore:[p.restore/sx,p.restore/sy],touching,review:!part||touching||warnings.includes(id)};
        if(part){
          const safe=/^[\p{L}\p{N}_-]+$/u.test(id)&&! /^(con|prn|aux|nul|com\d|lpt\d)$/i.test(id);
          row.file='images/'+(safe?id:'part-'+hash(id))+'.png';
          const png=PNG.sync.write(part);
          row.sha256=hash(png);
          if(compare){
            const stored=old.parts.find(a=>a.id===id);
            assert(stored?.file===row.file&&stored.page===page&&stored.sha256===row.sha256,'选件已变化，请重跑 cut '+id);
            row.bytes=fs.readFileSync(file('cut/'+row.file));
            if(hash(row.bytes)!==row.sha256)modified.push(id);
          }else row.bytes=png;
          pageRows.push(row);
        }
        rows.push(row);
      }
      if(compare){
        const {board,...stats}=await restore(image,scan.ids,selected,pageRows,threshold);
        boards.push(board);checks.push({page,...stats});
      }else if(unassigned.length||warnings.length||pageRows.some(r=>r.review)){
        report.numbers=inside('.','output/spine-anim-kit/.cache/numbers-'+hash(scan.preview)+'.png');
        if(!exists(report.numbers))save(report.numbers,scan.preview);
      }
    }
  }
  assert(discard.every(r=>pages.some(p=>p.page===r.page)),'落选记录来源已变化');
  assert(rows.length===ids.length&&ids.every(id=>rows.some(r=>r.id===id)),'排版与设计零件清单不一致');
  const names=rows.filter(r=>r.file).map(r=>r.file.toLowerCase());
  assert(new Set(names).size===names.length,'附件文件名冲突');
  const parts=rows.map(({bytes,...row})=>row);
  if(compare){
    assert(same&&JSON.stringify(parts)===JSON.stringify(old.parts)&&pages.every((p,i)=>p.sha256===old.pages[i]?.sha256&&p.request===old.pages[i]?.request),'来源或切割记录已变化，请重跑 cut');
    const path=file('cut/compare.png');
    save(path,stack(boards));
    const intact=!modified.length&&!problems.length&&checks.every(c=>c.expected&&!c.missing&&!c.changed&&!c.extra&&!c.duplicate);
    return {path,intact,modified,problems,checks};
  }
  const path=file('cut/overview.png'),board=await overview(rows,bytes);
  const manifest={designSHA256,config,pages,parts,problems};
  const outputs=rows.filter(r=>r.bytes).map(r=>[file('cut/'+r.file),r.bytes]);
  for(const [dest,data] of outputs){
    if(!exists(dest))continue;
    const digest=hash(fs.readFileSync(dest));
    assert(digest===hash(data)||old?.parts.some(p=>p.file&&file('cut/'+p.file)===dest&&p.sha256===digest),'保留已修改的附件 '+dest);
  }
  // 仅移走上一份清单登记且未修改的失效附件，避免缺件时留下同名旧图。
  for(const row of old?.parts??[]){
    if(!row.file||names.includes(row.file.toLowerCase()))continue;
    assert(/^images\/[\p{L}\p{N}_-]+\.png$/u.test(row.file),'未知旧附件路径');
    const dest=file('cut/'+row.file);
    if(!exists(dest))continue;
    assert(hash(fs.readFileSync(dest))===row.sha256,'保留已修改的附件 '+dest);
    const cache=inside('.','output/spine-anim-kit/.cache/cut-'+require('node:crypto').randomUUID()+'.png');
    fs.mkdirSync(require('node:path').dirname(cache),{recursive:true});
    fs.renameSync(dest,cache);
  }
  for(const [dest,data] of [...outputs,[path,board],[json,Buffer.from(JSON.stringify(manifest,null,2)+'\n')]]){
    if(!exists(dest)||!fs.readFileSync(dest).equals(data))save(dest,data);
  }
  return {json,path,count:outputs.length,total:ids.length,problems,review:pages.map(({components,...p})=>p)};
}
module.exports={run,scaled,pick};
