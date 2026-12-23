import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
import {readFile} from 'node:fs/promises'
import assert from 'node:assert/strict'
const read=async f=>JSON.parse(await readFile(new URL(f,import.meta.url),'utf8'))
const corrected=process.argv.includes('--correct-encoding')
const items=(await read('validation.json')).tickets
assert.deepEqual(items.map(x=>x.number),[34,36,37,39,40,42,46,71,73])
const files=['DELIVERY.md','ROUNDS.md','REVIEW.md','BLOCKERS.md','HANDOFF.md','tickets.csv','historical-issues.csv','mechanisms.csv','consumers.csv','resources.csv','acceptance.csv','evidence-reuse.csv','validation.json','runs.json','index.html']
for (const f of files)assert((await readFile(new URL(f,import.meta.url))).length>10)
const db=await openDatabase()
const c=await db.pool.connect()
try {
 await c.query('BEGIN')
 for(const row of items){
  const baseline=await read('raw/'+row.number+'.json')
  assert.equal(baseline.id,'MW-0'+row.number)
  const expected=corrected?await read('raw/encoding-'+row.number+'.json'):baseline
  const current=(await c.query('SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE',[baseline.id])).rows[0]
  for(const field of ['status','definition_sha256','progress_notes','completion_evidence','depends_on','assignee'])assert.deepEqual(current[field],expected[field])
  assert(['done','blocked'].includes(row.status))
  if(row.status==='done'){
   const deps=await c.query('SELECT status FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[])',[current.depends_on])
   assert(deps.rowCount===current.depends_on.length && deps.rows.every(r=>r.status==='done'))
  }
  const evidence=[...new Set([...current.completion_evidence,...files.map(x=>'tools/mainline-final-prerequisites/'+x)])]
  if(corrected) {
    assert(current.progress_notes.startsWith(baseline.progress_notes+'\n[2026-12-18 最终章前置联合收尾] '))
    assert(current.progress_notes.slice(baseline.progress_notes.length).includes('\uFFFD'))
    assert.equal(current.status,row.status)
  }
  assert(!JSON.stringify(row).includes('\uFFFD'))
  const notes=baseline.progress_notes+'\n[2026-12-18 最终章前置联合收尾] '+row.work+'。'+row.test+'。'+row.gap+'。见 tools/mainline-final-prerequisites/DELIVERY.md'
  const ret=await c.query('UPDATE miniwow_resources.development_tasks SET status=$2,progress_notes=$3,completion_evidence=$4::jsonb,progress_updated_at=now() WHERE id=$1 RETURNING *',[baseline.id,row.status,notes,JSON.stringify(evidence)])
  assert.deepEqual({...ret.rows[0],progress_updated_at:null},{...current,status:row.status,progress_notes:notes,completion_evidence:evidence,progress_updated_at:null})
  console.log(baseline.id,row.status,evidence.length)
 }
 await c.query(process.argv[2]==='--append'?'COMMIT':'ROLLBACK')
} catch(e){await c.query('ROLLBACK'); throw e}
finally {c.release();await db.close()}
