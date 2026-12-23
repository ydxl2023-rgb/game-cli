const fs=require('node:fs'), assert=require('node:assert/strict'), path=require('node:path')
const root=path.resolve(__dirname,'..'), html=fs.readFileSync(path.join(root,'index.html'),'utf8')
const elements=new Map()
function element(value=''){return {value,innerHTML:'',children:[],append(child){this.children.push(child)},querySelectorAll(tag){return tag==='button'?this.children:[]}}}
for(const [,key] of html.matchAll(/ id="([^"]+)"/g)) elements.set(key,element())
elements.get('metric').value='ws'
elements.get('limit').value='100'
const doc={getElementById:id=>elements.get(id),createElement:()=>element()}
const run=new Function('document',html.split('<script>')[1].split('</script>')[0]+'\nreturn {d,total,metrics}')
const {d,total,metrics}=run(doc)
for(const key of Object.keys(metrics)){
 const select=elements.get('metric')
 select.value=key
 select.onchange()
 assert(!elements.get('plot').innerHTML.includes('NaN'))
}
for (const btn of elements.get('buttons').children) btn.onclick()
for (const [id,obj] of elements) assert(!/NaN|undefined/.test(obj.innerHTML),id)
assert.equal(total,70950004)
assert.equal(d.memory.length,50)
assert.equal(d.issues.length,15)
assert.equal(d.trend.length,31)
assert.equal(d.pages.length,18)
assert.equal(d.pages.reduce((sum,r)=>sum+r.passed,0),540)
for (const rank of Object.values(d.ranked)) assert.equal(rank.length,30)
for(const name of fs.readdirSync(root).filter(s=>s.endsWith('.md')||s==='index.html')){
 const s=fs.readFileSync(path.join(root,name),'utf8')
 for(const m of s.matchAll(/(?:href="|\]\()([^")#]+)(?:["#)])/g)){
 if(!fs.existsSync(path.resolve(root,m[1])))console.log('Unresolved',name,m[1])
 }
}
console.log('Verified',d.meta.length,'runs',d.scenes.length,'scenes',d.hist.length,'spikes')
