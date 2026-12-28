const test=require('node:test');
const assert=require('node:assert/strict');
const {validate,measure}=require('../lib/design-model.cjs');
const {overview,detail}=require('../lib/design-view.cjs');
const {PNG}=require('pngjs');

function fixture(){
  const parts=['palm','rod','tips'].map((id,i)=>({
    id,name:id,category:'配件',owns:[id],hidden:'补内侧',motion:'随握点',
    region:[[2,4],[40,10],[42,58],[1,60]],segments:i===1?['shaft','tail']:['hand']
  }));
  Object.assign(parts[1],{grip:'B',contact:{back:'palm',front:'tips'}});
  parts[0].variants=[{id:'closed',when:'收紧',change:'掌缘内收'}];
  return {source:{project:'test'},joints:{
    A:{position:[8,34],source:'visible'},B:{position:[20,31],source:'estimated'},
    C:{position:[24,6],source:'visible'},D:{position:[16,56],source:'visible'}
  },segments:{
    hand:{parent:null,start:'A',end:'B'},
    shaft:{parent:'hand',start:'B',end:'C'},
    tail:{parent:'hand',start:'B',end:'D'}
  },parts};
}

test('动态骨段无需人体模板，支持一件多段和多件共段',async()=>{
  const plan=fixture();
  validate(plan,64,64);
  assert.deepEqual(measure([2,1],[2,11]),{length:10,angle:90});
  const img=new PNG({width:64,height:64});
  img.data.fill(255);
  const png=PNG.sync.write(img);
  const board=PNG.sync.read(await overview(png,plan));
  assert.ok(board.width>1500 && board.height>960);
  assert.equal(PNG.sync.read(await detail(png,[0,0,32,32])).width,208);
});

test('坐标相同但关节分离、循环、断链、错误归属和换层会被拒绝',()=>{
  const cases=[
    [p=>{p.joints.X={...p.joints.B};p.segments.shaft.start='X'},/共享/],
    [p=>{p.segments.hand={parent:'tail',link:'mount',reason:'挂接',start:'A',end:'B'}},/循环/],
    [p=>{p.segments.shaft.parent='lost'},/父段/],
    [p=>{p.joints.B.position=[64,20]},/越界/],
    [p=>{p.parts[0].owns=['rod']},/重复归属/],
    [p=>{p.parts[0].variants[0].id='rod'},/编号/],
    [p=>{p.parts.reverse()},/握持层序/],
    [p=>{p.parts[1].grip='C'},/握持点/],
    [p=>{p.parts[2].segments=['tail']},/同一持物手/],
    [p=>{p.orders=[{when:'转身',order:['palm','rod']}]},/换层/],
    [p=>{p.orders=[{when:'转身',order:['palm','tips','rod']}]},/握持层序/]
  ];
  for(const [mutate,pattern] of cases){
    const p=fixture();
    mutate(p);
    assert.throws(()=>validate(p,64,64),pattern);
  }
});

test('设计覆盖率取常态并集，外扩和重复搭接不扣分，缺口单列',async()=>{
  const {coverage}=require('../lib/design-view.cjs');
  const img=new PNG({width:12,height:10});
  img.data.fill(0);
  for(let y=0;y<10;y++)for(let x=0;x<8;x++)img.data[(y*12+x)*4+3]=255;
  const region=(x,r)=>({region:[[x,0],[r,0],[r,10],[x,10]]});
  const parts=[region(0,5),region(2,6),region(9,10)];
  parts[0].variants=[region(6,8)];
  const r=await coverage(PNG.sync.write(img),{parts});
  assert.equal(r.coverage,.75);
  assert.equal(r.uncoveredPixels,20);
  assert.equal(r.outsidePixels,10);
  const pixels=PNG.sync.read(r.png).data;
  assert.ok(pixels[24]>pixels[26] && pixels[38]>pixels[36]);
  img.data.fill(255);
  assert.equal((await coverage(PNG.sync.write(img),{parts})).coverage,null);
});
