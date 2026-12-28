const {createCanvas,loadImage}=require('@napi-rs/canvas');
const palette=['#9556cf','#ec7542','#147eb4','#d44774','#149b87','#a96c22','#5758d7','#269dc8','#b14c9c','#458442','#006a82','#c08311','#df3871','#8146be','#219170','#0f91a7','#c96323','#275aba'];
const ink='#142b40';
function text(g,s,x,y,width,size=18,color='#eff6ff',align='left') {
  g.font='bold '+size+'px "Microsoft YaHei",sans-serif';
  g.textAlign=align; g.fillStyle=color; g.fillText(s,x,y,width);
}
function line(g,a,b,color,width,dash=[]) {
  g.beginPath(); g.moveTo(...a); g.lineTo(...b);
  g.lineWidth=width; g.strokeStyle=color; g.setLineDash(dash); g.stroke(); g.setLineDash([]);
}
function disk(g,p,r,color) {
  g.beginPath(); g.arc(...p,r,0,2*Math.PI);
  g.fillStyle=color; g.fill(); g.strokeStyle='#ffffff'; g.lineWidth=1.5; g.stroke();
}
async function detail(bytes,[x,y,w,h]) {
  const scale=Math.min(4,1600/Math.max(w,h));
  const W=Math.ceil(w*scale),H=Math.ceil(h*scale);
  const g=createCanvas(W+80,H+65).getContext('2d');
  g.fillStyle=ink; g.fillRect(0,0,W+80,H+65);
  g.fillStyle='#eaf0f4'; g.fillRect(60,40,W,H);
  g.drawImage(await loadImage(bytes),x,y,w,h,60,40,W,H);
  const step=Math.max(1,Math.ceil(75/scale/5)*5);
  for (let i=0;i<w;i+=step) text(g,String(x+i),60+i*W/w,30,55,14,undefined,'center');
  for (let i=0;i<h;i+=step) text(g,String(y+i),50,45+i*H/h,48,14,undefined,'right');
  return g.canvas.toBuffer('image/png');
}

function skeleton(g,plan,xy,x,y,W,H) {
  const entries=Object.entries(plan.joints);
  for (const s of Object.values(plan.segments)) {
    const a=plan.joints[s.start],b=plan.joints[s.end];
    const dash=[a,b].some(j=>j.source==='estimated')?[10,5]:[];
    line(g,xy(a.position),xy(b.position),ink,7,dash);
    line(g,xy(a.position),xy(b.position),'#26e6da',3,dash);
    if (s.link==='mount') {
      const parent=plan.segments[s.parent];
      line(g,xy(plan.joints[parent.end].position),xy(a.position),'#536881',1.6,[3,4]);
    }
  }
  for (const left of [true,false]) {
    const labels=entries.map(([id,j])=>({id,p:xy(j.position),estimated:j.source==='estimated'}))
      .filter(({p})=>(p[0]<x+W/2)===left).sort((a,b)=>a.p[1]-b.p[1]);
    const step=Math.min(30,(H-40)/Math.max(1,labels.length));
    let last=y+20-step;
    for (const [i,{id,p,estimated}] of labels.entries()) {
      const row=Math.min(y+H-20-(labels.length-i-1)*step,Math.max(last+step,p[1]));
      last=row;
      const edge=left?x+98:x+W-98;
      line(g,p,[edge,row],'#183f5b99',1.5);
      g.fillStyle=ink; g.fillRect(left?x+6:edge,row-12,92,24);
      text(g,id,left?x+52:edge+46,row+6,86,16,estimated?'#ffca71':'#a6f9f1','center');
    }
  }
  for (const [,j] of entries) disk(g,xy(j.position),6,j.source==='estimated'?'#ef9327':'#006d73');
}

async function overview(bytes,plan) {
  const img=await loadImage(bytes);
  const W=660,H=870,cols=3,rowH=42,top=91;
  const width=3*W+72,height=top+H+114+Math.ceil(plan.parts.length/cols)*rowH;
  const g=createCanvas(width,height).getContext('2d');
  g.fillStyle=ink; g.fillRect(0,0,width,height);
  text(g,plan.source.project+'    /    拆件设计',18,35,1100,23);
  text(g,plan.parts.length+' 件    ·    '+Object.keys(plan.segments).length+' 骨段    ·    '+Object.keys(plan.joints).length+' 关节点',width-18,35,800,20,'#8edace','right');
  const scale=Math.min((W-50)/img.width,(H-28)/img.height);
  for (const [i,title] of ['01    原画','02    设计区域    /    非切割轮廓','03    视觉骨段    /    橙点为推断，左右按画面'].entries()) {
    const x=18+(W+18)*i;
    text(g,title,x,top-14,W,20);
    const a=x+(W-img.width*scale)/2,b=top+(H-img.height*scale)/2;
    const xy=([u,v])=>[a+u*scale,b+v*scale];
    g.fillStyle='#e7eef4'; g.fillRect(x,top,W,H);
    g.globalAlpha=[1,0.42,0.68][i]; g.drawImage(img,a,b,img.width*scale,img.height*scale); g.globalAlpha=1;
    if (i===2) skeleton(g,plan,xy,x,top,W,H);
    if (i!==1) continue;
    plan.parts.forEach((p,k)=>{
      const color=palette[k%palette.length];
      g.beginPath();
      p.region.forEach((v,j)=>j?g.lineTo(...xy(v)):g.moveTo(...xy(v)));
      g.closePath(); g.fillStyle=color+'a6'; g.fill(); g.lineWidth=2; g.strokeStyle='#ffffff'; g.stroke();
    });
    plan.parts.forEach((p,k)=>{
      const center=p.label??[0,1].map(axis=>p.region.reduce((s,q)=>s+q[axis],0)/p.region.length);
      const q=xy(center);
      disk(g,q,14,ink); text(g,String(k+1),q[0],q[1]+6,24,16,'white','center');
    });
  }
  text(g,'04    常态层序    /    编号由后至前，箭头指向驱动段',18,top+H+42,1200,21);
  text(g,'青线为骨段，灰色点线为挂接关系',width-18,top+H+42,750,18,'#b8d3e6','right');
  plan.parts.forEach((p,i)=>{
    const x=18+(i%cols)*(W+18),y=top+H+82+Math.floor(i/cols)*rowH;
    g.fillStyle=palette[i%palette.length]; g.fillRect(x,y-23,36,30);
    text(g,String(i+1),x+18,y,32,18,'white','center');
    text(g,p.name,x+50,y,214,19);
    text(g,'→  '+p.segments.join(' / '),x+276,y,W-284,18,'#a9d8e7');
  });
  return g.canvas.toBuffer('image/png');
}
async function coverage(bytes,plan){
  const {overlap,difference}=require('./compare.cjs');
  const img=await loadImage(bytes),{width:w,height:h}=img;
  const g=createCanvas(w,h).getContext('2d');
  g.drawImage(img,0,0);
  const art=g.getImageData(0,0,w,h).data;
  g.clearRect(0,0,w,h);
  // 常态件先取并集，搭接处只计一次。替换件不参与默认姿态。
  for(const [i,p] of plan.parts.entries()){
    g.beginPath();
    p.region.forEach((v,j)=>j?g.lineTo(...v):g.moveTo(...v));
    g.closePath();g.fillStyle=palette[i%palette.length];g.fill();
  }
  const regions=g.getImageData(0,0,w,h).data;
  const {first,second,both}=overlap(regions,art,w,h);
  const usable=second>0&&art.some((v,i)=>i%4===3&&v===0);
  const png=difference(g.canvas,img,w,h,usable?regions:null,usable?art:null);
  if(!usable)return {png,coverage:null,legend:'缺少透明背景或实色主体，仅叠图目检'};
  return {png,coverage:both/second,uncoveredPixels:second-both,outsidePixels:first-both,
    legend:'红色为原画未覆盖区域，青色为设计超出原画区域。检查红色缺口及青色搭接依据。'};
}
module.exports={overview,detail,coverage,skeleton};

