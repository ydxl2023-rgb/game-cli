import {readFile, access, mkdir, writeFile} from 'node:fs/promises';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const product = fileURLToPath(new URL('../../', import.meta.url));
const reportPath = 'tools/hospital-system/acceptance/OLD-MW019-MW020-INDEPENDENT-R.json';
const raw = await readFile(path.join(product, reportPath));
const report = JSON.parse(raw);
const expected = {
    'MW-019': '7262802762f4b69c19ffc8a608164b889f2d50d05ebd20a5bcecd73978528509',
    'MW-020': '5450e5115c31e24ee545ca8e05c0d33b1bfa167d5a61d8a3c97357f5fe204c48'
};
const records = [];
if (report.candidate !== 'candidate06' || report.status !== 'passed-with-explicit-scope')
    throw new Error('The independent historical scope report is not accepted.');
for (const [id, definition] of Object.entries(expected)) {
    const scope = report[id];
    if (scope.definitionSha256 !== definition || scope.items.length !== 3
        || scope.items.some(item => item.status !== 'passed'))
        throw new Error(`All three independent criteria must pass for ${id}.`);
    for (const item of scope.items)
        for (const evidence of item.evidence)
            await access(path.join(product, evidence));
}

const db = await openDatabase();
const client = await db.pool.connect();
try {
    for (const [id, definition] of Object.entries(expected)) {
        await client.query('BEGIN');
        const before = (await client.query(`SELECT id,status,definition_sha256,progress_notes,
            completion_evidence FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE`, [id])).rows[0];
        if (!before || before.definition_sha256 !== definition)
            throw new Error(`Definition changed for ${id}; review before changing its status.`);
        if (!['review', 'in_progress', 'done'].includes(before.status))
            throw new Error(`Unexpected current task state for ${id}: ${before.status}`);
        if (before.status !== 'done') {
            const scope = report[id];
            const evidence = [...new Set([...before.completion_evidence, reportPath,
                'tools/hospital-system/acceptance/OLD-MW019-MW020-INDEPENDENT-R.md',
                ...scope.items.flatMap(item => item.evidence)])];
            const finding = scope.items.map(item => `${item.criterion}：${item.finding}`).join('；');
            const note = `\n2026-12-09：按本工单原definition三条分别独立验收通过并收口。${finding}`
                + ' 使用合法旧首招检查点续跑及明确机制输入；不宣称本轮从零开场或完整区域探索/狩猎/墓地。'
                + ` 独立报告${reportPath}，SHA256 ${createHash('sha256').update(raw).digest('hex')}。保留历史记录；不以MW-065代签。`;
            await client.query(`UPDATE miniwow_resources.development_tasks SET status='done',
                progress_notes=progress_notes || $2, completion_evidence=$3::jsonb,
                progress_updated_at=now() WHERE id=$1`, [id, note, JSON.stringify(evidence)]);
        }
        const after = (await client.query(`SELECT id,status,definition_sha256,completion_evidence,
            progress_updated_at FROM miniwow_resources.development_tasks WHERE id=$1`, [id])).rows[0];
        await client.query('COMMIT');
        records.push({id, before, after, independentCriteria: report[id].items});
    }
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
const output = path.join(product, 'client/Library/GameCLI/HospitalSystem/historical-task-closeout.json');
await mkdir(path.dirname(output), {recursive: true});
await writeFile(output, JSON.stringify({records, hospitalTaskMutated: false}, null, 2));
console.log(JSON.stringify({output, states: records.map(row => ({id: row.id, status: row.after.status})),
    hospitalTaskMutated: false}));
