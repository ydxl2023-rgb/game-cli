const {createCanvas,loadImage}=require('@napi-rs/canvas');
const {overlap,difference}=require('./compare.cjs');

async function compare(sheet,items,gap,guide,result){
  const [w,h]=sheet.canvas;
  const [base,art]=await Promise.all([loadImage(guide),loadImage(result)]);
  const canvas=createCanvas(w,h),g=canvas.getContext('2d');
  g.drawImage(art,0,0,w,h);
  const actual=g.getImageData(0,0,w,h).data;
  g.clearRect(0,0,w,h);
  // 用设计路径生成掩膜，排除底色、蓝框和文字。保留整版相对位移。
  for(const {id,target:[x,y],scale} of sheet.placements){
    const {outline,box:[u,v]}=items.find(p=>p.id===id);
    g.save();g.translate(x,y);g.scale(scale,scale);g.translate(-u,-v);
    g.fill(outline);g.restore();
  }
  const mask=g.getImageData(0,0,w,h);
  const a=mask.data;
  const pad=Math.floor(gap/2);
  const rows=sheet.placements.map(({id,target:[x,y,bw,bh]},i)=>{
    const {iou,second}=overlap(a,actual,w,h,[x-pad,y-pad,bw+2*pad,bh+2*pad]);
    return {frame:i+1,id,iou:iou===null?null:+iou.toFixed(3),empty:!second};
  });
  return {png:difference(base,art,w,h,a,actual),size:[art.width,art.height],canvas:sheet.canvas,
    aspectChange:+(art.width*h/(art.height*w)-1).toFixed(4),rows:rows.sort((a,b)=>a.iou-b.iou)};
}
module.exports={compare};
