const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const {createCanvas}=require('@napi-rs/canvas');
const {hash,read,save}=require('../lib/library.cjs');
const {run}=require('../lib/layout.cjs');

test('返修先校验，保留旧版，支持双版和设计变化',async t=>{
  const cwd=process.cwd(),tmp=fs.mkdtempSync(path.join(__dirname,'revise-test-'));
  t.diagnostic(tmp);
  process.chdir(tmp);
  const project={id:'test'},root=path.join(tmp,'output/spine-anim-kit/test');
  const f=name=>path.join(root,name);
  const layout=f('layout/layout.json');
  const put=(name,obj)=>save(f(name),JSON.stringify(obj));
  t.after(()=>{
    process.chdir(cwd);
    for(const dir of ['layout/history/001','layout/history/002','layout/history','layout','design','art','reference','']){
      if(!fs.existsSync(f(dir)))continue;
      for(const name of fs.readdirSync(f(dir))){
        assert.match(name,/^(?:project|art|reference|design|input|layout)\.json$|^(?:guide|generated|overview|original|compare|candidate)(?:-[12])?\.png$/);
        fs.unlinkSync(path.join(f(dir),name));
      }
      fs.rmdirSync(f(dir));
    }
    for(const dir of [path.dirname(root),path.join(tmp,'output'),tmp])fs.rmdirSync(dir);
  });
  const canvas=createCanvas(512,512),g=canvas.getContext('2d');
  g.fillRect(0,0,400,400);
  const png=canvas.toBuffer('image/png'),digest=hash(png);
  const ref={project:'test',overviewSHA256:digest};
  const context=hash(JSON.stringify([project,ref]));
  put('project.json',project);put('reference/reference.json',ref);
  put('art/art.json',{project:'test',context,originalSHA256:digest,compareSHA256:digest,review:{status:'approved'}});
  for(const name of ['reference/overview','art/compare','art/original'])save(f(name+'.png'),png);
  g.fillRect(410,410,15,15);
  save(f('candidate.png'),canvas.toBuffer('image/png'));
  const design={source:{project:'test',context,originalSHA256:digest,width:512,height:512},
    joints:{a:{source:'visible',position:[10,10]},b:{source:'visible',position:[20,20]}},
    segments:{s:{parent:null,start:'a',end:'b'}},
    parts:['one','two'].map(id=>({id,name:id,owns:[id],category:'布',hidden:'补齐',motion:'摆动',
      region:[[0,0],[400,0],[400,400],[0,400]],segments:['s']}))};
  put('design/design.json',design);
  const part={shape:'方',look:'白',keep:'边',complete:'圆角',exclude:'孔'};
  const brief={style:'平涂',parts:{one:part,two:part}};
  put('input.json',{brief});
  const prepare=(...args)=>run(['prepare','--project','test',...args]);
  const archive=key=>prepare('--request',key,'--result',f('candidate.png'),'--notes','已查');
  const input=['--input',f('input.json')];
  await assert.rejects(prepare('--revise'),/没有已归档/);
  const initial=await prepare(...input,'--canvas','512x512');
  assert.equal(initial.requests.length,2);
  for(const r of initial.requests)await archive(r.key);
  const old=fs.readFileSync(layout);
  await assert.rejects(prepare('--canvas','1024x1024'),/--revise/);
  const second=f('layout/generated-2.png');
  save(second,png);
  await assert.rejects(prepare('--revise'),/保留已修改/);
  assert.deepEqual(fs.readFileSync(layout),old);
  save(second,fs.readFileSync(f('candidate.png')));
  const write=fs.writeFileSync;
  const failure=t.mock.method(fs,'writeFileSync',(dest,data,...args)=>{
    if(typeof dest==='number' && typeof data==='string')throw Error('模拟写入失败');
    return write(dest,data,...args);
  });
  try{
    await assert.rejects(prepare('--revise'),/模拟写入失败/);
  }finally{
    failure.mock.restore();
  }
  assert.deepEqual(fs.readFileSync(layout),old);
  assert.deepEqual(fs.readFileSync(second),fs.readFileSync(f('candidate.png')));
  assert.ok(!fs.existsSync(f('layout/history/001')));
  const next=await prepare('--revise','--canvas','1024x1024');
  assert.equal(next.requests.length,1);
  assert.equal(next.history,f('layout/history/001'));
  assert.deepEqual(fs.readFileSync(path.join(next.history,'layout.json')),old);
  for(const name of ['generated-1.png','generated-2.png','guide-1.png','guide-2.png']){
    assert.ok(fs.existsSync(path.join(next.history,name)));
    assert.ok(!fs.existsSync(f('layout/'+name)));
  }
  assert.deepEqual(read(layout).brief,brief);
  assert.ok(!read(layout).generation);
  await archive(next.requests[0].key);
  design.parts[0].motion='转动';
  put('design/design.json',design);
  await assert.rejects(prepare('--revise'),/复核受影响/);
  assert.ok(fs.existsSync(f('layout/generated.png')));
  const updated={designSHA256:hash(JSON.stringify(design)),guides:{},brief};
  put('input.json',{...updated,brief:{style:'平涂',parts:{}}});
  await assert.rejects(prepare('--revise',...input),/逐件扩写缺项/);
  assert.ok(!fs.existsSync(f('layout/history/002')));
  put('input.json',updated);
  const revised=await prepare('--revise',...input);
  assert.equal(revised.history,f('layout/history/002'));
  assert.match(read(layout).requests[0].prompt,/转动/);
  await archive(revised.requests[0].key);
  assert.ok(fs.existsSync(f('layout/generated.png')));
});
