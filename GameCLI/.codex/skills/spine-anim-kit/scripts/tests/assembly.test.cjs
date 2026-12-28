const test=require('node:test');
const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {solve,project}=require('../lib/assembly-fit.cjs');
const {fit,inverse,distance}=require('../lib/assembly-model.cjs');
const {merge}=require('../lib/assemble.cjs');
const {draw,compare}=require('../lib/assembly-view.cjs');

test('三点求解等比缩放、旋转和平移，拒绝退化',()=>{
  const points=[[0,0,50,10],[10,0,50,30],[0,10,30,10]];
  const pose=solve(points,[10,10]);
  assert.ok([40,20,2,90].every((n,i)=>Math.abs(n-pose[i])<1e-9));
  for(const [x,y,u,v] of points){
    assert.ok(distance(project(pose,[10,10],[x,y]),[u,v])<1e-6);
    assert.ok(distance(inverse(pose,[10,10],[u,v]),[x,y])<1e-6);
  }
  assert.throws(()=>solve([points[0],points[0]],[10,10]),/退化/);
});

function sample(){
  const design={source:{width:100,height:100},
    joints:Object.fromEntries([[10,10],[20,10],[30,10],[30,20],[12,15],[12,25]].map((position,i)=>['J'+i,{position}])),
    segments:{beam:{parent:'arm',start:'J1',end:'J2'},tail:{parent:'arm',start:'J1',end:'J3'},
      extra:{parent:'arm',link:'mount',start:'J4',end:'J5'},arm:{parent:null,start:'J0',end:'J1'}},
    parts:[{id:'base',segments:['arm']},{id:'rod',segments:['beam','tail']},
      {id:'trim',segments:['arm'],variants:[{id:'alt'}]},{id:'mount',segments:['extra']}]};
  const cut={parts:['base','rod','trim','mount','alt'].map(id=>({id,sha256:id,file:id+'.png',
    box:[0,0,32,32],restore:[1,1],originalBox:[0,0,32,32]}))};
  return {design,cut};
}

test('无人体命名，乱序父链、多段共用、侧挂、前后层和替换件共点',()=>{
  const {design,cut}=sample();
  const r=fit(design,cut,{drivers:{arm:'base'},parts:{
    base:{adjust:[3,2,1,0]},rod:{ports:{J1:[17,9]}},trim:{ports:{J1:[16,9]}},
    alt:{socket:{anchor:[16,9],local:[7,9]}}}});
  assert.deepEqual(r.order,['base','rod','trim','mount']);
  assert.deepEqual(r.joints.J1,[23,12]);
  assert.deepEqual(r.joints.J4,[15,17]);
  assert.equal(r.bones.beam.driver,r.bones.tail.driver);
  assert.ok(r.parts.flatMap(p=>p.links).every(l=>l.error<1e-7));
  assert.deepEqual(project(r.parts.at(-1).pose,[32,32],[7,9]),r.joints.J1);
  assert.throws(()=>fit(design,cut,{parts:{rod:{points:[[99,0,0,0]]}}}),/越界/);
  assert.throws(()=>fit(design,cut,{drivers:{arm:'rod'}}),/主件/);
});
test('局部修正保留其他件，换件后拒绝旧标注',()=>{
  const {cut}=sample(),previous={parts:cut.parts,config:{parts:{rod:{adjust:[1,0,1,0]}}}};
  const patch={parts:{trim:{points:[[1,1,10,10]]}}};
  assert.deepEqual(merge(previous,patch,cut).parts.rod,previous.config.parts.rod);
  const next=structuredClone(cut);next.parts[1].sha256='changed';
  assert.throws(()=>merge(previous,patch,next),/重测/);
  assert.ok(!merge(previous,{parts:{rod:null}},next).parts.rod);
});
test('只渲染真实常态附件，开口恢复下层，复核点与拟合点分离',async()=>{
  const {design,cut}=sample();
  design.parts=design.parts.slice(0,2);
  delete design.segments.extra;
  for(const p of design.parts)p.region=[[0,0],[32,0],[32,32],[0,32]];
  cut.parts=cut.parts.slice(0,2);
  const a=fit(design,cut,{parts:{rod:{checks:[[0,0,3,4]],opening:{under:'base',polygon:[[0,0],[10,0],[10,10],[0,10]]}}}});
  const images=new Map(cut.parts.map(p=>{
    const g=createCanvas(32,32).getContext('2d');
    g.fillStyle=p.id==='rod'?'blue':'red';g.fillRect(0,0,32,32);return [p.id,g.canvas];
  }));
  const initial=draw(design,a,images,'initial'),current=draw(design,a,images);
  const g=current.getContext('2d');
  assert.deepEqual([...g.getImageData(5,5,1,1).data],[255,0,0,255]);
  assert.deepEqual([...g.getImageData(15,5,1,1).data],[0,0,255,255]);
  assert.equal(g.getImageData(80,80,1,1).data[3],0);
  const {stats}=await compare(design,a,current.toBuffer('image/png'),initial,current);
  assert.equal(stats.maxCheckError,5);assert.equal(stats.maxFitError,null);
  assert.equal(stats.iou,1);
  assert.ok(stats.regions[0].beforeRGB>stats.regions[0].afterRGB);
});

test('只报告原画覆盖的封闭缺口，不把外部空白算成内部破洞',()=>{
  const {holes}=require('../lib/assembly-view.cjs');
  const a=Buffer.alloc(100,255),b=Buffer.from(a);
  for(const i of [0,1,12,18])b[i*4+3]=0;
  a[18*4+3]=0;
  assert.deepEqual(holes(a,b,5,5),[{box:[2,2,1,1],pixels:1}]);
});

test('固定转心求解整件，其他骨段参与拟合且不移动父关节',()=>{
  const {design,cut}=sample();
  const a=fit(design,cut,{parts:{base:{pin:'J0',ports:{J0:[10,10],J1:[20,10]}},
    rod:{pin:'J1',ports:{J1:[10,10],J2:[10,5],J3:[15,5]}}}});
  const rod=a.parts.find(p=>p.id==='rod');
  assert.ok(distance(project(rod.pose,rod.size,[10,10]),[20,10])<1e-8);
  assert.ok(distance(a.joints.J2,[30,10])<1e-8);
  assert.ok(distance(a.joints.J3,[30,20])<1e-8);
  assert.ok(Math.abs(rod.pose[2]-2)<1e-8);
  assert.throws(()=>fit(design,cut,{parts:{rod:{pin:'J1',ports:{J1:[10,10]}}}}),/有效定位点/);
});
test('即使共点无偏移也能检出交界处突出和中心断开',()=>{
  const {seam}=require('../lib/assembly-view.cjs');
  const a=Buffer.alloc(400);
  for(let y=0;y<10;y++)for(let x=3;x<7;x++)a[(y*10+x)*4+3]=255;
  const b=Buffer.from(a);
  b[42*4+3]=b[41*4+3]=255;
  assert.deepEqual(seam(a,b,10,10,[5,5],[5,9]),{axis:'x',radius:2,mean:0.2,max:2,breaks:0});
  b[55*4+3]=0;
  assert.equal(seam(a,b,10,10,[5,5],[5,9]).breaks,1);
});

test('关节复查按当前版排序，合并共点，区分遮挡、错位与中心断开',()=>{
  const {alerts,seam}=require('../lib/assembly-view.cjs');
  const design={source:{width:1148,height:1370},joints:{A:{position:[548,882]},B:{position:[0,0]}}};
  const before={mean:5.31,max:15,breaks:0},after={mean:1.68,max:3,breaks:0};
  const stats={reach:115,joints:[{id:'A',offset:0},{id:'B',offset:0}],gaps:[],
    seams:[{joint:'A',initial:before,nearby:after},{joint:'A',nearby:null}]};
  assert.deepEqual(alerts(stats,design),[]);
  stats.seams.forEach(s=>s.nearby=before);
  stats.seams.push({joint:'B',nearby:{breaks:1,max:0,mean:0}});
  const review=alerts(stats,design);
  assert.deepEqual(review.map(r=>r.joint),['B','A']);
  assert.deepEqual(review[0].box,[0,0,250,250]);
  stats.seams=[];stats.gaps=[{joint:'A',error:5}];stats.joints[1].offset=20;
  assert.equal(alerts(stats,design).length,2);
  const a=Buffer.alloc(400,255),b=Buffer.from(a);
  b[54*4+3]=0;
  assert.equal(seam(a,b,10,10,[5,5],[5,9],2),null);
});
test('大轮廓偏差在当前拼装画面标红并追加局部，修正后去除',async()=>{
  const {design,cut}=sample();
  const model=fit(design,cut),a=createCanvas(100,100),b=createCanvas(100,100);
  for(const p of design.parts)p.region=[[0,0],[40,0],[40,40],[0,40]];
  a.getContext('2d').fillRect(15,3,13,40);
  b.getContext('2d').fillRect(9,3,19,40);
  const png=a.toBuffer('image/png');
  const bad=await compare(design,model,png,b,b),good=await compare(design,model,png,b,a);
  assert.ok(bad.stats.review.some(r=>r.joint==='J1'));
  assert.equal(good.stats.review.length,0);
  const {PNG}=require('pngjs'),img=PNG.sync.read(bad.png),clean=PNG.sync.read(good.png);
  assert.ok(img.height>clean.height);
  const color=(x,y)=>[...img.data.subarray(4*(y*img.width+x),4*(y*img.width+x)+3)];
  assert.deepEqual(color(12+2*552+1,47),[198,35,64]);
  assert.deepEqual(color(13,clean.height+1),[255,82,99]);
});

test('08 继承共点、刚性持物、替换件和正反峰值，定位单帧脱节',async()=>{
  const {build,inspect}=require('../lib/trial-model.cjs');
  const {bounds,board}=require('../lib/trial-view.cjs');
  const {design,cut}=sample();
  const m=fit(design,cut,{drivers:{arm:'base'},parts:{alt:{socket:{anchor:[16,9],local:[7,9]}}}});
  const trial=build(m,{arm:30},[{id:'rod',grip:'J1'}]);
  const {frames,axes}=trial;
  assert.equal(frames.length,60);
  assert.deepEqual(trial.rigid,['tail']);
  assert.equal(axes.find(a=>a.id==='beam').peak,0);
  assert.throws(()=>build(m,{tail:15}),/合绘/);
  assert.throws(()=>build(m,{unknown:20}),/无效/);
  for(const [n,angle] of [[15,30],[45,-30]]){
    const f=frames[n],base=f.parts[0],rod=f.parts[1];
    assert.ok(Math.abs(rod.pose[3]-angle)<.001);
    assert.ok(distance(project(base.pose,[32,32],[20,10]),project(rod.pose,[32,32],[20,10]))<.001);
  }
  assert.equal(frames[56].parts[2].image,'alt');
  assert.ok(distance(project(frames[56].parts[2].pose,[32,32],[7,9]),
    project(frames[56].parts[0].pose,[32,32],[16,9]))<.001);
  const img=createCanvas(32,32);
  img.getContext('2d').fillRect(0,0,32,32);
  const images=new Map(m.parts.map(p=>[p.id,img]));
  assert.ok(inspect(m,trial,images).every(q=>q.min>0&&!q.reasons.length));
  frames[22].parts[1].pose[0]+=80;
  trial.checks=inspect(m,trial,images);
  const q=trial.checks.find(c=>c.joint==='J1');
  assert.equal(q.min,0);assert.equal(q.minFrame,22);assert.equal(q.gapFrame,22);
  assert.deepEqual(q.reasons,['局部无搭接','接口偏移']);
  trial.box=bounds(frames,images);
  const png=await board(trial,images,img.toBuffer('image/png'));
  assert.ok(png.length>1000);
});

test('08 肩肘腕错峰，独立达到双向极值，角度覆盖不改变节奏，首尾连续',()=>{
  const {build}=require('../lib/trial-model.cjs');
  const model={parts:[],order:[],joints:{a:[0,0],b:[0,20],c:[10,20],d:[20,20],e:[30,20]},
    bones:{左手:{start:'d',end:'e',length:10,driver:'p3',parent:'左前臂'},
      左前臂:{start:'c',end:'d',length:10,driver:'p2',parent:'左上臂'},
      左上臂:{start:'b',end:'c',length:10,driver:'p1',parent:'躯干'},
      躯干:{start:'a',end:'b',length:20,driver:'p0',parent:null}}};
  for(const cfg of [{},{左前臂:-12}]){
    const {axes,skeleton,frames}=build(model,cfg);
    const tracks=skeleton.animations.trial.bones;
    assert.equal(frames.length,60);
    for(const [i,n,peak] of [[1,9,26],[2,15,cfg.左前臂??-38],[3,21,16]]){
      const keys=tracks[axes[i].name].rotate.map(k=>-k.value);
      assert.equal(keys[n],peak);
      assert.equal(keys[n+30],-peak);
      assert.ok([0,30,60].every(t=>keys[t]===0));
      assert.ok(keys.every(v=>Math.abs(v)<=Math.abs(peak)));
      const [x,y,u,v]=frames[n].lines[i];
      const [a,b,c,d]=frames[n].lines[i-1];
      const relative=(Math.atan2(v-y,u-x)-Math.atan2(d-b,c-a))*180/Math.PI;
      assert.ok(Math.abs(relative+(i===1?90:0)-peak)<.001);
    }
    assert.ok(tracks[axes[1].name].rotate[21].value===0);
    assert.ok(tracks[axes[3].name].rotate[9].value===0);
  }
});

test('09 分页图集和默认皮肤可由 Spine 回读，保持开口顺序、换件和侧挂骨轴',()=>{
  const {build}=require('../lib/trial-model.cjs');
  const {bounds}=require('../lib/trial-view.cjs');
  const {compile,pack}=require('../lib/binding.cjs');
  const {sp}=require('../lib/runtime42.cjs');
  const {verify}=require('../lib/bind-view.cjs');
  const {PNG}=require('pngjs');
  const {design,cut}=sample();
  const model=fit(design,cut,{drivers:{arm:'base'},parts:{
    rod:{opening:{under:'base',polygon:[[0,0],[16,0],[16,32],[0,32]]}},
    alt:{socket:{anchor:[16,9],local:[7,9]}}}});
  const images=new Map(model.parts.map((p,i)=>{
    const c=createCanvas(32,32),g=c.getContext('2d');
    g.fillStyle=['red','green','blue','orange','purple'][i];g.fillRect(0,0,32,32);
    return [p.id,c];
  }));
  const trial={fps:30,...build(model)};
  trial.box=bounds(trial.frames,images);
  const source={trial,model,images},binding=compile(source);
  assert.deepEqual(binding.rig.slots.map(s=>s.name),['rod_back','base','rod_front','trim','mount']);
  const result=pack(binding.tiles,48),atlas=new sp.TextureAtlas(result.atlas);
  assert.equal(atlas.pages.length,6);
  for(const [i,page] of atlas.pages.entries())
    page.setTexture(new sp.CanvasTexture(PNG.sync.read(result.pages[i].png)));
  const data=new sp.SkeletonJson(new sp.AtlasAttachmentLoader(atlas)).readSkeletonData(JSON.stringify(binding.rig));
  const stats=verify(source,binding,{data,pma:false});
  assert.ok(stats.maxAxis<.001&&stats.maxCorner<.001);
  const {pose}=require('../lib/render.cjs');
  assert.equal(pose(data,0,1.95).findSlot('trim').getAttachment().name,'alt');
  assert.equal(pose(data,0,2).findSlot('trim').getAttachment().name,'trim');
  assert.throws(()=>pack(binding.tiles,30),/超出图集/);
  trial.frames[15].lines[0][0]+=2;
  assert.throws(()=>verify(source,binding,{data,pma:false}),/回读偏差/);
});
