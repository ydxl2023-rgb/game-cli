// Run from rpg3x via the bundled Node runtime, with @oai/artifact-tool installed.
// Without --apply this only stages and checks the tables. See README.md for setup.
import {FileBlob, SpreadsheetFile} from '@oai/artifact-tool'
import {execFileSync} from 'node:child_process'
import fs from 'node:fs/promises'
import path from 'node:path'
import os from 'node:os'
import assert from 'node:assert/strict'

const root=process.cwd()
const files='tools/workshop-monsters'
const config='config'
const art='art/MonsterWorkshop/Monsters'
const json=async file=>JSON.parse((await fs.readFile(file,'utf8')).replace(/^\uFEFF/, ''))
const roster=await json(files+'/roster.json')
const catalog=await json(art+'/catalogue.json')
assert.equal(roster.length,30)
assert.deepEqual(roster.map(m=>[m.name,m.cn]),catalog.map(m=>[m.name,m.cn]))
for (const key of ['id','name','nameId']) assert.equal(new Set(roster.map(m=>m[key])).size,roster.length)
const stage=await fs.mkdtemp(path.join(os.tmpdir(),'rpg3x-workshop-'))
console.log('STAGE',stage)
const input=stage+'/input', output=stage+'/export', backup=stage+'/before'
await fs.mkdir(input)
await fs.mkdir(backup)
for(const book of await fs.readdir(config)){
    if (!/^prop\w+\.xlsx$/.test(book)) continue
    await fs.copyFile(config+'/'+book,input+'/'+book)
    await fs.copyFile(config+'/'+book,backup+'/'+book)
}
const alias=m=>m.name.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase()
const model=m=>'Assets/Data/Monsters/'+m.name+'/'+m.name
const template=(rows,key,id)=>{
    const old=rows.find(row=>row[key]===id)
    assert(old,'Missing template '+id)
    return {...old}
}

async function addRows(name,key,make){
    const book='prop'+name+'.xlsx'
    const workbook=await SpreadsheetFile.importXlsx(await FileBlob.load(backup+'/'+book))
    const sheet=workbook.worksheets.getItem(name)
    const before=sheet.getUsedRange(true).values
    const headers=before[1]
    const old=before.slice(3).map(row=>Object.fromEntries(headers.map((h,i)=>[h,row[i]])))
    const records=roster.map(m=>make(old,m))
    const pending=[]
    for(const record of records){
        const existing=old.find(row=>row[key]===record[key])
        const canonical=row=>Object.fromEntries(Object.entries(row).map(([key,value])=>[key,value===''?null:value]))
        if(existing)assert.deepEqual(canonical(existing),canonical(record),name+' conflict '+record[key])
        else pending.push(headers.map(h=>record[h]??null))
    }
    if(!pending.length) return
    assert.equal(pending.length,roster.length,'Partial existing records')
    const range=sheet.getRangeByIndexes(before.length,0,pending.length,headers.length)
    range.values=pending
    workbook.recalculate()
    await (await SpreadsheetFile.exportXlsx(workbook)).save(input+'/'+book)
    const verify=await SpreadsheetFile.importXlsx(await FileBlob.load(input+'/'+book))
    const saved=verify.worksheets.getItem(name)
    const after=saved.getUsedRange(true).values
    const normalize=rows=>rows.map(row=>row.map(v=>v===''?null:v))
    assert.deepEqual(normalize(after),normalize(before.concat(pending)),name+' values')
    const check=await verify.inspect({kind:'table',range:name+'!A'+(before.length+1)+':G'+after.length,include:'values,formulas',tableMaxRows:2,tableMaxCols:7,maxChars:540})
    console.log(name,before.length,after.length,check.ndjson)
    const errors=await verify.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!',options:{useRegex:true,maxResults:3}})
    assert(!/#REF!|#DIV\/0!|#VALUE!|#NAME\?|#N\/A|#NUM!|#NULL!/.test(errors.ndjson),name+' error')
    const proof=await verify.render({sheetName:name,range:'A'+(before.length+1)+':G'+(before.length+4),scale:1})
    await fs.writeFile(stage+'/'+name+'.png',new Uint8Array(await proof.arrayBuffer()))
}
await addRows('Character','NumID',(rows,m)=>({
    ...template(rows,'NumID',m.template),
    ID:'CHAR_MONSTER_'+alias(m),NumID:m.id,Name:m.nameId,AttrFactor:m.attrFactor,
    AI:String(m.id),Scale:m.scale,Skeleton:model(m)+'.prefab',OverrideController:model(m)+'.OverrideController',
    Skills:'{'+m.skill+'}',DropId:m.dropId,BodyRadius:m.radius
}))
await addRows('AI','ID',(rows,m)=>({...template(rows,'ID',m.template),ID:m.id,GuardPolicy:''}))
await addRows('LegacyLanguage','NumID',(rows,m)=>({
    ...template(rows,'NumID',61001),ID:'LG_NAME_MONSTER_'+alias(m),NumID:m.nameId,
    EN:m.name.replace(/([a-z])([A-Z])/g,'$1 $2'),CN:m.cn
}))

const log=execFileSync(path.resolve(config,'bin/Release/net8.0/e2cs.exe'),
    ['-i',input,'-o',output,'-f','Config','-l','propLanguage.xlsx'],{cwd:root,maxBuffer:16*1024*1024})
await fs.writeFile(stage+'/e2cs.log',log)
const table=async (base,name)=>(await json(base+'/json/'+name+'Config.bytes')).data
const read=async name=>table(output,name)
const changed=['Character','AI','LegacyLanguage','Language']
let newNames=false
const [characters,ai,legacy,language]=await Promise.all(changed.map(read))
const [attrs,factors,drops,skills]=await Promise.all(['Attr','AttrFactor','MonsterDrop','Skill'].map(read))
const ids={Character:roster.map(m=>m.id),AI:roster.map(m=>m.id),LegacyLanguage:roster.map(m=>m.nameId),Language:roster.map(m=>legacy[m.nameId].CN)}
for(const m of roster){
    const c=characters[m.id]
    const base=characters[m.template]
    assert.deepEqual(c,{...base,ID:m.id,NumID:m.id,Name:m.nameId,AttrFactor:m.attrFactor,AI:String(m.id),Scale:m.scale,
        Skeleton:model(m)+'.prefab',OverrideController:model(m)+'.OverrideController',Skills:[m.skill],DropId:m.dropId,BodyRadius:m.radius})
    assert.deepEqual(ai[m.id],{...ai[m.template],ID:m.id})
    assert.equal(language[legacy[c.Name].CN],m.cn)
    assert.equal(base.Skills[0],m.skill)
    assert(Array.from({length:100},(_,i)=>attrs[c.Attr+i+1]).every(Boolean)&&factors[c.AttrFactor]&&drops[c.DropId]&&skills[m.skill],'references '+m.name)
    assert(Math.abs(c.Scale*1.7-m.height)<1e-5)
}
for (const name of [...changed,'WorldSpawn','WorldEvent']){
    const old=await table('config/data',name)
    const next=await read(name)
    const additions=Object.keys(next).filter(key=>!(key in old))
    if(name==='Language')newNames=additions.length>0
    const modified=Object.keys(old).filter(key=>JSON.stringify(old[key])!==JSON.stringify(next[key]))
    console.log(name,'added',additions.length,'modified',modified.length,modified.slice(0,5))
    assert(additions.every(key=>(ids[name]||[]).map(String).includes(key)),name+' unexpected new IDs')
    for(const key of Object.keys(old))assert.deepEqual(next[key],old[key],name+' changed '+key)
}
const moves=[]
for (const name of changed) {
    if(name!=='Language'||newNames)moves.push([input+'/prop'+name+'.xlsx','config/prop'+name+'.xlsx'])
    if(name==='Language'&&newNames)moves.push([output+'/dlls/Config.dll','config/data/dlls/Config.dll'])
    const cs='csharp/'+(name==='Language'?'language':'client')+'/'+name+'Config.cs'
    const bytes='json/'+name+'Config.bytes'
    const js='jscode/'+name+'Config.js'
    for(const item of [cs,bytes,...(name==='Language'?[]:[js])])moves.push([output+'/'+item,'config/data/'+item])
    moves.push([output+'/'+cs,'client/Assets/Scripts/Config/'+cs.slice(7)])
    moves.push([output+'/'+bytes,'client/Assets/Data/Jsons/Excels/'+name+'Config.bytes'])
}
const languageBook=await SpreadsheetFile.importXlsx(await FileBlob.load(input+'/propLanguage.xlsx'))
const loc=languageBook.worksheets.getItem('Language').getUsedRange(true).values
const words=new Map(loc.slice(3).map(row=>[String(row[1]),row[3]]))
for(const m of roster)assert.equal(words.get(legacy[m.nameId].CN),m.cn)
for(const [id,value] of Object.entries(await table('config/data','Language'))) assert.equal(words.get(id),value)
const publish=[]
for(const [src,dst] of moves){
    const current=await fs.readFile(dst)
    const updated=await fs.readFile(src)
    if(dst.endsWith('.xlsx'))assert(current.equals(await fs.readFile(backup+'/'+path.basename(dst))),dst+' changed during export')
    if(current.equals(updated))continue
    await fs.mkdir(path.dirname(backup+'/'+dst),{recursive:true})
    await fs.copyFile(dst,backup+'/'+dst)
    publish.push([src,dst])
}
await fs.writeFile(stage+'/publish.json',JSON.stringify(publish,null,2))
if(process.argv.includes('--apply')){
    for (const [source,destination] of publish){
        await fs.copyFile(source,destination)
        assert((await fs.readFile(destination)).equals(await fs.readFile(source)))
    }
}
console.log(process.argv.includes('--apply')?'Applied':'Staged',publish.map(([_,dst])=>dst))

