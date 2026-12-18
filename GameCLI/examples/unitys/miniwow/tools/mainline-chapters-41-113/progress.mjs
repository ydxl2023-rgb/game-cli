import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
import {readFile} from 'node:fs/promises'
import assert from 'node:assert/strict'
const read=async file=>JSON.parse(await readFile(new URL(file,import.meta.url),'utf8'))
const tail=process.argv.includes('--tail')
const baseline=await read(tail?'raw/R3-before-52.json':'raw/52.txt')
const {status,note}=await read(tail?'decision-R3.json':'decision.json')
assert(['done','blocked','review','in_progress'].includes(status) && note && baseline.id==='MW-052')
const paths=['DELIVERY.md','REVIEW.md','ROUNDS.md','BLOCKERS.md','HANDOFF.md','validation.json','acceptance.csv','runs.json','index.html']
for(const f of paths) assert((await readFile(new URL(f,import.meta.url))).length)
const db=await openDatabase()
const c=await db.pool.connect()
try {
    await c.query('BEGIN')
    const current=(await c.query('SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE',[baseline.id])).rows[0]
    for(const field of ['status','definition_sha256','progress_notes','completion_evidence','depends_on','assignee'])
        assert.deepEqual(current[field],baseline[field])
    const deps=await c.query('SELECT status FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[])',[current.depends_on])
    assert(deps.rowCount===current.depends_on.length && deps.rows.every(r=>r.status==='done'))
    const evidence=[...new Set([...current.completion_evidence,...paths.map(x=>'tools/mainline-chapters-41-113/'+x)])]
    const notes=[current.progress_notes,note].filter(Boolean).join('\n')
    const ret=await c.query('UPDATE miniwow_resources.development_tasks SET status=$2,progress_notes=$3,completion_evidence=$4::jsonb,progress_updated_at=now() WHERE id=$1 RETURNING *',[baseline.id,status,notes,JSON.stringify(evidence)])
    assert.deepEqual({...ret.rows[0],progress_updated_at:null},{...current,status,progress_notes:notes,completion_evidence:evidence,progress_updated_at:null})
    await c.query(process.argv[2]==='--append'?'COMMIT':'ROLLBACK')
    console.log(baseline.id,status,evidence.length)
} catch(e) {
    await c.query('ROLLBACK')
    throw e
} finally {
    c.release()
    await db.close()
}
