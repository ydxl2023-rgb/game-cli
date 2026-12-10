import {readFile, mkdir, writeFile} from 'node:fs/promises';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const product = fileURLToPath(new URL('../../', import.meta.url));
const definition = '5430f333aeea1173d0d52aefefef82d4a159096ac7fdfcf48a14fa3f27c3f066';
const finalPath = 'tools/hospital-system/acceptance/FINAL-ACCEPTANCE-R.json';
const hash = raw => createHash('sha256').update(raw).digest('hex');
const requireTrue = (value, message) => { if (!value) throw new Error(message); };
const load = async relative => {
    const raw = await readFile(path.resolve(product, relative));
    return {raw, sha256: hash(raw), value: JSON.parse(raw)};
};
const checkedReference = async reference => {
    const result = await load(reference.path);
    requireTrue(result.sha256 === reference.sha256, `Evidence changed: ${reference.path}`);
    return result.value;
};

const final = await load(finalPath);
const report = final.value;
requireTrue(report.status === 'passed' && report.requiredCount === 48 && report.passedCount === 48,
    'The independent whole-system acceptance must pass all 48 required criteria.');
requireTrue(Array.isArray(report.openRequiredDefects) && report.openRequiredDefects.length === 0,
    'Required defects remain open.');
const manifest = await load(report.manifestPath);
requireTrue(manifest.sha256 === report.manifestSha256, 'Final candidate manifest changed.');
for (const entry of [...manifest.value.files, ...manifest.value.policyDependencies]) {
    const raw = await readFile(path.resolve(product, entry.path));
    requireTrue(raw.length === entry.bytes && hash(raw) === entry.sha256,
        `Frozen input changed: ${entry.path}`);
}
const matrix = await checkedReference(report.matrix);
requireTrue(report.matrix.currentCandidate === report.candidate && matrix.requiredCriteria === 48
    && matrix.passed === 48 && matrix.wholeSystemAccepted === true
    && matrix.cases.length === 48 && new Set(matrix.cases.map(item => item.id)).size === 48
    && matrix.cases.every(item => item.required && item.status === 'passed'),
    'The current independent matrix is incomplete.');
for (const category of ['functionality', 'originalProcessAndUi', 'codeConventions']) {
    const reference = report.signatures[category];
    requireTrue(reference.status === 'passed' && reference.candidate === report.candidate
        && reference.manifestSha256 === report.manifestSha256,
        `The ${category} signature is not for this accepted candidate.`);
    await checkedReference(reference);
}
const restored = report.restoration;
requireTrue(restored.canonicalNamespaceSha256 ===
    '6349b6d1dc7514ccb55e3eaeac48f5bf1fdeb947cfde99bbf6c83ee25ee6f6ea'
    && restored.nativeValueCount === 7 && restored.typedValueCount === 3
    && restored.mirrorSha256Verified === true && restored.stopped === true
    && restored.unpaused === true && restored.activeBackup === false,
    'The latest complete user namespace was not independently restored.');
await checkedReference(restored);
await checkedReference(report.evidenceIndex);
const rootAuditPath = 'client/Library/GameCLI/HospitalSystem/acceptance/final-root-readonly-audit.json';
const rootAudit = await load(rootAuditPath);
requireTrue(rootAudit.value.status === 'passed' && rootAudit.value.candidate === report.candidate
    && rootAudit.value.manifestSha256 === report.manifestSha256
    && rootAudit.value.independentFinalReportSha256 === final.sha256,
    'The root final read-only verification is missing or stale.');

const checked = {candidate: report.candidate, manifestSha256: report.manifestSha256,
    independentAcceptanceSha256: final.sha256, requiredCount: 48, passedCount: 48,
    currentInputsVerified: manifest.value.files.length, policyDependenciesVerified: manifest.value.policyDependencies.length,
    rootAuditSha256: rootAudit.sha256};
if (!process.argv.includes('--complete')) {
    console.log(JSON.stringify({status: 'ready-without-database-write', ...checked}));
    process.exit(0);
}

const db = await openDatabase();
const client = await db.pool.connect();
let before;
let after;
try {
    await client.query('BEGIN');
    before = (await client.query(`SELECT id,status,definition_sha256,progress_notes,completion_evidence
        FROM miniwow_resources.development_tasks WHERE id=$1 FOR UPDATE`, ['MW-065'])).rows[0];
    requireTrue(before?.definition_sha256 === definition, 'MW-065 definition changed; review before closing.');
    requireTrue(['in_progress', 'review', 'done'].includes(before.status), 'Unexpected MW-065 task state.');
    if (before.status !== 'done') {
        const evidence = [...new Set([...before.completion_evidence, finalPath,
            'tools/hospital-system/DELIVERY.md', 'tools/hospital-system/acceptance/FINAL-ACCEPTANCE-R.md',
            report.matrix.path, report.evidenceIndex.path, report.restoration.path, rootAuditPath,
            ...Object.values(report.signatures).map(item => item.path)])];
        const note = `\n2026-12-09：完整医院MW-065独立48/48通过，必需缺陷0，功能/原过程与UI/规范三类独立签字齐全。`
            + `最终${report.candidate} manifest SHA256 ${report.manifestSha256}，最终报告SHA256 ${final.sha256}。`
            + '支持1～200级/1050商品/六档、本人支付、容量3+1、自动3秒补10及完整生命周期。'
            + '主英雄沿合法首招历史检查点续跑治疗→60105；非主仅声明最小健康输入后真实消费治疗→再探索。'
            + '完整原生7值和typed3键双备份核对精确恢复，Unity停止；保留历史和失败原件。'
            + '不包含狩猎、完整区域探索、墓地或批量章节，不代签旧019/020。';
        await client.query(`UPDATE miniwow_resources.development_tasks SET status='done',
            progress_notes=progress_notes || $2, completion_evidence=$3::jsonb,
            progress_updated_at=now() WHERE id=$1`, ['MW-065', note, JSON.stringify(evidence)]);
    }
    after = (await client.query(`SELECT id,status,definition_sha256,completion_evidence,progress_updated_at
        FROM miniwow_resources.development_tasks WHERE id=$1`, ['MW-065'])).rows[0];
    await client.query('COMMIT');
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
const output = path.join(product, 'client/Library/GameCLI/HospitalSystem/task065-closeout.json');
await mkdir(path.dirname(output), {recursive: true});
await writeFile(output, JSON.stringify({checked, before, after, historicalTasksMutated: false}, null, 2));
console.log(JSON.stringify({output, status: after.status, ...checked, historicalTasksMutated: false}));
