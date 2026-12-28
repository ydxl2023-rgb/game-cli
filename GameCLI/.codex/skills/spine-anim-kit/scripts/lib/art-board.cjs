const {overlay}=require('./compare.cjs');
const {createCanvas,loadImage} = require('@napi-rs/canvas');

const chains = [
  ['头顶','下巴','腰','地面'],['画左肩','画右肩'],
  ...['画左','画右'].flatMap(side=>[
    ['腰',side+'肩',side+'腕'],['腰',side+'踝',side+'脚尖']
  ])
];
const names = new Set(chains.flat());
const required = ['头顶','腰','地面'];
const round = x=>Math.round(x*1000)/1000;

function geometry(info,points,kind) {
  const {像素宽:w,像素高:h,可见边距:m}=info;
  const left=m?.左??0, right=w-(m?.右??0), top=m?.上??0, bottom=h-(m?.下??0);
  if (points===undefined) return {cx:(left+right)/2,base:bottom,height:bottom-top,metrics:{}};
  if (!points || typeof points!=='object' || !required.every(k=>points[k])) {
    throw Error(kind+' 需要头顶、腰、地面三个定位点');
  }
  for (const [name,p] of Object.entries(points)) {
    if (!names.has(name) || !Array.isArray(p) || p.length!==2 || !p.every(Number.isFinite)
      || p[0]<0 || p[0]>=w || p[1]<0 || p[1]>=h) throw Error(kind+' 无效关键点 '+name);
  }
  const base=points.地面[1], height=base-points.头顶[1];
  if (!(points.头顶[1]<points.腰[1] && points.腰[1]<base)) throw Error(kind+' 头顶、腰、地面高度顺序错误');
  const metrics={waistRatio:round((base-points.腰[1])/height)};
  if (points.下巴) {
    const head=points.下巴[1]-points.头顶[1];
    if (head<=0 || points.下巴[1]>=points.腰[1]) throw Error(kind+' 下巴位置异常');
    metrics.heads=round(height/head);
  }
  for (const [part,key] of [['肩','shoulderRatio'],['踝','stanceRatio']]) {
    const a=points['画左'+part], b=points['画右'+part];
    if (a && b) metrics[key]=round(Math.abs(a[0]-b[0])/height);
  }
  return {cx:points.腰[0],base,height,metrics,points};
}

function text(g,label,x,y,width,size=18,color='#ebf3fb') {
  g.fillStyle=color;
  g.font=size+'px "Microsoft YaHei",sans-serif';
  g.fillText(label,x,y,width);
}

async function board(ref,art,points,display) {
  if (points!==undefined && (!points?.reference || !points?.art)) throw Error('points 需同时提供 reference 和 art');
  const items=await Promise.all([ref,art].map(async (item,i)=>{
    const kind=i?'art':'reference';
    const image=await loadImage(item.bytes);
    const geo=geometry(item.info,points?.[kind],kind);
    const m=item.info.可见边距;
    const x=m?.左??0, y=m?.上??0;
    return {...geo,image,x,y,w:image.width-x-(m?.右??0),h:image.height-y-(m?.下??0)};
  }));
  // 共用缩放和地面基线，保留长武器和发饰超出人体基准的部分。
  const left=Math.max(...items.map(a=>(a.cx-a.x)/a.height),0);
  const right=Math.max(...items.map(a=>(a.x+a.w-a.cx)/a.height),0);
  const above=Math.max(...items.map(a=>(a.base-a.y)/a.height),0);
  const below=Math.max(...items.map(a=>(a.y+a.h-a.base)/a.height),0);
  const span=left+right, vertical=above+below;
  const scale=Math.min(460/span,560/vertical);
  const thumb=display??112;
  const smallW=Math.ceil(thumb*span)+32;
  const W=Math.max(1560,2*smallW+760), H=760+Math.max(178,Math.ceil(thumb*vertical)+24);
  if (W>5000 || H>3000) throw Error('对照尺寸过大，请检查标点或降低 --height');
  const g=createCanvas(W,H).getContext('2d');
  g.fillStyle='#122539'; g.fillRect(0,0,W,H);
  const colors=['#00a89a','#eb4f51'];
  function draw(index,x,y,w,h,s,lines,alpha=1) {
    const a=items[index], k=s/a.height;
    const tx=x+(w-span*s)/2+left*s-a.cx*k;
    const ty=y+(h-vertical*s)/2+above*s-a.base*k;
    g.save();
    g.globalAlpha=alpha;
    g.drawImage(a.image,a.x,a.y,a.w,a.h,tx+a.x*k,ty+a.y*k,a.w*k,a.h*k);
    g.restore();
    if (!lines || !points) return;
    const xy=p=>[tx+p[0]*k,ty+p[1]*k];
    g.lineWidth=2.5; g.strokeStyle=colors[index];
    for (const chain of chains) {
      g.beginPath();
      let last=false;
      for (const name of chain) {
        const p=a.points[name];
        if (p) last ? g.lineTo(...xy(p)) : g.moveTo(...xy(p));
        last=!!p;
      }
      g.stroke();
    }
    for (const p of Object.values(a.points)) {
      g.beginPath(); g.arc(...xy(p),4,0,Math.PI*2); g.fillStyle='white'; g.fill(); g.stroke();
    }
  }
  const col=(W-72)/3;
  for (const [i,label] of ['01    主参考','02    原画','03    叠加对照'].entries()) {
    const x=18+i*(col+18);
    text(g,label,x,38,col,22);
    g.fillStyle='#dce5ee'; g.fillRect(x,58,col,596);
    if (i<2) draw(i,x,58,col,596,scale,false);
    else overlay((index,alpha)=>draw(index,x,58,col,596,scale,true,alpha));
  }
  text(g,points?'按头顶至地面等高，腰部横坐标对齐    ·    青色为主参考，红色为原画':'按可见边界等高、底边居中    ·    未标点，武器、发饰或背景可能影响对齐',20,689,W-40,18,'#9cd5e6');
  text(g,display ? '显示高度对照    '+thumb+' px' : '缩略示意    112 px',20,731,600,19);
  for (let i=0;i<2;i++) {
    const x=20+i*(smallW+12);
    g.fillStyle='#dce5ee'; g.fillRect(x,750,smallW,H-770);
    draw(i,x,750,smallW,H-770,thumb,false);
  }
  const x= Math.max(600,2*smallW+70);
  text(g,'比例指标',x,731,215);
  text(g,'主参考',x+235,731,180); text(g,'原画',x+430,731,180);
  const labels={heads:'头身比（头数）',shoulderRatio:'肩宽 / 身高',waistRatio:'腰高 / 身高',stanceRatio:'踝间距 / 身高'};
  Object.entries(labels).forEach(([name,label],i)=>{
    const y=774+38*i;
    text(g,label,x,y,215);
    items.forEach((item,j)=>text(g,String(item.metrics[name]??'未标注'),x+235+j*195,y,185));
  });
  return {png:g.canvas.toBuffer('image/png'),metrics:{reference:items[0].metrics,art:items[1].metrics}};
}
module.exports={board};
