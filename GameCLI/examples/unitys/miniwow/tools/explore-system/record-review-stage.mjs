import {readFile} from 'node:fs/promises';
import {createHash} from 'node:crypto';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';

const raw = await readFile(process.argv[2]);
const manifest = JSON.parse(raw);
if (manifest.stage !== 'final-candidate' || manifest.independentAcceptanceClaimed !== false)
    throw new Error('Expected the concrete unsigned final candidate.');
const checksum = createHash('sha256').update(raw).digest('hex');
const definitions = new Map([
    ['MW-066', '070f6eea00f2009b2021f4cf700257963f29e2f2eecc40f0c78ef89116666c7e'],
    ['MW-041', '621af0cd75e8bde6ed12f078506581b7ef73a22f2067dc752efe2264e47a6dbc']
]);
const db = await openDatabase();
const client = await db.pool.connect();
try {
    await client.query('BEGIN');
    const before = (await client.query(`SELECT id,status,definition_sha256
        FROM miniwow_resources.development_tasks WHERE id=ANY($1) ORDER BY id FOR UPDATE`,
        [[...definitions.keys()]])).rows;
    if (before.length !== 2 || before.some(row => row.definition_sha256 !== definitions.get(row.id)
        || !['planned', 'in_progress', 'review'].includes(row.status)))
        throw new Error('Task definition/status changed; review before updating.');
    const note = `\n2026-12-10：实现与原生资源集成已冻结待独立R；candidate01 ${checksum}。
MW-066整体仍未签收；M early04仅合法七人用餐循环观察，医院与死亡支路待R。
MW-041按自身五条定义独立验收，不据066自动done；保留032/033/064/065历史。
来源与接口tools/explore-system/DELIVERY.md、CONTRACTS.md；无Git提交/发布。`;
    await client.query(`UPDATE miniwow_resources.development_tasks
        SET status=CASE WHEN id='MW-066' THEN 'review' ELSE 'in_progress' END,
            assignee=$2, progress_notes=coalesce(progress_notes,'') || $3, progress_updated_at=now()
        WHERE id=ANY($1)`, [[...definitions.keys()], 'M integration; independent R acceptance', note]);
    const after = (await client.query(`SELECT id,status,progress_updated_at
        FROM miniwow_resources.development_tasks WHERE id=ANY($1) ORDER BY id`, [[...definitions.keys()]])).rows;
    await client.query('COMMIT');
    console.log(JSON.stringify({before, after, candidateSha256: checksum, completed: false}));
} catch (error) {
    await client.query('ROLLBACK');
    throw error;
} finally {
    client.release();
    await db.close();
}
