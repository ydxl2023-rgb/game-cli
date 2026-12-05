import {readFile, writeFile, mkdir} from 'node:fs/promises';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const [id, status, note, ...evidence] = process.argv.slice(2);
if (!['MW-058', 'MW-027'].includes(id)
    || !['in_progress', 'review', 'done'].includes(status) || !note)
  throw Error('Provide this batch task, state and an evidence-backed note.');
if (status === 'done') {
  const summary = JSON.parse(await readFile(new URL('./acceptance/SUMMARY-' + id.slice(3) + '.json', import.meta.url), 'utf8'));
  if (summary.workOrder !== id || summary.implementationIndependent !== true || summary.passed !== true
      || summary.requiredFailed !== 0 || summary.requiredIncomplete !== 0
      || summary.requiredCount !== summary.requiredPassed)
    throw Error('Complete independent acceptance is required.');
}
const database = await openDatabase();
const client = await database.pool.connect();
try {
  await client.query('BEGIN');
  const before = (await client.query(
    'SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE', [id])).rows[0];
  if (!before) throw Error('Missing task');
  const combined = [...new Set([...before.completion_evidence, ...evidence])];
  await client.query(`UPDATE miniwow_resources.development_tasks
    SET status=$2, assignee=$3, progress_notes=progress_notes || $4,
        completion_evidence=$5::jsonb, progress_updated_at=now() WHERE id=$1`,
    [id, status, id === 'MW-058' ? 'M/A; R independent' : 'M; R independent',
      '\n2026-12-05 第三章：' + note, JSON.stringify(combined)]);
  const after = (await client.query(
    'SELECT * FROM miniwow_resources.development_tasks WHERE id=$1', [id])).rows[0];
  await client.query('COMMIT');
  const folder = new URL('../../client/Library/GameCLI/ChapterThree/database/', import.meta.url);
  await mkdir(folder, {recursive: true});
  await writeFile(new URL(id + '-' + Date.now() + '.json', folder), JSON.stringify({before, after}, null, 2));
  console.log(JSON.stringify({id, previousStatus: before.status, status: after.status}));
} catch (error) {
  await client.query('ROLLBACK');
  throw error;
} finally {
  client.release();
  await database.close();
}
