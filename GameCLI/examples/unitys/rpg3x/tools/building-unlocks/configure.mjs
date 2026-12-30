// Run from rpg3x via the bundled Node runtime, with @oai/artifact-tool installed.
// Without --apply this only stages and checks the tables.
import {FileBlob, SpreadsheetFile} from '@oai/artifact-tool'
import {execFileSync} from 'node:child_process'
import fs from 'node:fs/promises'
import path from 'node:path'
import os from 'node:os'
import assert from 'node:assert/strict'

const root=process.cwd()
const config='config'
const json=async file=>JSON.parse((await fs.readFile(file,'utf8')).replace(/^\uFEFF/, ''))
const stage=await fs.mkdtemp(path.join(os.tmpdir(),'rpg3x-construction-'))
console.log('STAGE',stage)
const input=stage+'/input', output=stage+'/export', backup=stage+'/before'
await fs.mkdir(input)
await fs.mkdir(backup)
for(const book of await fs.readdir(config)){
    if (!/^prop\w+\.xlsx$/.test(book)) continue
    await fs.copyFile(config+'/'+book,input+'/'+book)
    await fs.copyFile(config+'/'+book,backup+'/'+book)
}

const text = [
    ['PART_SAW_SHAFT',78202,'传动锯轴'],['PART_SAW_BLADE',78203,'精钢锯片'],
    ['PART_BELLOWS',78204,'军用风箱'],['PART_SHUTTLE',78205,'精密飞梭'],
    ['PART_LOOM',78206,'织机机芯'],['PART_HOIST',78207,'升降绞盘'],
    ['PART_CUTTER',78208,'宝石切割轮'],['PART_LOCK',78209,'金库锁芯'],
    ['PART_SHOP_BOLT',78211,'商铺门闩'],['PART_HOSPITAL_BRACE',78212,'医用支架'],
    ['PART_SPIRIT_STONE',78213,'安魂石'],['PART_STOVE',78214,'旅店炉架'],
    ['PART_GRYPHON_PERCH',78215,'狮鹫哨架'],
    ['TEXT_BUILDING_COST',78216,'{0} ×{1}'],['TEXT_BUILDING_MISSING',78217,'还缺{0}'],
    ['LEVEL_CARGO_COLLECT',78218,'前往拾取'],['LEVEL_CARGO_FOLLOW',78219,'继续追击'],
    ['LEVEL_CARGO_SETTLED',78220,'已入库    {0}'],['LEVEL_CARGO_GOAL',78221,'靠近拾取{0}'],
    ['LEVEL_CARGO_PICKED',78222,'已拾取{0}'],
    ['TEXT_BUILDING_BILL',78223,'{0}需要    {1}'],['TEXT_BUILDING_NEXT',78224,'第{0}关 {1}']
]
const parts=new Map(text.map(([,id,label])=>[id,label]))
const chains=[
    // Dispatch id, prerequisite, facility, steps, first construction task.
    [51,62029,11,[64010,64011,62005],62005],
    [52,62005,5,[64012,64013,64015,62007],62007],
    [53,62007,8,[64024]],
    [54,64024,5,[64016,64017,62008],62008],
    [55,59017,9,[64026]],
    [56,64026,5,[64027]],
    [57,64027,5,[64018,64019,62006],62006],
    [58,62006,7,[64028]],
    [59,64028,3,[64020,64021,62009,64025],62009],
    [60,64025,12,[64029,64022,64023]]
]
const prologue=[[59052,78211,78212,78213],[59034,78214],[59036,78215]]
const timber=[62012,59033,62016,62013,62017,64007,64009,62010,59018,62028,62029]
const raids=[
    [64024,99999,'守住铁匠铺，拦截首领的侦察队'],
    [64025,99996,'保护商店前的金库押运队'],
    [64026,100001,'保卫旅店里的旅客'],
    [64027,99999,'守住铁匠铺，保护矿道运来的金矿石'],
    [64028,99995,'保卫珠宝店的星砂商队'],
    [64029,100001,'保卫旅店，守住冬季补给线']
]
const groups=[
    [64007,11,'晚钟镇',52,43,64009,'锯机部件 1/2'],
    [64009,11,'老松锯木场',52,40,undefined,'部件已齐，返回伐木场'],
    [64011,5,'鸦栖哨塔',51,38],
    [64013,8,'灰水桥',50,34,64015,'织机部件 1/2'],
    [64015,8,'东渡货栈',48,34,undefined,'部件已齐，返回裁缝店'],
    [64017,9,'霍恩金矿',47,33],
    [64019,7,'赤炉工坊',45,32],
    [64021,12,'断旗营地',43,31]
]
const orders=[
    [64010,0,78204,'加伦','哨塔上的风箱','村长，那伙劫匪的盾上刻着鸦栖哨塔的标记。镇上丢的军用风箱也在那儿。拿回来，铁匠就能开炉了。'],
    [64012,1,78205,'旅店老板','扣在桥头的货车','村长，载着织机的货车在灰水桥被扣下了。先夺回精密飞梭，再追到东渡货栈取回织机机芯，裁缝才能给大家赶制冬衣。'],
    [64016,5,78207,'铁匠','矿井停转','村长，霍恩金矿的升降绞盘被劫匪占了。请把它夺回来，有矿工下井，我的炉子才不愁断料。'],
    [64018,5,78208,'铁匠','打磨宝石的工具','村长，采出的原石光靠铁锤可不行。赤炉工坊还有一只宝石切割轮，请把它带回来交给珠宝商。'],
    [64020,3,78209,'商人','失窃的金库锁芯','村长，强盗把账本和金库锁芯带进了断旗营地。请夺回锁芯，让大家的钱有个安全的去处。'],
    [64022,3,78101,'商人','黑棘堡的首领','村长，劫匪首领带着最后一批香料躲进了黑棘堡。请带队攻下城堡，让暮色森林的商路重新畅通。']
]
const encode=p=>JSON.stringify(p).replace(/[\u0080-\uffff]/g,c=>'\\u'+c.charCodeAt(0).toString(16).padStart(4,'0'))
const costs=(...ids)=>ids.map(id=>({id,number:1}))
const vector=ids=>'{'+ids.join(',')+'}'
const addReward=(task,...ids)=>{
    const current=task.Rewards==='{}'||!task.Rewards?[]:task.Rewards.split('},{').map(x=>Number(x.replace('{','').split(',')[0]))
    const extra=ids.filter(id=>!current.includes(id)).map(id=>vector([id,1]))
    if(extra.length)task.Rewards=[...(current.length?[task.Rewards]:[]),...extra].join(',')
}
const edits={}
const file=async (folder,book)=>SpreadsheetFile.importXlsx(await FileBlob.load(folder+'/prop'+book+'.xlsx'))
async function edit(book, changes) {
    const workbook=await file(backup,book)
    const checked={}
    for(const [name,callback] of Object.entries(changes)){
        const sheet=workbook.worksheets.getItem(name)
        const before=sheet.getUsedRange(true).values
        const headers=before[1]
        const rows=before.slice(3).map(row=>Object.fromEntries(headers.map((h,i)=>[h,row[i]])))
        const get=id=>{const row=rows.find(r=>r.NumID===id);assert(row,name+' missing '+id);return row}
        const push=row=>{
            const found=rows.find(r=>r.NumID===row.NumID)
            if(found)assert.deepEqual(found,row,name+' conflict '+row.NumID)
            else rows.push(row)
        }
        callback(get,push,rows)
        const after=[...before.slice(0,3),...rows.map(r=>headers.map(h=>r[h]??null))]
        edits[name]=new Set()
        let first=null
        for(let i=3;i<after.length;i++){
            if(JSON.stringify(after[i])===JSON.stringify(before[i]))continue
            first??=i
            if(before[i])edits[name].add(before[i][1])
            edits[name].add(after[i][1])
            sheet.getRangeByIndexes(i,0,1,headers.length).values=[after[i]]
        }
        checked[name]={after,first}
    }
    if(!Object.values(checked).some(item=>item.first!==null))return
    workbook.recalculate()
    await (await SpreadsheetFile.exportXlsx(workbook)).save(input+'/prop'+book+'.xlsx')
    const verify=await file(input,book)
    for(const [name,{after,first}] of Object.entries(checked)){
        const sheet=verify.worksheets.getItem(name)
        const normalize=rows=>rows.map(row=>row.map(v=>v===''?null:v))
        assert.deepEqual(normalize(sheet.getUsedRange(true).values),normalize(after),name+' values')
        if(first===null)continue
        const rng='A'+(first+1)+':'+String.fromCharCode(64+Math.min(5,after[1].length))+Math.min(after.length,first+4)
        const check=await verify.inspect({kind:'table',range:name+'!'+rng,include:'values,formulas',tableMaxRows:2,tableMaxCols:5,maxChars:310})
        console.log(name,edits[name].size,check.ndjson)
        const proof=await verify.render({sheetName:name,range:rng,scale:1})
        await fs.writeFile(stage+'/'+name+'.png',new Uint8Array(await proof.arrayBuffer()))
    }
    const errors=await verify.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!',options:{useRegex:true,maxResults:3}})
    assert(!/#REF!|#DIV\/0!|#VALUE!|#NAME\?|#N\/A|#NUM!|#NULL!/.test(errors.ndjson),book+' error')
}

await edit('Task',{
    Task(get,push,rows){
        const configs=new Map()
        const parameters=id=>{
            if(!configs.has(id))configs.set(id,JSON.parse(get(id).Parameters))
            return configs.get(id)
        }
        parameters(59002).openAfter=59052
        parameters(59034).skipIf=62001
        const raid='击退水井旁的劫匪，找回修建物资'
        const tutorial={...parameters(59034)}
        delete tutorial.buildParts
        if(!rows.some(r=>r.NumID===59052))push({...get(59034),ID:59052,NumID:59052,Order:0,Description:raid,
            Parameters:encode({...tutorial,raidGroupId:15,raidMessage:raid,
                raidBuildingId:99998,raidHealthPercent:40,raidAttackPercent:15,raidRetry:true,
                skipIf:62003,buildParts:prologue[0].slice(1)}),
            Rewards:'{78211,1},{78212,1},{78213,1}'})
        assert.equal(get(59052).Condition,'DefendVillage')
        Object.assign(parameters(59052),{guide:'Approach',facilityId:6,actionLabel:'前往'})
        for(const [id,...items] of prologue){
            parameters(id).buildParts=items
            addReward(get(id),...items)
        }
        for(const [id,part] of [[62003,78211],[62002,78212],[62011,78213],[62001,78214],[62004,78215]]){
            const p=parameters(id)
            p.costs??=[]
            if(!p.costs.some(c=>c.id===part))p.costs.push(...costs(part))
        }
        parameters(62012).followUps=timber.slice(1)
        get(62017).Description='停摆的锯轮，追查失窃的部件'
        parameters(62017).focusSeconds=2.4
        parameters(62017).dialogue=[
            {speaker:'旅行商人',text:'这车木头可救了急。你们的锯轴我在晚钟镇见过，劫匪正拿它修车呢。'},
            {speaker:'加伦',text:'那块大锯片呢？没有它，咱们还得一斧一斧地砍。'},
            {speaker:'旅行商人',text:'他们把锯片运去了北边的老松锯木场。沿着车辙就能找到。'},
            {speaker:'村长',text:'先去晚钟镇截住他们。带回锯轴和锯片，再备好 5 份木材，伐木场就能开工了。'}
        ]
        for(const [index,id] of timber.entries()){
            if(index<5)continue
            parameters(id).openAfter=timber[index-1]
            if(index>=7)continue
            get(id).TaskType='Branch'
            get(id).Order=index+3
            Object.assign(parameters(id),{skipIf:62010,priority:10})
        }
        get(62010).Description='装回锯轮，修复伐木场'
        let order=20
        for(const [,prev,,steps,build] of chains){
            for(const [i,id] of steps.entries()){
                get(id).Order=order++
                const p=parameters(id)
                p.openAfter=i?steps[i-1]:prev
                if(!i&&steps.length>1)p.followUps=steps.slice(1)
                else delete p.followUps
                if(build&&i<steps.indexOf(build))p.skipIf=build
            }
        }
        for(const [id,wood,gold,...ids] of [
            [62010,5,0,78202,78203],[62005,5,5,78204],[62007,5,10,78205,78206],
            [62008,6,0,78207],[62006,6,10,78208],[62009,8,0,78209]
        ]){
            const p=parameters(id)
            p.costs=costs(...ids)
            if(gold)p.costs.push({id:70001,number:gold})
            if(get(id).Condition==='RepairFacility')p.repairWood=wood
            else p.costs.push({id:70002,number:wood})
            p.shortageGuide='Tree'
            p.allowLogging=true
        }
        for(const [i,[id,buildFor,zone,enemyHealthPercent,enemyAttackPercent,nextExpedition,cargoProgress]] of groups.entries()){
            const materialId=78202+i
            const monsterCargo=parts.get(materialId)
            const title=zone+' · 夺回'+monsterCargo
            assert.equal(parameters(id).levelNumber,2+i)
            get(id).Description=title
            Object.assign(parameters(id),{title,materialId,monsterCargo,buildFor,nextExpedition,cargoProgress,
                enemyHealthPercent,enemyAttackPercent,minPartySize:2,
                cargoIcon:'Assets/Data/Widgets/Common/Icons/Construction/'+materialId+'.png'})
            addReward(get(id),materialId)
        }
        get(64023).Description='黑棘堡 · 击败首领，夺回香料'
        Object.assign(parameters(64023),{title:get(64023).Description,minPartySize:2,
            enemyHealthPercent:40,enemyAttackPercent:26})
        for(const [id,facilityId,materialId,author,subject,message] of orders){
            const p=parameters(id)
            get(id).Description='收取'+author+'的来信：'+subject
            Object.assign(p,{materialId,author,subject,message,facilityId,deliveryRadius:2.6,
                requiresNpc:true})
            if(!facilityId){
                p.senderRecruitId=59006
                delete p.facilityId
                delete p.requiresNpc
            }
        }
        for(const [id,raidBuildingId,raidMessage] of raids){
            get(id).Description=raidMessage
            Object.assign(parameters(id),{raidBuildingId,raidMessage})
        }
        for(const [id,value] of configs)get(id).Parameters=encode(value)
    },
    TaskChapter(get){
        get(0).TaskIDs=get(0).TaskIDs.replace(/(?:59052,)?59002,62003/,'59052,59002,62003')
        get(1).TaskIDs=vector(chains.flatMap(c=>c[3]))
        const old=get(4).TaskIDs.slice(1,-1).split(',').map(Number)
        get(4).TaskIDs=vector([...timber,...old.filter(id=>!timber.includes(id))])
    }
})
await edit('TaskDirector',{TaskDirector(get,push,rows){
    for(const [rule,prev,facility,steps] of chains){
        const row=rows.find(r=>r.NumID===rule)??get(rule-43)
        Object.assign(row,{ID:rule,NumID:rule,TaskId:steps[0],Priority:10,
            Condition:'HasCompleted('+prev+') && IsFacilityUnlocked('+facility+')'})
    }
}})
await edit('WorldSpawn',{WorldSpawn(get,push){
    push({...get(3),ID:15,NumID:15,Count:1,X:-16,Z:17,Points:'[[-16,17]]',TargetBuildingId:99998})
}})
await edit('CommonText',{CommonText(get,push){
    for(const [ID,NumID,Context] of text)push({ID,NumID,Context})
}})
const log=execFileSync(path.resolve(config,'bin/Release/net8.0/e2cs.exe'),
    ['-i',input,'-o',output,'-f','Config','-l','propLanguage.xlsx'],{cwd:root,maxBuffer:16*1024*1024})
await fs.writeFile(stage+'/e2cs.log',log)
const table=async (base,name)=>(await json(base+'/json/'+name+'Config.bytes')).data
const read=async name=>table(output,name)

console.log('Export complete')

const changed=Object.keys(edits).concat('Language')
const [task,chapter,director,spawn,common,language]=await Promise.all(changed.map(read))
const param=id=>JSON.parse(task[id].Parameters)
const dispatch=Object.values(director)
const ids=Object.values(chapter).flatMap(c=>c.TaskIDs)
assert.equal(ids.length,new Set(ids).size)
assert(!ids.some(id=>[64006,64008,64014].includes(id)))
assert.deepEqual(chapter[4].TaskIDs.slice(0,timber.length),timber)
assert.deepEqual(chapter[1].TaskIDs,chains.flatMap(c=>c[3]))
assert.equal(chapter[0].TaskIDs[chapter[0].TaskIDs.indexOf(59002)-1],59052)
assert.equal(param(62017).focusSeconds,2.4)
assert.equal(param(59052).guide,'Approach')
assert.equal(param(59052).facilityId,6)
assert.equal(param(59052).actionLabel,'前往')
assert.equal(spawn[15].Count,1)
assert.equal(spawn[15].Points,'[[-16,17]]')
assert.equal(spawn[15].TargetBuildingId,param(59052).raidBuildingId)
for(const [id,...items] of prologue)assert.deepEqual(param(id).buildParts,items)
const reachable=new Set(ids)
for(const id of ids){
    const p=param(id)
    for(const link of [p.openAfter,p.skipIf,p.nextExpedition,...(p.followUps??[])].filter(Boolean))
        assert(reachable.has(link),id+' unresolved '+link)
    if(task[id].Condition==='Expedition')assert.equal(task[id].AutoReceive,1)
    const seen=new Set([id])
    let prev=p.openAfter
    while(prev){
        assert(!seen.has(prev),'cycle '+id+' -> '+prev)
        seen.add(prev)
        prev=param(prev).openAfter
    }
}
for(const [rule,prev,facility,steps,build] of chains){
    assert.equal(director[rule].TaskId,steps[0])
    assert.equal(dispatch.filter(r=>r.TaskId===steps[0]).length,1)
    assert.deepEqual(param(steps[0]).followUps??[],steps.slice(1))
    assert.equal(director[rule].Condition,'HasCompleted('+prev+') && IsFacilityUnlocked('+facility+')')
    for(const [i,id] of steps.entries()){
        assert.equal(param(id).openAfter,i?steps[i-1]:prev)
        if(build&&i<steps.indexOf(build))assert.equal(param(id).skipIf,build)
    }
}
for(const [i,[id,building,,,,next,progress]] of groups.entries()){
    const p=param(id)
    assert.equal(p.levelNumber,2+i)
    assert.equal(p.buildFor,building)
    assert.equal(p.nextExpedition,next)
    assert.equal(p.cargoProgress,progress)
    assert.equal(p.minPartySize,2)
    assert.equal(p.materialId,78202+i)
    assert.equal(p.monsterCargo,parts.get(p.materialId))
    assert(p.cargoIcon.endsWith('/'+p.materialId+'.png'))
}
for(const [id,label] of parts){
    const key=common[id].Context
    assert.equal(language[key]??key,label)
    if(id>=78216)continue
    const sources=ids.filter(t=>task[t].Rewards.some(r=>r.Id===id&&r.Num===1))
    const sinks=ids.filter(t=>param(t).costs?.some(c=>c.id===id&&c.number===1))
    assert.equal(sources.length,1,label+' source')
    assert.equal(sinks.length,1,label+' sink')
    if(id<78210)assert.equal(param(sources[0]).buildFor,param(sinks[0]).facilityId)
}
let newNames=false
for(const name of changed){
    const old=await table('config/data',name)
    const next=await read(name)
    const modified=Object.keys(old).filter(key=>JSON.stringify(old[key])!==JSON.stringify(next[key]))
    const additions=Object.keys(next).filter(key=>!(key in old))
    console.log(name,'modified',modified.length,'added',additions.length)
    if(name==='Language'){
        newNames=additions.length>0
        const descriptions=new Set([...edits.Task].map(id=>task[id].Description))
        for(const key of modified)assert(descriptions.has(key)&&key in next,'Unrelated translation '+key)
    }
    else for(const id of modified.concat(additions))assert(edits[name].has(Number(id)),name+' unintended change '+id)
    if(name==='Task'){
        for(const id of Object.keys(old)){
            const previous=old[id].Rewards
            assert.deepEqual(next[id].Rewards.slice(0,previous.length),previous,'Original rewards '+id)
        }
    }
}
const moves=[]
for (const name of changed) {
    if(name!=='TaskChapter'&&(name!=='Language'||newNames))moves.push([input+'/prop'+name+'.xlsx','config/prop'+name+'.xlsx'])
    if(name==='Language'&&(newNames||edits.CommonText.size>0))moves.push([output+'/dlls/Config.dll','config/data/dlls/Config.dll'])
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
for(const [id,value] of Object.entries(language))assert.equal(words.get(id),value)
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



