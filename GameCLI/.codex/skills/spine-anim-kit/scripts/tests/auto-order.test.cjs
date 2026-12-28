const test=require('node:test'),assert=require('node:assert/strict');
const {solve}=require('../lib/auto-order.cjs');
const {prioritize}=require('../lib/review.cjs');
const {run}=require('../lib/parallel.cjs');
const ranks=list=>new Map(list.map((v,i)=>[v,i]));
test('参考手移到脸前，工具随握点，根段仍在披肩后，五官与发片保持连续',()=>{
  const names=['arm','sleeve','tool','hand','cape','face','eye','hair'];
  const slots=names.map(name=>({name,bone:name==='cape'?'body':name==='eye'?'face':name}));
  const input={slots,base:ranks(['limb','head','pupil','prop']),rank:ranks(['head','pupil','limb','prop']),
    shared:[{name:'tool',slot:'prop',bone:'hand'}],grips:[],parents:new Map([['arm','body'],['hand','sleeve'],['hair','face']]),
    map:{arm:'limb',sleeve:'limb',hand:'limb',face:'head',eye:'pupil'}};
  assert.deepEqual(solve(input).order,['face','eye','hair','arm','cape','sleeve','tool','hand']);
  assert.deepEqual(solve({...input,rank:input.base}).order,names);
  const extras=[{name:'fx1',slot:'eyes',bone:'face'},{name:'fx2',slot:'tears',bone:'face'}];
  const layered={...input,shared:[...input.shared,...extras],slots:[...slots.slice(0,-1),...extras,slots.at(-1)],
    parents:new Map([...input.parents,['hair','hairRoot'],['hairRoot','face']])};
  const expected=['face','eye','fx1','fx2','hair','arm','cape','sleeve','tool','hand'];
  assert.deepEqual(solve(layered).order,expected);
  const active={...layered,shared:layered.shared.map(s=>({...s,before:'hair'})),rank:ranks(['head','pupil','limb','prop','eyes'])};
  assert.deepEqual(solve({...active,visible:new Set(['prop'])}).order,expected);
  assert.ok(solve(active).order.indexOf('arm')<solve(active).order.indexOf('fx1'));
  assert.deepEqual(solve({...input,rank:ranks(['head','pupil','limb'])}).order,names);
});
test('武器保留手掌和手指夹层',()=>{
  const names=['palm','item','fingers','mask'];
  const result=solve({slots:names.map(name=>({name,bone:name})),map:{mask:'head',item:'rod'},shared:[],
    parents:new Map(),grips:[{id:'item',block:names.slice(0,3)}],base:ranks(['rod','head']),rank:ranks(['head','rod'])});
  assert.deepEqual(result.order,['mask','palm','item','fingers']);
});
test('头发、脸、眼睛与同一持物的交叉合并且先展示最大面积，报告保留全部证据',()=>{
  const ids=['face','eye','fringe','back'],axes=[{id:'head',driver:'face',parent:'neck'},
    {id:'front',parent:'head',driver:'fringe'},{id:'rear',parent:'head',driver:'back'}];
  const parts=ids.map((id,i)=>({id,segments:[['head','head','front','rear'][i]]}));
  const ctx={design:{parts},binding:{rows:ids.map((_,index)=>({index}))},source:{model:{order:ids},trial:{axes}}};
  const issues=['eye / shared_tool','face / shared_tool','fringe / shared_tool','back / eye'].map((id,i)=>({id,value:[10,15,80,200][i],reason:'层序反向'}));
  assert.deepEqual(prioritize(ctx,issues,ids.map(name=>({data:{name}}))),[issues[2],issues[3]]);
  assert.equal(issues.length,4);
});
test('小批量本地检查无额外线程，错误可见',async()=>{
  assert.deepEqual((await run({},[5],n=>n*2)).results,[10]);
  await assert.rejects(run({},[5],()=>{throw Error('bad')}),/bad/);
});
