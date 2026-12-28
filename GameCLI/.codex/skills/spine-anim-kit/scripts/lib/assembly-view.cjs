const {createCanvas,loadImage}=require('@napi-rs/canvas');
const {difference,overlap}=require('./compare.cjs');
const {skeleton}=require('./design-view.cjs');
const {distance}=require('./assembly-model.cjs');

function draw(design,assembly,images,key='pose'){
  const {width:w,height:h}=design.source;
  const g=createCanvas(w,h).getContext('2d');
  paint(g,assembly,images,key);
  return g.canvas;
}
function paint(g,assembly,images,key='pose'){
  const base=g.getTransform();
  function layer(id){
    const row=assembly.parts.find(r=>r.id===id);
    const [x,y,k,a]=row[key],img=images.get(id);
    g.save();g.translate(x,y);g.rotate(a*Math.PI/180);g.scale(k,k);
    g.drawImage(img,-img.width/2,-img.height/2);g.restore();
    if(key==='pose'&&row.opening){
      // 在袖口局部重现紧邻下层，保留近侧前沿，不改源附件。
      g.save();g.translate(x,y);g.rotate(a*Math.PI/180);g.scale(k,k);
      g.translate(-img.width/2,-img.height/2);
      g.beginPath();
      row.opening.polygon.forEach((p,i)=>i?g.lineTo(...p):g.moveTo(...p));
      g.closePath();g.clip();g.setTransform(base);
      layer(row.opening.under);g.restore();
    }
  }
  for(const id of assembly.order)layer(id);
}

function structure(design,assembly,canvas){
  const {width:w,height:h}=canvas;
  const g=createCanvas(w+248,h+50).getContext('2d');
  g.fillStyle='#e7eef4';g.fillRect(0,0,w+248,h+50);
  g.globalAlpha=0.8;g.drawImage(canvas,124,25);g.globalAlpha=1;
  const joints=Object.fromEntries(Object.entries(assembly.joints).map(([id,position])=>{
    const measured=assembly.parts.some(r=>!r.variant&&r.links.some(l=>l.joint===id&&l.measured));
    return [id,{position,source:measured?'visible':'estimated'}];
  }));
  skeleton(g,{segments:assembly.bones,joints},([x,y])=>[x+124,y+25],0,0,w+248,h+50);
  return g.canvas.toBuffer('image/png');
}

// 只列出原画对应实色且被合成轮廓围住的缺口。通向外侧的缺损看差异图。
function holes(a,b,w,h){
  const seen=new Uint8Array(w*h),queue=new Int32Array(w*h),out=[];
  for(let i=0;i<seen.length;i++){
    if(seen[i]||b[i*4+3]>=128)continue;
    let end=1,edge=false,count=0,l=w,r=0,t=h,d=0;
    queue[0]=i;seen[i]=1;
    for(let j=0;j<end;j++){
      const p=queue[j],x=p%w,y=Math.floor(p/w);
      if(!x||!y||x===w-1||y===h-1)edge=true;
      if(a[p*4+3]>=128){
        count++;l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);d=Math.max(d,y);
      }
      for(const q of [x?p-1:-1,x<w-1?p+1:-1,p-w,p+w]){
        if(q<0||q>=seen.length||seen[q]||b[q*4+3]>=128)continue;
        queue[end++]=q;seen[q]=1;
      }
    }
    if(!edge&&count)out.push({box:[l,t,r-l+1,d-t+1],pixels:count});
  }
  return out.sort((u,v)=>v.pixels-u.pixels);
}
// 在原画关节附近沿骨段取多个横截面，比较同一连续实色区的两侧边缘。
function seam(a,b,w,h,start,end,limit=Infinity){
  let [x,y]=start,dx=end[0]-x,dy=end[1]-y;
  const vertical=Math.abs(dy)>=Math.abs(dx);
  if(!vertical){[x,y]=[y,x];[dx,dy]=[dy,dx];}
  if(!dy)return null;
  const radius=Math.max(2,Math.min(32,Math.round(Math.abs(dy)*0.12)));
  let count=0,peak=0,sum=0,breaks=0;
  for(let v=Math.round(y)-radius;v<=Math.round(y)+radius;v++){
    const u=Math.round(x+(v-y)*dx/dy);
    if(v<0||v>=(vertical?h:w)||u<0||u>=(vertical?w:h))continue;
    const solid=(d,t)=>d[(vertical?v*w+t:t*w+v)*4+3]>=128;
    if(!solid(a,u))continue;
    if(!solid(b,u)){breaks++;continue;}
    for(const sign of [-1,1]){
      function edge(d){
        let t=u;
        while(t>=0&&t<(vertical?w:h)&&solid(d,t))t+=sign;
        return t;
      }
      const left=edge(a),right=edge(b);
      // 发根、颈部等位置的截面可能一直延伸到远侧头发，不能据此判定局部错位。
      if(Math.max(Math.abs(left-u),Math.abs(right-u))>limit)continue;
      const err=Math.abs(left-right);
      sum+=err;count++;peak=Math.max(peak,err);
    }
  }
  if(Number.isFinite(limit)&&!breaks&&count<Math.max(3,Math.ceil(radius/2)))return null;
  return {axis:vertical?'x':'y',radius,mean:count?+(sum/count).toFixed(2):null,max:count?peak:null,breaks};
}
function metrics(design,assembly,reference,initial,current){
  const {width:w,height:h}=design.source;
  const pixels=canvas=>canvas.getContext('2d').getImageData(0,0,w,h).data;
  const a=pixels(reference),b=pixels(initial),c=pixels(current);
  const usable=a.some((v,i)=>i%4===3&&!v)&&a.some((v,i)=>i%4===3&&v>=128);
  const score=(rgba,box)=>usable?overlap(a,rgba,w,h,box).iou:null;
  const regions=design.parts.map(p=>{
    const xs=p.region.map(v=>v[0]),ys=p.region.map(v=>v[1]);
    const x=Math.floor(Math.min(...xs)),y=Math.floor(Math.min(...ys));
    const box=[x,y,Math.ceil(Math.max(...xs))-x,Math.ceil(Math.max(...ys))-y];
    // 轮廓无法反映五官等内部细节，用预乘颜色平均绝对差辅助定位。
    function colorError(rgb){
      let diff=0,n=0;
      for(let j=y;j<y+box[3];j++)for(let i=x;i<x+box[2];i++){
        const t=(j*w+i)*4;
        if(!a[t+3]&&!rgb[t+3])continue;
        for(let k=0;k<3;k++)diff+=Math.abs(a[t+k]*a[t+3]-rgb[t+k]*rgb[t+3])/255;
        n+=3;
      }
      return n?+(diff/n).toFixed(2):null;
    }
    return {id:p.id,box,initial:score(b,box),iou:score(c,box),beforeRGB:colorError(b),afterRGB:colorError(c)};
  });
  let missing=0,extra=0,edge=0;
  for(let i=0;i<w*h;i++){
    const p=i*4+3;
    if(a[p]>=128&&c[p]<128)missing++;
    if(a[p]<128&&c[p]>=128)extra++;
    if(c[p]>=128&&(i<w||i>=w*(h-1)||i%w===0||i%w===w-1))edge++;
  }
  const joints=Object.entries(assembly.joints).map(([id,pos])=>({id,offset:distance(pos,design.joints[id].position)}));
  const seams=[],reach=Math.max(12,Math.round(Math.min(w,h)*0.10));
  if(usable)for(const [id,s] of Object.entries(assembly.bones)){
    if(!s.parent||assembly.bones[s.parent].driver===s.driver)continue;
    const start=design.joints[s.start].position,end=design.joints[s.end].position;
    seams.push({segment:id,joint:s.start,initial:seam(a,b,w,h,start,end),current:seam(a,c,w,h,start,end),
      nearby:seam(a,c,w,h,start,end,reach)});
  }
  const links=assembly.parts.flatMap(r=>r.links.map(l=>({id:r.id,...l})));
  const errors=key=>assembly.parts.flatMap(r=>r[key].map(p=>({id:r.id,error:p.error})));
  const max=rows=>rows.length?Math.max(...rows.map(p=>p.error)):null;
  return {initialIoU:score(b),iou:score(c),missing:usable?missing:null,extra:usable?extra:null,edge,
    regions,joints,seams,reach,holes:usable?holes(a,c,w,h):null,measuredPorts:links.filter(l=>l.measured).length,inferredPorts:links.filter(l=>!l.measured).length,
    maxGap:max(links),maxFitError:max(errors('points')),maxCheckError:max(errors('checks')),
    gaps:links.filter(l=>l.error>0.01),scaleChanges:assembly.parts.map(r=>({id:r.id,ratio:r.scaleRatio}))};
}

function alerts(stats,design){
  const {width:w,height:h}=design.source;
  const unit=Math.max(2,Math.min(w,h)*0.004);
  const review=[];
  for(const {id,offset} of stats.joints){
    const gap=Math.max(0,...stats.gaps.filter(g=>g.joint===id).map(g=>g.error));
    const candidates=stats.seams.filter(s=>s.joint===id&&s.nearby).map(s=>s.nearby);
    const rank=s=>s.breaks?10+s.breaks:Math.min(s.mean/unit,s.max/(2.5*unit));
    const worst=candidates.sort((a,b)=>rank(b)-rank(a))[0];
    const reasons=[];
    if(worst?.breaks)reasons.push('中心断开 '+worst.breaks+' 行');
    else if(worst&&rank(worst)>=1)reasons.push('边缘均差 '+worst.mean+' px，最大 '+worst.max+' px');
    if(offset>=2.5*unit)reasons.push('关节偏移 '+offset.toFixed(1)+' px');
    if(gap>=unit/2)reasons.push('接口偏差 '+gap.toFixed(1)+' px');
    if(!reasons.length)continue;
    const [x,y]=design.joints[id].position;
    const size=Math.min(w,h,Math.max(96,2*stats.reach+20));
    const at=(n,bound)=>Math.min(bound-size,Math.max(0,Math.round(n-size/2)));
    review.push({joint:id,reasons,box:[at(x,w),at(y,h),size,size],
      severity:Math.max(worst?rank(worst):0,offset/(2.5*unit),gap*2/unit)});
  }
  return review.sort((a,b)=>b.severity-a.severity);
}

function drawAlerts(g,review,images,k,W,H,cols,cell,rowHeight){
  const red='#ff5263',tile=Math.floor((cell-32)/3);
  for(const [i,{joint,reasons,box}] of review.entries()){
    const x=12+i%cols*cell,y=H+72+Math.floor(i/cols)*rowHeight;
    const [u,v,size]=box;
    const left=12+2*(W+12)+u*k,top=46+v*k;
    g.strokeStyle=red;g.lineWidth=3;g.strokeRect(left,top,size*k,size*k);
    g.fillStyle='#c62340';g.fillRect(left,top,30,24);
    g.font='bold 16px "Microsoft YaHei",sans-serif';g.fillStyle='white';
    g.fillText(String(i+1),left+6,top+18,24);
    g.fillStyle='#20394f';g.fillRect(x,y,cell-12,rowHeight-12);
    g.fillStyle=red;g.fillRect(x,y,5,42);
    g.font='bold 20px "Microsoft YaHei",sans-serif';g.fillStyle='#ff8792';
    g.fillText((i+1)+'   '+joint+'   ·   '+reasons.join('  /  '),x+15,y+28,cell-40);
    for(const [j,img] of images.entries()){
      const tx=x+5+j*(tile+5);
      g.fillStyle='#e7eef4';g.fillRect(tx,y+44,tile,tile);
      g.drawImage(img,...box,tx,y+44,tile,tile);
      g.fillStyle='#e0ebf5';g.font='16px "Microsoft YaHei",sans-serif';
      g.fillText(['原画','当前拼装','轮廓差异'][j],tx+4,y+tile+67,tile-8);
    }
  }
}

async function compare(design,assembly,original,initial,current){
  const {width:w,height:h}=design.source;
  const ref=createCanvas(w,h);
  ref.getContext('2d').drawImage(await loadImage(original),0,0);
  const stats=metrics(design,assembly,ref,initial,current);
  stats.review=alerts(stats,design);
  const mask=c=>stats.iou===null?null:c.getContext('2d').getImageData(0,0,w,h).data;
  const diff=await loadImage(difference(ref,current,w,h,mask(ref),mask(current)));
  const k=Math.min(540/w,760/h),W=Math.ceil(w*k),H=Math.ceil(h*k);
  const width=Math.max(620,(W+12)*4+12),cols=width>=1600?2:1;
  const cell=Math.floor((width-12)/cols),rowHeight=Math.floor((cell-32)/3)+92;
  const g=createCanvas(width,H+72+Math.ceil(stats.review.length/cols)*rowHeight).getContext('2d');
  g.fillStyle='#122539';g.fillRect(0,0,g.canvas.width,g.canvas.height);
  for(const [i,img] of [ref,initial,current,diff].entries()){
    const x=12+i*(W+12);
    g.fillStyle='#e7eef4';g.fillRect(x,46,W,H);
    g.drawImage(img,x,46,W,H);
    g.fillStyle='#ffffff';g.font='bold 18px "Microsoft YaHei",sans-serif';
    g.fillText(['01   原画','02   初拼','03   当前拼装','04   差异   青：原画    红：拼装'][i],x,30,W);
  }
  drawAlerts(g,stats.review,[ref,current,diff],k,W,H,cols,cell,rowHeight);
  return {stats,png:g.canvas.toBuffer('image/png')};
}
module.exports={paint,draw,structure,compare,holes,seam,alerts};
