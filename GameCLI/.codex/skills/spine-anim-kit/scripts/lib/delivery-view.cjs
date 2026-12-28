const fs=require('node:fs'),path=require('node:path');
const {raster}=require('./render.cjs');

// 播放器和回归共用同一条轨道。切换中不手动重置骨架，保留实际混合和打断状态。
function machine(sp,data){
  const sk=new sp.Skeleton(data),state=new sp.AnimationState(new sp.AnimationStateData(data));
  function step(dt){
    sk.update(dt);state.update(dt);state.apply(sk);sk.updateWorldTransform(sp.Physics.update);
  }
  function play(name,loop,mix){
    const active=state.getCurrent(0);
    const entry=state.setAnimation(0,name,loop);
    entry.mixDuration=active?mix:0;
    step(0);
    return entry;
  }
  return {sk,state,play,step};
}
async function player({rig,atlas,pages,camera,cameras,actions,title}){
  const sp=spine,$=id=>document.getElementById(id);
  const textures=new sp.TextureAtlas(atlas);
  for(const page of textures.pages){
    const image=new Image();image.src=pages[page.name];await image.decode();
    const c=document.createElement('canvas');c.width=image.width;c.height=image.height;
    const ctx=c.getContext('2d');ctx.drawImage(image,0,0);
    page.setTexture(new sp.CanvasTexture(ctx.getImageData(0,0,c.width,c.height)));
  }
  const data=new sp.SkeletonJson(new sp.AtlasAttachmentLoader(textures)).readSkeletonData(rig);
  const idle=actions.find(a=>a.name==='idle')?.name;
  const canvas=$('stage'),g=canvas.getContext('2d');
  const globalCamera={...camera};
  let draw=raster(g,camera,textures.pages[0].pma);
  let runtime=machine(sp,data),entry,playing=true,last=0,history=[];
  const buttons=new Map();
  $('title').textContent=title;
  $('home').disabled=!idle;$('home').checked=!!idle;
  function paint(){
    // 混合时可能同时出现两套动作的边界，按实时包围框留出余量。
    const preset=$('fit').checked&&!entry.mixingFrom?cameras[entry.animation.name]:globalCamera;
    const q=runtime.sk.getBoundsRect();
    const radius=Math.max(Math.abs(q.x-preset.cx),Math.abs(q.x+q.width-preset.cx),
      Math.abs(q.y-preset.cy),Math.abs(q.y+q.height-preset.cy));
    const frame=Number.isFinite(radius)&&radius*preset.scale>312?{...preset,scale:312/radius}:preset;
    if(camera.scale!==frame.scale||camera.cx!==frame.cx||camera.cy!==frame.cy){
      Object.assign(camera,frame);
      draw=raster(g,camera,textures.pages[0].pma);
    }
    draw(runtime.sk);
    if($('bones').checked){
      g.save();g.translate(camera.width/2,camera.height/2);g.scale(camera.scale,-camera.scale);
      g.translate(-camera.cx,-camera.cy);g.lineWidth=2/camera.scale;g.strokeStyle='#087eab';g.fillStyle='#e85623';
      for(const b of runtime.sk.bones){
        if(!b.active||!b.data.length)continue;
        g.beginPath();g.moveTo(b.worldX,b.worldY);
        g.lineTo(b.worldX+b.a*b.data.length,b.worldY+b.c*b.data.length);g.stroke();
        g.beginPath();g.arc(b.worldX,b.worldY,3/camera.scale,0,7);g.fill();
      }
      g.restore();
    }
    const t=entry.getAnimationTime(),d=entry.animation.duration;
    $('seek').value=t;
    $('info').textContent=entry.animation.name+'   '+t.toFixed(3)+' / '+d.toFixed(3)+' s'+(entry.mixingFrom&&entry.mixTime<entry.mixDuration?'   混合中':'');
  }
  function toggle(on){playing=on;last=0;$('play').textContent=on?'暂停':'播放'}
  function change(name){
    const loop=actions.find(a=>a.name===name).loop,mix=Number($('mix').value);
    if(entry){
      if(!entry.mixingFrom)history=history.slice(-1);
      history.at(-1).time=entry.trackTime;
    }
    history.push({name,loop,mix});entry=runtime.play(name,loop,mix);
    $('loop').checked=loop;$('seek').max=entry.animation.duration;
    for(const [key,b] of buttons)b.setAttribute('aria-pressed',String(key===name));
    toggle(true);paint();
  }
  function seek(t){
    toggle(false);
    runtime=machine(sp,data);
    for(const h of history){
      entry=runtime.play(h.name,h.loop,h.mix);
      const dt=h===history.at(-1)?Math.max(0,Math.min(entry.animation.duration,t)):h.time;
      if(h===history.at(-1)&&dt===entry.animation.duration)entry.loop=false;
      runtime.step(dt);
      // 跳过整个混合区间时，在目标时刻清理已经结束的上一轨。
      if(entry.mixingFrom&&entry.mixTime>=entry.mixDuration)runtime.step(0);
    }
    paint();
  }
  for(const {name} of actions){
    const btn=document.createElement('button');btn.textContent=name;btn.onclick=()=>change(name);
    $('actions').append(btn);buttons.set(name,btn);
  }
  $('play').onclick=()=>{
    if(!playing&&entry.trackTime>=entry.animation.duration&&!entry.loop)seek(0);
    entry.loop=$('loop').checked;toggle(!playing);
  };
  $('prev').onclick=()=>seek(entry.getAnimationTime()-1/60);
  $('next').onclick=()=>seek(entry.getAnimationTime()+1/60);
  $('seek').oninput=e=>seek(+e.target.value);
  $('bones').onchange=paint;
  $('fit').onchange=paint;
  $('loop').onchange=()=>{
    entry.trackTime=entry.getAnimationTime();
    history.at(-1).loop=entry.loop=$('loop').checked;paint();
  };
  $('mix').oninput=()=>$('mixValue').textContent=Number($('mix').value).toFixed(2)+' s';
  function tick(now){
    if(playing){
      const dt=(last?Math.min(.1,(now-last)/1000):0)*Number($('rate').value);
      last=now;
      if(!entry.loop&&entry.isComplete()&&!entry.mixingFrom){
        if(idle&&$('home').checked&&entry.animation.name!==idle&&entry.animation.name!=='death')change(idle);
        else toggle(false);
      }else{
        runtime.step(entry.loop||entry.isComplete()?dt:Math.min(dt,Math.max(0,entry.animation.duration-entry.trackTime)));
        paint();
      }
    }
    requestAnimationFrame(tick);
  }
  change(idle||actions[0].name);document.body.dataset.ready='true';requestAnimationFrame(tick);
}
function view(payload){
  const root=path.dirname(require.resolve('@esotericsoftware/spine-canvas'));
  const script=fs.readFileSync(path.join(root,'iife/spine-canvas.min.js'),'utf8');
  const license=fs.readFileSync(path.join(root,'../LICENSE'),'utf8');
  return `<!doctype html><html lang="zh"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Spine 4.2 · 动作预览</title><style>
*{box-sizing:border-box}body{margin:0;background:#101d2c;color:#e9f2fc;font:15px system-ui}
main{max-width:1000px;margin:auto;padding:18px}header,footer,nav{display:flex;align-items:center;gap:10px;flex-wrap:wrap}
header{justify-content:space-between;margin-bottom:14px}h1{margin:0;font-size:21px}small{letter-spacing:2px;color:#94c9cf}
section{background:radial-gradient(ellipse,#fffdf6,#dce5ec);border-radius:16px}
canvas{display:block;margin:auto;width:min(61vh,100%)}nav,footer{justify-content:center;margin-top:13px}
button,select{font:inherit;border:1px solid #45566a;background:#223448;color:inherit;border-radius:9px;padding:7px 15px;cursor:pointer}
button:hover,button[aria-pressed=true],#play{background:#0d746e;border-color:#55bab1}
input{accent-color:#46bcb0;vertical-align:middle}#seek{flex:1;min-width:140px}#info{font-variant-numeric:tabular-nums;color:#a8e5dd}
</style><main><header><h1 id="title">载入中</h1><small>SPINE 4.2　/　动作预览</small></header>
<section><canvas width="640" height="640" id="stage"></canvas></section>
<nav id="actions"></nav><footer><button id="prev">上一帧</button><button id="play">暂停</button><button id="next">下一帧</button>
<input id="seek" type="range" min="0" step="any" aria-label="时间"><span id="info"></span></footer>
<footer><select id="rate" aria-label="倍速"><option value=".25">0.25×</option><option value=".5">0.5×</option><option selected value="1">1×</option><option value="2">2×</option></select>
<label>混合 <input id="mix" type="range" min="0" max=".5" step=".01" value=".12"><span id="mixValue">0.12 s</span></label>
<label><input id="loop" type="checkbox">循环</label><label><input id="home" type="checkbox">结束回待机</label><label><input id="bones" type="checkbox">骨骼</label>
<label><input id="fit" type="checkbox">单动作取景</label></footer></main>
<script>/*${license}*/
${script}
</script><script>const sp=spine;
${raster}
${machine}
(${player})(${JSON.stringify(payload).replaceAll('<','\\u003c')}).catch(e=>{document.getElementById('info').textContent=e.message;console.error(e)})</script></html>`;
}
module.exports={view,machine};
