const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path');
const {PNG}=require('pngjs');
const {hash,read,save}=require('../lib/library.cjs');
const {run}=require('../lib/cut.cjs');
const {restore}=require('../lib/cut-view.cjs');

function sample(color){
  const png=new PNG({width:80,height:32,fill:true});
  for(let y=7;y<20;y++)for(let x=5;x<71;x++){
    if(x>=13&&x<22||x>=32&&x<48)continue;
    png.data.writeUInt32LE(color,4*(y*80+x));
  }
  png.data[4*(7*80+4)+3]=8;
  png.data[3]=3;
  return PNG.sync.write(png);
}
test('切割、双眉、低透明留边、历史混选、色块修正、实物回读与来源保护',async t=>{
  const cwd=process.cwd(),tmp=fs.mkdtempSync(path.join(__dirname,'cut-test-'));
  t.diagnostic(tmp);process.chdir(tmp);
  const root=path.join(tmp,'output/spine-anim-kit/test'),f=name=>path.join(root,name);
  t.after(()=>{
    process.chdir(cwd);
    for(const dir of ['layout/history/001','layout/history','layout','cut/images','cut','design','art','reference','']){
      if(!fs.existsSync(f(dir)))continue;
      for(const name of fs.readdirSync(f(dir))){
        assert.match(name,/^(?:project|art|reference|design|input|layout|parts)\.json$|^(?:generated|overview|original|compare|brows|face)\.png$/);
        fs.unlinkSync(path.join(f(dir),name));
      }
      fs.rmdirSync(f(dir));
    }
    for(const dir of [path.dirname(root),path.join(tmp,'output'),tmp])fs.rmdirSync(dir);
  });
  const put=(n,d)=>save(f(n),JSON.stringify(d));
  const project={id:'test'},art=sample(0xffededed),digest=hash(art);
  const ref={project:'test',overviewSHA256:digest},context=hash(JSON.stringify([project,ref]));
  put('project.json',project);put('reference/reference.json',ref);
  put('art/art.json',{project:'test',context,originalSHA256:digest,compareSHA256:digest,review:{status:'approved'}});
  for(const n of ['reference/overview','art/original','art/compare'])save(f(n+'.png'),art);
  const parts=[{id:'brows'},{id:'face'}];
  const d={source:{project:'test',context,originalSHA256:digest,width:80,height:32},parts};
  put('design/design.json',d);
  const raw=sample(0xff0000ff),other=sample(0xff00ff00);
  for(const [dir,b] of [['layout/',raw],['layout/history/001/',other]]){
    const req={prompt:'sample'},key=hash(JSON.stringify(req));
    const placements=parts.map(({id},i)=>({id,target:[i*80,0,80,64],restore:0.5}));
    put(dir+'layout.json',{designSHA256:hash(JSON.stringify(d)),requests:[{key,...req}],
      generation:{[key]:{name:'generated.png',sha256:hash(b)}},sheets:[{canvas:[160,64],placements}],
      items:parts.map(({id},i)=>({id,name:id,box:[i*40,0,40,32]}))});
    save(f(dir+'generated.png'),b);
  }
  const cut=(...args)=>run(['cut','--project','test',...args]);
  const check=()=>run(['compare','--project','test']);
  const {json,count}=await cut();
  assert.equal(count,2);
  const brows=read(json).parts[0];
  assert.deepEqual(brows.components,[1,2]);
  assert.deepEqual(brows.restore,[1,1]);
  const b=PNG.sync.read(fs.readFileSync(f('cut/'+brows.file)));
  assert.ok(b.data.some((v,i)=>i%4===3&&v===8));
  assert.equal((await check()).checks[0].faint,1);
  const manual=select=>{put('input.json',{select});return cut('--input',f('input.json'));};
  const choice={sha256:hash(raw),components:[1,2]};
  await assert.rejects(manual({brows:choice,face:choice}),/重复/);
  await assert.rejects(manual({brows:{...choice,sha256:'bad'}}),/sha256/);
  await manual({brows:choice,face:{source:'001'}});
  const r=await check();
  assert.equal(r.checks.length,2);assert.ok(r.intact);
  assert.ok(r.checks.every(c=>c.excluded>0));
  const face=f('cut/images/face.png'),img=PNG.sync.read(fs.readFileSync(face));
  const i=img.data.findIndex((v,i)=>i%4===3&&v===255);
  assert.equal(img.data[i-2],255);
  img.data[i]=0;img.data[i+1]=33;save(face,PNG.sync.write(img));
  const fail=await check();
  assert.equal(fail.intact,false);
  assert.equal(fail.checks[1].missing,1);
  assert.equal(fail.checks[1].changed,1);
  await assert.rejects(cut(),/保留已修改/);
  save(f('layout/generated.png'),other);
  await assert.rejects(check(),/生成图已变化/);
});
test('重贴重复和额外像素单独计数',async()=>{
  const image=PNG.sync.read(sample(0xffffffff));
  const ids=new Int32Array(image.width*image.height);
  ids[0]=1;
  const p=new PNG({width:2,height:1,fill:true});p.data.fill(255);
  const row={bytes:PNG.sync.write(p),box:[0,0,2,1]};
  const stats=await restore(image,ids,new Set([1]),[row,row],42);
  assert.equal(stats.duplicate,2);assert.equal(stats.extra,1);assert.equal(stats.changed,1);
});
