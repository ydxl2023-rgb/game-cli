const test=require('node:test');
const assert=require('node:assert/strict');
const {mount,vertices}=require('../lib/shared.cjs');
const {sp}=require('../lib/runtime42.cjs');
const {pose}=require('../lib/render.cjs');
const {difference}=require('../lib/delivery-check.cjs');
const {extremes,pointPath}=require('../lib/suite-check.cjs');
const {build}=require('../lib/motion-keys.cjs');
const {PNG}=require('pngjs');

const empty=()=>({bones:[{name:'root'}],skins:[{name:'default',attachments:{}}],slots:[],animations:{}});
function parse(rig,atlas,image){
  const texture=new sp.TextureAtlas(atlas);
  texture.pages[0].setTexture(new sp.CanvasTexture(image));
  return new sp.SkeletonJson(new sp.AtlasAttachmentLoader(texture)).readSkeletonData(rig);
}
function fixture(){
  const r=empty(),img=new PNG({width:4,height:4});img.data.fill(255);
  r.bones[0].scaleX=r.bones[0].scaleY=.08;
  for(const name of ['a','b']){
    r.slots.push({name,bone:'root'});
    r.skins[0].attachments[name]={pixel:{x:10,width:12,height:30}};
  }
  const t={attachment:[{time:0,name:'pixel'},{time:.75,name:null}],
    rgba:[{time:0,color:'ffffffff'},{time:.5,color:'ff000000'}]};
  r.animations.move={slots:{a:t,b:t},bones:{root:{rotate:[{time:0,value:0},{time:1,value:75}]}}};
  const data=parse(r,'a.png\nsize: 4,4\npixel\n  bounds: 0,0,4,4\n',img);
  const target=empty(),base=pose(new sp.SkeletonJson(null).readSkeletonData(target),-1,0);
  return {data,target,bases:[pose(data,-1,0),base]};
}
test('整套默认不迁移，flow 连续同向时保持速度且换向不超调',()=>{
  assert.throws(()=>build(empty(),[],{bones:{},slots:{},order:[],migrate:{}},1));
  const v=build(empty(),[],{bones:{root:{rotate:[[0,0,'flow'],[.2,3,'flow'],[.6,10,'flow'],[1,5]]}},slots:{},order:[]},1);
  const [a,b,c]=v.bones.root.rotate;
  assert(a.curve[3]<3&&b.curve[1]>3);
  assert.equal(b.curve[3],10);assert.equal(c.curve[1],10);
});
test('复用的两槽共用一张纹理，根骨缩放、换件与透明度按原时刻回读',()=>{
  const {data,target,bases}=fixture(),times=[0,.25,.5,.75,1],poses=times.map(t=>pose(data,0,t));
  const binding=mount(target,[{slot:'a'},{slot:'b',before:'shared_a'}],data,2,bases);
  binding.apply(target.animations.move={slots:{}},poses,times);
  const {atlas,png}=binding.finish();
  assert.equal(atlas.match(/bounds/g).length,1);
  assert.equal(target.slots[0].name,'shared_b');
  const out=parse(target,atlas,PNG.sync.read(png));
  const left=vertices(poses[0].findSlot('a')),right=vertices(pose(out,0,0).findSlot('shared_a'));
  assert(left.every((v,i)=>Math.abs(2*v-right[i])<.0001));
  assert.equal(pose(out,0,.5).findSlot('shared_b').color.a,0);
  assert.equal(pose(out,0,.75).findSlot('shared_b').attachment,null);
  const path=pointPath({name:'edge',slot:'a',index:0},[[poses[0],pose(out,0,0)]],[{h:1,x:0,y:0},{h:2,x:0,y:0}]);
  assert.equal(path.error,0);
});
test('缺失、重复或未激活的复用槽阻止发布',()=>{
  const {data,target,bases}=fixture();
  assert.throws(()=>mount(target,[{slot:'missing'}],data,1,bases));
  const a=mount(target,[{slot:'a'}],data,1,bases);
  assert.throws(()=>mount(target,[{slot:'a'}],data,1,bases));
  assert.throws(()=>a.finish());
});
test('切换后空 deform 和同一组未加权设置顶点等价，真实残留仍报错',()=>{
  const sk=deform=>({bones:[],slots:[{data:{name:'fx'},deform,color:{},attachment:{name:'a',triangles:[0,1,2],vertices:[1,2]}}],drawOrder:[{data:{name:'fx'}}]});
  assert.deepEqual(difference(sk([]),sk([1,2])).slots,[]);
  assert.deepEqual(difference(sk([]),sk([1,2.01])).slots,['fx']);
});
test('绝对位置与峰值时间能区分同幅异相和整体错位',()=>{
  const v=extremes([[[0,0],[1,0]],[[2,0],[1,0]],[[0,0],[3,0]]],[0,.2,.5]);
  assert.equal(v.max,3);assert.equal(v.ranges[0][0].maxAt,.2);assert.equal(v.ranges[1][0].maxAt,.5);
});

test('受击换色支持与换件同槽并在直通、预乘和线性预览中显示',()=>{
  const {target:r}=fixture();
  r.slots.push({name:'face',bone:'root',attachment:'pixel'});
  r.skins[0].attachments.face={pixel:{width:16,height:16}};
  const cfg={bones:{},order:[],slots:{face:[[0,'pixel']]},colors:{face:[[0,'800000ff'],[1,'ffffffff']]}};
  const a=build(r,[],cfg,1);
  assert.equal(a.slots.face.attachment.length,1);
  r.animations.hit=a;
  const img=new PNG({width:4,height:4});img.data.fill(255);
  const data=parse(r,'a.png\nsize: 4,4\npixel\n  bounds: 0,0,4,4\n',img);
  const g=require('@napi-rs/canvas').createCanvas(8,8).getContext('2d');
  for(const pma of [true,false])for(const linear of [true,false]){
    const draw=require('../lib/render.cjs').raster(g,{width:8,height:8,scale:1,cx:0,cy:0,linear,linearPma:true},pma);
    const v=draw(pose(data,0,0));
    assert.deepEqual([...v.slice(40,44)],[128,0,0,255]);
    assert.deepEqual([...draw(pose(data,0,1)).slice(40,44)],[255,255,255,255]);
  }
  cfg.colors.face[0][1]='800000';
  assert.throws(()=>build(r,[],cfg,1));
});

test('分段的首尾与循环按真实运行时姿势检查，普通名字不强制回到首帧',()=>{
  const r=empty();
  for(const name of ['cast_1','cast_2','idle','death'])r.animations[name]={bones:{root:{translate:[{time:0,x:name==='cast_2'?2:0},{time:1,x:name==='cast_1'?2:0}]}}};
  const data=new sp.SkeletonJson(null).readSkeletonData(r);
  const result=require('../lib/delivery-check.cjs').seams(data,data.animations.map(({name,duration})=>({name,duration,loop:name==='idle'})));
  assert.deepEqual(result.map(r=>[r.from,r.to,r.max]),[['idle','idle',0],['cast_1','cast_2',0],['cast_2','cast_1',0]]);
});
test('同图多槽只统计最前方实际可见的遮挡，连续网格不会重复计像素',()=>{
  const {data}=fixture(),a=pose(data,0,0),b=pose(data,0,0);
  a.drawOrder.reverse();
  const r=require('../lib/layer-check.cjs').checkLayers([[a,b]],{a:'a',b:'b'});
  assert.equal(r.alerts.length,1);assert(r.alerts[0].value>0);
  const dup={...b.drawOrder[1],data:{name:'top'},getAttachment(){return this.attachment}};
  b.drawOrder.push(dup);
  assert.equal(require('../lib/layer-check.cjs').checkLayers([[a,b]],{a:'a',b:'b'}).alerts.length,0);
});
test('未挂载的工具不影响其他动作，默认显示的槽和层序仍属全局依赖',()=>{
  const {dependencies}=require('../lib/suite-check.cjs');
  const deps=(bone,visible)=>dependencies({slots:[{name:'shared_tool',bone,attachment:visible?'tool':undefined}],
    skins:[{attachments:{shared_tool:{mesh:bone}}}]},[{slot:'tool',bone}]);
  const a=deps('hand'),b=deps('arm');
  assert.deepEqual(a.core,b.core);
  assert.deepEqual(a.used({}),b.used({}));
  const active={slots:{shared_tool:{attachment:[{name:'tool'}]}}};
  assert.notDeepEqual(a.used(active),b.used(active));
  assert.notDeepEqual(deps('hand',true).core,deps('arm',true).core);
});
