import {readFile, writeFile, mkdir} from 'node:fs/promises';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const [id, status, note, ...evidence] = process.argv.slice(2);
if (!['MW-059', 'MW-062', 'MW-060', 'MW-063'].includes(id)
    || !['in_progress', 'review', 'blocked', 'done'].includes(status) || !note)
  throw Error('Provide a scoped task, explicit state and evidence-backed note.');
if (status === 'done') {
  const summary = JSON.parse(await readFile(new URL('./acceptance/SUMMARY-' + id.slice(3) + '.json', import.meta.url), 'utf8'));
  if (summary.workOrder !== id || summary.implementationIndependent !== true || summary.passed !== true
      || summary.requiredFailed !== 0 || summary.requiredIncomplete !== 0
      || summary.requiredCount !== summary.requiredPassed
      || summary.cases.some(item => item.status !== 'passed' && item.status !== 'not-applicable'))
    throw Error('This task lacks complete independent acceptance.');
}
const database = await openDatabase();
const client = await database.pool.connect();
try {
  await client.query('BEGIN');
  const before = (await client.query(
    'SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE', [id])).rows[0];
  if (!before) throw Error('Missing task');
  if (id === 'MW-063' && status === 'in_progress') {
    const dependencies = (await client.query(
      'SELECT id,status FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[])',
      [before.depends_on])).rows;
    if (dependencies.length !== before.depends_on.length || dependencies.some(row => row.status !== 'done'))
      throw Error('MW-063 implementation prerequisites have not passed.');
  }
  const combined = [...new Set([...before.completion_evidence, ...evidence])];
  await client.query(`UPDATE miniwow_resources.development_tasks
    SET status=$2, assignee=$3, progress_notes=progress_notes || $4,
        completion_evidence=$5::jsonb, progress_updated_at=now() WHERE id=$1`,
    [id, status, id === 'MW-059' || id === 'MW-063' ? 'M/A' : 'M/B',
      '\n2026-12-04 多人编队与101002：' + note, JSON.stringify(combined)]);
  const after = (await client.query(
    'SELECT * FROM miniwow_resources.development_tasks WHERE id=$1', [id])).rows[0];
  await client.query('COMMIT');
  const folder = new URL('../../client/Library/GameCLI/MultiPartyBattle/database/', import.meta.url);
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
