const {at,unwrap}=require('./action-data.cjs');
const axis=b=>Math.atan2(b.c,b.a)*180/Math.PI;
const length=v=>Math.hypot(...v);
const delta=(a,b)=>a.map((x,j)=>x-b[j]);
const speed=(a,b,dt)=>delta(a,b).map(x=>x/Math.max(dt,1e-6));

// 用相邻区间速度的变化量筛查突变，按实际秒差换算为 1/60 秒的变化。
// 同一时段参考也有爆发时提高提示线，不将正常挥击当成跳帧。
function jump(times,points,reference,limit,loop){
  const n=times.length;
  if(n<3)return;
  const diff=(v,i)=>{
    if(!v)return 0;
    const j=i||n-1;
    const before=speed(v[j],v[j-1],times[j]-times[j-1]);
    const after=speed(v[i+1],v[i],times[i+1]-times[i]);
    return length(delta(after,before))/60;
  };
  let worst;
  for(let i=loop?0:1;i<n-1;i++){
    const value=diff(points,i),ref=diff(reference,i);
    const score=value/Math.max(limit,ref*1.6);
    if(score>1&&(!worst||score>worst.score))worst={i,value,ref,score};
  }
  return worst;
}
function bounds(samples,[ox,oy]){
  let l=Infinity,r=-Infinity,t=Infinity,b=-Infinity;
  for(const s of samples){
    const q=s.getBoundsRect();
    l=Math.min(l,ox+q.x);r=Math.max(r,ox+q.x+q.width);
    t=Math.min(t,oy-q.y-q.height);b=Math.max(b,oy-q.y);
  }
  return [l-2,t-2,r-l+4,b-t+4];
}
function state(s){
  return s.slots.map(slot=>({name:slot.data.name,attachment:slot.attachment?.name??null,
    visible:!!(slot.attachment&&slot.bone.active&&slot.color.a>0),layer:s.drawOrder.indexOf(slot)}));
}
function inspect(input,loop){
  const {pairs,times,axes,paths,report,anchors}=input;
  const samples=pairs.map(p=>p[1]),last=samples.length-1,h=anchors[1].h;
  const issues=[],switches=[],seam={bones:[],slots:[]};
  const states=samples.map(state);
  const same=(a,b)=>a.attachment===b.attachment&&a.visible===b.visible&&a.layer===b.layer;
  for(const [j,a] of states[0].entries()){
    const id=a.name,xy=i=>at(samples[i].slots[j].bone);
    for(let i=1;i<=last;i++){
      const before=states[i-1][j],after=states[i][j];
      if(same(before,after))continue;
      switches.push({id,i,before,after});
      if(before.visible&&!after.visible)issues.push({id,i,reason:'附件消失',xy:xy(i)});
    }
    if(!same(a,states[last][j])){
      seam.slots.push(id);
      if(loop)issues.push({id,i:0,reason:'循环换件或层序',xy:xy(0)});
    }
  }
  for(const a of axes){
    const source=report.mapping[a.id],parent=axes.find(k=>k.id===a.parent);
    const cur=samples.map(s=>s.findBone(a.name)),start=cur[0],end=cur[last];
    const gap=Math.max(...['a','b','c','d','worldX','worldY'].map(k=>Math.abs(start[k]-end[k])));
    if(gap>.0001){
      seam.bones.push({id:a.id,gap});
      if(loop)issues.push({id:a.id,i:0,reason:'循环姿势差',value:gap,xy:at(start)});
    }
    function angles(j,name,parentName){
      let prev=0;
      return pairs.map(p=>{
        const b=p[j].findBone(name),parent=parentName&&p[j].findBone(parentName);
        prev=unwrap(axis(b)-(parent?axis(parent):0),prev);return [prev];
      });
    }
    const change=jump(times,angles(1,a.name,parent?.name),source&&angles(0,source,report.mapping[a.parent]),12,loop);
    if(change)issues.push({...change,id:a.id,reason:change.i?'角速度突变':'循环角速度差',xy:at(cur[change.i])});
  }
  const tracks=paths.slice();
  for(const a of axes.filter(a=>/脚|足|foot|ankle/i.test(a.id)&&!tracks.some(p=>p.target===a.id))){
    const source=report.mapping[a.id];
    tracks.push({name:a.id,coords:pairs.map(([ref,s])=>[source?at(ref.findBone(source)).map(x=>x/anchors[0].h):[0,0],at(s.findBone(a.name)).map(x=>x/h)])});
  }
  for(const p of tracks){
    const points=p.coords.map(x=>x[1]),ref=p.coords.map(x=>x[0]);
    const change=jump(times,points,ref,.05,loop);
    if(change){
      const [x,y]=points[change.i];
      issues.push({...change,id:p.name,reason:change.i?'轨迹突变':'循环速度差',
        xy:p.target?[x*h+anchors[1].x,y*h+anchors[1].y]:[x*h,y*h]});
    }
  }
  return {issues,seam,switches};
}
module.exports={inspect,bounds,jump};
