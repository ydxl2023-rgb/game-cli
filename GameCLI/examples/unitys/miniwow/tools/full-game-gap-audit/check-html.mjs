import {readFileSync} from 'node:fs'
import vm from 'node:vm'
const str=readFileSync(new URL('./index.html',import.meta.url),'utf8')
class Element {
 children=[]
 value=''
 append(...c){this.children.push(...c)}
 replaceChildren(...c){this.children=c;this.value=''}
 setAttribute(){}
}
const dom={}
const document={createElement:()=>new Element(),getElementById:id=>dom[id]??=new Element(),querySelector:()=>new Element()}
const code=str.split('<script>')[1].split('</script>')[0]
vm.runInNewContext(code+`
for (let i=0;i<6;i++){ select(i); if(!el('body').children.length)throw Error('tab '+i) }
select(2); el('chap').value='41';el('sys').value='S05';el('pri').value='P0';el('state').value='固定战配置与资源';el('query').value='63826';el('query').oninput()
if (el('body').children.length!==1)throw Error('41-1')
select(2);el('chap').value='114';draw();if(el('body').children.length!==7)throw Error('114')
select(1);el('sys').value='S27';draw();if(el('body').children.length!==6)throw Error('pet')
select(2);el('next').onclick();if(page!==1)throw Error('pagination')
`,{document,Option:Element})
console.log('PASS: 6 tabs, filters, paging, 41-1, 114, S27 (DOM stub)')
