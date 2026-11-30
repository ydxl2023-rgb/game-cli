import {createHash} from 'node:crypto';
import {mkdir, readFile, writeFile} from 'node:fs/promises';
import {join, basename} from 'node:path';
import {pathToFileURL} from 'node:url';
import {openDatabase} from '../server/database.mjs';
import {schemaSql} from '../server/templates.mjs';
import {projectUiSchema} from '../server/project-ui.mjs';
import {templateScriptsSchema} from '../server/template-scripts.mjs';
import {workspaceSchema} from '../server/workspace-schema.mjs';
import {standardAnimationsSchema} from '../server/standard-animations.mjs';
import {templateDraftSchema} from '../server/template-editor.mjs';
import {unityBindingSchema} from '../server/unity-bindings.mjs';
import {designChatSchema} from '../server/design-chat.mjs';

export const sha256 = value => createHash('sha256').update(value).digest('hex');
const columns = {
  template_categories: ['id','name','sort'],
  template_groups: ['category_id','id','name','sort'],
  templates: ['id','category_id','name','description','sort','version','payload','created_at','updated_at','group_id','scripts','deprecated_at'],
  template_versions: ['template_id','version','name','category_id','payload','scripts','created_at'],
  standard_animations: ['id','version','name','category','status','definition','sha256','created_by','created_at'],
};
const baseExtras = `
CREATE TABLE gamecli_ui.template_groups(category_id text REFERENCES gamecli_ui.template_categories(id),id text NOT NULL,name text NOT NULL,sort integer NOT NULL DEFAULT 0,PRIMARY KEY(category_id,id));
ALTER TABLE gamecli_ui.templates ADD COLUMN group_id text NOT NULL DEFAULT 'general';
ALTER TABLE gamecli_ui.templates ADD CONSTRAINT templates_group_fk FOREIGN KEY(category_id,group_id) REFERENCES gamecli_ui.template_groups(category_id,id);
CREATE TABLE gamecli_ui.assets(id text PRIMARY KEY,mime text NOT NULL,body bytea NOT NULL,source_path text NOT NULL,created_at timestamptz NOT NULL DEFAULT now());`;

export function collectHashes(value, result = new Set()) {
  if (typeof value === 'string') for (const match of value.matchAll(/\b[a-f0-9]{64}\b/g)) result.add(match[0]);
  else if (value && typeof value === 'object') for (const item of Object.values(value)) collectHashes(item,result);
  return result;
}
function canonical(value) {
  if (Array.isArray(value)) return value.map(canonical);
  if (value && typeof value === 'object') return Object.fromEntries(Object.keys(value).sort().map(k=>[k,canonical(value[k])]));
  return value;
}
const digest = value => sha256(JSON.stringify(canonical(value)));
async function rows(client, table) {
  return (await client.query(`SELECT ${columns[table].join(',')} FROM gamecli_ui.${table} ORDER BY 1,2`)).rows;
}
async function insert(client, table, records) {
  const names=columns[table];
  for(const record of records) await client.query(`INSERT INTO gamecli_ui.${table}(${names.join(',')}) VALUES(${names.map((_,i)=>'$'+(i+1)).join(',')})`,names.map(k=>record[k]));
}
export async function exportLibrary(directory, connect = openDatabase) {
  await mkdir(directory,{recursive:false});
  await mkdir(join(directory,'blobs'));
  const db=await connect(), client=await db.pool.connect();
  try {
    await client.query('BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY');
    const snapshot={format:'gamecli-library/1',createdAt:new Date().toISOString(),postgres:(await client.query('SHOW server_version')).rows[0].server_version,tables:{},assets:[],configurations:[]};
    for(const table of Object.keys(columns)) snapshot.tables[table]=await rows(client,table);
    snapshot.tables.standard_animations=snapshot.tables.standard_animations.filter(r=>r.status==='published').map(r=>({...r,created_by:'distribution'}));
    const hashes=collectHashes([snapshot.tables.templates,snapshot.tables.template_versions,snapshot.tables.standard_animations]);
    for(const table of ['assets','configuration_assets']) {
      const ids=(await client.query(`SELECT id FROM gamecli_ui.${table} ORDER BY id`)).rows.filter(r=>hashes.has(r.id));
      for(const {id} of ids) {
        const row=(await client.query(`SELECT * FROM gamecli_ui.${table} WHERE id=$1`,[id])).rows[0];
        if(sha256(row.body)!==id) throw Error('Asset hash mismatch: '+id);
        await writeFile(join(directory,'blobs',id),row.body);
        if(table==='assets') snapshot.assets.push({id,mime:row.mime,source_path:basename(row.source_path.replaceAll('\\','/')),created_at:row.created_at});
        else snapshot.configurations.push({id,created_at:row.created_at});
      }
    }
    // Explicit image, font and configuration references must never silently disappear.
    const available=new Set([...snapshot.assets,...snapshot.configurations].map(r=>r.id));
    for(const row of [...snapshot.tables.templates,...snapshot.tables.template_versions]) {
      for(const node of row.payload?.design?.nodes??[]) for(const key of ['image','fontAsset']) if(/^[a-f0-9]{64}$/.test(node[key]??'')&&!available.has(node[key])) throw Error('Missing '+key+': '+node[key]);
      for(const table of row.payload?.configurations?.tables??[]) if(!available.has(table.source.assetId)) throw Error('Missing configuration: '+table.name);
    }
    await client.query('COMMIT');
    await writeFile(join(directory,'library.json'),JSON.stringify(snapshot));
    return {templates:snapshot.tables.templates.length,versions:snapshot.tables.template_versions.length,assets:snapshot.assets.length,configurations:snapshot.configurations.length};
  } catch(error) {await client.query('ROLLBACK');throw error;} finally {client.release();await db.close();}
}

export async function importLibrary(directory, actor='local', connect=openDatabase) {
  const raw=await readFile(join(directory,'library.json'),'utf8'), snapshot=JSON.parse(raw), receipt=sha256(raw);
  if(snapshot.format!=='gamecli-library/1') throw Error('Unsupported library format');
  // Validate all bytes before opening a write transaction.
  for(const item of [...snapshot.assets,...snapshot.configurations]) {
    if(!/^[a-f0-9]{64}$/.test(item.id)||sha256(await readFile(join(directory,'blobs',item.id)))!==item.id) throw Error('Invalid library blob');
  }
  const db=await connect(), client=await db.pool.connect();
  try {
    await client.query('BEGIN');
    await client.query("SELECT pg_advisory_xact_lock(716002134)");
    const existing=(await client.query("SELECT to_regnamespace('gamecli_ui') AS value")).rows[0].value;
    if(existing) {
      if(!(await client.query("SELECT to_regclass('gamecli_ui.distribution_receipt') AS value")).rows[0].value) throw Error('目标数据库已有 GameCLI 数据，拒绝覆盖。请使用新的独立数据库。');
      const old=(await client.query('SELECT hash FROM gamecli_ui.distribution_receipt')).rows[0];
      if(old?.hash!==receipt) throw Error('目标库属于另一个版本，拒绝覆盖。');
      await client.query('ROLLBACK');
      return {alreadyInstalled:true,receipt};
    }
    await client.query(schemaSql+baseExtras+templateScriptsSchema+projectUiSchema+standardAnimationsSchema);
    for(const table of ['template_categories','template_groups','templates']) await insert(client,table,snapshot.tables[table]);
    await client.query(workspaceSchema+templateDraftSchema+unityBindingSchema+designChatSchema);
    for(const table of ['template_versions','standard_animations']) await insert(client,table,snapshot.tables[table]);
    for(const item of snapshot.assets) await client.query('INSERT INTO gamecli_ui.assets(id,mime,body,source_path,created_at) VALUES($1,$2,$3,$4,$5)',[item.id,item.mime,await readFile(join(directory,'blobs',item.id)),item.source_path,item.created_at]);
    for(const item of snapshot.configurations) await client.query('INSERT INTO gamecli_ui.configuration_assets(id,body,created_at) VALUES($1,$2,$3)',[item.id,await readFile(join(directory,'blobs',item.id)),item.created_at]);
    await client.query('INSERT INTO gamecli_ui.template_admins(actor) VALUES($1)',[actor]);
    await client.query('CREATE TABLE gamecli_ui.distribution_receipt(hash text PRIMARY KEY,installed_at timestamptz NOT NULL DEFAULT now())');
    await client.query('INSERT INTO gamecli_ui.distribution_receipt(hash) VALUES($1)',[receipt]);
    await client.query('COMMIT');
    return {alreadyInstalled:false,receipt};
  } catch(error) {await client.query('ROLLBACK');throw error;} finally {client.release();await db.close();}
}

export async function verifyLibrary(directory, connect=openDatabase) {
  const snapshot=JSON.parse(await readFile(join(directory,'library.json'),'utf8')), db=await connect(),client=await db.pool.connect();
  try {
    await client.query('BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY');
    for(const table of Object.keys(columns)) {
      const actual=JSON.parse(JSON.stringify(await rows(client,table)));
      if(digest(actual)!==digest(snapshot.tables[table])) throw Error('数据库与安装快照不一致: '+table);
    }
    for(const [table,items] of [['assets',snapshot.assets],['configuration_assets',snapshot.configurations]]) for(const item of items) {
      const row=(await client.query(`SELECT body FROM gamecli_ui.${table} WHERE id=$1`,[item.id])).rows[0];
      if(!row||sha256(row.body)!==item.id) throw Error('数据库资源损坏: '+item.id);
    }
    await client.query('COMMIT');
    return {passed:true,templates:snapshot.tables.templates.length,versions:snapshot.tables.template_versions.length,assets:snapshot.assets.length,configurations:snapshot.configurations.length};
  } finally {client.release();await db.close();}
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href) {
  const [command,directory,actor]=process.argv.slice(2);
  if(!directory||!['export','import','verify'].includes(command)) throw Error('Usage: distribution-db.mjs export|import|verify DIRECTORY [ACTOR]');
  const fn={export:exportLibrary,import:importLibrary,verify:verifyLibrary}[command];
  console.log(JSON.stringify(await fn(directory,command==='import'?actor:undefined)));
}
