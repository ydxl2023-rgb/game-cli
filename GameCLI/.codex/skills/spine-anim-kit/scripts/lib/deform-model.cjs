const assert=require('node:assert/strict');
const {project}=require('./assembly-fit.cjs');
const {inverse}=require('./assembly-model.cjs');
const rad=Math.PI/180;
const clamp=x=>Math.min(1,Math.max(0,x));

// 以关节两侧骨轴的角平分线为过渡方向。外缘增宽过渡带，降低弯折时的压缩。
function blend(a,b,[x,y]){
  const angle=a.theta*rad+Math.atan2(Math.sin((b.theta-a.theta)*rad),Math.cos((b.theta-a.theta)*rad))/2;
  const dx=x-b.start[0],dy=y-b.start[1],c=Math.cos(angle),s=Math.sin(angle);
  const span=Math.hypot(1.15*Math.min(a.length,b.length),2.75*(dy*c-dx*s));
  const t=clamp(.5+(dx*c+dy*s)/span);
  const z=Math.min(t,1-t),v=(z<.25?2*z*z:z-.125)/.75;
  return t<.5?v:1-v;
}

// 沿用原网格的外圈优先顺序和 Spine 加权顶点格式，在每个屈折带增加采样行或列。
function grid(part,chain){
  const [width,height]=part.size,vertices=[],uvs=[],triangles=[];
  const steps=(length,other)=>Array.from({length:1+Math.max(5,Math.ceil(10*length/Math.max(length,other)))},
    (_,i)=>i);
  const xs=steps(width,height),ys=steps(height,width);
  for(const list of [xs,ys])for(let i=0;i<list.length;i++)list[i]/=list.length-1;
  for(const a of chain.slice(1)){
    const [x,y]=inverse(part.pose,part.size,a.start);
    const vertical=Math.abs(Math.sin((a.theta-part.pose[3])*rad))>.707;
    const list=vertical?ys:xs;
    for(const offset of [-.32,-.16,0,.16,.32]){
      const q=((vertical?y:x)+offset*a.length/part.pose[2])/(vertical?height:width);
      if(q>0&&q<1&&list.every(v=>Math.abs(v-q)>.027))list.push(q);
    }
    list.sort((a,b)=>a-b);
  }
  const n=xs.length-1,m=ys.length-1,index=[];
  function add(i,j){
    const u=xs[i],v=ys[j],p=project(part.pose,part.size,[u*width,v*height]);
    index[j*(n+1)+i]=uvs.length/2;uvs.push(u,v);
    let rest=1;
    const weights=[];
    for(const [k,a] of chain.entries()){
      const next=k===chain.length-1?0:Math.min(rest,blend(a,chain[k+1],p));
      if(rest>next){
        const dx=p[0]-a.start[0],dy=p[1]-a.start[1],c=Math.cos(a.theta*rad),s=Math.sin(a.theta*rad);
        weights.push(a.index,dx*c+dy*s,dx*s-dy*c,rest-next);
      }
      rest=next;
    }
    vertices.push(weights.length/4,...weights);
  }
  for(let i=0;i<n;i++)add(i,0);
  for(let j=0;j<m;j++)add(n,j);
  for(let i=n;i>0;i--)add(i,m);
  for(let j=m;j>0;j--)add(0,j);
  const hull=uvs.length/2;
  for(let j=1;j<m;j++)for(let i=1;i<n;i++)add(i,j);
  for(let j=0;j<m;j++)for(let i=0;i<n;i++){
    const a=j*(n+1)+i,b=a+n+1;
    triangles.push(index[a],index[b],index[b+1],index[a],index[b+1],index[a+1]);
  }
  return {type:'mesh',width,height,hull,uvs,triangles,vertices};
}

function weights(mesh,count){
  const out=[],v=mesh.vertices;
  let i=0;
  while(i<v.length){
    const n=v[i++],row=[];
    assert(Number.isInteger(n)&&n>0&&n<=count,'权重数量无效');
    let sum=0;
    for(let j=0;j<n;j++){
      const b=v[i++],x=v[i++],y=v[i++],w=v[i++];
      assert(Number.isInteger(b)&&b>=0&&b<count&&[x,y,w].every(Number.isFinite)&&w>0&&w<=1,'权重或骨索引无效');
      row.push([b,w]);sum+=w;
    }
    assert(Math.abs(sum-1)<1e-6,'权重未归一化');
    out.push(row);
  }
  assert(out.length*2===mesh.uvs.length,'权重与 UV 数量不符');
  return out;
}

function compile({source:{trial,model},binding,design},options={}){
  assert(options&&Object.keys(options).every(k=>['rigid','lock'].includes(k)),'只支持 rigid 和 lock');
  const {rigid=[],lock=[]}=options;
  const rig=structuredClone(binding.rig),skin=rig.skins[0].attachments;
  const axes=trial.axes.map(a=>({...a,index:rig.bones.findIndex(b=>b.name===binding.names.get(a.name))}));
  const byId=new Map(axes.map(a=>[a.id,a])),plans=new Map(),activated=[];
  const parts=new Map(model.parts.map(p=>[p.id,p]));
  assert(Array.isArray(rigid)&&rigid.every(id=>model.order.includes(id))&&Array.isArray(lock),'未知刚性附件或锁定格式错误');
  const soft=new Set(design.parts.filter(p=>!rigid.includes(p.id)&&!p.grip&&
    !/刚性|硬质|盔甲|铠甲|武器|道具/.test(p.category+p.motion+p.name)&&
    /服装|布料|袖|裙|披风|飘带|围巾|cloth|fabric|sleeve|skirt|cape/i.test(p.name+p.category+p.motion)).map(p=>p.id));
  for(const id of soft){
    const chain=axes.filter(a=>a.driver===id);
    if(chain.length>1&&chain.slice(1).every((a,i)=>a.parent===chain[i].id&&a.link!=='mount')){
      plans.set(id,chain);
      for(const a of chain.slice(1)){
        const name=binding.names.get(a.name),track=rig.animations.bind_check.bones[name].rotate;
        const motion=design.parts.find(p=>p.id===id).motion??'';
        if(a===chain.at(-1)&&/(裙脚|裙摆|下摆)(保持)?贴地/.test(motion)&&!lock.includes(a.id)){
          // 下摆跟随横移，按 root 保持初始高度与方向，弯曲由中段过渡带吸收。
          (rig.transform??=[]).push({name:'hem_'+name,bones:[name],target:'root',order:lock.length+rig.transform.length,
            rotation:-a.theta,y:binding.origin[1]-a.start[1],mixRotate:1,mixX:0,mixY:1,mixScaleX:0,mixScaleY:0,mixShearY:0});
          activated.push(a.id);
          continue;
        }
        if(track.some(k=>k.value))continue;
        for(const key of track)key.value=+(-12*Math.sin(Math.PI*key.time)).toFixed(6);
        activated.push(a.id);
      }
    }
  }
  for(const a of axes){
    const parent=byId.get(a.parent);
    if(!parent||a.link==='mount'||a.driver===parent.driver||!soft.has(a.driver)||!soft.has(parent.driver))continue;
    if(!plans.has(a.driver)&&!plans.has(parent.driver)){
      plans.set(parent.driver,[parent,a]);plans.set(a.driver,[parent,a]);
    }
  }
  const cache=new Map(),meshes=[];
  for(const [i,{index,side}] of binding.rows.entries()){
    if(binding.rows[i].extra)continue;
    const id=model.order[index],chain=plans.get(id);
    if(!chain)continue;
    const slot=rig.slots[i].name;
    for(const key of Object.keys(skin[slot])){
      const part=parts.get(side?key.slice(0,-side.length):key);
      if(!part)continue;
      if(!cache.has(part.id))cache.set(part.id,grid(part,chain));
      const mesh=structuredClone(cache.get(part.id));
      weights(mesh,rig.bones.length);
      skin[slot][key]=mesh;
      meshes.push({slot,key,source:part.id,bones:chain.map(a=>a.id)});
    }
  }
  // 仅显式要求的两骨接触链才挂 root 空间目标，取设置姿势末端，保持原有弯曲方向。
  const used=new Set();
  for(const id of lock){
    const tip=byId.get(id),base=byId.get(tip?.parent);
    assert(base&&tip.link!=='mount'&&base.end===model.bones[id].start&&!used.has(id)&&!used.has(base.id),'需要独立连续的两骨链 '+id);
    used.add(id);used.add(base.id);
    const [x,y]=model.joints[tip.end],target='lock_'+id;
    assert(!rig.bones.some(b=>b.name===target),'锁定目标重名');
    rig.bones.push({name:target,parent:'root',x:x-binding.origin[0],y:binding.origin[1]-y});
    (rig.ik??=[]).push({name:target,target,bones:[base,tip].map(a=>binding.names.get(a.name)),
      order:rig.ik.length,bendPositive:Math.sin((base.theta-tip.theta)*rad)>=0,mix:1});
  }
  return {rig,meshes,activated,lock};
}
module.exports={compile,grid,weights};
