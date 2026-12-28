const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {raster}=require('./render.cjs');

// 以正式槽为单位。明确对应优先；仅在驱动骨唯一对应时补全，允许多个槽映射到同一参考槽。
function mapSlots(ctx,report,ref,pair){
  const explicit=ctx.layers?.reference??{},map={};
  assert(explicit&&typeof explicit==='object'&&!Array.isArray(explicit),'layers.reference 应为对象');
  for(const [name,target] of Object.entries(explicit))
    assert(pair[1].findSlot(name)&&(target===null||pair[0].findSlot(target)),'无效层序映射 '+name+' / '+target);
  for(const s of pair[1].slots){
    const name=s.data.name;
    if(Object.hasOwn(explicit,name)){if(explicit[name])map[name]=explicit[name];continue}
    if(!ctx.binding.rows[s.data.index])continue;
    const axis=ctx.source.trial.axes.find(a=>ctx.binding.names.get(a.name)===s.bone.data.name);
    const owner=ctx.source.model.order[ctx.binding.rows[s.data.index].index];
    if(!axis||axis.driver!==owner)continue;
    const bone=report.mapping[axis.id];
    if(!bone)continue;
    const parts=ref.parts.filter(p=>p.drivers.includes(bone));
    if(parts.length===1)map[name]=parts[0].slot;
  }
  return map;
}
function ranks(sk){
  return new Map(sk.drawOrder.flatMap((s,i)=>s.attachment&&s.bone.active&&s.color.a*(s.attachment.color?.a??1)>0?[[s.data.name,i]]:[]));
}
function masks(sk){
  const q=sk.getBoundsRect(),scale=Math.min(1,960/Math.max(q.width,q.height));
  const width=Math.ceil(q.width*scale)+4,height=Math.ceil(q.height*scale)+4;
  const camera={width,height,cx:q.x+q.width/2,cy:q.y+q.height/2,scale};
  // 从前向后一次统计每对槽实际露出的交叠。stamp 去掉同一张网格内部重复覆盖。
  const g=createCanvas(1,1).getContext('2d'),cache=new Map(),count=sk.drawOrder.length;
  const front=new Int32Array(width*height).fill(-1),stamp=new Int32Array(width*height).fill(-1);
  const area=new Uint32Array(count*count),sumX=new Float64Array(count*count),sumY=new Float64Array(count*count);
  let idx;
  const draw=raster(g,camera,false,k=>{
    if(stamp[k]===idx)return;
    stamp[k]=idx;
    if(front[k]<0){front[k]=idx;return}
    const pair=front[k]*count+idx;
    area[pair]++;sumX[pair]+=k%width+.5;sumY[pair]+=Math.floor(k/width)+.5;
  });
  for(idx=count-1;idx>=0;idx--){
    const s=sk.drawOrder[idx];
    if(!s.attachment||!s.bone.active||s.color.a<=0)continue;
    draw({color:sk.color,drawOrder:[s]});
    cache.set(s.data.name,idx);
  }
  return (a,b,top)=>{
    const pair=top*count+Math.min(cache.get(a),cache.get(b));
    const n=area[pair],x=sumX[pair],y=sumY[pair];
    if(!n)return {pixels:0};
    return {pixels:n,xy:[camera.cx+(x/n-width/2)/scale,camera.cy-(y/n-height/2)/scale]};
  };
}
function checkLayers(pairs,map,measure=masks){
  const conflicts=new Map();
  for(const [i,[ref,sk]] of pairs.entries()){
    const left=ranks(ref),right=ranks(sk);
    // 未映射或共用参考槽的部件仍需检查自身设置层序。仅比较当前实际可见的槽。
    const entries=sk.slots.filter(s=>right.has(s.data.name)).map(s=>[s.data.name,map[s.data.name],s.data.index]);
    let overlap;
    for(const [j,[a,ra,ia]] of entries.entries())for(const [b,rb,ib] of entries.slice(j+1)){
      const setup=ra===rb||!left.has(ra)||!left.has(rb);
      const expected=setup?ia>ib:left.get(ra)>left.get(rb),actual=right.get(a)>right.get(b);
      if(expected===actual)continue;
      overlap??=measure(sk);
      const front=actual?a:b,back=actual?b:a,key=JSON.stringify([front,back,setup]);
      const hit=overlap(front,back,right.get(front));
      let row=conflicts.get(key);
      if(!row){
        row={front,back,setup,...setup?{}:{referenceFront:map[back],referenceBack:map[front]},i,pixels:0,frames:0,overlapFrames:0};
        conflicts.set(key,row);
      }
      row.frames++;
      if(hit.pixels)row.overlapFrames++;
      if(hit.pixels>row.pixels)Object.assign(row,hit,{i});
    }
  }
  const differences=[...conflicts.values()].sort((a,b)=>b.pixels-a.pixels);
  const alerts=differences.filter(x=>x.pixels).map(x=>({id:x.front+' / '+x.back,i:x.i,xy:x.xy,
    value:x.pixels,setup:x.setup,reason:'层序反向：'+(x.setup?'设置姿势中 ':'参考中 ')+x.back+' 在前'}));
  return {map,differences,alerts};
}
module.exports={mapSlots,checkLayers};
