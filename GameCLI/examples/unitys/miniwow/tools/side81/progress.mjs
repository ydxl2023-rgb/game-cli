import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
import fs from 'node:fs'
import assert from 'node:assert/strict'
const db=await openDatabase()
const local='client/Library/GameCLI/Side81/'
const original=JSON.parse(fs.readFileSync(local+'development_tasks.json'))
const old=original.find(x=>x.id==='MW-081')
const c=await db.pool.connect()
try{
  await c.query('begin')
  if(process.argv[2]==='record'){
    const note=fs.readFileSync('tools/side81/progress.txt','utf8').trim()
    const current=(await c.query("select * from miniwow_resources.development_tasks where id='MW-081' for update")).rows[0]
    assert.deepEqual(JSON.parse(JSON.stringify(current)),old)
    assert.equal(old.status,'planned')
    assert(note.includes('MW-081') && note.includes('未整单签收'))
    const paths=['tools/side81/DELIVERY.md','tools/side81/source/README.md','tools/side81/movies.csv','tools/side81/ledger.csv','tools/side81/ACCEPTANCE.md','tools/side81/R2.json']
    assert(paths.every(p=>fs.statSync(p).size>0))
    const result=await c.query(`UPDATE miniwow_resources.development_tasks SET status='in_progress',
      progress_notes=concat_ws(E'\\n',NULLIF(progress_notes,''),$1::text),
      completion_evidence=completion_evidence || $2::jsonb,progress_updated_at=now()
      WHERE id='MW-081' and status='planned' RETURNING definition_sha256`,[note,JSON.stringify(paths)])
    assert.equal(result.rows[0].definition_sha256,old.definition_sha256)
  }
  await c.query('commit')
  const rows=(await c.query('select * from miniwow_resources.development_tasks order by id')).rows
  fs.writeFileSync(local+'read-'+Date.now()+'.json',JSON.stringify(rows,null,2))
  console.log(rows.length,rows.filter(x=>x.status==='done').length,rows.filter(x=>x.status!=='done').map(x=>[x.id,x.status]))
  console.log('changed',rows.filter(x=>JSON.stringify(x)!==JSON.stringify(original.find(a=>a.id===x.id))).map(x=>x.id))
} catch(e){await c.query('rollback');throw e}finally{c.release();await db.close()}
