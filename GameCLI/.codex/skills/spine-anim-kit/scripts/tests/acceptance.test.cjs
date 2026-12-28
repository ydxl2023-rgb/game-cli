const test=require('node:test');
const assert=require('node:assert/strict');
const {clip,defaults,sample}=require('../lib/test-motion.cjs');
const {classify}=require('../lib/test-visibility.cjs');
const {sp}=require('../lib/runtime42.cjs');

function fixture(){
  const axes=[{name:'b0',id:'躯干',peak:5},{name:'b1',id:'上臂',parent:'躯干',peak:26},{name:'b2',id:'前臂',parent:'上臂',peak:-38}];
  const names=new Map(axes.map(a=>[a.name,a.id]));
  const rig={skeleton:{spine:'4.2.121'},bones:[{name:'root'},...axes.map(a=>({name:a.id,parent:a.parent??'root',x:15,length:15}))],
    animations:{bind_check:{slots:{}}}};
  return {axes,names,rig};
}

test('11 组合姿势指定角度、未指定项回零、切换轨保留且不改正式动画',()=>{
  const {axes,names,rig}=fixture();
  rig.animations.bind_check.slots.eye={attachment:[{time:0,name:'open'},{time:1.8,name:'blink'},{time:2,name:'open'}]};
  const original=structuredClone(rig);
  const seq=clip(rig,axes,names,[{name:'举',frame:9,angles:{上臂:-43,前臂:17}},{name:'收',frame:35,angles:{前臂:25}}]);
  assert.equal(seq.bones.上臂.rotate[9].value,43);
  assert.equal(seq.bones.前臂.rotate[35].value,-25);
  assert.ok([0,35,59,60].every(n=>seq.bones.上臂.rotate[n].value===0));
  assert.deepEqual(seq.slots,rig.animations.bind_check.slots);
  assert.deepEqual(rig,original);
});
test('11 不重复驱动约束、不接受乱序或无效动作',()=>{
  const {axes,names,rig}=fixture();
  rig.ik=[{bones:['前臂'],mix:1}];
  const poses=defaults(axes,names,rig);
  assert.ok(poses.every(p=>!Object.hasOwn(p.angles,'前臂')));
  const run=p=>clip(rig,axes,names,p);
  assert.throws(()=>run([...poses].reverse()),/递增/);
  for(const angles of [{前臂:1},{不存在:1},{躯干:181},{上臂:0}]){
    assert.throws(()=>run([{name:'触发',frame:23,angles}]));
  }
});
test('11 实际相对角排除父骨转角并能回到设置姿势',()=>{
  const {axes,names,rig}=fixture();
  rig.slots=[{name:'slot',bone:'前臂',attachment:'tile'}];
  rig.skins=[{name:'default',attachments:{slot:{tile:{type:'region',width:20,height:30}}}}];
  const atlas=new sp.TextureAtlas('a.png\nsize: 24,34\ntile\n  bounds: 2,2,20,30\n');
  atlas.pages[0].setTexture(new sp.CanvasTexture({width:24,height:34}));
  const ctx={source:{trial:{axes,fps:30}},binding:{origin:[5,60],names}};
  const {samples,extrema,box}=sample(ctx,{rig},{atlas},[{name:'转身',frame:18,angles:{躯干:33,上臂:27}}]);
  assert.equal(samples.length,60);assert.ok(box[2]>20);
  assert.ok(Math.abs(extrema.上臂.max-27)<.001);
  assert.ok(Math.abs(extrema.前臂.max)<.001);
});
test('11 识别持物与非相邻遮挡，排除原有遮挡和换件',()=>{
  function view(n,image='a'){
    return [{id:'a',image,visible:100-n,total:100,by:new Map([[1,{count:n,x:4*n,y:5*n}]])},
      {id:'b',image:'b',visible:100,total:100,by:new Map()}];
  }
  const scan=(h,held=false,adj=false)=>classify(h,new Set(held?['a']:[]),()=>adj,(x,y)=>[x,y]).review;
  assert.deepEqual(scan([view(60),view(60)]),[]);
  assert.deepEqual(scan([view(0),view(40,'alt')]),[]);
  assert.deepEqual(scan([view(0),view(16)],false,true),[]);
  assert.equal(scan([view(0),view(16)])[0].reason,'非相邻遮挡');
  assert.equal(scan([view(0),view(38)])[0].reason,'可见占比骤降');
  const [r]=scan([view(0),view(13),view(14),view(0)],true);
  assert.equal(r.reason,'持物交叉');assert.deepEqual(r.neighbors,[1,2,3]);assert.deepEqual(r.xy,[4,5]);
});
