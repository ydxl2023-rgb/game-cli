const {createCanvas}=require('@napi-rs/canvas');
const {sp}=require('./runtime42.cjs');
const {pose,cameraFor,raster}=require('./render.cjs');
const {machine}=require('./delivery-view.cjs');
const {samples}=require('./samples.cjs');
const {check}=require('./motion.cjs');
const {visibility}=require('./test-visibility.cjs');
const {bounds}=require('./review-motion.cjs');
const {checkLayers}=require('./layer-check.cjs');
const {read}=require('./library.cjs');

// 未加权网格离开 deform 时，Spine 可返回空数组或一份设置姿势顶点。
function effective(slot){
  const a=slot.attachment;
  return !slot.deform.length&&a?.triangles&&!a.bones?a.vertices:slot.deform;
}
function difference(a,b){
  let max=0;
  for(const [j,x] of a.bones.entries()){
    const y=b.bones[j];
    for(const k of ['worldX','worldY','a','b','c','d']){
      const gap=Math.abs(x[k]-y[k]);
      if(!Number.isFinite(gap))throw Error('非有限骨骼矩阵 '+x.data.name);
      max=Math.max(max,gap);
    }
  }
  const slots=[];
  for(const [j,x] of a.slots.entries()){
    const y=b.slots[j],left=effective(x),right=effective(y);
    if(x.attachment?.name!==y.attachment?.name||a.drawOrder[j].data.name!==b.drawOrder[j].data.name||
      left.length!==right.length||left.some((v,i)=>!(Math.abs(v-right[i])<=.0001))||
      ['r','g','b','a'].some(k=>Math.abs(x.color[k]-y.color[k])>.0001))slots.push(x.data.name);
  }
  return {max,slots};
}
// 在直接相接的片段边界检查真实姿势。隐藏水波一类不可见的顶点变化单独列出。
function seams(data,clips){
  const result=[],groups=new Map();
  function compare(from,to,kind){
    const end=pose(data,data.animations.findIndex(a=>a.name===from.name),from.duration);
    const start=pose(data,data.animations.findIndex(a=>a.name===to.name),0);
    const {max,slots}=difference(end,start),hidden=[],visible=[];
    const shown=s=>s.attachment&&s.bone.active&&s.color.a*(s.attachment.color?.a??1)>.001;
    for(const name of slots){
      const a=end.findSlot(name),b=start.findSlot(name);
      if(!shown(a)&&!shown(b)){hidden.push(name);continue}
      let gap=null;
      if(shown(a)&&shown(b)&&a.attachment===b.attachment&&a.attachment.region){
        const get=require('./shared.cjs').vertices,v=get(a),w=get(b);
        gap=Math.max(...v.map((x,i)=>Math.abs(x-w[i])));
      }
      visible.push({name,gap});
    }
    result.push({from:from.name,to:to.name,kind,max,visible,hidden});
  }
  for(const clip of clips){
    if(clip.loop)compare(clip,clip,'循环');
    const m=clip.name.match(/^(.+)_(\d+)$/);
    if(!m)continue;
    if(!groups.has(m[1]))groups.set(m[1],new Map());
    groups.get(m[1]).set(+m[2],clip);
  }
  for(const group of groups.values()){
    if(group.size<2)continue;
    for(const [i,a] of group)if(group.has(i+1))compare(a,group.get(i+1),'相邻编号');
    compare(group.get(Math.max(...group.keys())),group.get(Math.min(...group.keys())),'整段重播');
  }
  return result;
}
function scenarios(clips){
  const out=[],idle=clips.find(c=>c.name==='idle');
  for(const a of clips){
    for(const b of clips)if(a!==b)for(const mix of [0,.12])
      out.push({from:a.name,to:b.name,cut:a.duration/2,mix,mode:'打断'});
    if(!a.loop&&idle&&a!==idle&&a.name!=='death')out.push({from:a.name,to:idle.name,cut:a.duration,mix:.12,mode:'回待机'});
    if(clips.length===1)out.push({from:a.name,to:a.name,cut:a.duration,mix:.12,mode:'重播'});
  }
  return out;
}
// 复制运行时已求解的世界姿势，后续采样继续使用原 AnimationState。
function snapshot(sk){
  const copy=new sp.Skeleton(sk.data);
  for(const [i,b] of sk.bones.entries())for(const k of ['worldX','worldY','a','b','c','d','active'])copy.bones[i][k]=b[k];
  for(const [i,s] of sk.slots.entries()){
    const dest=copy.slots[i];dest.setAttachment(s.attachment);dest.color.setFromColor(s.color);
    dest.deform=Array.from(s.deform);
  }
  copy.drawOrder=sk.drawOrder.map(s=>copy.slots[s.data.index]);
  return copy;
}
function board(rows,pma){
  const c=createCanvas(1470,90+rows.length*244),g=c.getContext('2d');
  g.fillStyle='#132639';g.fillRect(0,0,c.width,c.height);
  function text(x,y,s,color='#eff6ff',size=18,w=1410){
    g.fillStyle=color;g.font='bold '+size+'px Microsoft YaHei';g.fillText(s,x,y,w);
  }
  text(20,36,'15    /    动作切换回归',undefined,25);
  ['切换前','切换起点','过渡或提示帧','混合结束','恢复核对','目标单播'].forEach((s,i)=>text(20+240*i,68,s,'#a6d9df'));
  const tile=createCanvas(222,202),ctx=tile.getContext('2d');
  rows.forEach(({test:t,poses},i)=>{
    const cam=cameraFor(poses);
    const draw=raster(ctx,{...cam,width:222,height:202,scale:cam.scale*202/256,linear:true},pma);
    const y=90+i*244;
    const issue=t.error||t.alerts[0]?.reason;
    text(20,y+17,t.from+'  →  '+t.to+'     '+t.mode+'   '+t.cut.toFixed(3)+' s    /    混合 '+t.mix.toFixed(2)+' s'+(issue?'    '+issue:''),issue?'#ffb478':'#eff6ff');
    for(const [j,sk] of poses.entries()){
      draw(sk);const x=20+j*240;
      g.fillStyle=j===5?'#ddf5ee':'#eef3fa';g.fillRect(x,y+27,222,202);g.drawImage(tile,x,y+27);
    }
  });
  return c.toBuffer('image/png');
}
function transitionKey(test,a,b){
  return require('./library.cjs').hash(JSON.stringify([test,a.source,a.loop,b.source,b.loop]));
}
// 硬切没有过渡姿势。混合时跟踪换件、换层、转角与接触风险，并稳定抽检普通组合。
function detailFrames(test,poses,alerts){
  const last=1+Math.ceil(test.mix*60),mid=1+Math.ceil(test.mix*30);
  const changes=[];
  for(let i=1;i<=last;i++){
    const a=poses[i-1],b=poses[i];
    if(b.drawOrder.some((s,j)=>s.data.index!==a.drawOrder[j].data.index)||
      b.slots.some((s,j)=>s.attachment!==a.slots[j].attachment||Math.abs(s.color.a-a.slots[j].color.a)>.2))changes.push(i);
  }
  if(test.error||alerts.some(a=>/网格翻转|单步转角/.test(a.reason)))return poses.map((_,i)=>i);
  const sample=parseInt(test.key.slice(0,6),16)%16===0;
  if(!sample&&(!test.mix||(!changes.length&&!alerts.length&&test.mode==='打断')))return [];
  const ids=new Set([0,1,mid,last,...alerts.map(a=>a.i)]);
  for(const i of changes){ids.add(i-1);ids.add(i)}
  return [...ids].sort((a,b)=>a-b);
}
function audit(ctx,runtime,clips,suite,previous=[],batch){
  const cache=new Map(previous.filter(t=>!t.error).map(t=>[t.key,t]));
  let reused=0;
  const {data,pma}=runtime,{trial,file}=ctx.source;
  const axes=trial.axes.map(a=>({...a,name:ctx.binding.names.get(a.name)})),base=pose(data,-1,0);
  const errors=[],tests=[],single=[],rows=[];
  const byName=new Map(clips.map(c=>[c.name,c]));
  const index=name=>data.animations.findIndex(a=>a.name===name);
  const maps=new Map(clips.map(c=>[c.name,(c.report??read(file('actions/'+c.name+'/14/review.json'))).layers?.map??{}]));
  const ref=read(file('reference/reference.json')).references.find(r=>r.role==='main');
  const lib=require('./reference.cjs'),hero=lib.select(lib.catalog(),ref.id);
  const source=require('./preview.cjs').source(hero,ref.scene).data;
  if(!batch)for(const clip of clips){
    const original=new sp.SkeletonJson(new sp.AtlasAttachmentLoader(runtime.atlas)).readSkeletonData({
      ...(suite??read(file('deform/character.json'))),animations:{[clip.name]:clip.animation}});
    const n=index(clip.name),times=samples(original.animations[0],60);
    let max=0;
    for(const {秒:t} of times){
      const r=difference(pose(original,0,t),pose(data,n,t));max=Math.max(max,r.max);
      if(r.max>.0001||r.slots.length){errors.push({action:clip.name,t,...r});break}
    }
    single.push({name:clip.name,samples:times.length,max});
  }
  for(const test of batch??scenarios(clips)){
    const {from,to,cut,mix}=test,a=byName.get(from),b=byName.get(to);
    test.key=transitionKey(test,a,b);
    const cached=cache.get(test.key);
    const runner=machine(sp,data);
    runner.play(from,a.loop,0);
    const lead=Math.min(cut,1/60);
    runner.step(cut-lead);const prior=snapshot(runner.sk);
    runner.step(lead);const start=snapshot(runner.sk);
    const entry=runner.play(to,b.loop,mix),poses=[start,snapshot(runner.sk)],times=[-lead,0];
    const count=Math.ceil(mix*60)+3;
    for(let i=1;i<=count;i++){
      runner.step(1/60);poses.push(snapshot(runner.sk));times.push(i/60);
    }
    const goal=pose(data,index(to),entry.getAnimationTime()),end=difference(poses.at(-1),goal);
    test.restored=end;test.samples=poses.length;
    if(end.max>.001||end.slots.length||entry.mixingFrom){
      test.error='混合结束后有残留';errors.push({from,to,mix,...end});
    }
    let alerts;
    if(cached&&!test.error){
      reused++;
      alerts=cached.alerts;
      test.contactMinimum=cached.contactMinimum;
      test.detail=cached.detail;
    }else{
      const checked=check(ctx,base,poses,axes);
      alerts=checked.alerts;
      test.contactMinimum=Math.min(...checked.checks.map(q=>q.min));
      for(const axis of axes){
        let peak=0,frame=0;
        for(let i=1;i<poses.length;i++){
          if(i===1&&!mix)continue;
          const x=poses[i-1].findBone(axis.name),y=poses[i].findBone(axis.name);
          const angle=Math.abs(Math.atan2(x.a*y.c-x.c*y.a,x.a*y.a+x.c*y.c)*180/Math.PI);
          if(angle>peak){peak=angle;frame=i}
        }
        if(peak>45)alerts.push({id:axis.id,i:frame,reason:'单步转角过大',value:peak});
      }
      const ids=test.detail=detailFrames(test,poses,alerts);
      if(ids.length){
        const frames=ids.map(i=>poses[i]);
        const vis=visibility(ctx,frames,bounds(frames,ctx.binding.origin));
        for(const r of vis.review)alerts.push({id:r.id,reason:r.reason,i:ids[r.frame]});
        const refId=source.animations.findIndex(x=>x.name===to);
        const pairs=ids.slice(1).map(i=>[pose(source,refId,b.loop?times[i]%b.duration:Math.min(b.duration,times[i])),poses[i]]);
        for(const r of checkLayers(pairs,maps.get(to)).alerts)alerts.push({...r,i:ids[r.i+1]});
      }
    }
    test.alerts=alerts.map(r=>({...r,time:times[r.i]}));
    tests.push(test);
    const mid=alerts.find(r=>r.i<=1+Math.ceil(mix*60))?.i??(1+Math.ceil(mix*30));
    rows.push({test,poses:[prior,poses[1],poses[mid],poses[1+Math.ceil(mix*60)],poses.at(-1),goal]});
  }
  if(batch)return tests;
  return {reused,single,seams:seams(data,clips),pairs:clips.length*(clips.length-1),tests,errors,png:board(selectRows(rows),pma)};
}
function selectRows(rows){
  const priority=t=>t.error?4:t.alerts.some(a=>/网格翻转|形变异常|搭接不足|层序反向|单步转角/.test(a.reason))?3:t.alerts.length?2:t.mix?1:0;
  const selected=[],from=new Set(),to=new Set();
  // 同档优先覆盖不同的起点和终点，避免倒地等高遮挡动作占满所有行。
  for(const rank of [4,3,2,1,0]){
    const group=rows.filter(r=>priority(r.test)===rank).sort((a,b)=>b.test.alerts.length-a.test.alerts.length);
    while(group.length&&selected.length<16){
      const cost=r=>Number(from.has(r.test.from))+Number(to.has(r.test.to));
      const i=group.findIndex(r=>!cost(r)),j=i<0?group.findIndex(r=>cost(r)===1):i;
      const [r]=group.splice(Math.max(0,j),1);
      selected.push(r);from.add(r.test.from);to.add(r.test.to);
    }
    if(selected.length===16)break;
  }
  return selected.slice(0,16);
}
async function parallel(live,runtime,clips,previous){
  const {ctx,rig,signature,project}=live;
  const byName=new Map(clips.map(c=>[c.name,c]));
  const done=new Set(previous.filter(t=>!t.error).map(t=>t.key));
  const todo=scenarios(clips).filter(t=>!done.has(transitionKey(t,byName.get(t.from),byName.get(t.to))));
  if(todo.length<24)return {...audit(ctx,runtime,clips,rig,previous),workers:1};
  const batches=[];
  for(let i=0;i<todo.length;i+=12)batches.push(todo.slice(i,i+12));
  const {workers,results}=await require('./parallel.cjs').run({stage:15,project,signature},batches,
    batch=>audit(ctx,runtime,clips,rig,[],batch));
  // 主线程回读单播、复核状态恢复并绘制统一风险榜，复用各线程计算的逐帧证据。
  const result=audit(ctx,runtime,clips,rig,previous.concat(results.flat()));
  return {...result,workers,reused:result.tests.length-todo.length};
}
module.exports={parallel,transitionKey,detailFrames,audit,seams,difference,scenarios,selectRows};

