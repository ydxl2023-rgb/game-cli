const assert=require('node:assert/strict');
const {writer}=require('./motion-writer.cjs');
const {unwrap}=require('./action-data.cjs');
const round=x=>Math.round(x*1e6)/1e6;
function merge(base,patch){
  if(!patch||typeof patch!=='object'||Array.isArray(patch))return patch;
  const out={...base};
  for(const [k,v] of Object.entries(patch)){
    assert(!Object.hasOwn(Object.prototype,k),'无效字段');
    if(v===null)delete out[k];else out[k]=merge(out[k],v);
  }
  return out;
}
// 只对依次写入的采样角展开，显式轨道仍可表达整圈旋转。
function key(bones,id,type,t,...values){
  assert(id&&!Object.hasOwn(Object.prototype,id)&&['rotate','translate','scale','shear'].includes(type),'无效轨道');
  const rotate=type==='rotate';
  assert(values.length===(rotate?1:2)&&[t,...values].every(Number.isFinite)&&t>=0,'无效采样键');
  const list=((bones[id]??={})[type]??=[]),last=list.at(-1);
  assert(!last||t>last[0],'写键时间须递增');
  if(rotate&&last)values[0]=unwrap(values[0],last[1]);
  list.push([t,...values]);
}
// 非均匀时间步长的单调三次插值。换向处切线归零，连续摆动保留中间速度。
function flow(rows,i,size){
  const a=rows[i],b=rows[i+1];
  assert(b,'末键不能设置流畅曲线');
  const dt=(b[0]-a[0])/3;
  function tangent(n,k){
    const p=rows[n-1],q=rows[n],r=rows[n+1];
    if(!p||!r)return 0;
    const l=q[0]-p[0],h=r[0]-q[0],u=(q[k]-p[k])/l,v=(r[k]-q[k])/h;
    if(u*v<=0)return 0;
    return 3*(l+h)/((l+2*h)/u+(2*l+h)/v);
  }
  return a.slice(1,1+size).flatMap((x,j)=>[a[0]+dt,x+dt*tangent(i,j+1),b[0]-dt,b[j+1]-dt*tangent(i+1,j+1)]);
}
function build(rig,axes,config,duration){
  const w=writer(rig),ids=new Map(axes.map(a=>[a.id,a.name]));
  for(const b of rig.bones)if(b.name==="root"||(!axes.some(a=>a.name===b.name)&&rig.slots.some(s=>s.bone===b.name&&!s.attachment)))ids.set(b.name,b.name);
  const allowed=(o,fields)=>assert(o&&typeof o==='object'&&!Array.isArray(o)&&Object.keys(o).every(k=>fields.includes(k)),'未知或无效制作字段 '+Object.keys(o??{}));
  allowed(config,['bones','slots','colors','order','notes']);
  allowed(config.bones,[...ids.keys()]);
  const locked=new Set([...(rig.ik??[]).filter(k=>k.mix===1),...(rig.transform??[]).filter(k=>k.mixRotate===1)].flatMap(k=>k.bones));
  function time(t){
    assert(Number.isFinite(t)&&t>=0&&t<=duration+.000001,'关键帧超出动作时间 '+t);
    return Math.abs(t-duration)<1e-6?duration:t;
  }
  for(const [id,name] of ids){
    const opt=config.bones[id]??{}, {gain=1,offset=0,delay=0}=opt;
    allowed(opt,['gain','offset','delay','rotate','translate','scale','shear','edits']);
    assert([gain,offset,delay].every(Number.isFinite),'无效调整 '+id);
    for(const type of ['rotate','translate','scale','shear']){
      const rot=type==='rotate',size=rot?1:2;
      let list=opt[type]??[];
      assert(Array.isArray(list),'轨道应为数组');
      list=list.map((row,index)=>{
        assert(Array.isArray(row)&&row.length>=size+1&&row.length<=size+2,'关键帧格式错误 '+id);
        const [t,...v]=row,curve=v[size];
        const adjust=x=>rot?x*gain+offset:x;
        const shift=x=>x===0||Math.abs(x-duration)<1e-6?x:x+delay;
        assert([t,...v.slice(0,size)].every(Number.isFinite),'无效键 '+id);
        const a=time(shift(t)),end=list[index+1]?.[0];
        function handle(x){
          assert(Number.isFinite(x)&&x>=t&&x<=end,"曲线控制时间越界 "+id);
          if(!delay)return time(x);
          return time(a+(x-t)*(shift(end)-a)/(end-t));
        }
        return [a,...v.slice(0,size).map(x=>round(adjust(x))),Array.isArray(curve)?curve.map((x,j)=>j%2?round(adjust(x)):handle(x)):curve];
      });
      if(rot&&opt.edits){
        assert(typeof opt.edits==="object"&&!Array.isArray(opt.edits),"edits 应为秒数到角度的映射");
        for(const [s,v] of Object.entries(opt.edits)){
          const t=time(Number(s)),i=list.findIndex(k=>Math.abs(k[0]-t)<1e-6);
          assert(s.trim()&&Number.isFinite(v),'edits 需要秒数和角度');
          if(i>=0){
            const d=v-list[i][1];list[i][1]=v;
            if(Array.isArray(list[i][2]))list[i][2][1]+=d;
            if(Array.isArray(list[i-1]?.[2]))list[i-1][2][3]+=d;
          }else{
            const j=list.findLastIndex(k=>k[0]<t);
            if(j>=0&&Array.isArray(list[j][2]))list[j][2]=undefined;
            list.splice(j+1,0,[t,v]);
          }
        }
      }
      if(rot&&locked.has(name)){assert(!opt.rotate&&!opt.edits,'骨骼已由约束驱动 '+id);continue}
      for(const [i,row] of list.entries()){
        const [t,x,y]=row,next=list[i+1];let curve=row[size+1];
        if(curve==='flow')curve=flow(list,i,size);
        if(curve==='smooth'){
          assert(next,'末键不能设置缓动');
          const step=(next[0]-t)/3;
          curve=row.slice(1,size+1).flatMap((v,j)=>[t+step,v,next[0]-step,next[j+1]]);
        }
        w.key(name,type,t,rot?x:{x,y},curve);
      }
    }
  }
  for(const [slot,list] of Object.entries(config.slots))for(const [t,name] of list)w.key(slot,'attachment',time(t),name);
  for(const [slot,keys] of Object.entries(config.colors??{})){
    assert(rig.slots.some(s=>s.name===slot)&&Array.isArray(keys)&&keys.length,'检查颜色轨 '+slot);
    let last=-1;
    (w.data.slots[slot]??={}).rgba=keys.map(([t,color])=>{
      const sec=time(t);
      assert(sec>last&&typeof color==='string'&&/^[0-9a-f]{8}$/i.test(color),'检查 RGBA 键 '+slot);
      last=sec;
      return {time:sec,color};
    });
  }
  for(const [t,moves] of config.order)w.order(time(t),moves);
  return w.data;
}
module.exports={merge,build,key};
