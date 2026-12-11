import {readFile, writeFile, mkdir} from 'node:fs/promises';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const [status, note, ...evidence] = process.argv.slice(2);
if (!['in_progress', 'review', 'done'].includes(status) || !note)
  throw Error('Provide an explicit MW-026 status and evidence-backed note.');
if (status === 'done') {
  const report = JSON.parse(await readFile(new URL('./acceptance/SUMMARY.json', import.meta.url), 'utf8'));
  if (report.passed !== true || report.requiredFailed !== 0 || report.requiredIncomplete !== 0)
    throw Error('Independent second-chapter acceptance has not passed.');
}
const db = await openDatabase();
const client = await db.pool.connect();
try {
  await client.query('BEGIN');
  const before = (await client.query(
    'SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE', ['MW-026'])).rows[0];
  if (!before) throw Error('Missing MW-026 definition');
  const combined = [...new Set([...before.completion_evidence, ...evidence])];
  await client.query(`UPDATE miniwow_resources.development_tasks
    SET status=$2, progress_notes=progress_notes || $3, completion_evidence=$4::jsonb, progress_updated_at=now()
    WHERE id=$1`, ['MW-026', status, '\n2026-12-03 第二章：' + note, JSON.stringify(combined)]);
  const after = (await client.query(
    'SELECT * FROM miniwow_resources.development_tasks WHERE id=$1', ['MW-026'])).rows[0];
  await client.query('COMMIT');
  const folder = new URL('../../client/Library/GameCLI/ChapterTwo/', import.meta.url);
  await mkdir(folder, {recursive: true});
  await writeFile(new URL('database-progress-' + Date.now() + '.json', folder),
    JSON.stringify({before, after}, null, 2));
  console.log(JSON.stringify({id: after.id, previousStatus: before.status, status: after.status}));
} catch (error) {
  await client.query('ROLLBACK');
  throw error;
} finally {
  client.release();
  await db.close();
}
