const assert=require('node:assert/strict');
const {project,solve,insideBox,pinned}=require('./assembly-fit.cjs');
const distance=([a,b],[x,y])=>Math.hypot(a-x,b-y);
const own=(o,k)=>Object.hasOwn(o,k)?o[k]:undefined;
function inverse([x,y,k,a],[w,h],[u,v]){
  return project([w/2,h/2,1/k,-a],[0,0],[u-x,v-y]);
}
function follow(pose,parent){
  const [x,y,k,a]=pose,[,,s,d]=parent.pose,[,,s0,d0]=parent.initial;
  const local=inverse(parent.initial,parent.size,[x,y]);
  return [...project(parent.pose,parent.size,local),k*s/s0,a+d-d0];
}
function fit(design,cut,config={}){
  const {segments,joints,parts}=design,options=config.parts??{},drivers=config.drivers??{};
  const rows=new Map(),world=Object.create(null),bones=Object.create(null);
  const target=j=>joints[j].position;
  const hosts=new Map(parts.flatMap(p=>[[p.id,p],...(p.variants??[]).map(v=>[v.id,p])]));
  for(const id of Object.keys(options))assert(hosts.has(id),'未知零件 '+id);
  for(const id of Object.keys(drivers))assert(Object.hasOwn(segments,id),'未知骨段 '+id);
  for(const c of cut.parts){
    const host=hosts.get(c.id),cfg=own(options,c.id)??{};
    assert(host&&!rows.has(c.id)&&c.box&&c.file,'缺件、重复或未登记 '+c.id);
    const [x,y,w,h]=c.originalBox,size=c.box.slice(2);
    const scale=Math.sqrt(c.restore[0]*c.restore[1]);
    assert(Number.isFinite(scale)&&scale>0,'无效还原倍率 '+c.id);
    const initial=[x+w/2,y+h/2,scale,0];
    const {points=[],checks=[],ports={},adjust=[0,0,1,0]}=cfg;
    assert(Object.keys(cfg).every(k=>['points','checks','ports','adjust','opening','socket','pin'].includes(k)),'未知校正字段 '+c.id);
    if(cfg.opening){
      const {under,polygon}=cfg.opening;
      const index=parts.findIndex(p=>p.id===c.id);
      assert(index>0&&parts[index-1].id===under&&Array.isArray(polygon)&&polygon.length>=3&&polygon.every(q=>insideBox(q,size)),'开口应对应紧邻下层且在本件内 '+c.id);
    }
    assert(Array.isArray(points)&&Array.isArray(checks)&&ports&&typeof ports==='object'&&!Array.isArray(ports),'标点格式错误 '+c.id);
    for(const p of [...points,...checks]){
      assert(Array.isArray(p)&&p.length===4&&insideBox(p.slice(0,2),size)&&insideBox(p.slice(2),[design.source.width,design.source.height]),'定位点越界 '+c.id);
    }
    assert(new Set(points.map(p=>p.slice(0,2).join())).size===points.length,'重复定位点 '+c.id);
    assert(new Set(points.map(p=>p.slice(2).join())).size===points.length,'重复目标点 '+c.id);
    for(const [j,p] of Object.entries(ports))assert(Object.hasOwn(joints,j)&&insideBox(p,size),'未知或越界接口 '+c.id+' '+j);
    assert(Array.isArray(adjust)&&adjust.length===4&&adjust.every(Number.isFinite)&&adjust[2]>0,'调整应为 dx,dy,正倍率,角度 '+c.id);
    if(cfg.pin!==undefined){
      assert(typeof cfg.pin==='string'&&own(ports,cfg.pin)&&!cfg.adjust&&!cfg.socket,'固定关节须提供局部点，不能叠加 adjust 或 socket '+c.id);
    }
    const base=points.length&&!cfg.pin?solve(points,size,initial.slice(2)):initial;
    const pose=[base[0]+adjust[0],base[1]+adjust[1],base[2]*adjust[2],base[3]+adjust[3]];
    rows.set(c.id,{id:c.id,host:host.id,segments:host.segments,size,initial,pose,sha256:c.sha256,
      points,checks,ports,pin:cfg.pin,opening:cfg.opening,socket:cfg.socket,local:Object.create(null),links:[],variant:c.id!==host.id});
    assert(!cfg.socket||c.id!==host.id,'只有替换件可指定 socket');
  }
  assert(rows.size===hosts.size,'选件清单不完整');
  // 先定主件。优先有实测端点的件，其次选包含起止点较多的件。
  const primary=new Map();
  for(const [name,s] of Object.entries(segments)){
    const candidates=parts.filter(p=>p.segments.includes(name)).map(p=>rows.get(p.id));
    const score=r=>[s.start,s.end].reduce((n,j)=>n+(own(r.ports,j)?4:insideBox(inverse(r.initial,r.size,target(j)),r.size)?1:0),0);
    const chosen=own(drivers,name)??candidates.sort((a,b)=>score(b)-score(a))[0].id;
    assert(candidates.some(r=>r.id===chosen),'主件不属于骨段 '+name);
    primary.set(name,rows.get(chosen));
  }
  const placed=new Set();
  function local(r,j){
    return r.local[j]??=own(r.ports,j)??inverse(r.points.length||r.pin?r.pose:r.initial,r.size,target(j));
  }
  function at(r,j){return project(r.pose,r.size,local(r,j));}
  function place(r,parent,j){
    if(placed.has(r))return;
    if(r.pin){
      assert(j===r.pin,'固定关节须为该件的接入点 '+r.id);
      const samples=Object.entries(r.ports).filter(([k])=>k!==j).map(([k,p])=>[...p,...(world[k]??target(k))]);
      r.pose=pinned([...samples,...r.points],r.size,r.ports[j],world[j]??target(j));
    }
    // 先固定局部坐标，再执行父件变换。缺少实测点时只作推断。
    for(const s of r.segments){local(r,segments[s].start);local(r,segments[s].end);}
    for(const s of Object.values(segments))if(r.segments.includes(s.parent))local(r,s.start);
    if(j&&!own(r.ports,j)&&own(options,r.id)?.adjust)r.local[j]=inverse(r.pose,r.size,target(j));
    if(!r.pin&&parent&&!r.points.length)r.pose=follow(r.pose,parent);
    if(j&&!r.pin){
      const [x,y]=at(r,j),[u,v]=world[j];
      r.pose[0]+=u-x;r.pose[1]+=v-y;
    }
    placed.add(r);
  }
  function visit(name){
    if(bones[name])return;
    const s=segments[name],r=primary.get(name),parent=primary.get(s.parent);
    if(parent)visit(s.parent);
    if(parent&&!world[s.start])world[s.start]=at(parent,s.start);
    place(r,parent,world[s.start]||r.pin?s.start:null);
    for(const j of [s.start,s.end])world[j]??=at(r,j);
    const length=distance(world[s.start],world[s.end]);
    assert(length>1e-6,'求解后骨段长度为零 '+name);
    bones[name]={...s,driver:r.id,length};
  }
  for(const name of Object.keys(segments))visit(name);
  for(const r of rows.values()){
    if(placed.has(r)||r.variant)continue;
    const parent=primary.get(r.segments[0]);
    const j=r.pin??Object.keys(r.ports).find(k=>world[k]);
    place(r,parent,j);
  }
  for(const r of rows.values())if(r.variant){
    const host=rows.get(r.host);
    place(r,host,Object.keys(r.ports).find(k=>world[k]));
    if(r.socket){
      const {local,anchor}=r.socket;
      assert(!Object.keys(r.ports).length&&insideBox(local,r.size)&&insideBox(anchor,host.size),'替换件共点无效 '+r.id);
      const [x,y]=project(r.pose,r.size,local),[u,v]=project(host.pose,host.size,anchor);
      r.pose[0]+=u-x;r.pose[1]+=v-y;
    }
  }
  for(const r of rows.values()){
    const linked=new Set([...Object.keys(r.ports),...r.segments.flatMap(n=>primary.get(n)===r?[segments[n].start,segments[n].end]:[])]);
    for(const j of linked){
      const xy=at(r,j);
      r.links.push({joint:j,local:local(r,j),measured:!!own(r.ports,j),position:xy,error:distance(xy,world[j])});
    }
    for(const k of ['points','checks'])r[k]=r[k].map(p=>{
      const xy=project(r.pose,r.size,p.slice(0,2));
      return {point:p,position:xy,error:distance(xy,p.slice(2))};
    });
    r.scaleRatio=r.pose[2]/r.initial[2];
  }
  return {joints:world,bones,parts:[...rows.values()],order:parts.map(p=>p.id)};
}
module.exports={fit,inverse,distance};
