import {readFile, writeFile, mkdir} from 'node:fs/promises';
import {createHash} from 'node:crypto';
import {resolve, relative} from 'node:path';
import {fileURLToPath} from 'node:url';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
const args = process.argv.slice(2);
const option = name => args[args.indexOf(name) + 1];
if (!args.includes('--summary') || !args.includes('--manifest') || !args.includes('--note'))
    throw Error('Supply independent summary, frozen manifest and factual note files.');
const summaryPath = resolve(option('--summary'));
const manifestPath = resolve(option('--manifest'));
const summary = JSON.parse(await readFile(summaryPath, 'utf8'));
const note = (await readFile(resolve(option('--note')), 'utf8')).trim();
const allowed = new Set(['MW-061', 'MW-028', 'MW-029', 'MW-031']);
const candidateSha256 = createHash('sha256').update(await readFile(manifestPath)).digest('hex');
if (!allowed.has(summary.workOrder) || !note || summary.implementationIndependent !== true
    || summary.passed !== true || summary.requiredFailed !== 0 || summary.requiredIncomplete !== 0
    || !(summary.requiredCount > 0) || summary.requiredCount !== summary.requiredPassed
    || summary.candidateSha256 !== candidateSha256)
    throw Error('Complete independent acceptance of this frozen candidate is required.');
if (summary.workOrder === 'MW-031' && summary.MW031NewArchiveConditionSatisfied !== true)
    throw Error('The genuine new archive condition is required for MW-031.');
const evidence = [summaryPath, manifestPath];
if (args.includes('--evidence')) {
    for (let index = args.indexOf('--evidence') + 1; index < args.length && !args[index].startsWith('--'); index++)
        evidence.push(args[index]);
}
const paths = [];
for (const entry of evidence) {
    const path = resolve(entry);
    const productPath = relative(root, path).replaceAll('\\', '/');
    if (productPath.startsWith('../'))
        throw Error('Evidence must belong to this product.');
    await readFile(path);
    paths.push(productPath);
}
if (!args.includes('--apply')) {
    console.log(JSON.stringify({preview: true, workOrder: summary.workOrder, candidateSha256, evidence: paths}));
    process.exit(0);
}
const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    await client.query("SELECT pg_advisory_xact_lock(hashtext('miniwow-development-tasks'))");
    const marker = (await client.query(
        "SELECT obj_description('miniwow_resources.development_tasks'::regclass) AS marker")).rows[0].marker;
    if (marker !== 'miniwow-development-tasks/v1')
        throw Error('Unexpected task ownership.');
    const before = (await client.query(
        'SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE', [summary.workOrder])).rows[0];
    if (!before || !['planned', 'in_progress', 'review', 'done'].includes(before.status))
        throw Error('Inspect current task progress before changing completion status.');
    if ((summary.definition_sha256 ?? summary.definitionSha256) !== before.definition_sha256)
        throw Error('The independent summary must cover the current task definition.');
    const combined = [...new Set([...before.completion_evidence, ...paths])];
    const after = (await client.query(`UPDATE miniwow_resources.development_tasks
        SET status='done', assignee='M/A/B; R independent',
            progress_notes=progress_notes || E'\n' || $2,
            completion_evidence=$3::jsonb, progress_updated_at=now()
        WHERE id=$1 RETURNING *`, [summary.workOrder, note, JSON.stringify(combined)])).rows[0];
    if (after.definition_sha256 !== before.definition_sha256)
        throw Error('Acceptance must not modify task definitions.');
    await client.query('COMMIT');
    const output = resolve(root, 'client/Library/GameCLI/DungeonTaxBatch/database');
    await mkdir(output, {recursive: true});
    await writeFile(resolve(output, summary.workOrder + '-accepted-' + Date.now() + '.json'),
        JSON.stringify({candidateSha256, before, after}, null, 2) + '\n');
    console.log(JSON.stringify({id: summary.workOrder, previousStatus: before.status, status: after.status}));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
