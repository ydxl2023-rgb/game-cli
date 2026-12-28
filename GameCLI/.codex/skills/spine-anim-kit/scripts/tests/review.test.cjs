const test=require('node:test');
const assert=require('node:assert/strict');
const {decide,neighbors}=require('../lib/review.cjs');
const {jump,inspect}=require('../lib/review-motion.cjs');
const {classify}=require('../lib/test-visibility.cjs');

test('不等时距匀速、参考爆发和额外跳变分开识别',()=>{
  const t=[0,.005,.02,.05],smooth=t.map(x=>[x*3000]),step=[[0],[0],[40],[40]];
  assert.equal(jump(t,smooth,null,12,false),undefined);
  assert.equal(jump(t,step,step,12,false),undefined);
  assert.equal(jump(t,step,smooth,12,false).i,1);
  assert.equal(jump(t,[[0,0],[0,0],[0,.15],[0,.15]],null,.05,false).i,1);
});

test('循环检查接缝速度、矩阵、附件和层序，非循环允许不同收势',()=>{
  const times=[0,1/60,2/60,3/60,4/60];
  const pts=[[0],[9],[12],[9],[0]];
  assert.equal(jump(times,pts,null,12,false),undefined);
  assert.equal(jump(times,pts,null,12,true).i,0);
  assert.deepEqual(neighbors(0,5,true),[3,0,1]);
  const pairs=times.map((t,i)=>{
    const bone={a:1,b:0,c:0,d:1,worldX:t,worldY:0,active:true};
    const slots=['a','b'].map(name=>({data:{name},attachment:i===4&&name==='a'?null:{name},bone,color:{a:1}}));
    return [null,{slots,drawOrder:i===4?[...slots].reverse():slots,findBone:()=>bone}];
  });
  const src={pairs,times,axes:[{name:'base',id:'base'}],paths:[],report:{mapping:{}},anchors:[{}, {h:10}]};
  const plain=inspect(src,false),loop=inspect(src,true);
  assert.deepEqual(plain.issues.map(q=>q.reason),['附件消失']);
  assert.equal(loop.seam.bones.length,1);
  assert.deepEqual(loop.seam.slots,['a','b']);
  assert.equal(loop.issues.length,4);
});

test('正式动画换件后仍跟踪新附件的遮挡，试姿默认逻辑保持不变',()=>{
  const frame=(image,n)=>[{id:'a',image,total:100,visible:100-n,by:new Map(n?[[1,{count:n,x:n,y:n}]]:[])},
    {id:'b',image:'b',total:100,visible:100,by:new Map()}];
  const args=[[frame('eye',0),frame('blink',10),frame('blink',60)],new Set(),()=>false,(x,y)=>[x,y]];
  assert.equal(classify(...args).review.length,0);
  const r=classify(...args,true);
  assert.equal(r.review[0].frame,2);
  assert.equal(r.minimum[0].visible,.4);
});

test('只有查看过的版本可提交，复查保留结论，输入变化撤销旧结论',()=>{
  const old={source:'a',review:{status:'approved',notes:'已复核'}};
  assert.deepEqual(decide(old,'a'),old.review);
  assert.equal(decide(old,'b').status,'pending');
  assert.throws(()=>decide(old,'b','approved','旧资料'));
  assert.throws(()=>decide(null,'a','approved','未生成'));
  assert.throws(()=>decide(old,'a','approved',' '));
  assert.equal(decide(old,'a','rejected','回 13 调腕').status,'rejected');
});
