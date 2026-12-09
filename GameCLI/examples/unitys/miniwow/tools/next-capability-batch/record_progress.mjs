import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';
import {mkdir, writeFile} from 'node:fs/promises';

const notes = {
    'MW-061': '2026-12-06 能力批次：实际方法/事件身份/模式边界和原资源准备中。发现算法、号角取消失败策略、随机波次分配、金币分账税率及未知掉落裁剪未批准，不实施；完整副本税金及自然章节尚未通过。',
    'MW-028': '2026-12-06 能力批次：M已接60432原3036配置对话、修复前置及60002导航所有权，R开始独立自然前缀验证；C未决阻塞60330/60431，尚未通过第四章。能力与自然章节分开签收，不沿撤回单章停止边界。',
    'MW-029': '2026-12-06 能力批次：A隔离补101003/101004原配置/资源及通用随机目标；B隔离补30138 AutoUse→138、真实人数观察与获得恢复；M已接4→5→6源表。新能力/自然第五六章尚未独立通过，不能用夹具或库存英雄物品替代合法归属。'
};
if (!process.argv.includes('--apply')) {
    console.log(JSON.stringify({preview: true, notes}));
    process.exit(0);
}
const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    await client.query("SELECT pg_advisory_xact_lock(hashtext('miniwow-development-tasks'))");
    const marker = (await client.query("SELECT obj_description('miniwow_resources.development_tasks'::regclass) AS marker")).rows[0].marker;
    if (marker !== 'miniwow-development-tasks/v1') throw Error('Unexpected task table ownership.');
    const before = (await client.query('SELECT id,status,progress_notes FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[]) ORDER BY id', [Object.keys(notes)])).rows;
    if (before.some(row => !['planned', 'in_progress'].includes(row.status))) throw Error('Review concurrent progress before recording.');
    for (const [id, note] of Object.entries(notes)) {
        await client.query(`UPDATE miniwow_resources.development_tasks
            SET status='in_progress', assignee='M/A/B/R', progress_notes=progress_notes || E'\n' || $2,
                progress_updated_at=now() WHERE id=$1`, [id, note]);
    }
    const after = (await client.query('SELECT id,status,progress_notes FROM miniwow_resources.development_tasks WHERE id=ANY($1::text[]) ORDER BY id', [Object.keys(notes)])).rows;
    await client.query('COMMIT');
    const folder = new URL('../../client/Library/GameCLI/NextCapabilityBatch/', import.meta.url);
    await mkdir(folder, {recursive: true});
    await writeFile(new URL('database-start-progress.json', folder), JSON.stringify({before, after}, null, 2));
    console.log(JSON.stringify({updated: after.map(row => ({id: row.id, status: row.status})), doneUnchanged: true}));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
