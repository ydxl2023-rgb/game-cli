const test=require('node:test');
const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {PNG}=require('pngjs');
const {geometry,render}=require('../lib/layout-guide.cjs');
const {planSheets}=require('../lib/layout-plan.cjs');

const config={canvases:[[512,512]],gap:20,minDetail:96,minScale:0.8};
const square=size=>Array.from({length:6},(_,i)=>({id:String(i),box:[0,0,size,size]}));
test('一张优先，只有清晰度不足才拆批，两张仍不足时报告',()=>{
  for(const [size,count,ok] of [[150,1,true],[220,2,true],[360,2,false]]){
    const result=planSheets(square(size),config);
    assert.equal(result.sheets.length,count);
    assert.equal(result.meetsTarget,ok);
    assert.deepEqual(result.sheets.flatMap(s=>s.placements.map(p=>p.id)).sort(),['0','1','2','3','4','5']);
    for(const s of result.sheets)for(const [i,p] of s.placements.entries()){
      const [x,y,w,h]=p.target;
      assert.ok(x>=10&&y>=10&&x+w<=502&&y+h<=502);
      for(const q of s.placements.slice(0,i)){
        const [a,b,c,d]=q.target;
        assert.ok(x+w+20<=a||a+c+20<=x||y+h+20<=b||b+d+20<=y);
      }
    }
  }
});

test('小件放大可逆，长附件保持朝向',()=>{
  const result=planSheets([{id:'rod',box:[0,0,90,410]},{id:'eye',box:[0,0,50,30]}],config);
  const sheet=result.sheets[0];
  const rod=sheet.placements.find(p=>p.id==='rod'),eye=sheet.placements.find(p=>p.id==='eye');
  assert.ok(rod.target[3]>rod.target[2]);
  assert.ok(eye.scale>rod.scale && eye.scale<=3*rod.scale);
  assert.ok(Math.abs(eye.restore*eye.scale-1)<1e-8);
});

test('估算关节搭接、排除前景、替换件独立引导并隔离原图',()=>{
  const plan={source:{width:100,height:100},segments:{arm:{start:'a',end:'b'}},
    joints:{a:{position:[22,40],source:'estimated'},b:{position:[60,50],source:'visible'}},
    parts:[{id:'arm',segments:['arm'],region:[[20,20],[70,20],[70,80],[20,80]],variants:[{id:'alt',change:'弯曲'}]},
      {id:'front',segments:['arm'],region:[[40,20],[70,20],[70,80],[40,80]]}]};
  const items=geometry(plan,{alt:{outline:'M10 10 L50 10 L50 60 L10 60Z',visible:false,fill:'#125ac3'}});
  assert.ok(items[0].box[0]<20);
  assert.deepEqual(items[1].box,[10,10,40,50]);
  assert.equal(items[1].host,'arm');
  const src=createCanvas(100,100),g=src.getContext('2d');
  g.fillStyle='#ee4433';g.fillRect(0,0,100,100);
  g.fillStyle='#099b33';g.fillRect(40,20,30,60);
  const sheet=planSheets(items,config).sheets[0];
  const png=PNG.sync.read(render(sheet,items,src));
  for(const p of sheet.placements){
    const [x,y,w,h]=p.target;
    const i=4*((y+Math.floor(h/2))*png.width+x+Math.floor(w*.7));
    assert.deepEqual([...png.data.subarray(i,i+3)],{arm:[238,68,51],front:[9,155,51],alt:[18,90,195]}[p.id]);
  }
  assert.throws(()=>geometry(plan,{unknown:{}}),/未知零件/);
});
