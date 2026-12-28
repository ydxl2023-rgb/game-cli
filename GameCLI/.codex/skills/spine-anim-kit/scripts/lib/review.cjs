const fs=require('node:fs'),assert=require('node:assert/strict');
const {parseArgs}=require('node:util');
const {read,save,hash,exists}=require('./library.cjs');
const {createCanvas}=require('@napi-rs/canvas');
const {raster}=require('./render.cjs');
const {at}=require('./action-data.cjs');
const {visibility}=require('./test-visibility.cjs');
const {inspect,bounds}=require('./review-motion.cjs');

function neighbors(i,n,loop){
  if(loop&&(i===0||i===n-1)&&n>2)return [n-2,0,1];
  return [Math.max(0,i-1),i,Math.min(n-1,i+1)];
}
function board(input,rows){
  const {pairs,pma,times,anchors,report}=input,h=anchors[1].h;
  const c=createCanvas(1110,85+rows.length*322),g=c.getContext('2d');
  g.fillStyle='#142638';g.fillRect(0,0,c.width,c.height);
  function label(x,y,s,w=1060,color='#f2f7fb',size=20){
    g.fillStyle=color;g.font='bold '+size+'px Microsoft YaHei';g.fillText(s,x,y,w);
  }
  label(20,36,'14    '+report.action+'    /    邻帧复查     '+times.length+' 个采样',1060,'#ffffff',25);
  label(20,66,'固定镜头   ·   左右为相邻采样   ·   橙色为待复核项，蓝色为抽查项',1060,'#a5cde5',17);
  const w=350,height=244,tile=createCanvas(w,height),ctx=tile.getContext('2d');
  for(const [j,q] of rows.entries()){
    const y=85+j*322;
    label(20,y+21,q.id+'    '+q.reason,1050,q.setup?'#ff4949':q.spot?'#83d1ed':'#ffb372');
    const [cx,cy]=q.xy,scale=height/(h*(q.reason.includes('轨迹') ? .52 : .34));
    const draw=raster(ctx,{width:w,height,cx,cy,scale},pma);
    for(const [k,i] of q.neighbors.entries()){
      const x=20+k*360;
      draw(pairs[i][1]);g.fillStyle='#eef4fa';g.fillRect(x,y+33,w,height);
      g.drawImage(tile,x,y+33);
      if(k===1){
        g.strokeStyle=q.setup?'#ff4949':q.spot?'#83d1ed':'#ffb372';g.lineWidth=3;g.strokeRect(x,y+33,w,height);
      }
      label(x,y+301,'#'+i+'    '+times[i].toFixed(4)+' s',340,'#eaf5ff',17);
    }
  }
  return c.toBuffer('image/png');
}
function decide(old,source,status,notes){
  if(!status){
    assert(!notes,'请同时填写 --status');
    return old?.source===source?old.review:{status:'pending'};
  }
  assert(old?.source===source,'请先运行 compare 14 并查看本版结果');
  assert(['approved','rejected'].includes(status)&&notes?.trim(),'请提供 approved 或 rejected 和 --notes 目检结论');
  return {status,notes:notes.trim()};
}
async function run([cmd,...args]){
  const {values:{project,action,loop,status,notes}}=parseArgs({args,options:Object.fromEntries(['project','action','loop','status','notes'].map(k=>[k,{type:'string'}]))});
  assert(cmd==='compare'&&project&&action,'请指定 --project ID --action 动作名');
  assert(loop==null||['true','false'].includes(loop),'--loop 仅接受 true 或 false');
  const input=await require('./motion.cjs').run(['review','--project',project,'--action',action]);
  const {ctx,axes,anchors,times,pairs,paths,checks,alerts,html,summary}=input;
  const out=f=>ctx.source.file('actions/'+action+'/14/'+f),json=out('review.json'),path=out('compare.png');
  const old=exists(json)?read(json):null;
  const looping=loop==null?(old?.loop??/(^|_)(idle|run|walk|loop|runaway|fishing_2)(_|$)/i.test(action)):loop==='true';
  const {data,png}=evaluate(input,looping),{issues}=data;
  data.hashes=Object.fromEntries([html,input.clip,input.json].map(f=>[require('node:path').basename(f),hash(fs.readFileSync(f))]));
  const source=hash(JSON.stringify(data)+hash(png));
  const review=decide(old,source,status,notes);
  save(path,png);save(json,JSON.stringify({...data,source,review},null,2)+'\n');
  return {json,path,html,loop:looping,frames:times.length,issues:issues.map(({id,i,reason,time})=>({id,i,reason,time})),review};
}
// 仅合并展示，完整逐槽告警仍保留在 issues 中。
function prioritize(ctx,issues,slots){
  const parts=ctx.design.parts,axes=ctx.source.trial.axes;
  const props=new Set(parts.filter(p=>p.grip).map(p=>p.id));
  const owner=new Map();
  for(const [i,slot] of slots.entries()){
    const part=parts.find(p=>p.id===ctx.source.model.order[ctx.binding.rows[i]?.index]);
    if(!part)continue;
    const axis=axes.find(a=>a.id===part.segments[0]);
    const parent=axes.find(a=>a.id===axis?.parent);
    owner.set(slot.data.name,parent?.parent&&axes.some(a=>a.parent===parent.id&&a!==axis)?parent.driver:axis?.driver??part.id);
  }
  const groups=new Map();
  for(const item of issues){
    const layer=item.reason.startsWith('层序反向'),pair=String(item.id).split(' / ');
    const tool=pair.some(n=>props.has(n)||n.startsWith('shared_'));
    const priority=/网格翻转|搭接不足|步幅偏差|抬脚|交替跨步/.test(item.reason)?6:layer&&tool?5:item.setup?4:
      /持物交叉|可见占比骤降|形变异常/.test(item.reason)?3:layer?1:2;
    const key=layer?JSON.stringify([item.setup,...pair.map(n=>owner.get(n)??n)]):JSON.stringify([item.reason,item.id]);
    const old=groups.get(key);
    if(!old||priority>old.priority||priority===old.priority&&item.value>old.item.value)
      groups.set(key,{priority,item});
  }
  return [...groups.values()].sort((a,b)=>b.priority-a.priority||(b.item.value??0)-(a.item.value??0)).map(r=>r.item);
}
function evaluate(input,looping){
  const {ctx,axes,anchors,times,pairs,paths,checks,alerts,summary,report:{action}}=input;
  const samples=pairs.map(p=>p[1]),origin=ctx.binding.origin;
  const vis=visibility(ctx,samples,bounds(samples,origin)),{issues,seam,switches}=inspect(input,looping);
  for(const v of vis.review)issues.push({id:v.id,reason:v.reason,i:v.frame,value:v.score,
    xy:[v.xy[0]-origin[0],origin[1]-v.xy[1]]});
  for(const a of alerts){
    if(a.xy){issues.unshift(a);continue}
    const s=samples[a.i],q=ctx.source.trial.checks.find(q=>q.joint===a.id);
    const slot=s.slots.find(slot=>slot.attachment?.name===a.id);
    issues.push({...a,xy:at(q?s.findBone(axes[q.index].name):slot?.bone??s.findBone(axes[0].name))});
  }
  const spots=paths.filter(p=>Number.isFinite(p.error)).sort((a,b)=>b.error-a.error).map(p=>{
    const [x,y]=p.coords[p.i][1],{x:ox,y:oy,h}=anchors[1];
    return {id:p.name,i:p.i,spot:true,xy:[ox+h*x,oy+h*y],reason:'位移差峰值 '+(100*p.error).toFixed(1)+'%'};
  });
  const ranked=prioritize(ctx,issues,samples[0].slots);
  const rows=[...ranked.slice(0,10),...spots.slice(0,Math.max(0,4-ranked.length))];
  if(!rows.length)rows.push({id:'主体',reason:'中段',i:Math.floor(samples.length/2),spot:true,xy:[anchors[1].x,anchors[1].y]});
  for(const q of new Set([...issues,...spots,...rows]))Object.assign(q,{time:times[q.i],neighbors:neighbors(q.i,times.length,looping)});
  const png=board(input,rows);
  const data={action,loop:looping,...summary,times,checks,layers:input.layers,layerSource:hash(JSON.stringify(ctx.layers?.reference??{})),minimum:vis.minimum,seam,switches,issues,spots,board:rows};
  return {data,png};
}
module.exports={prioritize,run,decide,neighbors,evaluate};
