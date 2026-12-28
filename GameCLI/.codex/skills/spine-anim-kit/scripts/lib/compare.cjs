const {createCanvas}=require('@napi-rs/canvas');

function overlay(draw){
  draw(0,0.70);
  draw(1,0.52);
}

// 输入已对齐的 RGBA，所有统计使用同一实色阈值。范围为左、上、宽、高。
function overlap(a,b,w,h,[x,y,bw,bh]=[0,0,w,h]){
  let first=0,second=0,both=0;
  for(let j=Math.max(0,y);j<Math.min(h,y+bh);j++){
    for(let k=Math.max(0,x);k<Math.min(w,x+bw);k++){
      const p=4*(j*w+k)+3;
      const left=a[p]>=128,right=b[p]>=128;
      if(left)first++;
      if(right)second++;
      if(left&&right)both++;
    }
  }
  const union=first+second-both;
  return {first,second,both,iou:union?both/union:null};
}

// 展示层可含编号或材质，掩膜须独立提供，避免标注影响统计。
function difference(base,art,w,h,a,b){
  const g=createCanvas(w,h).getContext('2d');
  g.fillStyle='white';g.fillRect(0,0,w,h);
  overlay((i,alpha)=>{g.globalAlpha=alpha;g.drawImage(i?art:base,0,0,w,h);});
  g.globalAlpha=1;
  if(a&&b){
    const diff=createCanvas(w,h),ctx=diff.getContext('2d');
    const mask=ctx.createImageData(w,h),d=mask.data;
    for(let p=0;p<d.length;p+=4){
      const left=a[p+3]>=128,right=b[p+3]>=128;
      if(left===right)continue;
      d[p]=left?0:255;d[p+1]=left?192:48;d[p+2]=left?210:84;d[p+3]=192;
    }
    ctx.putImageData(mask,0,0);
    g.drawImage(diff,0,0);
  }
  return g.canvas.toBuffer('image/png');
}
module.exports={overlay,overlap,difference};
