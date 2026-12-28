const test=require('node:test');
const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {validateBrief,expand,contactSheet}=require('../lib/layout-prompt.cjs');
const items=['eye','blink'].map(id=>({id,host:'eye'}));
const eye={shape:'椭圆',look:'琥珀色',keep:'眼角',complete:'上睑',exclude:'眉毛'};
const brief={style:'硬边',parts:{eye,blink:{...eye,shape:'弧线'}},details:[{name:'眼角',box:[0,0,10,10]}]};
test('遗漏替换件、占位词和多余编号均拦截',()=>{
  validateBrief(items,brief);
  assert.throws(()=>validateBrief(items,{...brief,parts:{eye}}),/blink.shape.*blink.exclude/);
  assert.throws(()=>validateBrief(items,{...brief,parts:{...brief.parts,eye:{...eye,keep:'待填'}}}),/eye.keep/);
  assert.throws(()=>validateBrief(items,{...brief,parts:{...brief.parts,extra:eye}}),/多余扩写/);
});
test('每页提示词按实际框号绑定常态与替换件',()=>{
  const design={parts:[{id:'eye',name:'眼',variants:[{id:'blink',change:'闭眼'}],owns:['瞳孔'],segments:['head'],hidden:'补全',motion:'随头'}],segments:{head:{start:'颈',end:'顶'}}};
  const sheet={canvas:[200,100],placements:[{id:'blink',target:[20,10,40,30]},{id:'eye',target:[100,20,40,30]}]};
  const prompt=expand(sheet,items,design,brief);
  assert.match(prompt,/框1 \[10.0%,10.0%,20.0%,30.0%\].*闭眼.*弧线/);
  assert.match(prompt,/框2 .*瞳孔.*椭圆.*琥珀色.*眼角.*上睑.*颈→顶.*眉毛/);
  assert.match(prompt,/图3.*眼角/);
  assert.doesNotMatch(expand(sheet,items,design,{...brief,details:[]}),/图3/);
});
test('原画局部只取有效范围',()=>{
  const image=createCanvas(10,10);
  assert.ok(contactSheet(image,brief.details).length>0);
  assert.throws(()=>contactSheet(image,[{name:'眼角',box:[1,0,10,10]}]),/越界/);
});
