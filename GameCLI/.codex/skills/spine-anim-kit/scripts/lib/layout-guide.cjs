const assert=require('node:assert/strict');
const {createCanvas,Path2D}=require('@napi-rs/canvas');

function polygon(points) {
  const path=new Path2D();
  points.forEach(([x,y],i)=>i?path.lineTo(x,y):path.moveTo(x,y));
  path.closePath();
  return path;
}
function shape(d,id) {
  assert(typeof d==='string' && /^[Mm]/.test(d) && /[zZ]\s*$/.test(d),'请提供闭合 SVG 路径 '+id);
  const path=new Path2D(d);
  const [l,t,r,b]=path.computeTightBounds();
  assert(r>l&&b>t,'空轮廓 '+id);
  return path;
}

function geometry(plan,guides) {
  const items=[];
  const {width,height}=plan.source;
  const masks=plan.parts.map(p=>polygon(p.region));
  for(const [index,part] of plan.parts.entries()){
    const base=masks[index];
    const [l,t,r,b]=base.getBounds();
    for(const v of [null,...(part.variants||[])]){
      const id=v?v.id:part.id;
      const spec=Object.hasOwn(guides,id)?guides[id]:{};
      assert(spec && Object.keys(spec).every(k=>['outline','visible','fill','reason'].includes(k)),'未知轮廓参数 '+id);
      const fill=spec.fill;
      assert(fill===undefined||/^#[0-9a-f]{6}$/i.test(fill),'底色无效 '+id);
      const outline=spec.outline?shape(spec.outline,id):new Path2D(base);
      const radius=Math.max(2,Math.min(r-l,b-t)*0.16);
      const ports=[];
      for(const joint of new Set(part.segments.flatMap(s=>[plan.segments[s].start,plan.segments[s].end]))){
        const {position:[x,y],source}=plan.joints[joint];
        // 同一骨段上的装饰不应被延长到整个宿主骨段。
        if(x<l-radius||x>r+radius||y<t-radius||y>b+radius) continue;
        ports.push({joint,x,y,source});
        if(!spec.outline && !v && !part.grip && source==='estimated' && base.isPointInPath(x,y,0)){
          const circle=new Path2D();
          circle.arc(x,y,radius,0,2*Math.PI);
          outline.op(circle,2); // PathOp.Union
        }
      }
      const bounds=outline.computeTightBounds();
      const x=Math.floor(bounds[0]),y=Math.floor(bounds[1]);
      const w=Math.ceil(bounds[2])-x,h=Math.ceil(bounds[3])-y;
      assert(w>0&&h>0&&x<width&&y<height&&x+w>0&&y+h>0&&w<=width*2&&h<=height*2,'完整轮廓无效 '+id);
      assert(spec.visible===undefined || typeof spec.visible==='boolean' || (typeof spec.visible==='string' && spec.visible.length>0),'可见区域无效 '+id);
      const visible=spec.visible===true?outline:spec.visible===false?null:spec.visible?shape(spec.visible,id):v?null:base;
      const occluders=spec.visible===undefined?masks.slice(index+1):[];
      items.push({id,name:v?v.change:part.name,host:part.id,variant:!!v,
        box:[x,y,w,h],ports,segments:part.segments,hidden:part.hidden,
        method:spec.outline?'specified':v?'host-placeholder':'estimated',
        outline,fill,visible,occluders});
    }
  }
  for(const id of Object.keys(guides))assert(items.some(p=>p.id===id),'未知零件 '+id);
  return items;
}

// 只在排除前景遮挡后的原画可见区取色，降低描边和高光的影响。
function baseColor(item,image) {
  const [x,y,w,h]=item.box;
  const ctx=createCanvas(80,80).getContext('2d');
  ctx.scale(80/w,80/h);ctx.translate(-x,-y);
  ctx.clip(item.outline);ctx.clip(item.visible);ctx.drawImage(image,0,0);
  ctx.globalCompositeOperation='destination-out';
  for(const path of item.occluders)ctx.fill(path);
  const rgba=ctx.getImageData(0,0,80,80).data;
  const bins=new Map();
  for(let i=0;i<rgba.length;i+=4){
    if(rgba[i+3]<180)continue;
    const r=rgba[i],g=rgba[i+1],b=rgba[i+2];
    const key=(r>>5)*64+(g>>5)*8+(b>>5);
    const bin=bins.get(key)||[0,0,0,0];
    bin[0]++;bin[1]+=r;bin[2]+=g;bin[3]+=b;
    bins.set(key,bin);
  }
  const first=[...bins.values()].sort((a,b)=>b[0]-a[0])[0];
  return first?'rgb('+first.slice(1).map(c=>Math.round(c/first[0])).join(',')+')':'#b4c1cf';
}

function render(sheet,items,image,gap=24) {
  const canvas=createCanvas(...sheet.canvas),g=canvas.getContext('2d');
  g.fillStyle='#f0f4f8';g.fillRect(0,0,...sheet.canvas);
  for(const {id,target:[x,y,w,h],scale} of sheet.placements){
    const item=items.find(p=>p.id===id);
    const {box:[u,v],outline,visible,occluders}=item;
    const fill=item.fill??(visible?baseColor(item,image):'#b4c1cf');
    item.guideColor=fill;
    const tile=createCanvas(w,h),ctx=tile.getContext('2d');
    ctx.scale(scale,scale);ctx.translate(-u,-v);
    ctx.clip(outline);
    ctx.fillStyle=fill;ctx.fill(outline);
    if(visible){
      ctx.save();
      ctx.clip(visible);
      ctx.drawImage(image,0,0);
      ctx.restore();
      ctx.fillStyle=fill;
      for(const mask of occluders)ctx.fill(mask);
    }
    g.drawImage(tile,x,y);
  }
  const pad=Math.min(7,Math.floor(gap/3));
  for(const [i,{target:[x,y,w,h]}] of sheet.placements.entries()){
    g.strokeStyle='#006bdd';g.lineWidth=2;g.strokeRect(x-pad,y-pad,w+2*pad,h+2*pad);
    const n=Math.min(23,h+2*pad,w*0.8);
    g.fillStyle='#006bdd';g.fillRect(x-pad-1,y-pad-1,n*1.26,n);
    g.font='bold '+Math.floor(n*.8)+'px Arial';g.fillStyle='white';g.textAlign='center';
    g.fillText(String(i+1),x-pad+n*.59,y-pad+n*.74,n*1.2);
  }
  return canvas.toBuffer('image/png');
}
module.exports={geometry,render};
