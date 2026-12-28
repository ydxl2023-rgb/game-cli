const test=require('node:test');
const assert=require('node:assert/strict');
const {scan,motion,select,unwrap}=require('../lib/action-data.cjs');
const {inherited,validate}=require('../lib/action.cjs');
const r=require('../lib/reference.cjs');
const {data}=require('../lib/preview.cjs').source(r.select(r.catalog(),'20039'),'Town');
const anim=data.findAnimation('skill');
const {frames,poses,timelines}=scan(data,data.animations.indexOf(anim));

test('技能保留所有原键、分通道曲线及精确末帧',()=>{
  assert.equal(frames.length,41);
  assert.equal(frames.at(-1).time,anim.duration);
  assert.equal(timelines.length,23);
  assert.equal(timelines.flatMap(t=>t.keys).length,105);
  assert(timelines.some(t=>t.keys.some(k=>k.curve==='stepped')));
  timelines.forEach((t,j)=>{
    for(const key of t.keys){
      assert(frames.some(f=>f.time===key.time));
      if(key.curve!=='bezier')continue;
      assert.equal(key.samples.length,key.values.length);
      for(const channel of key.samples){
        assert.equal(channel.length,9);
        if(t.type==='Rotate')for(const [x,y] of channel)
          assert(Math.abs(anim.timelines[j].getCurveValue(x)-y)<.0001);
      }
    }
  });
});

test('局部点随骨运动，选姿保留两端和最高速，角度跨界连续',()=>{
  const {paths,angles}=motion(frames,poses,[{name:'握点',bone:'bone11',local:[0,0]}]);
  const p=paths[0];
  assert.deepEqual(p.points,frames.map(f=>f.bones.bone11.start));
  assert.equal(p.peak.i,28);
  const chosen=select(frames,paths,angles).map(s=>s.i);
  assert(chosen.includes(28)&&chosen.length<=8);
  assert.equal(chosen[0],0);
  assert.equal(chosen.at(-1),40);
  assert.equal(unwrap(-179,179),181);
});

test('参考中换件、层序和形变可追溯',()=>{
  const found=new Set();
  for(const [i,a] of data.animations.entries()){
    if(!a.timelines.some(t=>/DrawOrder|Attachment|Deform/.test(t.constructor.name)))continue;
    const {timelines,frames}=scan(data,i);
    for(const t of timelines){
      const field={DrawOrder:'drawOrder',Attachment:'attachment',Deform:'vertices'}[t.type];
      if(!field)continue;
      assert(t.keys.every(k=>Object.hasOwn(k,field)&&frames.some(f=>f.time===k.time)));
      found.add(field);
    }
  }
  assert.equal(found.size,3);
});

test('跨动作仅继承同源、无冲突且经手工设置的映射',()=>{
  const entry=(mapping,mappingKey='a')=>({mappingKey,config:{mapping},tentative:{头:'bone12'}});
  assert.deepEqual(inherited([entry({裙上:null,手:'bone8'}),entry({手:'bone11'}),entry({头:'bone12'},'b')],'a'),{裙上:null});
  const check=(mapping,phases=[])=>validate({mapping,phases,notes:''},{手:[]},data,anim.duration);
  check({手:'bone8'});
  assert.throws(()=>check({手:'unknown'}));
  assert.throws(()=>check({错:null}));
  assert.throws(()=>check({},[{time:.3,label:'收势'},{time:.2,label:'起势'}]));
  assert.throws(()=>check({},[{time:1,label:'超时'}]));
});
