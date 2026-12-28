const test=require('node:test');
const assert=require('node:assert/strict');
const {expand,artContext}=require('../lib/project.cjs');
const {scenarios}=require('../lib/delivery-check.cjs');
const {attach}=require('../lib/equipment.cjs');
const {build}=require('../lib/motion-keys.cjs');
const {check}=require('../lib/motion.cjs');

test('从已有项目扩展完整清单，保留原画依据、动作顺序和明确的既有需求',()=>{
  const project={animations:{scope:'原画',required:['idle'],suggested:['jump']}};
  const original=artContext(project,{});
  const names=['idle',...Array.from({length:16},(_,i)=>'action_'+i)];
  assert.deepEqual(expand(project,names),names);
  assert.equal(project.animations.scope,'reference-all');
  assert.equal(artContext(project,{}),original);
  assert.deepEqual(expand(project,names),names);
  for(const invalid of [[],['../a'],['idle','Idle'],names.slice(1)])assert.throws(()=>expand(project,invalid));
  assert.deepEqual(project.animations.required,names);
  assert.equal(scenarios(names.map(name=>({name,duration:1,loop:true}))).length,544);
  assert.equal(scenarios([{name:'idle',loop:true,duration:1},{name:'death',duration:1}]).length,4);
});

test('道具替换和默认隐藏子附件沿用手部绑定，允许子骨和根骨关键帧',async()=>{
  const rig={bones:[{name:'root'}],slots:[{name:'tool',bone:'root',attachment:'rod'}],
    skins:[{attachments:{tool:{rod:{}}}}]};
  const binding={rig,tiles:new Map(),rows:[{index:1}]};
  const png=require('@napi-rs/canvas').createCanvas(8,8).toBuffer('image/png');
  await attach(binding,[{slot:'tool',name:'pick',pivot:[2,3]},{slot:'tool',name:'line',child:[6,2],pivot:[0,4]}],()=>png);
  assert.equal(rig.slots[1].attachment,'rod');
  assert.equal(rig.slots[0].attachment,undefined);
  assert.equal(rig.skins[0].attachments.tool.pick.x,2);
  assert.equal(binding.rows[0].index,1);
  const keys=build(rig,[],{bones:{root:{translate:[[0,0,1]]},line:{rotate:[[0,12]]}},slots:{line:[[0,'line']]},order:[]},1);
  assert.equal(keys.bones.line.rotate[0].value,12);
  assert.equal(keys.bones.root.translate[0].y,1);
  await assert.rejects(attach(binding,[{slot:'tool',name:'pick',pivot:[2,3]}],()=>png));
});

test('主动收起道具时不对空槽统计握点搭接',()=>{
  const ctx={design:{parts:[{id:'tool',grip:true}]},source:{model:{order:['tool']},trial:{checks:[{ids:['tool'],joint:'握点'}]}}};
  assert.deepEqual(check(ctx,null,[{slots:[]}],[]),{checks:[],alerts:[]});
});

test('全动作切换优先列出远端形变风险，普通交叉提示按起始动作分散展示',()=>{
  const {selectRows}=require('../lib/delivery-check.cjs');
  const row=(from,reason)=>({test:{from,alerts:[{reason}]}});
  const rows=Array.from({length:20},()=>row('attack','持物交叉'));
  rows.push(row('fish','持物交叉'),row('death','形变异常'));
  const list=selectRows(rows);
  assert.equal(list.length,16);
  assert.deepEqual(list.slice(0,3).map(r=>r.test.from),['death','attack','fish']);
  const mix=['attack','run','walk'].flatMap(from=>['death','fish','idle'].map(to=>({test:{from,to,alerts:[]}})));
  const top=selectRows(mix).slice(0,3);
  assert.equal(new Set(top.map(r=>r.test.to)).size,3);
  assert.equal(new Set(top.map(r=>r.test.from)).size,3);
});
