const test=require('node:test');
const assert=require('node:assert/strict');
const path=require('node:path'),fs=require('node:fs');
const {targets,artContext}=require('../lib/project.cjs');
const {progress,run}=require('../lib/batch.cjs');
const {hash}=require('../lib/library.cjs');

test('只读取明确目标，去重、拒绝目录逃逸及大小写冲突',()=>{
  assert.deepEqual(targets({suggested:['skill']}),[]);
  assert.deepEqual(targets({required:['idle','attack',' idle ','施法']}),['idle','attack','施法']);
  for(const required of [['../x'],['run','RUN'],['NUL'],['x.'],null])assert.throws(()=>targets({required}));
});

test('追加目标不撤销已验收原画，造型和参考变化仍生效',()=>{
  const p={id:'a',character:'mage',animations:{scope:'原画',suggested:[]}},ref={id:'1'};
  const key=hash(JSON.stringify([p,ref]));
  p.animations.required=['skill','idle'];
  assert.equal(artContext(p,ref,key),key);
  const old=hash(JSON.stringify([p,ref]));
  assert.equal(artContext(p,ref,old),old);
  assert.notEqual(artContext({...p,character:'rogue'},ref,key),key);
  assert.notEqual(artContext(p,{id:'2'},key),key);
});

test('批量禁止整批审批和覆写参数',async()=>{
  for(const opt of ['--action','--status','--input','--notes','--loop'])
    await assert.rejects(run('14',['--project','demo','--all',opt,'x']),/Unknown option/);
});

test('逐阶段推断、残缺保护、验收失效与返修，查询不写文件',t=>{
  const dir=fs.mkdtempSync(path.join(__dirname,'batch-test-'));
  t.diagnostic(dir);
  const files=new Set(),file=k=>path.join(dir,k.replaceAll('/','_'));
  const put=(name,v)=>{
    const f=file('actions/idle/'+name),s=typeof v==='string'?v:JSON.stringify(v);
    files.add(f);fs.writeFileSync(f,s);return hash(s);
  };
  t.after(()=>{for(const f of files)fs.unlinkSync(f);fs.rmdirSync(dir)});
  const src={names:new Set(['idle']),key:'ref',root:'body'},state=()=>progress('idle',file,src);
  assert.equal(state().next,'analyze');
  const source=put('analysis.json',{action:'idle',mappingKey:'ref',mapping:{body:'bone'},config:{}});
  assert.match(state().blocked,/不完整/);
  put('overview.png','a');put('preview.html','b');
  assert.equal(state().next,'build');
  const a=put('13/animation.json','{}'),m=put('13/motion.json',{source,action:'idle',config:{bones:{},slots:{},order:[]},animationSHA256:a});
  assert.equal(state().next,'13');
  put('13/compare.png','c');put('13/preview.html','old');
  assert.match(state().blocked,/预览/);
  const p=put('13/preview.html','<!--motion:'+m+'-->');
  assert.equal(state().next,'14');
  const data={action:'idle',hashes:{'motion.json':m,'animation.json':a,'preview.html':p}};
  const sig=hash(JSON.stringify(data)+put('14/compare.png','d'));
  for(const status of ['pending','approved','rejected']){
    put('14/review.json',{...data,source:sig,review:{status,notes:'目检'}});
    assert.equal(state().status,status);
    assert.equal(state().next,undefined);
  }
  put('14/compare.png','changed');assert.match(state().blocked,/验收/);
  put('13/animation.json','changed');assert.match(state().blocked,/动画/);
  src.key='changed';assert.match(state().blocked,/来源/);
  assert.equal(fs.readdirSync(dir).length,9);
});
