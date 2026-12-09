import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';
import {readFile, writeFile, mkdir} from 'node:fs/promises';

const index = process.argv.indexOf('--notes');
if (index < 0) throw Error('Supply the reviewed factual notes file.');
const notes = JSON.parse(await readFile(process.argv[index + 1], 'utf8'));
const allowed = new Set(['MW-061', 'MW-028', 'MW-029', 'MW-031']);
if (Object.keys(notes).some(id => !allowed.has(id))) throw Error('Outside current delivery scope.');
if (!process.argv.includes('--apply')) {
    console.log(JSON.stringify({preview: true, notes, statusChanges: false}));
    process.exit(0);
}
const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    await client.query("SELECT pg_advisory_xact_lock(hashtext('miniwow-development-tasks'))");
    const marker = (await client.query("SELECT obj_description('miniwow_resources.development_tasks'::regclass) AS marker")).rows[0].marker;
    if (marker !== 'miniwow-development-tasks/v1') throw Error('Unexpected task table ownership.');
    const query = 'SELECT id,status,definition_sha256,progress_notes FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[]) ORDER BY id';
    const before = (await client.query(query, [Object.keys(notes)])).rows;
    for (const [id, note] of Object.entries(notes)) {
        await client.query(`UPDATE miniwow_resources.development_tasks
            SET progress_notes=progress_notes || E'\n' || $2, progress_updated_at=now()
            WHERE id=$1 AND strpos(progress_notes,$2)=0`, [id, note]);
    }
    const after = (await client.query(query, [Object.keys(notes)])).rows;
    if (after.some((row, offset) => row.status !== before[offset].status
        || row.definition_sha256 !== before[offset].definition_sha256)) throw Error('Unexpected concurrent state change.');
    await client.query('COMMIT');
    const folder = new URL('../../client/Library/GameCLI/DungeonTaxBatch/', import.meta.url);
    await mkdir(folder, {recursive: true});
    await writeFile(new URL('database-progress-' + Date.now() + '.json', folder), JSON.stringify({before, after}, null, 2));
    console.log(JSON.stringify({recorded: after.map(row => ({id: row.id, status: row.status})), statusChanges: false}));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
