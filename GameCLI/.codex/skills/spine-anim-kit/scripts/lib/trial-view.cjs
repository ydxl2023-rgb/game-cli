const {createCanvas,loadImage}=require('@napi-rs/canvas');
const {paint}=require('./assembly-view.cjs');

function bounds(frames,images){
  let l=Infinity,t=Infinity,r=-Infinity,b=-Infinity;
  for(const f of frames)for(const {image,pose:[x,y,k,a]} of f.parts){
    const {width:w,height:h}=images.get(image);
    const c=Math.abs(Math.cos(a*Math.PI/180))*k/2,s=Math.abs(Math.sin(a*Math.PI/180))*k/2;
    const u=w*c+h*s,v=w*s+h*c;
    l=Math.min(l,x-u);t=Math.min(t,y-v);r=Math.max(r,x+u);b=Math.max(b,y+v);
  }
  return [l-8,t-8,r-l+16,b-t+16];
}
function render(g,frame,images,box,x,y,w,h){
  const [l,t,u,v]=box,k=Math.min(w/u,h/v);
  g.save();g.beginPath();g.rect(x,y,w,h);g.clip();
  g.translate(x+(w-u*k)/2,y+(h-v*k)/2);g.scale(k,k);g.translate(-l,-t);
  if(frame)paint(g,frame,new Map(frame.parts.map(p=>[p.id,images.get(p.image)])));
  else g.drawImage(images,0,0);
  g.restore();
}

// 只嵌入已验算的姿势和选件，离线播放无需外部运行时。
async function player({sprites,frames,box,marks}){
  const $=id=>document.getElementById(id),g=$('stage').getContext('2d');
  const images=new Map();
  await Promise.all(sprites.map(async ([id,src])=>{
    const img=new Image();img.src=src;await img.decode();images.set(id,img);
  }));
  let pos=0,last=0,playing=true;
  function draw(){
    const n=Math.floor(pos),frame=frames[n];
    g.clearRect(0,0,1080,1080);
    render(g,frame,images,box,0,0,1080,1080);
    if($('bones').checked){
      const [x,y,w,h]=box,k=1080/Math.max(w,h);
      g.save();g.translate((1080-w*k)/2,(1080-h*k)/2);g.scale(k,k);g.translate(-x,-y);
      g.lineWidth=4/k;g.strokeStyle='#00e1e6';g.fillStyle='#ff5745';
      for(const [a,b,c,d] of frame.lines){
        g.beginPath();g.moveTo(a,b);g.lineTo(c,d);g.stroke();
        g.beginPath();g.arc(a,b,6/k,0,Math.PI*2);g.fill();
      }
      g.restore();
    }
    $('seek').value=n;
    $('info').textContent='F'+n+' / 59  '+frame.parts.filter(p=>p.id!==p.image).map(p=>p.image).join(' ');
  }
  function toggle(on){playing=on;last=0;$('play').textContent=on?'暂停':'播放'}
  function jump(n){toggle(false);pos=(n+60)%60;draw()}
  $('play').onclick=()=>toggle(!playing);
  $('prev').onclick=()=>jump(Math.floor(pos)-1);
  $('next').onclick=()=>jump(Math.floor(pos)+1);
  $('seek').oninput=e=>jump(+e.target.value);
  $('bones').onchange=draw;
  for(const [name,n] of marks){
    const btn=document.createElement('button');btn.textContent=name+' F'+n;
    btn.onclick=()=>jump(n);$('marks').append(btn);
  }
  function tick(now){
    if(playing){
      const prev=Math.floor(pos);
      pos=(pos+(last?now-last:0)*.03*Number($('speed').value))%60;
      if(prev!==Math.floor(pos))draw();
      last=now;
    }
    requestAnimationFrame(tick);
  }
  draw();requestAnimationFrame(tick);
}
function html(trial,sprites,extra={}){
  const peaks=[...new Set(trial.axes.filter(a=>a.peak).map(a=>a.peakFrame))].sort((a,b)=>a-b);
  const marks=extra.custom?[]:peaks.map(n=>['正向',n]).concat(peaks.map(n=>['反向',n+30]));
  for(const q of trial.checks)if(!extra.custom&&q.reasons.length){
    marks.push([q.joint+' 搭接',q.minFrame]);
    if(q.maxGap>2&&q.minFrame!==q.gapFrame)marks.push([q.joint+' 偏移',q.gapFrame]);
  }
  for(const [n,f] of trial.frames.entries())if(n&&f.parts.some((p,i)=>p.image!==p.id&&p.image!==trial.frames[n-1].parts[i].image))
    marks.push(['换件',n]);
  marks.push(...(extra.marks??[]));
  const payload=JSON.stringify({sprites,frames:trial.frames,box:trial.box,marks}).replaceAll('<','\\u003c');
  return `<!doctype html><html lang="zh"><meta charset="utf-8"><title>${extra.title??'08 · 连续试绑'}</title>
<style>body{background:#132338;color:#eff5ff;font:16px system-ui;text-align:center;margin:14px auto;max-width:850px}canvas{display:block;margin:auto;background:#e7eef4;width:min(96vw,70vh);border-radius:12px}input[type=range]{width:85%;accent-color:#04babe}button,select{margin:4px;border:0;border-radius:6px;background:#294461;color:white;padding:8px 13px;cursor:pointer}button:hover,#play{background:#087875}#info{margin:6px;color:#92f5ed}</style>
<canvas id="stage" width="1080" height="1080"></canvas><div id="info">正在载入</div>
<input id="seek" aria-label="帧" type="range" min="0" max="59"><br>
<button id="prev">上一帧</button><button id="play">暂停</button><button id="next">下一帧</button>
<select id="speed" aria-label="速度"><option value="1">1×</option><option value=".5">0.5×</option><option value=".25">0.25×</option></select>
<label><input id="bones" type="checkbox">骨骼</label>${extra.controls??''}<div id="marks"></div>
<script>${paint}
${extra.render??render}
(${player})(${payload}).catch(e=>document.getElementById('info').textContent=e.message)</script></html>`;
}
async function board(trial,images,bytes){
  const {frames,box,checks}=trial,art=await loadImage(bytes);
  const flagged=checks.filter(q=>q.reasons.length);
  const ratio=q=>q.min/q.samples[0].pixels;
  const rows=flagged.length?flagged:[...checks].sort((a,b)=>ratio(a)-ratio(b)).slice(0,1);
  const g=createCanvas(1480,510+rows.length*318).getContext('2d');
  g.fillStyle='#14263a';g.fillRect(0,0,1480,g.canvas.height);
  function tile(col,y,h,label,n,area,color='#edf7ff'){
    const x=12+col*367;
    g.font='bold 18px "Microsoft YaHei", sans-serif';g.fillStyle=color;g.fillText(label,x,y+26,355);
    g.fillStyle='#e7eef4';g.fillRect(x,y+38,355,h);
    render(g,frames[n],n<0?art:images,area,x,y+38,355,h);
  }
  [-1,0,15,45].forEach((n,i)=>tile(i,0,456,['原画','静态 F0','正向 F15','反向 F45'][i],n,box));
  rows.forEach((q,i)=>{
    const y=504+i*318,color=flagged.length?'#ff7676':'#85eee8';
    const worst=q.maxGap>2?q.gapFrame:q.minFrame;
    const peak=trial.axes[q.index].peakFrame;
    const nums=[...new Set([0,q.minFrame,worst,peak,peak+30,-1])].slice(0,4).sort((a,b)=>a-b);
    nums.forEach((n,j)=>{
      const [x,t]=frames[Math.max(0,n)].lines[q.index],r=q.radius*2;
      const label=n<0?'原画':n===q.minFrame?'最小搭接 '+q.min+' px²':
        n===worst?'偏移 '+q.maxGap+' px':n===0?'静态':'峰值';
      const title=(j?'':q.joint+' · ')+label+(n<0?'':' F'+n)+(j?'':'  '+q.reasons.join(' / '));
      tile(j,y,270,title,n,[x-r,t-r,r*2,r*2],color);
      if(flagged.length&&(n===worst||n===q.minFrame)){
        g.strokeStyle=color;g.lineWidth=4;g.strokeRect(14+j*367,y+40,351,266);
      }
    });
  });
  return g.canvas.toBuffer('image/png');
}
module.exports={bounds,html,board};
