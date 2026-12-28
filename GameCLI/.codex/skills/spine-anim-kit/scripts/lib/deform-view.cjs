const {createCanvas}=require('@napi-rs/canvas');
const {snapshot}=require('./deform-audit.cjs');
const {html}=require('./trial-view.cjs');

// 网格与骨骼使用同一帧的 Spine 世界坐标，权重颜色从近端蓝色过渡到远端橙色。
function overlay(g,frame,topology,box,mode){
  const [x,y,w,h]=box,k=1080/Math.max(w,h);
  g.save();g.translate((1080-w*k)/2,(1080-h*k)/2);g.scale(k,k);g.translate(-x,-y);
  for(const {id,points:p} of frame.meshes){
    const {triangles,weights}=topology[id];
    if(mode==='mesh'){
      g.beginPath();g.strokeStyle='#008684bb';g.lineWidth=1.85/k;
      for(let i=0;i<triangles.length;i+=3){
        const a=2*triangles[i],b=2*triangles[i+1],c=2*triangles[i+2];
        g.moveTo(p[a],p[a+1]);g.lineTo(p[b],p[b+1]);g.lineTo(p[c],p[c+1]);g.closePath();
      }
      g.stroke();
    }else{
      const bones=[...new Set(weights.flat().map(([b])=>b))].sort((a,b)=>a-b);
      for(const [i,row] of weights.entries()){
        const t=row.reduce((s,[b,z])=>s+z*bones.indexOf(b),0)/Math.max(1,bones.length-1);
        g.fillStyle='hsl('+Math.round(211-189*t)+' 96% 55%)';
        g.beginPath();g.arc(p[i*2],p[i*2+1],5/k,0,Math.PI*2);g.fill();
      }
    }
  }
  g.restore();
}
function render(g,frame,images,box){
  const mode=document.getElementById('layer').value;
  const [,,w,h]=box,k=1080/Math.max(w,h);
  g.drawImage(images.get(frame.n),(1080-w*k)/2,(1080-h*k)/2,w*k,h*k);
  if(mode!=='art')overlay(g,frame,topology,box,mode);
}
function preview(input,runtime,report,tag,extra={}){
  const {trial}=input.source,{origin}=input.binding;
  const scale=Math.min(1,820/Math.max(...trial.box.slice(2)));
  const sprites=report.frameData.map((f,n)=>{
    f.n=n;
    const {canvas}=snapshot(runtime,n,trial,origin,scale);
    return [n,canvas.toDataURL('image/webp',.93)];
  });
  const controls='<select id="layer" aria-label="显示" onchange="document.getElementById(\'seek\').dispatchEvent(new Event(\'input\'))"><option value="art">形变</option><option value="mesh">网格</option><option value="weights">权重 · 蓝近橙远</option></select>';
  const code='const topology='+JSON.stringify(report.topology).replaceAll('<','\\u003c')+';\n'+overlay+'\n'+render;
  const marks=report.review.filter(r=>r.frame>=0).map(r=>[r.id+' '+r.reason,r.frame]);
  return html({...trial,frames:report.frameData},sprites,{title:'10 · 网格与权重',controls,render:code,...extra,marks:[...(extra.marks??[]),...marks]})+'\n<!--'+tag+'-->';
}
function board(input,runtime,report){
  const {trial}=input.source,{origin}=input.binding;
  const [l,t,w,h]=trial.box;
  const worst=[...report.peaks].sort((a,b)=>b.worst-a.worst)[0];
  const focus=report.review.length?[...report.review]:[worst].filter(Boolean);
  for(const id of report.activated){
    const axis=trial.axes.find(a=>a.id===id),q=report.peaks.find(p=>p.id===axis.driver);
    if(q&&!focus.some(f=>f.id===q.id))focus.push({...q,xy:axis.start,wide:true});
  }
  const n=focus.find(p=>p.frame>=0)?.frame??15;
  const c=createCanvas(1440,480+316*focus.length),g=c.getContext('2d');
  g.fillStyle='#142638';g.fillRect(0,0,c.width,c.height);
  function tile(i,y,height,title,src,[x,y0,u,v],alarm=false){
    const left=12+357*i,k=Math.min(345/u,height/v);
    g.font='bold 17px "Microsoft YaHei", sans-serif';g.fillStyle=alarm?'#ff7374':'#eff5ff';g.fillText(title,left,y+23,344);
    g.fillStyle='#e6edf4';g.fillRect(left,y+34,345,height);
    g.drawImage(src,x,y0,u,v,left+(345-u*k)/2,y+34+(height-v*k)/2,u*k,v*k);
  }
  function pair(f){
    return [input.runtime,runtime].map(r=>snapshot(r,f,trial,origin).canvas);
  }
  const base=pair(-1),extreme=pair(n);
  [...base,...extreme].forEach((img,i)=>tile(i,0,432,['09 静态','10 静态','09 刚性 F'+n,'10 形变 F'+n][i],img,[0,0,w,h]));
  for(const [i,q] of focus.entries()){
    const [x,y]=q.xy,size=Math.min(w,h,Math.max(150,Math.min(w,h)*(q.wide?.46:.29)));
    const region=[Math.max(0,Math.min(w-size,x-l-size/2)),Math.max(0,Math.min(h-size,y-t-size/2)),size,size];
    const [a,b]=q.frame===n?extreme:q.frame===-1?base:pair(q.frame);
    const row=474+316*i;
    tile(0,row,270,q.id+' · 09 '+(q.frame<0?'静态':'F'+q.frame),a,region);
    tile(1,row,270,q.reason??'10 · 边长变化最大处',b,region,!!q.reason);
    for(const [j,mode] of ['mesh','weights'].entries()){
      const ctx=createCanvas(1080,1080).getContext('2d');
      ctx.drawImage(b,...region,0,0,1080,1080);
      const box=[region[0]+l,region[1]+t,size,size];
      overlay(ctx,report.frameData[Math.max(0,q.frame)],report.topology,box,mode);
      tile(j+2,row,270,j?'权重 · 蓝近橙远':'三角网格',ctx.canvas,[0,0,1080,1080]);
    }
  }
  return c.toBuffer('image/png');
}
module.exports={preview,board};
