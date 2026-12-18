import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
import {readFile} from 'node:fs/promises'
import assert from 'node:assert/strict'
const notes=JSON.parse(await readFile(new URL('progress.json',import.meta.url),'utf8'))
const closed=JSON.parse(await readFile(new URL('closed.json',import.meta.url),'utf8'))
const ids=Object.keys(notes).sort()
assert.deepEqual(ids,['042','046','053','054','055','056','078'])
const stamp='[2026-12-18 历史收尾 R1]'
const paths=['DELIVERY.md','REVIEW.md','runs.json','architecture/README.md','arena/README.md','search/README.md'].map(p=>'tools/mainline-history-closure/'+p)
const db=await openDatabase()
const c=await db.pool.connect()
try {
    await c.query('BEGIN')
    for (const n of ['042','046','053','054','078','055','056']) {
        const id='MW-'+n
        const q='SELECT * FROM miniwow_resources.development_tasks WHERE id=$1'
        const before=(await c.query(q+' FOR UPDATE',[id])).rows[0]
        const line=stamp+' '+notes[n]+' 见 '+paths[0]
        if(before.progress_notes.includes(stamp)) {
            assert(before.progress_notes.includes(line))
            continue
        }
        const prior=JSON.parse(await readFile(new URL('raw/live/'+n+'.json',import.meta.url),'utf8'))
        for(const key of ['definition_sha256','status','depends_on','progress_notes','completion_evidence'])assert.deepEqual(before[key],prior[key])
        const status=closed.includes(n)?'done':before.status
        if(status==='done') {
            const deps=(await c.query('SELECT id,status FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[])',[before.depends_on])).rows
            assert(deps.length===before.depends_on.length && deps.every(d=>d.status==='done'))
        }
        const progress_notes=[before.progress_notes,line].filter(Boolean).join('\n')
        const completion_evidence=[...before.completion_evidence,...paths.filter(p=>!before.completion_evidence.includes(p))]
        const updated=(await c.query('UPDATE miniwow_resources.development_tasks SET status=$2,progress_notes=$3,completion_evidence=$4::jsonb,progress_updated_at=now() WHERE id=$1 RETURNING *',[id,status,progress_notes,JSON.stringify(completion_evidence)])).rows[0]
        assert.deepEqual({...updated,progress_updated_at:null},{...before,progress_updated_at:null,status,progress_notes,completion_evidence})
        console.log(id,status,completion_evidence.length)
    }
    await c.query(process.argv[2]==='--append'?'COMMIT':'ROLLBACK')
} catch(e) {
    await c.query('ROLLBACK')
    throw e
} finally {
    c.release()
    await db.close()
}


