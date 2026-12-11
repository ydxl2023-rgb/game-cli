import {readFile, writeFile} from 'node:fs/promises';
import {createHash} from 'node:crypto';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

// Record delivery facts without changing task definitions or completion status.
const notes = JSON.parse(await readFile(new URL('./delivery-progress-notes.json', import.meta.url), 'utf8'));
const allowed = new Set(['MW-061', 'MW-028', 'MW-029', 'MW-031']);
if (Object.keys(notes).some(id => !allowed.has(id)) || Object.values(notes).some(note => !note.trim()))
    throw Error('Unexpected task or empty delivery note.');
if (!process.argv.includes('--apply')) {
    console.log(JSON.stringify({preview: true, statusChanges: false, notes}, null, 2));
    process.exit(0);
}
const candidateOption = process.argv.indexOf('--candidate');
const candidateLabel = candidateOption >= 0 ? process.argv[candidateOption + 1] : '';
if (!/^next-capability-candidate-\d{2}$/.test(candidateLabel))
    throw Error('Specify the independently reviewed delivery candidate with --candidate.');
const candidateUrl = new URL(`../../client/Library/GameCLI/MultiPartyBattle/${candidateLabel}/manifest.json`, import.meta.url);
const candidateSha256 = createHash('sha256').update(await readFile(candidateUrl)).digest('hex');
const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    await client.query("SELECT pg_advisory_xact_lock(hashtext('miniwow-development-tasks'))");
    const marker = (await client.query("SELECT obj_description('miniwow_resources.development_tasks'::regclass) AS marker")).rows[0].marker;
    if (marker !== 'miniwow-development-tasks/v1') throw Error('Unexpected task table ownership.');
    const select = 'SELECT id,status,definition_sha256,progress_notes FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[]) ORDER BY id';
    const before = (await client.query(select, [Object.keys(notes)])).rows;
    if (before.length !== Object.keys(notes).length || before.some(row => !['planned', 'in_progress'].includes(row.status)))
        throw Error('Review concurrent task progress before recording.');
    for (const [id, note] of Object.entries(notes)) {
        await client.query(`UPDATE miniwow_resources.development_tasks
            SET progress_notes=progress_notes || E'\n' || $2, progress_updated_at=now()
            WHERE id=$1 AND strpos(progress_notes,$2)=0`, [id, note]);
    }
    const after = (await client.query(select, [Object.keys(notes)])).rows;
    if (after.some((row, index) => row.status !== before[index].status || row.definition_sha256 !== before[index].definition_sha256))
        throw Error('Delivery notes must not change definitions or status.');
    await client.query('COMMIT');
    await writeFile(new URL('../../client/Library/GameCLI/NextCapabilityBatch/database-final-progress.json', import.meta.url),
        JSON.stringify({candidateSha256, before, after, statusChanges: false}, null, 2));
    console.log(JSON.stringify({recorded: after.map(row => ({id: row.id, status: row.status})), candidateSha256, statusChanges: false}));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
