import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';
import {writeFile} from 'node:fs/promises';
const db=await openDatabase(), c=await db.pool.connect();
try {
 await c.query('BEGIN READ ONLY');
 const snapshot={};
 for(const nm of ['assets','exports','sources','annotations','scene_imports']){
  if((await c.query("select to_regclass($1) as reg",['miniwow_resources.'+nm])).rows[0].reg)
   snapshot[nm]=Number((await c.query('select count(*) as n from miniwow_resources.'+nm)).rows[0].n)
 }
 snapshot.byType=(await c.query("select payload->>'type' as type,payload->>'status' as status,count(*) as n from miniwow_resources.assets group by 1,2 order by 1,2")).rows;
 if(snapshot.scene_imports)snapshot.main=(await c.query("select source_asset_id,payload->>'unityPath' as path from miniwow_resources.scene_imports order by source_asset_id")).rows;
 await c.query('ROLLBACK');
 await writeFile(new URL('asset-index.json',import.meta.url),JSON.stringify(snapshot,null,2));
} finally { c.release();await db.close() }
