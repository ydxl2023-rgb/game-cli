const assert=require('node:assert/strict');
// 从 spine-animation/lib/author.cjs 提取写键与层序校验，沿用正式骨架。
function writer(rig){
    const {slots}=rig,attachments=rig.skins[0].attachments;
    const id=x=>{assert(typeof x==='string'&&x&&!Object.hasOwn(Object.prototype,x),'无效名字');return x};
    const hasBone=name=>rig.bones.some(b=>b.name===id(name));
    const a={bones:Object.create(null),slots:Object.create(null)};
    function key(target,track,time,value,curve){
      assert(Number.isFinite(time)&&time>=0,'Invalid key time')
      const swap=track==='attachment'
      const fields={rotate:['value'],translate:['x','y'],scale:['x','y'],shear:['x','y']}[track]
      if(swap) assert(attachments[id(target)]&&(value===null||attachments[target][id(value)]),'Unknown slot attachment')
      else assert(hasBone(target)&&Array.isArray(fields),'Unknown bone or transform')
      const entry={time}
      if(swap) entry.name=value
      else for(const f of fields){
        entry[f]=f==='value'?value:value[f]
        assert(Number.isFinite(entry[f]),'Invalid '+track+' value')
      }
      if(curve!=null){
        assert(!swap&&(curve==='stepped'||(Array.isArray(curve)&&curve.length===4*fields.length&&curve.every(Number.isFinite))),'Invalid curve')
        entry.curve=structuredClone(curve)
      }
      const keys=(((swap?a.slots:a.bones)[target]??={})[track]??=[])
      const prev=keys.at(-1)
      if(prev){
        assert(time>prev.time,'Keys must increase on each track')
        if(Array.isArray(prev.curve)) for(let i=0;i<prev.curve.length;i+=4){
          const x=prev.curve[i],y=prev.curve[i+2]
          assert(prev.time<=x&&x<=y&&y<=time,'Curve time outside segment')
        }
      }
      keys.push(entry)
    }
    // Slots in setup order, offsets relative to that order. An empty key resets it.
    function order(time,moves={}){
      const keys=a.drawOrder??=[]
      assert(Number.isFinite(time)&&time>=0&&(!keys.length||keys.at(-1).time<time),'Invalid draw order time')
      const offsets=[],used=new Set()
      for(const [i,{name}] of slots.entries()){
        if(!Object.hasOwn(moves,name)) continue
        const offset=moves[name],to=i+offset
        assert(Number.isInteger(offset)&&to>=0&&to<slots.length&&!used.has(to),'Invalid slot destination: '+name)
        used.add(to)
        offsets.push({slot:name,offset})
      }
      assert(offsets.length===Object.keys(moves).length,'Unknown draw order slot')
      keys.push(offsets.length?{time,offsets}:{time})
    }
    return {key,order,data:a}
}
module.exports={writer};
