// Record the authorized current remediation without erasing historical acceptance evidence.
import {writeFile} from 'node:fs/promises';
import {openDatabase} from '../../../../../../../integrations/codex/server/database.mjs';

const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    const marker = (await client.query("SELECT obj_description('miniwow_resources.development_tasks'::regclass) AS marker")).rows[0].marker;
    if (marker !== 'miniwow-development-tasks/v1') throw new Error('Task table ownership mismatch');
    const before = (await client.query('SELECT * FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE', ['MW-024'])).rows[0];
    if (!before) throw new Error('MW-024 missing');
    await writeFile(new URL('./task-status-before-current-remediation.json', import.meta.url), JSON.stringify(before, null, 2));
    const note = '2026-12-02 当前整改状态更正：历史done证明当时的功能和局部验收，不证明后续逐帧复核整体一致。原CommonItem等级/白框/留白/底板与传送像素单位、顺序等待、异步开窗和加载淡出已修复；final12（1852文件，SHA84afe66ce89822c77d0ebe770a62c6f1ef17c45882801a4b43a5b8ee7b79d8f9）正在独立复验，尚未整体签收。当前完整1540帧77.819秒开发录制通过强局65/58/44、回城19000、手领19400和重复领取防重，不能替代独立复验。外部CurveSampler和完整攻击/受击/VFX逐帧一致仍未证明。原存档49841未恢复，当前d4b双不可变备份及逐次Restore/stop/外部校验保护有效。目标仍止于首关，不推进后续MW。';
    const evidence = [
        'tools/first-battle/fidelity/exact/GOAL-AUDIT-20261202.md',
        'tools/first-battle/fidelity/exact/CANDIDATE-native-final12.json',
        'tools/first-battle/fidelity/acceptance/independent-final11-dispatch/REVIEW.md',
        'tools/first-battle/fidelity/acceptance/dev-map-items-transition-3/summary.json'
    ];
    const combined = [...new Set([...(before.completion_evidence ?? []), ...evidence])];
    const after = (await client.query(`UPDATE miniwow_resources.development_tasks
        SET status='in_progress', progress_notes=$2, completion_evidence=$3::jsonb, progress_updated_at=now()
        WHERE id=$1 RETURNING id,status,progress_notes,completion_evidence,progress_updated_at`,
        ['MW-024', `${before.progress_notes}\n${note}`, JSON.stringify(combined)])).rows[0];
    await client.query('COMMIT');
    await writeFile(new URL('./task-status-current-remediation.json', import.meta.url), JSON.stringify(after, null, 2));
    console.log(JSON.stringify({id: after.id, status: after.status, historicalEvidencePreserved: true, updatedAt: after.progress_updated_at}));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
