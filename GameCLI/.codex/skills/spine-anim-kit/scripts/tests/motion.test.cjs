const test=require('node:test');
const assert=require('node:assert/strict');
const {sp}=require('../lib/runtime42.cjs');
const {pose}=require('../lib/render.cjs');
const {build,merge,key}=require('../lib/motion-keys.cjs');
const {sparse}=require('../lib/compact.cjs');
const duration=2/3;
const axes=[{id:'body',name:'body'},{id:'upper',name:'upper',parent:'body'},{id:'hand',name:'hand',parent:'upper'},{id:'hair',name:'hair',parent:'body'}];
const rig={bones:[{name:'root'},...axes.map(a=>({name:a.id,parent:a.parent||'root',rotation:15,length:81}))],
  slots:[{name:'eye',bone:'body'},{name:'face',bone:'body'}],skins:[{name:'default',attachments:{eye:{blink:{type:'point'}}}}]};
function parse(animation){
  return new sp.SkeletonJson({newPointAttachment:(s,n)=>new sp.PointAttachment(n)}).readSkeletonData({...rig,animations:{skill:animation}});
}
const empty={bones:{body:{rotate:[[0,0],[.2,15],[duration,0]]},hand:{rotate:[[0,2],[duration,3]]}},slots:{},order:[]};
const make=patch=>build(rig,axes,merge(empty,patch),duration);

test('写键跨越角度边界连续，显式整圈不被重写',()=>{
  const bones={};
  key(bones,'body','rotate',0,170);key(bones,'body','rotate',.2,-170);
  assert.equal(bones.body.rotate[1][1],190);
  assert.throws(()=>key(bones,'body','rotate',.2,5));
  assert.equal(make({bones:{body:{rotate:[[0,0],[duration,360]]}}}).bones.body.rotate[1].value,360);
});

test('只插入右手键，其他轨道和附属表演不变，支持局部撤销',()=>{
  const cfg={bones:{hair:{rotate:[[0,0,'smooth'],[.3,7],[duration,0]]},hand:{gain:.8}},notes:'试验'};
  const extra=merge(cfg,{bones:{hand:{edits:{'0.466667':23}}}});
  const a=make(cfg),b=make(extra);
  assert.deepEqual(b.bones.hair,a.bones.hair);
  assert.deepEqual(b.bones.body,a.bones.body);
  assert.equal(b.bones.hand.rotate.find(k=>k.time===.466667).value,23);
  assert.deepEqual(make(merge(extra,{bones:{hand:{edits:null}}})),a);
  assert.equal(extra.notes,'试验');
});

test('回读换件、层序恢复、双通道曲线、时移和分段保持',()=>{
  const animation=make({slots:{eye:[[0,'blink'],[.4,null]]},order:[[.2,{eye:1}],[.4,{}]],
    bones:{body:{delay:.01},hair:{rotate:[[0,2,'stepped'],[.5,7]],translate:[[0,0,0,'smooth'],[.5,5,7]]}}});
  const target=parse(animation),p=pose(target,0,.3),q=pose(target,0,.6);
  assert.equal(p.findSlot('eye').attachment.name,'blink');
  assert.equal(q.findSlot('eye').attachment,null);
  assert.equal(p.drawOrder[1].data.name,'eye');
  assert.equal(q.drawOrder[0].data.name,'eye');
  assert.equal(p.findBone('hair').rotation,17);
  assert.equal(animation.bones.hair.translate[0].curve.length,8);
  assert.equal(animation.bones.body.rotate[1].time,.2+.01);
});

test('无效曲线、越界、未知附件和非法层序被拒绝',()=>{
  for(const patch of [{bones:{hair:{rotate:[[0,1,[.3,0,.2,1]],[.4,2]]}}},{bones:{hair:{rotate:[[1,0]]}}},
    {bones:{bad:{}}},{slots:{eye:[[0,'unknown']]}},{order:[[0,{face:1}]]}])assert.throws(()=>make(patch));
  assert.deepEqual(sparse([0,.5,1],[[0],[1],[2]],[],.1),[[0,0],[1,2]]);
});
