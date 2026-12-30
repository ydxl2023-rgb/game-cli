import {openDatabase} from '../../../../../integrations/codex/server/database.mjs'
import fs from 'node:fs'
const db=await openDatabase()
try{
const tables=await db.pool.query("select table_name from information_schema.tables where table_schema='miniwow_resources' and table_name like '%task%'")
console.log(tables.rows)
const rows=(await db.pool.query("select * from miniwow_resources.development_tasks order by id")).rows
fs.writeFileSync('client/Library/GameCLI/Joint83030/'+(process.argv[2]||'baseline')+'.json',JSON.stringify(rows,null,2))
console.log(Object.keys(rows[0]))
for(const r of rows)if([42,82,30,45,49,53,57,60,63,76,77,79,80,37,40,83].includes(+r.id.slice(3))) console.log(r.id,r.status,r.title,r.depends_on)
}finally{await db.close()}


