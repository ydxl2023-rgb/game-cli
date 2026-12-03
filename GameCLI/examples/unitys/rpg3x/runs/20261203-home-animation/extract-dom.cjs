const { chromium } = require('C:/Users/Administrator/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const fs = require('node:fs');
const path = require('node:path');
(async()=>{
 const dir=__dirname;
 const browser=await chromium.launch({headless:true,channel:"msedge"});
 const page=await browser.newPage({viewport:{width:1080,height:1920}});
 await page.goto('file:///'+path.join(dir,'HomeJoystick.html').replaceAll('\\','/'));
 const result=await page.evaluate(()=>{
 const resolution=document.querySelector('meta[name="fui-design-resolution"]').content.split('x').map(Number);
 function node(e){ const r=e.getBoundingClientRect(); const style=getComputedStyle(e);return {id:e.id,name:e.id,element:e.dataset.uiType,rect:{x:r.x,y:r.y,width:r.width,height:r.height},style:{color:e.dataset.sprite?'#ffffff':'#ffffff00',opacity:Number(style.opacity),sprite:e.dataset.sprite||'',imageType:'simple'},text:null,children:Array.from(e.children).filter(c=>c.dataset.uiType).map(node)}; }
 return {schemaVersion:'1.0',uiName:'UIHomeJoystick',referenceResolution:{width:resolution[0],height:resolution[1]},nodes:[node(document.getElementById('HomeJoystick'))]};
 });
 fs.writeFileSync(path.join(dir,'HomeJoystick.visual-ui.json'),JSON.stringify(result,null,2));
 await page.screenshot({path:path.join(dir,'HomeJoystick.web.png'),omitBackground:true});
 await browser.close();
})();


