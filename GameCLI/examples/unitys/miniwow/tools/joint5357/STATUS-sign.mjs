import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
import fs from 'node:fs'
import assert from 'node:assert/strict'
const root='tools/joint5357/', local='client/Library/GameCLI/Joint5357/'
const read=p=>JSON.parse(fs.readFileSync(p,'utf8'))
const [id,round]=process.argv.slice(2)
assert(['MW-053','MW-057'].includes(id)&&/^R[123]$/.test(round))
const old=read(local+'baseline.json').find(x=>x.id===id)
const verdict=read(root+'ACCEPTANCE-'+round+'.json')[id]
assert(verdict.passed===true && typeof verdict.reason==='string' && verdict.reason.length>10)
assert(read(root+'ACCEPTANCE-'+round+'.json').media===true)
const protectedState=read(local+'protected/verified.json')
assert(protectedState.fields&&protectedState.nativeBusiness&&protectedState.mirrors&&!protectedState.changed.length)
assert(!read(local+'stopped-R2.json').data.isPlayingOrWillChangePlaymode)
const docs=['ACCEPTANCE-'+round+'.md','ACCEPTANCE-'+round+'.json','MEDIA-'+round+'.md','DELIVERY.md','source.md','ledger.csv','movies.csv','hits.csv','audit/revised/criteria.csv','audit/revised/mainline.csv','audit/revised/validation.json',round+'.json'].map(f=>root+f)
assert(docs.every(p=>fs.statSync(p).size>0))
const db=await openDatabase()
const c=await db.pool.connect()
try{
  await c.query('BEGIN')
  const rows=(await c.query('SELECT * FROM miniwow_resources.development_tasks ORDER BY id FOR UPDATE')).rows
  const row=rows.find(r=>r.id===id)
  assert.deepEqual(JSON.parse(JSON.stringify(row)),old)
  const done=new Set(rows.filter(r=>r.status==='done').map(r=>r.id))
  assert(row.depends_on.every(key=>done.has(key)))
  if(id==='MW-057'){
    assert(done.has('MW-053'))
    const check=read(root+'audit/current/validation.json')
    assert.equal(check.open057,'')
    assert.equal(check.status.done,done.size)
    assert(check.mandatory057.every(key=>done.has(key)))
  }
  const note='[2026-12-30 MW-053/057 新增联合验收 '+round+'] '+verdict.reason+' 见 '+docs[0]
  const result=await c.query(`UPDATE miniwow_resources.development_tasks SET status='done',
    progress_notes=concat_ws(E'\\n',NULLIF(progress_notes,''),$2::text),completion_evidence=completion_evidence || $3::jsonb,
    progress_updated_at=now() WHERE id=$1 AND status<>'done' RETURNING *`,[id,note,JSON.stringify(docs.filter(p=>!old.completion_evidence.includes(p)))])
  assert.equal(result.rowCount,1)
  const changed=JSON.parse(JSON.stringify(result.rows[0]))
  assert(changed.progress_notes.includes(old.progress_notes||'') && changed.progress_notes.endsWith(note))
  assert.deepEqual(changed.completion_evidence,[...old.completion_evidence,...docs.filter(p=>!old.completion_evidence.includes(p))])
  for(const field of ['definition','depends_on','definition_sha256'])assert.deepEqual(old[field],changed[field])
  await c.query('COMMIT')
  console.log(id,changed.status)
}catch(e){await c.query('ROLLBACK');throw e}
finally{c.release();await db.close()}

