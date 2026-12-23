import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
const db=await openDatabase(), c=await db.pool.connect()
try{
 await c.query('BEGIN READ ONLY')
 await (await import('node:fs/promises')).writeFile(process.argv[2],JSON.stringify((await c.query('select * from miniwow_resources.development_tasks order by id')).rows))
 await c.query('ROLLBACK')
}finally{c.release();await db.close()}
