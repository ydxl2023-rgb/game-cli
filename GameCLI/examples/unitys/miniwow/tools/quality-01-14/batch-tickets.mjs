import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
import {readFile,writeFile} from 'node:fs/promises'
import assert from 'node:assert/strict'

const evidence = 'examples/unitys/miniwow/tools/quality-01-14/BATCH-REPORT.md'
const stamp = '[2026-12-15 质量专项追加 R3-R4 d41cd7b8]'
const notes = JSON.parse(await readFile(new URL('batch-notes.json',import.meta.url),'utf8'))
const ids = Object.keys(notes).sort()
assert(ids.every(id => /^MW-0\d\d$/.test(id)))
const db = await openDatabase()
const client = await db.pool.connect()
try {
    const fetchRows = async lock => (await client.query(
        'SELECT * FROM miniwow_resources.development_tasks WHERE id = ANY($1::text[]) ORDER BY id'+lock,[ids])).rows
    await client.query('BEGIN')
    const before = await fetchRows(' FOR UPDATE')
    assert.deepEqual(before.map(r=>r.id),ids)
    const write = process.argv[2]==='--append'
    for (const r of before) {
        const line = stamp+' '+notes[r.id]+' 证据见 '+evidence
        if (r.progress_notes.includes(stamp)) {
            assert(r.progress_notes.includes(line))
            continue
        }
        if (write) {
            r.progress_notes = [r.progress_notes,line].filter(Boolean).join('\n')
            await client.query('UPDATE miniwow_resources.development_tasks SET progress_notes=$2, progress_updated_at=now() WHERE id=$1',[r.id,r.progress_notes])
        }
    }
    const verify = rows => {
        assert.equal(rows.length,before.length)
        for (const [i,r] of rows.entries()) {
            assert.deepEqual({...r, progress_updated_at:null},{...before[i],progress_updated_at:null})
        }
    }
    verify(await fetchRows(''))
    await client.query('COMMIT')
    const after = await fetchRows('')
    verify(after)
    const table=after.map(r=>[r.id,r.status,r.depends_on.join('、'),notes[r.id]].join('|'))
    if (write) await writeFile(new URL('BATCH-TICKETS.md',import.meta.url),
        '# 数据库提交后回读\n\n仅追加进展。已逐行比对定义、状态、依赖、历史进展、原证据及其他字段，排除更新时间。\n\n工单|状态|依赖|新增进展\n---|---|---|---\n'+table.join('\n')+'\n')
    console.log({write,count:after.length,blocked:after.filter(r=>r.status==='blocked').map(r=>r.id)})
} catch(e) {
    await client.query('ROLLBACK')
    throw e
} finally {
    client.release()
    await db.close()
}

