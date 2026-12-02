import {readFile} from 'node:fs/promises';
import {createHash} from 'node:crypto';
import {openDatabase} from 'file:///G:/Works/GameCLI/GameCLI/integrations/codex/server/database.mjs';
const records=JSON.parse(await readFile(new URL('./assets.json',import.meta.url),'utf8'));
const db=await openDatabase();const client=await db.pool.connect();
try {
 await client.query('BEGIN');
 for(const asset of Object.values(records)) {
  const body=await readFile(asset.path);
  if(createHash('sha256').update(body).digest('hex')!==asset.id) throw Error('Source asset changed');
  await client.query('INSERT INTO gamecli_ui.assets(id,mime,body,source_path) VALUES($1,$2,$3,$4) ON CONFLICT(id) DO NOTHING',[asset.id,'image/png',body,asset.path]);
 }
 await client.query('COMMIT');console.log('Imported 5 unchanged legacy images; no templates modified.');
} catch(e){await client.query('ROLLBACK');throw e;} finally{client.release();await db.close();}
