const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { execFileSync } = require('node:child_process');
const { PNG } = require('pngjs');
const { run } = require('../lib/reference.cjs');
const { hash } = require('../lib/library.cjs');

test('按职业动作和标签查询，保留未标注的候选', () => {
  const result = run('query',['--class','Mage','--action','skill','--tag','武器=法杖']);
  assert.ok(result.candidates.some(h => h.id==='20039' && h.状态==='匹配'));
  assert.ok(result.counts.未标注 > 0);
  assert.ok(result.candidates.every(h => h.profession==='Mage' && h.actions.includes('skill')));
  assert.throws(()=>run('query',['--tag','武器=非法值']), /非法标签/);
  assert.throws(()=>run('preview',['--ids','00000']), /未找到/);
});

test('预览与主辅分析使用本地 Spine，复用图片，保留观察记录', t => {
  const cwd=fs.mkdtempSync(path.join(__dirname,'reference-test-'));
  t.diagnostic(cwd);
  const root=path.join(cwd,'output','spine-anim-kit');
  const dir=path.join(root,'test','reference');
  const cli=path.resolve(__dirname,'../cli.cjs');
  const call=(...args)=>execFileSync(process.execPath,[cli,...args],{cwd,encoding:'utf8'});
  const config=JSON.parse(fs.readFileSync(path.resolve(__dirname,'../../references/01-requirements.md'),'utf8')
    .match(/@'\r?\n([\s\S]+?)\r?\n'@ \| node/)[1]);
  const file=execFileSync(process.execPath,[cli,'init'],{cwd,encoding:'utf8',input:JSON.stringify({...config,id:'test'})}).trim();
  const preview=JSON.parse(call('preview','--ids','20039,20046'));
  t.after(()=>{
    for (const f of [file,preview.file,path.join(dir,'overview.png'),path.join(dir,'reference.json')]) {
      if (fs.existsSync(f)) fs.unlinkSync(f);
    }
    for (const d of [dir,path.dirname(file),path.dirname(preview.file),root,path.dirname(root),cwd]) {
      if (fs.existsSync(d)) fs.rmdirSync(d);
    }
  });
  assert.equal(PNG.sync.read(fs.readFileSync(preview.file)).width,544);
  const args=['inspect','--project','test','--main','20039','--aux','20046'];
  const out=JSON.parse(call(...args,'--reason','持杖','--gap','晶体'));
  assert.deepEqual(fs.readdirSync(dir).sort(),['overview.png','reference.json']);
  const time=fs.statSync(out.png).mtimeMs;
  call(...args,'--notes','持杖臂屈曲');
  assert.equal(fs.statSync(out.png).mtimeMs,time);
  const report=JSON.parse(fs.readFileSync(out.json));
  assert.deepEqual(report.review,{reason:'持杖',gap:'晶体',notes:'持杖臂屈曲'});
  assert.equal(report.overviewSHA256,hash(fs.readFileSync(out.png)));
  assert.deepEqual(report.references.map(r=>r.id),['20039','20046']);
  for (const ref of report.references) {
    assert.ok(ref.parts.some(p=>p.drivers.length>1));
    assert.ok(ref.parts.every(p=>p.drivers.every(name=>ref.bones.some(b=>b.name===name))));
    assert.ok(ref.motion.some(m=>m.name==='skill' && m.time>0 && m.time<=m.duration));
  }
  const single=JSON.parse(call('inspect','--project','test','--main','20039','--height','220'));
  assert.equal(single.references.length,1);
  assert.deepEqual(single.review,{});
  config.id='test';
  config.animations.required=['idle','jump','evade','skill','jump','missing-action'];
  fs.writeFileSync(file,JSON.stringify(config));
  const inspect=()=>JSON.parse(call('inspect','--project','test','--main','20039','--height','220'));
  const target=inspect().references[0];
  assert.deepEqual(target.shown,['jump','evade','skill','battle_idle','run','attack']);
  assert.deepEqual(target.missing,['missing-action']);
  assert.deepEqual(target.overflow,[]);
  config.animations.required=['jump','evade','skill','run','attack','hit','death'];
  fs.writeFileSync(file,JSON.stringify(config));
  assert.deepEqual(inspect().references[0].overflow,['death']);
  config.animations.required=['skill'];
  config.animations.suggested=['mining','idle'];
  fs.writeFileSync(file,JSON.stringify(config));
  assert.deepEqual(inspect().references[0].shown.slice(0,2),['skill','mining']);
  const saved=fs.readFileSync(single.json,'utf8');
  const expanded=JSON.parse(call('inspect','--project','test','--scope','reference-all'));
  assert.equal(fs.readFileSync(single.json,'utf8'),saved);
  assert.equal(expanded.required.length,17);
  assert.deepEqual(JSON.parse(fs.readFileSync(file)).animations.required,expanded.required);
  config.animations={scope:'reference-all',suggested:[]};
  fs.writeFileSync(file,JSON.stringify(config));
  const all=inspect();
  assert.deepEqual(all.required,expanded.required);
  assert.equal(all.references[0].shown.length,6);
  assert.equal(all.references[0].overflow.length,10);
  assert.deepEqual(all.references[0].missing,[]);
});
