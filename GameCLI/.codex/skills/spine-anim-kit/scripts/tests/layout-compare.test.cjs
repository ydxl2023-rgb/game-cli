const test=require('node:test');
const assert=require('node:assert/strict');
const {createCanvas,Path2D}=require('@napi-rs/canvas');
const {PNG}=require('pngjs');
const {compare}=require('../lib/layout-compare.cjs');

const sheet={canvas:[100,50],placements:[
  {id:'a',target:[10,10,20,20],scale:2},
  {id:'b',target:[60,10,20,20],scale:2}
]};
const items=sheet.placements.map(({id})=>({id,box:[5,5,10,10],outline:new Path2D('M5 5H15V15H5Z')}));
function image(w,h,rects){
  const c=createCanvas(w,h),g=c.getContext('2d');
  for(const rect of rects)g.fillRect(...rect);
  return c.toBuffer('image/png');
}
const guide=image(100,50,[[0,0,100,50]]);
test('整版等比缩小后位置不变，底色和编号不计入轮廓',async()=>{
  const {rows,aspectChange}=await compare(sheet,items,10,guide,image(50,25,[[5,5,10,10],[30,5,10,10]]));
  assert.equal(aspectChange,0);
  assert.deepEqual(rows.map(r=>r.iou),[1,1]);
});
test('保留位移，青红区分差异，空框优先复核',async()=>{
  const {rows,png,aspectChange}=await compare(sheet,items,10,guide,image(200,50,[[30,10,40,20]]));
  assert.equal(aspectChange,1);
  assert.deepEqual(rows.map(r=>[r.frame,r.empty,r.iou]),[[2,true,0],[1,false,0.6]]);
  const {data}=PNG.sync.read(png);
  const pixel=x=>data.subarray((2000+x)*4,(2000+x)*4+3);
  assert.ok(pixel(12)[2]>pixel(12)[0]);
  assert.ok(pixel(32)[0]>pixel(32)[2]);
});
