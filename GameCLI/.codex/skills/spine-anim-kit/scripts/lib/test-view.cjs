const {createCanvas,loadImage}=require('@napi-rs/canvas');
const {snapshot}=require('./deform-audit.cjs');
const {delta}=require('./bind-view.cjs');
const {difference}=require('./compare.cjs');
const {pose,raster}=require('./render.cjs');

function markOverlap(ctx,runtime,img,pair,n){
  const {trial,model}=ctx.source,{origin,rows}=ctx.binding;
  const sk=pose(runtime.data,0,Math.fround(n/trial.fps)),g=img.getContext('2d');
  const {width,height}=img,[x,y,w,h]=trial.box;
  const mask=new Uint8Array(width*height);
  let id;
  const draw=raster(g,{width,height,cx:x+w/2-origin[0],cy:origin[1]-y-h/2,scale:1},false,i=>{
    if(mask[i]===1)return;
    if(id===pair[0])mask[i]=mask[i]===2?1:0;
    else mask[i]=id===pair[1]?2:0;
  });
  // 从前向后，只有实际最前遮挡者为指定附件的像素才着色。
  for(let i=sk.drawOrder.length-1;i>=0;i--){
    id=model.order[rows[i].index];
    draw({color:sk.color,drawOrder:[sk.drawOrder[i]]});
  }
  const pixels=g.getImageData(0,0,width,height),d=pixels.data;
  for(let i=0;i<mask.length;i++)if(mask[i]===1){
    d[4*i]*=.55;d[4*i+1]=d[4*i+1]*.55+105;d[4*i+2]=d[4*i+2]*.55+111;
  }
  g.putImageData(pixels,0,0);
}

async function staticView(ctx,runtime){
  const {file}=ctx.source,{width:w,height:h}=ctx.design.source;
  async function source(path){
    const c=createCanvas(w,h),g=c.getContext('2d');
    g.drawImage(await loadImage(file(path)),0,0);
    return {canvas:c,rgba:g.getImageData(0,0,w,h).data};
  }
  const original=await source('art/original.png'),assembled=await source('assemble/assembled.png');
  const current=snapshot(runtime,-1,{box:[0,0,w,h]},ctx.binding.origin);
  const overlay=await loadImage(difference(original.canvas,current.canvas,w,h,original.rgba,current.rgba));
  return {imgs:[original.canvas,assembled.canvas,current.canvas,overlay],stats:{
    artToAssembly:delta(original.rgba,assembled.rgba,w,h),artToRig:delta(original.rgba,current.rgba,w,h),
    assemblyToRig:delta(assembled.rgba,current.rgba,w,h)}};
}

function board(ctx,runtime,imgs,poses,review){
  const {trial}=ctx.source,{origin}=ctx.binding;
  const [l,t,w,h]=trial.box;
  const groups=Math.ceil(poses.length/4);
  const c=createCanvas(1440,475+groups*380+review.length*300);
  const g=c.getContext('2d');
  g.fillStyle='#142638';g.fillRect(0,0,c.width,c.height);
  function tile(i,y,height,label,img,area=null,red=false){
    const x=12+357*i,[u,v,a,b]=area??[0,0,img.width,img.height];
    const k=Math.min(345/a,height/b);
    g.fillStyle=red?'#ff8386':'#e6eef7';g.font='bold 17px "Microsoft YaHei", sans-serif';
    g.fillText(label,x,y+24,344);g.fillStyle='#e6eef7';g.fillRect(x,y+34,345,height);
    g.drawImage(img,u,v,a,b,x+(345-a*k)/2,y+34+(height-b*k)/2,a*k,b*k);
    if(red){g.lineWidth=3;g.strokeStyle='#ff606b';g.strokeRect(x,y+34,345,height)}
  }
  imgs.forEach((img,i)=>tile(i,0,424,['03 原画','07 校正拼装','10 绑定设置姿势','青 · 原画独有   红 · 绑定独有'][i],img));
  const image=n=>snapshot(runtime,n,trial,origin).canvas;
  poses.forEach(({name,frame},i)=>tile(i%4,475+380*Math.floor(i/4),330,name+' F'+frame,image(frame)));
  review.forEach(({frame,xy,id,reason,pair},i)=>{
    const y=475+380*groups+300*i,n=Math.max(0,frame);
    const size=Math.min(w,h,Math.max(180,Math.min(w,h)*.29));
    const region=[Math.max(0,Math.min(w-size,xy[0]-l-size/2)),Math.max(0,Math.min(h-size,xy[1]-t-size/2)),size,size];
    const current=image(frame);
    tile(0,y,248,id+' · '+reason,current);
    if(pair)markOverlap(ctx,runtime,current,pair,n);
    for(const [j,f] of [Math.max(0,n-1),n,Math.min(59,n+1)].entries())
      tile(j+1,y,248,(j===1?(pair?'青色 · 被遮区域 ':'复核 '):'')+'F'+f,f===n?current:image(f),region,j===1);
  });
  return c.toBuffer('image/png');
}
module.exports={staticView,board};
