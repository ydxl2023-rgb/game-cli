import {readFile, writeFile, mkdir} from 'node:fs/promises';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

// Scoped progress/evidence changes only; definitions and prior evidence remain intact.
const input = JSON.parse(await readFile(new URL('./progress.json', import.meta.url), 'utf8'));
const allowed = new Set(['MW-015', 'MW-017', 'MW-024', 'MW-025']);
const db = await openDatabase();
const client = await db.pool.connect();
try {
  await client.query('BEGIN');
  const changes = [];
  for (const row of input) {
    if (!allowed.has(row.id) || !['in_progress', 'review', 'done'].includes(row.status) || !row.note)
      throw Error('Invalid closeout progress entry');
    const before = (await client.query('SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE', [row.id])).rows[0];
    if (!before) throw Error('Missing task ' + row.id);
    const evidence = row.evidence ?? [];
    if (!Array.isArray(evidence) || evidence.some(path => typeof path !== 'string' || !path))
      throw Error('Invalid closeout evidence paths');
    const combinedEvidence = [...new Set([...before.completion_evidence, ...evidence])];
    const note = '\n2026-12-02 首章收尾：' + row.note;
    await client.query(`UPDATE miniwow_resources.development_tasks
      SET status=$2, progress_notes=progress_notes || $3, completion_evidence=$4::jsonb, progress_updated_at=now()
      WHERE id=$1`, [row.id, row.status, note, JSON.stringify(combinedEvidence)]);
    const after = (await client.query('SELECT * FROM miniwow_resources.development_tasks WHERE id=$1', [row.id])).rows[0];
    changes.push({id: row.id, previousStatus: before.status, status: row.status, note: row.note, before, after});
  }
  await client.query('COMMIT');
  const folder = new URL('../../client/Library/GameCLI/ChapterOneCloseout/', import.meta.url);
  await mkdir(folder, {recursive: true});
  await writeFile(new URL('database-progress-' + Date.now() + '.json', folder), JSON.stringify(changes, null, 2));
  console.log(JSON.stringify(changes, null, 2));
} catch (error) {
  await client.query('ROLLBACK');
  throw error;
} finally {
  client.release();
  await db.close();
}
