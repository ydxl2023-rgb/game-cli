const {createCanvas}=require('@napi-rs/canvas');
const {raster}=require('./render.cjs');
const {at}=require('./action-data.cjs');
function paint(g,imgs,state,i,{paths,axes,size,colors}){
  const {overlay,bones,trail,focus,opacity}=state;
  g.fillStyle='#f0f5fa';g.fillRect(0,0,g.canvas.width,g.canvas.height);
  for(const j of [0,1]){
    g.save();g.translate(overlay?0:j*size,0);
    g.drawImage(imgs[overlay?1:j],0,0,size,size);
    if(overlay){
      g.globalAlpha=opacity;g.drawImage(imgs[0],0,0,size,size);g.globalAlpha=1;
    }
    g.restore();
    if(overlay)break;
  }
  for(const j of [0,1]){
    g.save();g.translate(overlay?0:j*size,0);
    g.strokeStyle=colors[j];g.fillStyle=colors[j];g.lineWidth=2;
    if(bones)for(const [x,y,u,v] of axes[i][j]){
      g.beginPath();g.moveTo(x,y);g.lineTo(u,v);g.stroke();
      g.beginPath();g.arc(x,y,3,0,7);g.fill();
    }
    if(trail)for(const [k,p] of paths.entries()){
      if(focus>=0&&focus!==k)continue;
      g.beginPath();for(const q of p.coords)g.lineTo(...q[j]);g.stroke();
      g.beginPath();g.arc(...p.coords[i][j],5,0,7);g.fill();
    }
    g.restore();
  }
}
async function player(d,active=()=>true){
  const $=id=>document.getElementById(id),c=$('screen'),g=c.getContext('2d');
  const {sprites,paths,times,size,marks}=d;
  const images=await Promise.all(sprites.map(row=>Promise.all(row.map(async uri=>{
    const image=new Image();image.src=uri;await image.decode();return image;
  }))));
  if(!active())return;
  let i=0,playing=false,last=0,t=0;
  function draw(n){
    i=n;const overlay=$('overlay').checked;
    c.width=size*(overlay?1:2);c.height=size;
    c.style.width=overlay?'min(65vh,97vw)':'min(130vh,97vw)';
    paint(g,images[i],{overlay,bones:$('bones').checked,trail:$('trail').checked,focus:+$('focus').value,opacity:+$('alpha').value},i,d);
    $('info').textContent='采样 '+i+' / '+(times.length-1)+'   ·   '+times[i].toFixed(4)+' s';
    $('seek').value=i;
  }
  function toggle(on){playing=on;last=0;$('play').textContent=on?'暂停':'播放'}
  function jump(n){toggle(false);t=times[n];draw(n)}
  $('prev').onclick=()=>jump(Math.max(0,i-1));$('next').onclick=()=>jump(Math.min(times.length-1,i+1));
  $('play').onclick=()=>toggle(!playing);
  $('seek').max=times.length-1;$('seek').oninput=e=>jump(+e.target.value);
  for(const id of ['bones','trail','overlay','alpha','focus'])$(id).oninput=()=>draw(i);
  paths.forEach((p,j)=>$('focus').add(new Option(p.name,j)));
  for(const [label,n,k] of marks){
    const b=document.createElement('button');b.textContent=label+' '+times[n].toFixed(3)+'s';
    b.onclick=()=>{if(k!=null){$('focus').value=k;$('trail').checked=true}jump(n)};
    $(k!=null?'peaks':'marks').append(b);
  }
  function tick(now){
    if(!active())return;
    if(playing&&times.at(-1)>0){
      t=(t+(last?now-last:0)*+$('rate').value/1000)%times.at(-1);last=now;
      const n=times.findLastIndex(v=>v<=t);if(n!==i)draw(n);
    }
    requestAnimationFrame(tick);
  }
  draw(0);requestAnimationFrame(tick);
}
function views({pairs,anchors,axes,report,times,paths,alerts,pma}){
  const size=640,colors=['#087cbe','#dc4d21'];
  let l=Infinity,r=-Infinity,b=Infinity,t=-Infinity;
  for(const pair of pairs)pair.forEach((sk,j)=>{
    const a=anchors[j],q=sk.getBoundsRect();
    l=Math.min(l,(q.x-a.x)/a.h);r=Math.max(r,(q.x+q.width-a.x)/a.h);
    b=Math.min(b,(q.y-a.y)/a.h);t=Math.max(t,(q.y+q.height-a.y)/a.h);
  });
  const scale=(size-36)/Math.max(r-l,t-b),cx=(l+r)/2,cy=(t+b)/2;
  const xy=([x,y])=>[size/2+(x-cx)*scale,size/2-(y-cy)*scale];
  const screens=anchors.map((a,j)=>{
    const canvas=createCanvas(size,size),camera={scale:scale/a.h,cx:a.x+cx*a.h,cy:a.y+cy*a.h,width:size,height:size};
    return {canvas,draw:raster(canvas.getContext('2d'),camera,pma[j])};
  });
  const d={size,colors,paths:paths.map(p=>({...p,coords:p.coords.map(pair=>pair.map(xy))})),axes:[],sprites:[],times,marks:[]};
  const nearest=time=>times.reduce((n,t,i)=>Math.abs(t-time)<Math.abs(times[n]-time)?i:n,0);
  for(const p of report.config.phases)d.marks.push([p.label,nearest(p.time)]);
  for(const a of alerts)d.marks.push([a.id+' '+a.reason,a.i]);
  const picks=new Map();
  for(const [k,p] of paths.entries())d.marks.push([p.name+' '+(100*p.error).toFixed(1)+'%',p.i,k]);
  const pick=(i,label)=>{if(picks.size<6&&!picks.has(i))picks.set(i,label)};
  pick(0,'起始');pick(times.length-1,'结束');
  const fast=report.paths.filter(p=>p.peak).sort((a,b)=>b.peak.value-a.peak.value)[0];
  if(fast?.peak.value>0)pick(nearest(report.frames[fast.peak.i].time),fast.name+'速度峰值');
  for(const a of alerts.slice(0,2))pick(a.i,a.id+' '+a.reason);
  for(const p of paths.slice().sort((a,b)=>b.error-a.error).slice(0,2))pick(p.i,p.name+'位移偏差');
  for(const s of report.selected.slice().sort((a,b)=>b.reasons.length-a.reasons.length))pick(nearest(s.time),s.reasons[0]||'姿势');
  const ids=[...picks.keys()].sort((a,b)=>a-b);
  const board=createCanvas(1440,1080),g=board.getContext('2d');
  g.fillStyle='#142638';g.fillRect(0,0,1440,1080);
  g.font='bold 25px Microsoft YaHei';g.fillStyle='#f4fbff';
  g.fillText('13    '+report.action+'     /     左侧参考  ·  右侧新角色      '+report.duration.toFixed(3)+' s',20,42);
  g.font='18px Microsoft YaHei';
  g.fillText('各轨迹最大位移差  /  设置姿势高度',20,1000);
  g.fillText(paths.map(p=>p.name+' '+(p.error*100).toFixed(1)+'%').join('     '),20,1040,1390);
  for(const [i,pair] of pairs.entries()){
    const lines=[],sprites=[];
    for(const [j,sk] of pair.entries()){
      const a=anchors[j],pt=v=>xy([(v[0]-a.x)/a.h,(v[1]-a.y)/a.h]);
      lines.push(axes.flatMap(k=>{
        const name=j?k.name:report.mapping[k.id],bone=name&&sk.findBone(name);
        if(!bone)return [];
        const propEnd=!j&&d.paths.find(p=>p.target===k.id&&p.tip);
        return [[...pt(at(bone)),...(propEnd?propEnd.coords[i][0]:pt(at(bone,bone.data.length)))]];
      }));
      const s=screens[j];s.draw(sk);sprites.push(s.canvas.toDataURL('image/webp',.95));
    }
    d.axes.push(lines);d.sprites.push(sprites);
    const k=ids.indexOf(i);if(k<0)continue;
    const x=15+(k%2)*710,y=65+Math.floor(k/2)*303;
    g.fillStyle='#f0f5fa';g.fillRect(x,y,699,259);
    screens.forEach((s,j)=>g.drawImage(s.canvas,x+45+j*350,y,259,259));
    g.fillStyle='#f5fbff';g.fillText(times[i].toFixed(4)+' s     '+picks.get(i),x+6,y+285,685);
  }
  return {page:page(d),png:board.toBuffer("image/png"),payload:d};
}
function page(d){
  return `<!doctype html><html lang="zh"><meta charset="utf-8"><title>13 · 动作对照</title>
<style>body{background:#122436;color:white;text-align:center;font:15px system-ui}canvas{display:block;margin:8px auto;border-radius:8px}button,label,select{border:0;border-radius:6px;padding:6px;margin:3px;background:#25445f;color:white;cursor:pointer}button:hover,#play{background:#097a73}#seek{width:75vw}#peaks button{background:#66422d}#info{margin:6px}input{vertical-align:middle}</style>
<span style="color:#7ad5ff">参考</span>　/　<span style="color:#ffa17d">新角色</span>
<select id="actions" hidden></select><canvas id="screen"></canvas><div id="info">加载中</div>
<input id="seek" type="range" min="0" aria-label="时间"><br>
<button id="prev">上一帧</button><button id="play">播放</button><button id="next">下一帧</button>
<select id="rate"><option value="1">1×</option><option value=".5">0.5×</option><option value=".25">0.25×</option></select>
<label><input id="overlay" type="checkbox">重叠</label><input type="range" min="0" max="1" step=".05" value=".45" id="alpha" aria-label="参考透明度">
<label><input id="bones" type="checkbox">骨骼</label><label><input id="trail" type="checkbox">轨迹</label><select id="focus"><option value="-1">全部</option></select>
<div id="marks"></div>最大位移差 / 设置姿势高度<div id="peaks"></div>
<script>${paint}
const clips=${JSON.stringify(d.sprites?[["",d]]:d).replaceAll('<','\\u003c')},list=document.getElementById('actions');
const play=${player};let version=0;
function select(){
 const v=++version;
 for(const id of ['marks','peaks'])document.getElementById(id).replaceChildren();
 document.getElementById('focus').length=1;document.getElementById('play').textContent='播放';
 const [name,clip]=clips[list.selectedIndex];if(name)location.hash=encodeURIComponent(name);
 play(clip,()=>version===v).catch(e=>document.getElementById('info').textContent=e.message)
}
for(const [name] of clips)list.add(new Option(name,name));
list.hidden=clips.length<2;list.selectedIndex=Math.max(0,clips.findIndex(([n])=>n===decodeURIComponent(location.hash.slice(1))));
list.onchange=select;select()</script></html>`;
}
module.exports={views,page};
