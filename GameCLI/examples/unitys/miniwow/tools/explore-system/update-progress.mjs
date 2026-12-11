import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    const before = (await client.query(
        'SELECT id,status,definition_sha256 FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE',
        ['MW-066'])).rows[0];
    if (before.definition_sha256 !== '070f6eea00f2009b2021f4cf700257963f29e2f2eecc40f0c78ef89116666c7e')
        throw new Error('Exploration definition changed; review before updating progress.');
    await client.query(`UPDATE miniwow_resources.development_tasks
        SET status='in_progress', assignee=$2, progress_notes=progress_notes || $3, progress_updated_at=now()
        WHERE id=$1 AND status='planned'`, ['MW-066', 'M integration/health/death; regions; explore_world; independent reviewer',
        '\n2026-12-10：明确完整实施授权；HEAD40fee36d及既有规划改动保留，66项定义check一致；已实际核来源并启动地区/等级/地图与HP实现、独立R准备。新用户档native7/typed3双保护UTC02:56:28，尚无独立运行签收，不标done。tools/explore-system/MECHANISMS.md。']);
    const after = (await client.query(
        'SELECT id,status,assignee,progress_updated_at FROM miniwow_resources.development_tasks WHERE id=$1',
        ['MW-066'])).rows[0];
    await client.query('COMMIT');
    console.log(JSON.stringify({before,after}));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
