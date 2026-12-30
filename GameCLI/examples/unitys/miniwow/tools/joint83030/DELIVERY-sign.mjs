import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
import fs from 'node:fs'
import assert from 'node:assert/strict'
const root='tools/joint83030/', local='client/Library/GameCLI/Joint83030/'
const read=p=>JSON.parse(fs.readFileSync(p,'utf8'))
const before=read(local+'baseline.json')
const round=process.argv[2]
assert(/^R[123]$/.test(round))
const document=root+'ACCEPTANCE-'+round+'.md'
const approvals={}
const signed={}
for(let i=1;i<=Number(round.slice(1));i++){
  const key='R'+i
  for(const [id,item] of Object.entries(read(root+'ACCEPTANCE-'+key+'.json'))){
    if(approvals[id]?.passed)continue
    approvals[id]=item
    signed[id]=key
  }
}
const ids=[1,2,3,4,5,6,7,8,10,11,12,13,14,16,30,83].map(n=>'MW-'+String(n).padStart(3,'0'))
assert.deepEqual(Object.keys(approvals).sort(),ids)
assert(fs.existsSync(document))
const passed=ids.filter(id=>approvals[id].passed===true)
if(passed.includes('MW-083'))assert(ids.slice(0,14).every(id=>passed.includes(id)))
const verified=read(local+'protected/verified.json')
assert(verified.fields&&verified.nativeBusiness&&verified.mirrors&&!verified.changed.length)
const db=await openDatabase()
const c=await db.pool.connect()
try{
  await c.query('BEGIN')
  for(const id of passed){
    const old=before.find(row=>row.id===id)
    const result=await c.query('SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE',[id])
    assert.deepEqual(JSON.parse(JSON.stringify(result.rows[0])),old)
    const n=Number(id.slice(3))
    const document=root+'ACCEPTANCE-'+signed[id]+'.md'
    const files=[document,root+'EDGES.md',root+'SELFTEST.md',root+(n===30?'audit/README.md':n<=5?'foundation/README.md':'scene/MATRIX.md')]
    if(n!==30) files.push(root+'ledger.csv',root+'hits.csv',root+'movies.csv')
    else files.push(root+'audit/snapshot/validation.json',root+'audit/snapshot/tasks.csv')
    if(n===6||n===83) files.push(root+'foundation/README.md')
    assert(files.every(p=>fs.existsSync(p)))
    const note=approvals[id].reason
    assert(typeof note==='string'&&note.length>6)
    const update=await c.query(`UPDATE miniwow_resources.development_tasks SET status='done',
      progress_notes=concat_ws(E'\\n',NULLIF(progress_notes,''),$2::text),completion_evidence=completion_evidence || $3::jsonb,
      progress_updated_at=now() WHERE id=$1 AND status<>'done'`,
      [id,'[2026-12-30 联合独立 '+signed[id]+'] '+note+' 见 '+document,JSON.stringify(files.filter(f=>!old.completion_evidence.includes(f)))])
    assert.equal(update.rowCount,1)
  }
  await c.query('COMMIT')
  console.log(passed)
} catch(e){await c.query('ROLLBACK');throw e}
finally{c.release();await db.close()}
