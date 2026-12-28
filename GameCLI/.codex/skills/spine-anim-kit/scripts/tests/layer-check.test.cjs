const test=require('node:test');
const assert=require('node:assert/strict');
const {reorder}=require('../lib/binding.cjs');
const {checkLayers,mapSlots}=require('../lib/layer-check.cjs');
const {artContext}=require('../lib/project.cjs');
function rig(names){
  const slots=names.map((name,index)=>({data:{name,index},bone:{active:true,data:{name:'body'}},attachment:{},color:{a:1}}));
  return {slots,drawOrder:slots,findSlot:name=>slots.find(s=>s.data.name===name)};
}

test('正式槽顺序同步更改绑定行，保留握持关系',()=>{
  const names=['palm','skirt','staff','fingers'];
  const b={rig:{slots:names.map(name=>({name}))},rows:names.map((_,index)=>({index}))};
  const design={parts:[{id:'staff',grip:'hand',contact:{back:'palm',front:'fingers'}}]};
  const order=['palm','staff','fingers','skirt'];
  reorder(b,order,design);
  assert.deepEqual(b.rig.slots.map(s=>s.name),order);
  assert.deepEqual(b.rows.map(s=>s.index),[0,2,3,1]);
  assert.throws(()=>reorder(b,['staff','palm','fingers','skirt'],design));
  assert.throws(()=>reorder(b,['palm','staff','staff','skirt'],design));
  assert.equal(artContext({animations:{}},{}),artContext({animations:{},layers:{slots:order}},{}));
});

test('衣裙和身体允许对应同一参考槽，按实际换层与可见状态检查',()=>{
  const ref=rig(['weapon','chest']),hero=rig(['staff','skirt','body']);
  const reversed=rig(['skirt','body','staff']),hidden=rig(['skirt','body','staff']);
  hidden.slots[2].attachment=null;
  const mapped={staff:'weapon',skirt:'chest',body:'chest'};
  const pixels=()=> (a,b)=>b==='skirt'?{pixels:50,xy:[15,9]}:{pixels:0};
  const r=checkLayers([[ref,hero],[ref,reversed],[ref,hidden],[rig(['chest','weapon']),reversed]],mapped,pixels);
  assert.equal(r.differences.length,2);
  assert.equal(r.alerts.length,1);
  assert.equal(r.alerts[0].i,1);
  assert.equal(r.differences[0].frames,1);
  assert.equal(r.differences[0].front,'staff');
  assert.deepEqual(r.alerts[0].xy,[15,9]);
  assert.deepEqual(checkLayers([[ref,hero]],mapped).differences,[]);
});

test('挂在同骨的披肩不误判成躯干，允许显式映射和排除',()=>{
  const pair=[rig(['chest','armor']),rig(['body','cape'])];
  const ctx={layers:{},source:{model:{order:['body','cape']},trial:{axes:[{name:'a',id:'body',driver:'body'}]}},
    binding:{names:new Map([['a','body']]),rows:[{index:0},{index:1}]}};
  const map=()=>mapSlots(ctx,{mapping:{body:'torso'}},{parts:[{slot:'chest',drivers:['torso']}]},pair);
  assert.deepEqual(map(),{body:'chest'});
  ctx.layers.reference={cape:'armor',body:null};
  assert.deepEqual(map(),{cape:'armor'});
  ctx.layers.reference={cape:'missing'};
  assert.throws(map);
});
test('无参考披肩按自身层序复核，首帧就翻层也能定位，隐藏或无交叠不报',()=>{
  const hero=rig(['arm','cape']),ref=rig(['hand']);
  hero.drawOrder=[...hero.slots].reverse();
  const check=n=>checkLayers([[ref,hero]],{arm:'hand'},()=>()=>({pixels:n,xy:[1,2]}));
  assert.equal(check(0).alerts.length,0);
  assert.deepEqual(check(50).alerts.map(a=>[a.id,a.i,a.setup]),[['arm / cape',0,true]]);
  hero.slots[1].attachment=null;
  assert.equal(check(50).alerts.length,0);
});
