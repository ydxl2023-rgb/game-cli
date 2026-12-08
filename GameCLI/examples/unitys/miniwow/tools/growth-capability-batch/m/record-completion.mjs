import {openDatabase} from '../../../../../../integrations/codex/server/database.mjs';
import {createHash} from 'node:crypto';
import {readFile, writeFile, mkdir} from 'node:fs/promises';
import {fileURLToPath} from 'node:url';

const root = new URL('../../../', import.meta.url);
const evidencePath = 'tools/growth-capability-batch/acceptance/ACCEPTANCE-SUMMARY.json';
const summaryBytes = await readFile(new URL(evidencePath, root));
const summary = JSON.parse(summaryBytes);
const hash = bytes => createHash('sha256').update(bytes).digest('hex');
const expected = 'dce61a68450a2c68904eedc6bcfee838793d6b87982c792a8a5b5937082033a0';
const required = ['functionalPassed', 'uiMotionPassed', 'codeStylePassed',
    'exactUserNamespaceRestored', 'candidateUnchanged', 'stoppedUnpaused', 'productAcceptancePassed'];
for (const key of required) {
    if (summary[key] !== true)
        throw Error('Independent acceptance is incomplete: ' + key);
}
if (summary.computerUse !== false || summary.activeBackup !== false
    || summary.candidate?.manifestSha256 !== expected)
    throw Error('Independent acceptance identity, method or restoration differs.');

const manifestPath = 'client/Library/GameCLI/GrowthCapability/candidate07/manifest.json';
const manifestBytes = await readFile(new URL(manifestPath, root));
if (hash(manifestBytes) !== expected)
    throw Error('The accepted manifest differs.');
const manifest = JSON.parse(manifestBytes);
for (const row of manifest.files) {
    if (hash(await readFile(new URL(row.path, root))) !== row.sha256)
        throw Error('Accepted candidate changed: ' + row.path);
}

const seed = JSON.parse(await readFile(new URL('tools/development-tasks/tasks.json', root), 'utf8'));
const ids = ['MW-032', 'MW-033'];
const definitions = new Map(seed.tasks.filter(task => ids.includes(task.id))
    .map(task => [task.id, hash(JSON.stringify(task))]));
if (definitions.size !== 2)
    throw Error('The two current task definitions are missing.');
if (process.argv.slice(2).join(' ') !== '--execute') {
    console.log(JSON.stringify({ready: true, writes: false, ids, manifestSha256: expected}));
    process.exit(0);
}

const db = await openDatabase();
const client = await db.pool.connect();
const folder = new URL('client/Library/GameCLI/GrowthCapability/database/', root);
await mkdir(folder, {recursive: true});
const stamp = Date.now();
try {
    await client.query('BEGIN');
    await client.query("SELECT pg_advisory_xact_lock(hashtext('miniwow-development-tasks'))");
    const before = (await client.query(
        'SELECT * FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[]) ORDER BY id FOR UPDATE',
        [ids])).rows;
    if (before.length !== 2 || before.some(row => !['in_progress', 'review'].includes(row.status)
        || row.definition_sha256 !== definitions.get(row.id) || !Array.isArray(row.completion_evidence)))
        throw Error('Concurrent task state or definition changed; preserve it.');
    await writeFile(new URL('complete-before-' + stamp + '.json', folder),
        JSON.stringify({before, evidencePath, evidenceSha256: hash(summaryBytes)}, null, 2));
    const evidence = [{path: evidencePath, sha256: hash(summaryBytes),
        kind: 'Independent current functional/UI-motion/code acceptance with full user-save restoration',
        manifest: manifestPath, manifestSha256: expected}];
    const note = '2026-12-07：MW-032/033本批完整定义经独立功能、原过程/UI动态及代码规范验收通过；'
        + '候选07，未使用Computer Use，原用户完整namespace精确恢复。'
        + '只交付两项和五条代表任务，不签第七章、不自动开下一批。'
        + '证据：' + evidencePath + '；tools/growth-capability-batch/DELIVERY.md。';
    await client.query(`UPDATE miniwow_resources.development_tasks
        SET status='done', assignee='M/A/B; independent R and media reviewer',
            progress_notes=progress_notes || E'\n' || $2,
            completion_evidence=completion_evidence || $3::jsonb, progress_updated_at=now()
        WHERE id=ANY($1::text[])`, [ids, note, JSON.stringify(evidence)]);
    const after = (await client.query(
        'SELECT * FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[]) ORDER BY id', [ids])).rows;
    if (after.some(row => row.status !== 'done' || row.definition_sha256 !== definitions.get(row.id)))
        throw Error('Completion readback differs.');
    await client.query('COMMIT');
    const result = {committed: true, ids, manifestSha256: expected,
        evidencePath, evidenceSha256: hash(summaryBytes), before, after};
    await writeFile(new URL('complete-' + stamp + '.json', folder), JSON.stringify(result, null, 2));
    await writeFile(new URL('tools/growth-capability-batch/DATABASE-CLOSEOUT.json', root),
        JSON.stringify({committed: true, ids, manifestSha256: expected,
            independentEvidence: evidencePath, independentEvidenceSha256: hash(summaryBytes),
            rawTransaction: fileURLToPath(new URL('complete-' + stamp + '.json', folder)),
            statuses: after.map(row => ({id: row.id, status: row.status,
                definitionSha256: row.definition_sha256}))}, null, 2) + '\n');
    console.log(JSON.stringify(after.map(row => ({id: row.id, status: row.status}))));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
