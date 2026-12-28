const {mapSlots}=require('./layer-check.cjs');
const {writer}=require('./motion-writer.cjs');

// 以设置姿势为基准，只迁移发生变化的相对层序，保留角色自身的拆件结构。
function place(order,block,anchor,after){
  const rest=order.filter(n=>!block.includes(n)),index=rest.indexOf(anchor);
  if(index<0)return order;
  rest.splice(index+Number(after),0,...block);
  return rest;
}
function solve({slots,map,base,rank,shared,grips,parents,visible=rank}){
  const byName=new Map(shared.map(s=>[s.name,s]));
  const bones=new Map(slots.map(s=>[s.name,s.bone]));
  let order=slots.map(s=>s.name);
  const warnings=[],handled=new Set();
  const move=(block,ref)=>{
    const crossed=order.filter(n=>!block.includes(n)&&rank.has(map[n])&&base.has(map[n])&&
      (base.get(ref)>base.get(map[n]))!==(rank.get(ref)>rank.get(map[n])));
    const below=crossed.filter(n=>rank.get(map[n])<rank.get(ref)),above=crossed.filter(n=>rank.get(map[n])>rank.get(ref));
    if(below.length&&above.length){warnings.push(ref);return}
    if(!crossed.length)return;
    let anchor=below.at(-1)??above[0];
    const root=bones.get(anchor);
    // 不把手或工具插入连续的脸、五官与发片之间。
    for(let i=order.indexOf(anchor)+1;below.length&&i<order.length;i++){
      const n=order[i];
      if(block.includes(n))break;
      // 隐藏公共件占用槽位，但不会截断同一骨骼分支上的连续可见部件。
      const item=byName.get(n);
      if(item&&!visible.has(item.slot))continue;
      if(item)break;
      let bone=bones.get(n);
      while(bone&&bone!==root)bone=parents.get(bone);
      if(!bone)break;
      anchor=n;
    }
    order=place(order,block,anchor,!!below.length);
  };
  for(const g of grips)if(rank.has(map[g.id])&&base.has(map[g.id]))move(g.block,map[g.id]);
  for(const item of shared){
    if(handled.has(item.name)||!rank.has(item.slot))continue;
    const hand=slots.find(s=>s.bone===item.bone&&map[s.name]&&rank.has(map[s.name])&&
      slots.some(t=>t.bone!==s.bone&&map[t.name]===map[s.name]&&parents.get(s.bone)===t.bone));
    if(!hand)continue;
    const ref=map[hand.name],limb=slots.filter(s=>map[s.name]===ref);
    const tools=shared.filter(s=>s.bone===item.bone&&rank.has(s.slot)).sort((a,b)=>rank.get(a.slot)-rank.get(b.slot));
    const names=tools.map(s=>s.name);
    names.forEach(n=>handled.add(n));
    // 共用一个参考槽的肢体保留袖口和握点。肩部父骨上的覆盖件紧跟根段。
    const cover=slots.filter(s=>!map[s.name]&&!shared.some(t=>t.name===s.name)&&
      s.bone===parents.get(limb[0].bone)&&order.indexOf(s.name)>order.indexOf(limb[0].name));
    const block=limb.map(s=>s.name);
    block.splice(1,0,...cover.map(s=>s.name));
    block.splice(block.indexOf(hand.name),0,...names);
    if(base.has(ref))move(block,ref);
    order=place(order,names,hand.name,false);
  }
  // 无握持约束的复用件按实际参考层序插入；显式挂点优先。
  for(const item of shared.filter(s=>rank.has(s.slot)).sort((a,b)=>rank.get(a.slot)-rank.get(b.slot))){
    if(item.before||handled.has(item.name))continue;
    const higher=order.find(n=>rank.has(map[n])&&rank.get(map[n])>rank.get(item.slot));
    if(higher)order=place(order,[item.name],higher,false);
    else order=order.filter(n=>n!==item.name).concat(item.name);
  }
  return {order,warnings};
}
function apply(x,rig,plan,mapping,animation,frames,poses){
  const {slots}=rig,setup=slots.map(s=>s.name),shared=(plan.shared??[]).map(s=>({...s,name:'shared_'+s.slot}));
  const map=mapSlots(x.ctx,{mapping},x.ref,x.bases);
  const parents=new Map(rig.bones.map(b=>[b.name,b.parent]));
  const grips=x.ctx.design.parts.filter(p=>p.grip&&p.contact).map(p=>({
    id:p.id,block:setup.filter(n=>[p.contact.back,p.id,p.contact.front].includes(n))}));
  const ranks=sk=>new Map(sk.drawOrder.flatMap((s,i)=>s.attachment&&s.bone.active?[[s.data.name,i]]:[]));
  const base=new Map(x.bases[0].drawOrder.map((s,i)=>[s.data.name,i]));
  const w=writer(rig),warnings=new Set();
  let last=setup,previous;
  for(const [i,sk] of poses.entries()){
    const rank=ranks(sk);
    const visible=new Set(shared.filter(({slot})=>{
      const s=sk.findSlot(slot);
      return rank.has(slot)&&s.color.a*(s.attachment.color?.a??1)>0;
    }).map(s=>s.slot));
    const key=JSON.stringify([[...rank],[...visible]]);
    if(previous===key)continue;
    previous=key;
    const result=solve({slots,map,base,rank,shared,grips,parents,visible});
    for(const n of result.warnings)warnings.add(n);
    if(result.order.every((n,j)=>n===last[j]))continue;
    last=result.order;
    const moves=Object.fromEntries(setup.flatMap((n,j)=>last[j]===n?[]:[[n,last.indexOf(n)-j]]));
    w.order(frames[i].time,moves);
  }
  if(w.data.drawOrder)animation.drawOrder=w.data.drawOrder;
  return {keys:animation.drawOrder?.length??0,conflicts:[...warnings]};
}
module.exports={solve,apply};
