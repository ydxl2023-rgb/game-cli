import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    const before = (await client.query(
        'SELECT id,status,definition_sha256 FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE',
        ['MW-065'])).rows[0];
    if (before.definition_sha256 !== '5430f333aeea1173d0d52aefefef82d4a159096ac7fdfcf48a14fa3f27c3f066')
        throw new Error('Hospital definition changed; review before updating progress.');
    await client.query(`UPDATE miniwow_resources.development_tasks
        SET status='in_progress', assignee=$2, progress_notes=progress_notes || $3, progress_updated_at=now()
        WHERE id=$1 AND status='planned'`, ['MW-065', 'M integration; UI/reference development; independent R',
        '\n2026-12-09：明确授权完整医院实施，已复核HEAD/原工作区/check65项与依赖，按原方法核健康、逐英雄服务与当前事务；医院专属技能/完整48项独立矩阵已建立。尚未独立验收，不标done。tools/hospital-system/。']);
    const after = (await client.query(
        'SELECT id,status,assignee,progress_updated_at FROM miniwow_resources.development_tasks WHERE id=$1',
        ['MW-065'])).rows[0];
    await client.query('COMMIT');
    console.log(JSON.stringify({before,after}));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
