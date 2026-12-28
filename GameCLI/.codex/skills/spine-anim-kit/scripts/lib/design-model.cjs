const assert = require('node:assert/strict');

const text = s => typeof s === 'string' && s.trim().length && s === s.trim();
const record = x => x && typeof x === 'object' && !Array.isArray(x);
const list = x => Array.isArray(x) && x.length > 0 && x.every(text) && new Set(x).size === x.length;
function point(p,w,h,name) {
  assert(Array.isArray(p) && p.length===2 && p.every(Number.isFinite) &&
    p[0]>=0 && p[0]<w && p[1]>=0 && p[1]<h,'坐标无效或越界 '+name);
}
function measure([x,y],[u,v]) {
  const dx=u-x,dy=v-y;
  assert(dx || dy,'骨段或测量线两端重合');
  return {length:Math.hypot(dx,dy),angle:Math.atan2(dy,dx)*180/Math.PI};
}

function validate(plan,w,h) {
  const {joints,segments,parts}=plan;
  assert(record(joints) && record(segments) && Object.keys(segments).length,'需要关节点和骨段表');
  assert(Array.isArray(parts) && parts.length,'需要从后到前的零件清单');
  for (const [id,j] of Object.entries(joints)) {
    assert(text(id) && ['visible','estimated'].includes(j?.source),'关节点需要可见或推断依据 '+id);
    point(j.position,w,h,id);
  }
  const used=new Set(), drivers=new Set(), owners=new Map(), ids=new Set();
  let roots=0;
  for (const [id,s] of Object.entries(segments)) {
    assert(text(id) && record(s),'骨段名称或定义无效');
    for (const key of [s.start,s.end]) {
      assert(text(key) && Object.hasOwn(joints,key),'骨段引用未知关节 '+id);
      used.add(key);
    }
    measure(joints[s.start].position,joints[s.end].position);
    if (s.parent===null) {
      roots++;
      assert(s.link===undefined,'根段不设连接方式');
    } else {
      assert(text(s.parent) && Object.hasOwn(segments,s.parent),'父段不存在 '+id);
      const parent=segments[s.parent];
      if (s.link==='mount') {
        assert(text(s.reason),'挂接须说明位置依据 '+id);
      } else {
        assert((s.link===undefined || s.link==='chain') && parent.end===s.start,
          '连续骨段必须共享父段终点 '+id);
      }
    }
  }
  for (const id of Object.keys(segments)) {
    const seen=new Set();
    for (let k=id;k!==null;k=segments[k].parent) {
      assert(!seen.has(k),'骨段循环 '+k);
      seen.add(k);
    }
  }
  assert(roots===1,'骨段须有唯一根段');
  for (const j of Object.keys(joints)) assert(used.has(j),'未使用关节 '+j);
  function register(id) {
    assert(text(id)&&!ids.has(id),'零件或替换件编号缺失或重复 '+id);
    ids.add(id);
  }
  for (const p of parts) {
    assert(record(p),'零件格式错误');
    register(p.id);
    assert([p.name,p.category,p.motion,p.hidden].every(text),'缺名称、类别、运动或隐藏面说明 '+p.id);
    assert(list(p.owns),'归属清单为空或重复 '+p.id);
    for (const feature of p.owns) {
      assert(!owners.has(feature),'结构重复归属 '+feature+' / '+owners.get(feature)+' / '+p.id);
      owners.set(feature,p.id);
    }
    assert(list(p.segments),'缺驱动段或重复 '+p.id);
    for (const id of p.segments) {
      assert(Object.hasOwn(segments,id),'未知驱动段 '+id);
      drivers.add(id);
    }
    assert(Array.isArray(p.region) && p.region.length>=3,'需要设计区域多边形 '+p.id);
    p.region.forEach(q=>point(q,w,h,p.id));
    const area=p.region.reduce((sum,[x,y],i)=>{
      const [u,v]=p.region[(i+1)%p.region.length];
      return sum+x*v-u*y;
    },0);
    assert(area,'设计区域面积为零 '+p.id);
    if (p.label!==undefined) point(p.label,w,h,p.id);
    if (p.grip!==undefined) {
      assert(text(p.grip) && p.segments.some(id=>{
        const s=segments[id];
        return s.start===p.grip && s.parent!==null && segments[s.parent].end===p.grip;
      }),'道具须与持物手共享握持点 '+p.id);
    }
    if (p.variants!==undefined) {
      assert(Array.isArray(p.variants),'替换件须为数组');
      for (const v of p.variants) {
        register(v?.id);
        assert(text(v.when)&&text(v.change),'替换件缺触发条件或绘制说明 '+v.id);
      }
    }
  }
  for (const id of Object.keys(segments)) assert(drivers.has(id),'没有关联零件的骨段 '+id);
  if (plan.orders!==undefined) {
    assert(Array.isArray(plan.orders),'换层方案须为数组');
    for (const o of plan.orders) {
      assert(text(o?.when) && list(o.order) && o.order.length===parts.length &&
        parts.every(p=>o.order.includes(p.id)),'换层必须包含全部常态零件且不重复');
    }
  }
  const layers=[parts.map(p=>p.id),...(plan.orders??[]).map(o=>o.order)];
  for (const p of parts) {
    if (p.contact===undefined) continue;
    const {back,front}=p.contact??{};
    assert(p.grip && text(back) && text(front),'握持层需指定握点、掌底和前指 '+p.id);
    const hands=parts.filter(q=>q.id===back || q.id===front);
    assert(hands.length===2 && p.segments.some(s=>segments[s].start===p.grip &&
      hands.every(q=>q.segments.includes(segments[s].parent))),
      '前后握持件需跟随同一持物手 '+p.id);
    for (const order of layers) {
      assert(order.indexOf(back)<order.indexOf(p.id) && order.indexOf(p.id)<order.indexOf(front),
        '握持层序应为掌底、道具、前指 '+p.id);
    }
  }
}
module.exports={point,measure,validate};
