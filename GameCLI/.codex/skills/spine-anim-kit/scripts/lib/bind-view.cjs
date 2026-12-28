const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {pose,raster}=require('./render.cjs');
const {paint}=require('./assembly-view.cjs');
const {project}=require('./assembly-fit.cjs');

function delta(a,b,w,h){
  const cols=Math.ceil(w/64),cells=new Float64Array(cols*Math.ceil(h/64));
  let union=0,diff=0,error=0,visible=0;
  for(let i=0;i<a.length;i+=4){
    const x=a[i+3],y=b[i+3];
    if(!x&&!y)continue;
    visible++;
    if(x>=128||y>=128)union++;
    if((x>=128)!==(y>=128))diff++;
    let e=Math.abs(x-y);
    for(let k=0;k<3;k++)e+=Math.abs(a[i+k]*x-b[i+k]*y)/255;
    error+=e;
    cells[Math.floor(i/4/w/64)*cols+Math.floor((i/4%w)/64)]+=e;
  }
  const cell=cells.indexOf(Math.max(...cells));
  return {iou:union?1-diff/union:0,mae:error/(4*Math.max(1,visible)),
    center:[(cell%cols)*64+32,Math.floor(cell/cols)*64+32]};
}

function verify({images,trial},{origin:[ox,oy],rows,names,rig},{data,pma}){
  const [l,t,u,v]=trial.box;
  const w=Math.ceil(u),h=Math.ceil(v);
  const ref=createCanvas(w,h),g=ref.getContext('2d'),out=createCanvas(w,h);
  const draw=raster(out.getContext('2d'),{width:w,height:h,scale:1,cx:l+w/2-ox,cy:oy-t-h/2,linear:true},pma);
  let maxAxis=0,maxCorner=0;
  const samples=[];
  function frame(n){
    const f=trial.frames[Math.max(n,0)];
    const sk=pose(data,n<0?-1:0,Math.fround(Math.max(n,0)/trial.fps));
    for(const [i,a] of trial.axes.entries()){
      const b=sk.findBone(names.get(a.name)),len=b.data.length;
      const line=[b.worldX+ox,oy-b.worldY,b.worldX+ox+b.a*len,oy-b.worldY-b.c*len];
      maxAxis=Math.max(maxAxis,...line.map((x,j)=>Math.abs(x-f.lines[i][j])));
    }
    assert.equal(sk.drawOrder.length,rows.length);
    for(const [i,slot] of sk.drawOrder.entries()){
      const {index,side}=rows[i],row=f.parts[index],att=slot.getAttachment();
      assert.equal(slot.data.name,rig.slots[i].name,'层序异常 F'+n);
      if(rows[i].extra){assert(!att);continue}
      assert.equal(att?.name,row.image+side,'换件异常 F'+n+' '+row.id);
      const points=[],{width,height}=images.get(row.image);
      att.computeWorldVertices(slot,points,0,2);
      for(const [j,point] of [[0,height],[0,0],[width,0],[width,height]].entries()){
        const [x,y]=project(row.pose,[width,height],point);
        maxCorner=Math.max(maxCorner,Math.hypot(points[2*j]+ox-x,oy-points[2*j+1]-y));
      }
    }
    g.clearRect(0,0,w,h);g.save();g.translate(-l,-t);
    paint(g,f,new Map(f.parts.map(p=>[p.id,images.get(p.image)])));g.restore();
    const a=g.getImageData(0,0,w,h).data,b=draw(sk);
    return {n,...delta(a,b,w,h)};
  }
  for(let n=-1;n<trial.frames.length;n++)samples.push(frame(n));
  const setup=samples[0],worst=samples.slice(1).reduce((a,b)=>a.mae>b.mae?a:b);
  const min=samples.reduce((a,b)=>a.iou<b.iou?a:b);
  const review=samples.filter(s=>s.iou<.995||s.mae>2).map(s=>s.n);
  assert(maxAxis<.01&&maxCorner<.01,'回读偏差超过 0.01 px，骨轴 '+maxAxis+'，附件 '+maxCorner);
  const board=createCanvas(1440,900),ctx=board.getContext('2d');
  ctx.fillStyle='#13263a';ctx.fillRect(0,0,1440,900);
  function tile(x,y,width,height,label,c,box){
    ctx.fillStyle='#eaf2fa';ctx.font='bold 18px "Microsoft YaHei", sans-serif';
    ctx.fillText(label,x,y+24,width);
    ctx.fillRect(x,y+36,width,height);
    const [a,b,cw,ch]=box,k=Math.min(width/cw,height/ch);
    ctx.drawImage(c,a,b,cw,ch,x+(width-cw*k)/2,y+36+(height-ch*k)/2,cw*k,ch*k);
  }
  for(const [i,n] of [-1,worst.n].entries()){
    frame(n);
    const x=12+i*714;
    tile(x,4,345,425,i?'08 试绑 F'+n:'07 静态',ref,[0,0,w,h]);
    tile(x+357,4,345,425,i?'09 回读 F'+n:'09 设置姿势',out,[0,0,w,h]);
  }
  const [x,y]=worst.center,size=Math.min(208,w,h);
  const box=[Math.max(0,Math.min(w-size,x-size/2)),Math.max(0,Math.min(h-size,y-size/2)),size,size];
  tile(12,478,345,350,'最大颜色均差局部 · 08',ref,box);
  tile(369,478,345,350,'最大颜色均差局部 · 09',out,box);
  const swap=trial.frames.findIndex(f=>f.parts.some(p=>p.id!==p.image));
  const n=swap<0?min.n:swap;
  frame(n);
  const alt=trial.frames[n].parts.find(p=>p.id!==p.image);
  const region=alt?[alt.pose[0]-l-size/2,alt.pose[1]-t-size/2,size,size]:[0,0,w,h];
  tile(726,478,345,350,(alt?'换件':'最低 IoU')+' · 导出前 F'+n,ref,region);
  tile(1083,478,345,350,'回读 F'+n,out,region);
  return {png:board.toBuffer('image/png'),maxAxis,maxCorner,setup,worst,min,review};
}
module.exports={verify,delta};
