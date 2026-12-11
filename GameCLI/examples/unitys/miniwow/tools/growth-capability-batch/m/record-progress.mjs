import {openDatabase} from '../../../../../../integrations/codex/server/database.mjs';
import {mkdir, writeFile} from 'node:fs/promises';

const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    await client.query("SELECT pg_advisory_xact_lock(hashtext('miniwow-development-tasks'))");
    const ids = ['MW-032', 'MW-033'];
    const before = (await client.query('SELECT * FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[]) ORDER BY id', [ids])).rows;
    if (before.length !== 2 || before.some(row => !['planned', 'in_progress'].includes(row.status)))
        throw Error('Unexpected current batch state; preserve concurrent delivery.');
    const note = '2026-12-07：当前批次已实际开工；核原方法/源表，已集成手动探索等级、持续采集产出、通用建筑条件/事务、绿武配置与绿色副本原五波；尚在开发集成，未独立验收，不标done。证据：tools/growth-capability-batch/。';
    await client.query(`UPDATE miniwow_resources.development_tasks
        SET status='in_progress',assignee='M/A/B; independent R',
            progress_notes=progress_notes || E'\n' || $2,progress_updated_at=now()
        WHERE id=ANY($1::text[]) AND strpos(progress_notes,$2)=0`, [ids, note]);
    const after = (await client.query('SELECT * FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[]) ORDER BY id', [ids])).rows;
    await client.query('COMMIT');
    const folder = new URL('../../../client/Library/GameCLI/GrowthCapability/database/', import.meta.url);
    await mkdir(folder, {recursive: true});
    await writeFile(new URL('start-' + Date.now() + '.json', folder), JSON.stringify({before, after}, null, 2));
    console.log(JSON.stringify(after.map(row => ({id: row.id,status: row.status,definition: row.definition_sha256}))));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
