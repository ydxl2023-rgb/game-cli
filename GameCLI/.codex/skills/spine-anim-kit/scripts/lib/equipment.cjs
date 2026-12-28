const assert=require('node:assert/strict');
const {loadImage}=require('@napi-rs/canvas');

// 可选动作专用附件。沿用宿主槽或新增默认隐藏的子槽，原绑定不受默认换件影响。
async function attach(binding,items=[],file){
  const {rig,tiles,rows}=binding;
  assert(Array.isArray(items),'equipment 应为数组');
  for(const {slot,name,pivot,child,angle=0} of items){
    const idx=rig.slots.findIndex(s=>s.name===slot);
    assert(idx>=0&&typeof name==='string'&&/^[\p{L}\p{N}_-]+$/u.test(name)&&!tiles.has(name)&&!Object.hasOwn(Object.prototype,name),'无效或重复的换件 '+name);
    const img=await loadImage(file('equipment/'+name+'.png'));
    assert(Array.isArray(pivot)&&pivot.length===2&&pivot.every(Number.isFinite)&&Number.isFinite(angle),'需要 PNG 内局部轴心 '+name);
    let target=slot;
    if(child){
      assert(!rig.bones.some(b=>b.name===name)&&!rig.slots.some(s=>s.name===name)&&Array.isArray(child)&&child.length===2&&child.every(Number.isFinite),'无效子附件 '+name);
      target=name;
      rig.bones.push({name,parent:rig.slots[idx].bone,x:child[0],y:child[1],length:img.width});
      rig.slots.splice(idx,0,{name,bone:name});
      rows.splice(idx,0,{...rows[idx],extra:true});
      rig.skins[0].attachments[name]={};
    }
    const x=img.width/2-pivot[0],y=pivot[1]-img.height/2,r=angle*Math.PI/180;
    rig.skins[0].attachments[target][name]={type:'region',x:x*Math.cos(r)-y*Math.sin(r),y:x*Math.sin(r)+y*Math.cos(r),rotation:angle,width:img.width,height:img.height};
    tiles.set(name,img);
  }
}
module.exports={attach};
