const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {hash,inside,exists,save}=require('./library.cjs');
const fs=require('node:fs');

function valid(s) {
  return typeof s==='string' && s.trim() && !/TODO|待填|待定|待核实/i.test(s);
}
function validateBrief(items,brief){
  assert(valid(brief?.style),'请提供本次美术要求 style');
  const missing=[];
  for(const {id} of items){
    for(const field of ['shape','look','keep','complete','exclude']){
      if(!valid(brief.parts?.[id]?.[field]))missing.push(id+'.'+field);
    }
  }
  assert(!missing.length,'逐件扩写缺项 '+missing.join('、'));
  for(const id of Object.keys(brief.parts))assert(items.some(p=>p.id===id),'多余扩写 '+id);
  assert(Array.isArray(brief.details??[]),'details 应为数组');
}
function contactSheet(image,details){
  const cols=Math.min(3,details.length),rows=Math.ceil(details.length/cols);
  const c=createCanvas(512*cols,480*rows),g=c.getContext('2d');
  g.fillStyle='#e3ecf4';g.fillRect(0,0,c.width,c.height);
  details.forEach(({box,name},i)=>{
    assert(valid(name)&&Array.isArray(box)&&box.length===4&&box.every(Number.isInteger),'高清局部需要名称和矩形框');
    const [x,y,w,h]=box;
    assert(x>=0&&y>=0&&w>0&&h>0&&x+w<=image.width&&y+h<=image.height,'局部越界 '+name);
    const s=Math.min(492/w,460/h);
    g.drawImage(image,x,y,w,h,i%cols*512+(512-w*s)/2,Math.floor(i/cols)*480+(480-h*s)/2,w*s,h*s);
  });
  return c.toBuffer('image/png');
}
function expand(sheet,items,design,brief) {
  const [W,H]=sheet.canvas;
  const lines=['Use case: stylized-concept',
    '直接在图1这张 '+W+'×'+H+' 的布局底稿上原位补全并精绘 Spine 透明附件图集，保持整张宽高比。图2是唯一完整角色原画，用于还原造型与透视。'];
  if(brief.details?.length)lines.push('图3仅为图2高清局部，按从左到右、从上到下依次是'+brief.details.map(d=>d.name).join('、')+'。不要画出参考拼图和相邻遮挡物。');
  lines.push('图1共'+sheet.placements.length+'个蓝框，每框原地一件。框内四个百分数依次是相对全画布的左、上、宽、高。锁定各件中心、轮廓尺度、朝向和透明间距，绝不重新排版、均分网格、缩短长件、镜像或跨框。灰色、平涂和截断处按图2补全为独立完整表面。');
  lines.push(brief.style,'左右均按画面。每件保持原图粗细和前后差异。骨段和关节只约束朝向、搭接及握轴，不能画出辅助线。');
  for (const [i,{id,target}] of sheet.placements.entries()){
    const item=items.find(p=>p.id===id),p=design.parts.find(p=>p.id===item.host);
    const variant=p.variants?.find(v=>v.id===id);
    const b=brief.parts[id];
    const coords=target.map((v,k)=>(v*100/(k%2?H:W)).toFixed(1)+'%').join(',');
    const axes=p.segments.map(k=>{
      const {start,end}=design.segments[k];
      return start+'→'+end;
    });
    const role=variant?p.name+'替换：'+variant.change:p.name+'（'+p.owns.join('、')+'）';
    lines.push('框'+(i+1)+' ['+coords+'] '+role+'。'+b.shape+'。'+b.look+'。保留'+b.keep+'。补全要求：'+b.complete+'。'+(variant?'沿用宿主眼位或接口':p.hidden)+'。跟随'+axes.join('、')+'，'+p.motion+'。禁止'+b.exclude+'。');
  }
  lines.push('逐框核对，不漏画、不添加额外附件。最终彻底清除蓝线、编号、标签、占位、底色、投影、文字，透明背景，只交付图1各框对应零件，不输出整个人。');
  return lines.join('\n');
}
function requests(report,design,brief,image,file,files){
  validateBrief(report.items,brief);
  const inputs=[file('art/original.png')];
  if(brief.details?.length){
    const png=contactSheet(image,brief.details);
    const path=inside('.','output/spine-anim-kit/.cache/parts-'+hash(png)+'.png');
    if(!exists(path))save(path,png);
    inputs.push(path);
  }
  return report.sheets.map((sheet,i)=>{
    const prompt=expand(sheet,report.items,design,brief);
    const images=[{file:files[i][0],sha256:sheet.sha256},...inputs.map(path=>({file:path,sha256:hash(fs.readFileSync(path))}))];
    const request={prompt,images,transparent_background:true};
    return {...request,key:hash(JSON.stringify(request))};
  });
}
module.exports={validateBrief,expand,contactSheet,requests};
