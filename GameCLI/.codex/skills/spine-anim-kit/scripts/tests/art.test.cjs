const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {spawnSync} = require('node:child_process');
const {PNG} = require('pngjs');
const {createCanvas}=require('@napi-rs/canvas');
const {catalog}=require('../lib/reference.cjs');
const {model}=require('../lib/library.cjs');

test('取景、原画归档和同版验收',t=>{
  const cwd=fs.mkdtempSync(path.join(__dirname,'art-test-'));
  t.diagnostic(cwd);
  const root=path.join(cwd,'output','spine-anim-kit');
  const project=path.join(root,'test');
  const dir=path.join(project,'art');
  const files=new Set();
  function put(file,data) {
    fs.writeFileSync(file,data);
    files.add(file);
    return file;
  }
  t.after(()=>{
    for (const file of files) if (fs.existsSync(file)) fs.unlinkSync(file);
    for (const folder of [dir,path.join(project,'reference'),project,path.join(root,'.cache'),root,path.dirname(root),cwd]) {
      if (fs.existsSync(folder)) fs.rmdirSync(folder);
    }
  });
  fs.mkdirSync(path.join(project,'reference'),{recursive:true});
  const projectFile=put(path.join(project,'project.json'),'{"id":"test"}');
  const hero=catalog().find(h=>model(h)==='20039');
  put(path.join(project,'reference','reference.json'),JSON.stringify({project:'test',references:[
    {role:'main',id:'20039',scene:'Town',version:hero.资源版本,pose:{name:'idle',time:0}}
  ]}));
  const cli=path.resolve(__dirname,'../cli.cjs');
  function call(args,input,error) {
    const p=spawnSync(process.execPath,[cli,'art',...args,'--project','test'],{cwd,encoding:'utf8',input:JSON.stringify(input)});
    if (error) {
      assert.equal(p.status,1);
      assert.match(p.stderr,error);
      return;
    }
    assert.equal(p.status,0,p.stderr);
    return JSON.parse(p.stdout);
  }
  call(['reference','--time','123'],null,/时间超出/);
  call(['reference','--role','aux'],null,/未选定/);
  const ref=call(['reference']);
  files.add(ref.file);
  const time=fs.statSync(ref.file).mtimeMs;
  assert.equal(call(['reference']).file,ref.file);
  assert.equal(fs.statSync(ref.file).mtimeMs,time);
  const img=PNG.sync.read(fs.readFileSync(ref.file));
  assert.ok(img.height>=1000 && img.data[3]===0);
  const canvas=createCanvas(250,400);
  const jpeg=put(path.join(cwd,'source.jpg'),canvas.toBuffer('image/jpeg'));
  const out=call(['compare','--image',jpeg]);
  for (const key of ['original','compare','json']) files.add(out[key]);
  assert.equal(PNG.sync.read(fs.readFileSync(out.original)).height,400);
  assert.ok(out.warnings.length);
  const args=['compare','--image',ref.file,'--input','-'];
  const points={头顶:[380,80],腰:[400,650],地面:[400,960],画左肩:[310,520],画右肩:[470,520]};
  const meta={points:{reference:points,art:points},generation:{prompt:'测试输入',images:[ref.file]}};
  call(args,{generation:{prompt:'测试',images:[jpeg]}},/缺少当前主参考/);
  call(args,{points:{reference:points,art:{...points,腰:[-1,24]}}},/无效关键点/);
  const result=call(args,meta);
  assert.deepEqual(fs.readdirSync(dir).sort(),['art.json','compare.png','original.png']);
  assert.equal(result.review.status,'pending');
  assert.deepEqual(result.metrics.reference,result.metrics.art);
  assert.equal(result.metrics.reference.shoulderRatio,0.182);
  assert.equal(result.metrics.art.heads,undefined);
  const record=JSON.parse(fs.readFileSync(out.json));
  assert.equal(record.generation.images[0].sha256,ref.sha256);
  assert.equal(record.originalSHA256,ref.sha256);
  const approve=['compare','--status','approved','--notes','测试记录'];
  assert.equal(call(approve).review.status,'approved');
  call(args,meta,/受保护/);
  put(projectFile,'{"id":"test","changed":true}');
  call(approve,null,/同版/);
  const withdrawn=call(['compare','--status','rejected','--notes','项目已变更']);
  assert.equal(withdrawn.review.contextChanged,true);
  assert.equal(call(args,meta).review.status,'pending');
  fs.appendFileSync(out.compare,'test');
  call(approve,null,/已变化/);
});

test('透明度容差只影响可见边界，保留原始统计与像素',()=>{
  const {measure}=require('../lib/art-image.cjs');
  const image=new PNG({width:5,height:5});
  image.data.fill(0);
  const set=(x,y,a)=>image.data[4*(5*y+x)+3]=a;
  set(0,4,1);
  set(2,2,255);
  const before=Buffer.from(image.data);
  const info=measure(image);
  assert.deepEqual(info.透明边距,{左:0,上:2,右:2,下:0});
  assert.deepEqual(info.可见边距,{左:2,上:2,右:2,下:2});
  assert.deepEqual(info.提示,[]);
  assert.equal(info.半透明像素,1);
  assert.deepEqual(image.data,before);
  set(0,4,2);
  assert.match(measure(image).提示[0],/触边/);
  set(0,4,1);
  set(2,2,1);
  assert.throws(()=>measure(image),/容差/);
});
