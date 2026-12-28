const {samples}=require('./samples.cjs');
const {pose}=require('./render.cjs');


const round=x=>Math.round(x*1e5)/1e5;
const dist=(a,b)=>Math.hypot(a[0]-b[0],a[1]-b[1]);
const axis=b=>Math.atan2(b.c,b.a)*180/Math.PI;
const unwrap=(x,last=x)=>x+360*Math.round((last-x)/360);
const at=(b,x=0,y=0)=>[round(b.worldX+b.a*x+b.b*y),round(b.worldY+b.c*x+b.d*y)];

// Spine 4.2 的曲线索引指向每个通道的 9 对中间采样值。原始键和采样值均不取整。
function timeline(t,data){
  const type=t.constructor.name.replace(/Timeline$/,''),stride=t.getFrameEntries();
  const bone=data.bones[t.boneIndex]?.name,slot=data.slots[t.slotIndex]?.name;
  const keys=[];
  for(let i=0;i<t.getFrameCount();i++){
    const offset=i*stride,key={time:t.frames[offset],values:Array.from(t.frames.slice(offset+1,offset+stride))};
    if(t.attachmentNames)key.attachment=t.attachmentNames[i];
    if(t.drawOrders)key.drawOrder=t.drawOrders[i];
    if(t.events){
      const e=t.events[i];
      key.event={name:e.data.name,int:e.intValue,float:e.floatValue,string:e.stringValue};
    }
    if(t.vertices)key.vertices=Array.from(t.vertices[i]);
    if(t.curves&&i<t.getFrameCount()-1){
      const code=t.curves[i];
      key.curve=code===0?'linear':code===1?'stepped':'bezier';
      if(code>=2){
        const start=code-2;
        const next=t.curves.slice(i+1,t.getFrameCount()).find(v=>v>=2);
        const end=next?next-2:t.curves.length;
        key.samples=[];
        for(let k=start;k+18<=end;k+=18)
          key.samples.push(Array.from({length:9},(_,j)=>[t.curves[k+2*j],t.curves[k+2*j+1]]));
      }
    }
    keys.push(key);
  }
  return {type,bone,slot,attachment:t.attachment?.name,properties:t.propertyIds,keys};
}

function state(sk){
  return sk.slots.map(s=>({slot:s.data.name,attachment:s.attachment?.name??null,
    active:!!(s.bone.active&&s.attachment&&s.color.a*sk.color.a*(s.attachment.color?.a??1)>0),
    layer:sk.drawOrder.indexOf(s)}));
}
function scan(data,index){
  const anim=data.animations[index],timelines=anim.timelines.map(t=>timeline(t,data));
  const initial=state(pose(data,-1,0)),last=new Map(),poses=[];
  let previous=initial;
  const frames=samples(anim,60).map(({秒:time,键:keys},i)=>{
    const sk=pose(data,index,time),slots=state(sk);
    poses.push(sk);
    const changes=slots.filter((s,j)=>['layer','attachment','active'].some(k=>previous[j][k]!==s[k]));
    previous=slots;
    const bones=Object.create(null);
    for(const b of sk.bones){
      const id=b.data.name;
      if(!b.active){last.delete(id);continue}
      const relative=unwrap(axis(b)-(b.parent?axis(b.parent):0),last.get(id)??0);
      last.set(id,relative);
      bones[id]={start:at(b),end:at(b,b.data.length),relative:round(relative),local:[b.x,b.y,b.rotation,b.scaleX,b.scaleY]};
    }
    return {i,time,keys,changes,bones};
  });
  return {frames,poses,timelines,initial};
}

function range(values){
  let min,max;
  values.forEach((v,i)=>{
    if(!Number.isFinite(v))return;
    if(!min||v<min.value)min={i,value:v};
    if(!max||v>max.value)max={i,value:v};
  });
  return {min,max};
}
function motion(frames,poses,tracks){
  const paths=tracks.map(({name,bone,local,slot,index,positions})=>{
    const points=positions??poses.map(sk=>{
      const b=sk.findBone(bone);
      return b?.active?at(b,...local):null;
    });
    const speed=points.map((p,i)=>{
      if(!i||!p||!points[i-1])return null;
      const dt=frames[i].time-frames[i-1].time;
      return dt>1e-6?round(dist(p,points[i-1])/dt):null;
    });
    return {name,bone,local,...slot?{slot,index}:{},points,speed,peak:range(speed).max};
  });
  const angles=Object.create(null);
  for(const b of poses[0].bones){
    const id=b.data.name,values=frames.map(f=>f.bones[id]?.relative);
    const r=range(values);
    if(!r.max)continue;

    const last=values.findLastIndex((v,i)=>i>0&&Math.abs(v-values[i-1])>.01);
    angles[id]={...r,onset:values.findIndex(v=>Math.abs(v-values[0])>.25),lastChange:last};
  }
  return {paths,angles};
}

// 先纳入事件、极值、速度峰值和方向反转，时间邻近的同类姿势合并。
function select(frames,paths,angles){
  const n=frames.length,rank=frames.map(()=>({score:0,reasons:[]}));
  function vote(i,score,why){
    if(i<0||i>=n)return;
    rank[i].score+=score;rank[i].reasons.push(why);
  }
  for(const f of frames){
    if(f.changes.length||f.keys.some(k=>/Event|Attachment|DrawOrder/.test(k)))vote(f.i,18,'换件或事件');
  }
  for(const p of paths){
    if(!p.peak||p.peak.value<.01)continue;
    vote(p.peak.i,4,p.name+'速度峰值');
    for(let i=1;i<n-1;i++){
      const a=p.points[i-1],b=p.points[i],c=p.points[i+1];
      if(!a||!b||!c)continue;
      const u=dist(a,b),v=dist(b,c);
      if(u*v>1e-7&&((b[0]-a[0])*(c[0]-b[0])+(b[1]-a[1])*(c[1]-b[1]))<0)
        vote(i,3,p.name+'转向');
      if(p.speed[i]<p.peak.value*.08&&p.speed[i-1]>p.peak.value*.15)vote(i,2,p.name+'减速');
    }
    for(const k of [0,1]){
      const {min,max}=range(p.points.map(p=>p?.[k]));
      if(max.value-min.value>.1)for(const v of [min,max])vote(v.i,1,p.name+(k?' Y':' X')+'极值');
    }
  }
  for(const [id,r] of Object.entries(angles)){
    if(r.max.value-r.min.value>3)for(const {i} of [r.min,r.max])vote(i,1,id+'角度极值');
  }
  const chosen=new Set([0,n-1]),duration=frames.at(-1).time;
  const leader=paths.filter(p=>p.peak).sort((a,b)=>b.peak.value-a.peak.value)[0];
  const fastest=leader?.peak;
  if(fastest?.value>0){
    chosen.add(fastest.i);
    rank[fastest.i].reasons.unshift(leader.name+'速度峰值');
  }
  const ordered=frames.map(f=>f.i).sort((a,b)=>rank[b].score-rank[a].score);
  for(const i of ordered){
    if(chosen.size>=8||rank[i].score===0)break;
    if([...chosen].every(j=>Math.abs(frames[i].time-frames[j].time)>=duration*.065))chosen.add(i);
  }
  while(chosen.size<Math.min(n,5)){
    const free=ordered.filter(i=>!chosen.has(i));
    const gap=i=>Math.min(...[...chosen].map(j=>Math.abs(frames[i].time-frames[j].time)));
    chosen.add(free.sort((a,b)=>gap(b)-gap(a))[0]);
  }
  return [...chosen].sort((a,b)=>a-b).map(i=>({i,time:frames[i].time,reasons:[...new Set(rank[i].reasons)]}));
}
module.exports={scan,motion,select,unwrap,timeline,dist,at};
