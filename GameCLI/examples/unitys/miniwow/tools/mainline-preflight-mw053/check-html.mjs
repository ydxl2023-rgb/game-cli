import {readFileSync} from 'node:fs'
import vm from 'node:vm'
const html=readFileSync(new URL('index.html',import.meta.url),'utf8')
class Element {
    children=[]
    value=''
    get length(){return this.children.length}
    append(...c){this.children.push(...c)}
    replaceChildren(...c){this.children=c;this.value=''}
    setAttribute(){}
    scrollTo(){}
    insertRow(){const row=new Element();this.append(row);return row}
    add(o){this.append(o)}
}
const dom={}
const get=id=>dom[id]??=new Element()
const document={createElement:()=>new Element(),getElementById:get,querySelector:get}
vm.runInNewContext(html.split('<script>')[1].split('</script>')[0]+`
for(let i=0;i<10;i++){
    openTab(i)
    if(!keys.includes(field)||!by('tbody').length||by('tbody').length!==rows.length)throw Error('tab '+i)
}
openTab(0)
by('choice').value='C'
by('choice').onchange()
if(by('tbody').length!==408)throw Error('C')
by('query').value='63826'
by('query').oninput()
if(by('tbody').length!==1)throw Error('41-1')
by('reset').onclick()
if(by('tbody').length!==425)throw Error('reset')
`,{document,Option:Element})
console.log('PASS 10 tabs, C, 63826, reset (DOM stub)')
