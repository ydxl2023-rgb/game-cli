const {createCanvas}=require('@napi-rs/canvas');
const {cameraFor,raster}=require('./render.cjs');
const palette=['#008374','#8250cb','#df4e51','#176bce','#c65d00','#ac3077','#4a6b1e','#366675'];
function chart(g,paths,frames,colors,x,y,w,h,index=-1){
  const duration=frames.at(-1).time||1;
  g.save();g.translate(x,y);
  g.fillStyle='#f4f7fa';g.fillRect(0,0,w,h);
  g.strokeStyle='#c9d3dd';g.lineWidth=1;g.beginPath();
  for(let j=1;j<8;j++){g.moveTo(j*w/8,0);g.lineTo(j*w/8,h)}
  for(let j=1;j<4;j++){g.moveTo(0,j*h/4);g.lineTo(w,j*h/4)}
  g.stroke();
  for(const [k,p] of paths.entries()){
    g.strokeStyle=colors[k%colors.length];g.lineWidth=2;g.beginPath();
    let first=true;
    p.speed.forEach((v,i)=>{
      if(v==null){first=true;return}
      const u=w*frames[i].time/duration,t=h-4-(h-8)*v/(p.peak?.value||1);
      if(first)g.moveTo(u,t);else g.lineTo(u,t);
      first=false;
    });
    g.stroke();
  }
  if(index>=0){g.fillStyle='#12263a';g.fillRect(w*frames[index].time/duration-1,0,2,h)}
  g.restore();
}
function pathsOn(g,paths,colors,camera,index){
  const {scale,cx,cy,width,height}=camera;
  for(const [k,p] of paths.entries()){
    g.strokeStyle=g.fillStyle=colors[k%colors.length];g.lineWidth=2.5;g.beginPath();
    let first=true;
    for(const xy of p.points){
      if(!xy){first=true;continue}
      const x=width/2+(xy[0]-cx)*scale,y=height/2-(xy[1]-cy)*scale;
      if(first)g.moveTo(x,y);else g.lineTo(x,y);
      first=false;
    }
    g.stroke();
    const at=p.points[index];
    if(at){g.beginPath();g.arc(width/2+(at[0]-cx)*scale,height/2-(at[1]-cy)*scale,5,0,Math.PI*2);g.fill()}
  }
}
async function player({sprites,frames,paths,colors,camera,marks}){
  const $=s=>document.getElementById(s),g=$('view').getContext('2d'),plot=$('plot').getContext('2d');
  const images=await Promise.all(sprites.map(async s=>{const i=new Image();i.src=s;await i.decode();return i}));
  let index=0,playing=false,last=0,time=0;
  const duration=frames.at(-1).time;
  function draw(n){
    index=n;const f=frames[n];
    const {width:w,height:h,cx,cy,scale:k}=camera;
    g.clearRect(0,0,w,h);
    if($('ghost').checked){
      g.globalAlpha=.21;
      for(const i of [n-2,n+2])if(images[i])g.drawImage(images[i],0,0);
      g.globalAlpha=1;
    }
    g.drawImage(images[n],0,0);
    if($('skeleton').checked){
      g.save();g.translate(w/2,h/2);g.scale(k,-k);g.translate(-cx,-cy);
      g.lineWidth=1.6/k;g.strokeStyle='#007e91';g.fillStyle='#f04f4d';
      for(const {start,end} of Object.values(f.bones)){
        if(start[0]===end[0]&&start[1]===end[1])continue;
        g.beginPath();g.moveTo(...start);g.lineTo(...end);g.stroke();
        g.beginPath();g.arc(...start,2.5/k,0,7);g.fill();
      }
      g.restore();
    }
    const visible=paths.map((p,i)=>$('p'+i).checked?p:{...p,points:[],speed:[]});
    if($('trail').checked)pathsOn(g,visible,colors,camera,n);
    chart(plot,visible,frames,colors,0,0,900,145,n);
    $('seek').value=n;
    $('info').textContent='采样 '+n+' / '+(frames.length-1)+'    '+f.time.toFixed(4)+' s    '+f.keys.join(' · ');
  }
  function toggle(on){playing=on;last=0;$('play').textContent=on?'暂停':'播放'}
  function jump(n){toggle(false);time=frames[n].time;draw(n)}
  $('play').onclick=()=>toggle(!playing);
  $('prev').onclick=()=>jump(Math.max(0,index-1));$('next').onclick=()=>jump(Math.min(frames.length-1,index+1));
  $('seek').max=frames.length-1;$('seek').oninput=e=>jump(+e.target.value);
  $('plot').onclick=e=>jump(Math.max(0,frames.findLastIndex(f=>f.time<=duration*e.offsetX/e.target.clientWidth)));
  for(const [i,p] of paths.entries()){
    const label=document.createElement('label'),check=document.createElement('input');
    check.id='p'+i;check.type='checkbox';check.checked=true;
    label.style.color=colors[i%colors.length];label.append(check,p.name);$('tracks').append(label);
  }
  for(const input of document.querySelectorAll('[type=checkbox]'))input.onchange=()=>draw(index);
  for(const [name,n] of marks){
    const button=document.createElement('button');button.textContent=name+' '+frames[n].time.toFixed(3)+'s';
    button.onclick=()=>jump(n);$('marks').append(button);
  }
  function tick(now){
    if(playing&&duration>0){
      time=(time+(last?now-last:0)*Number($('rate').value)/1000)%duration;
      const n=frames.findLastIndex(f=>f.time<=time);
      if(n!==index)draw(n);
      last=now;
    }
    requestAnimationFrame(tick);
  }
  draw(0);requestAnimationFrame(tick);
}

function views(report,poses,pma,boardOnly=false){
  const {frames,paths,selected,action,duration,reference}=report;
  const dim=560,raw=cameraFor(poses),camera={...raw,width:dim,height:dim,scale:raw.scale*dim/256};
  const frame=createCanvas(dim,dim),ctx=frame.getContext('2d'),draw=raster(ctx,camera,pma);
  const c=createCanvas(1440,1110),g=c.getContext('2d');
  g.fillStyle='#142638';g.fillRect(0,0,c.width,c.height);
  function text(s,x,y,size=18,color='#eef7ff',width=1390){
    g.fillStyle=color;g.font='bold '+size+'px "Microsoft YaHei", sans-serif';g.fillText(s,x,y,width);
  }
  text('12    '+reference.id+'   /   '+action+'      '+duration.toFixed(3)+' s',20,35,24);
  text('实际采样时间  ·  原始关键帧 + 60 Hz',1030,34);
  const sprites=poses.map((sk,i)=>{
    const j=selected.findIndex(s=>s.i===i);
    if(boardOnly&&j<0)return;
    draw(sk);
    if(j>=0){
      const x=16+j%4*354,y=55+Math.floor(j/4)*348;
      g.fillStyle='#eaf0f6';g.fillRect(x,y,344,298);
      g.drawImage(frame,x+23,y,298,298);
      text(frames[i].time.toFixed(3)+' s    '+(selected[j].reasons[0]??(i===poses.length-1?'结束':'采样')),x+5,y+324,17,'#ecf6ff',338);
    }
    return !boardOnly&&frame.toDataURL('image/webp',.94);
  });
  draw(poses[0]);ctx.globalAlpha=.8;ctx.fillStyle='#eeeff4';ctx.fillRect(0,0,dim,dim);ctx.globalAlpha=1;
  pathsOn(ctx,paths,palette,camera,0);g.drawImage(frame,16,750,340,340);
  text('速度  ·  各轨按自身峰值归一化',382,770,20);
  chart(g,paths,frames,palette,382,793,1039,204);
  for(const [i,p] of paths.entries())text(p.name+'  '+(p.peak?.value.toFixed(1)??'—')+' /s',385+174*(i%6),1038+32*Math.floor(i/6),16,'#f1f6fe',164);
  for(const [i] of paths.entries()){
    g.fillStyle=palette[i%palette.length];g.fillRect(385+174*(i%6),1009+32*Math.floor(i/6),160,5);
  }
  if(boardOnly)return {png:c.toBuffer("image/png")};
  const marks=report.config.phases.length?report.config.phases.map(p=>[p.label,frames.reduce((a,b)=>Math.abs(b.time-p.time)<Math.abs(a.time-p.time)?b:a).i]):selected.map(s=>[s.reasons[0]??'姿势',s.i]);
  const payload=JSON.stringify({frames,paths,sprites,colors:palette,camera,marks}).replaceAll('<','\\u003c');
  const page=`<!doctype html><html lang="zh"><meta charset="utf-8"><title>12 · 参考动作分析</title>
<style>body{background:#102336;color:white;font:15px system-ui;text-align:center;max-width:1000px;margin:12px auto}button,select,label{padding:6px 9px;margin:3px;border:0;border-radius:6px;background:#26435f;color:white;cursor:pointer}button:hover,#play{background:#007a76}canvas{display:block;margin:8px auto;background:#edf2f7;border-radius:8px}#view{width:min(51vh,95vw)}#plot{width:90%;cursor:pointer}#seek{width:80%}#info{color:#9de8ee}#tracks label{background:white;display:inline-block;font-weight:bold}</style>
<canvas id="view" width="560" height="560"></canvas><div id="info">加载中</div>
<input type="range" id="seek" min="0" aria-label="采样"><br>
<button id="prev">上一帧</button><button id="play">播放</button><button id="next">下一帧</button>
<select id="rate" aria-label="速度"><option value="1">1×</option><option value=".5">0.5×</option><option value=".25">0.25×</option></select>
<label><input type="checkbox" id="skeleton">骨骼</label><label><input type="checkbox" id="trail">轨迹</label><label><input type="checkbox" id="ghost">洋葱皮</label>
<div id="marks"></div><div id="tracks"></div>相对速度 · 各轨独立归一化
<canvas id="plot" width="900" height="145"></canvas>
<script>${chart}
${pathsOn}
(${player})(${payload}).catch(e=>document.getElementById('info').textContent=e.message)</script></html>`;
  return {png:c.toBuffer('image/png'),page};
}
module.exports={views};
