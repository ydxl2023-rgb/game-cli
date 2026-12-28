const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');

const cli = path.resolve(__dirname, '../cli.cjs');
const doc = fs.readFileSync(path.resolve(__dirname, '../../references/01-requirements.md'), 'utf8');
const sample = doc.match(/@'\r?\n([\s\S]+?)\r?\n'@ \| node/)[1];

function workspace(t) {
  const cwd = fs.mkdtempSync(path.join(__dirname, 'init-test-'));
  t.diagnostic(cwd);
  const base = path.join(cwd, 'output', 'spine-anim-kit');
  const file = path.join(base, 'astral-mage', 'project.json');
  const inputFile = path.join(cwd, 'input.json');
  t.after(() => {
    for (const f of [file, inputFile]) if (fs.existsSync(f)) fs.unlinkSync(f);
    for (const d of [path.dirname(file), base, path.dirname(base), cwd]) {
      if (fs.existsSync(d)) fs.rmdirSync(d);
    }
  });
  function run(input, ...args) {
    return spawnSync(process.execPath, [cli, 'init', ...args], { cwd, input, encoding: 'utf8' });
  }
  return { run, file, inputFile, base };
}

test('文档示例只生成一个项目配置，第二次写入不覆盖', t => {
  const { run, file } = workspace(t);
  const result = run(sample);
  assert.equal(result.status, 0, result.stderr);
  assert.equal(result.stdout.trim(), file);
  assert.deepEqual(fs.readdirSync(path.dirname(file)), ['project.json']);
  const saved = fs.readFileSync(file, 'utf8');
  assert.deepEqual(JSON.parse(saved), JSON.parse(sample));
  const duplicate = run(sample.replace('星辰女法师', '另一角色'));
  assert.equal(duplicate.status, 1);
  assert.match(duplicate.stderr, /未覆盖/);
  assert.equal(fs.readFileSync(file, 'utf8'), saved);
});

test('支持带 BOM 的文件和命令行项目名', t => {
  const { run, file, inputFile } = workspace(t);
  const config = JSON.parse(sample);
  delete config.id;
  fs.writeFileSync(inputFile, '\uFEFF' + JSON.stringify(config));
  const result = run('', '--project', 'astral-mage', '--input', inputFile);
  assert.equal(result.status, 0, result.stderr);
  assert.deepEqual(JSON.parse(fs.readFileSync(file)), JSON.parse(sample));
});

test('无效输入在创建目录前拒绝', t => {
  const { run, base } = workspace(t);
  for (const [patch, error] of [
    [{ request: ' ' }, /request/], [{ id: '../bad' }, /id/],
    [{ animations: { scope: '静态' } }, /suggested/],
    [{ animations: { scope: '动作', suggested: [], required: [''] } }, /required/],
    [{ deliverables: [] }, /deliverables/], [{ sources: [null] }, /sources/]
  ]) {
    const result = run(JSON.stringify({ ...JSON.parse(sample), ...patch }));
    assert.equal(result.status, 1);
    assert.match(result.stderr, error);
  }
  assert.match(run(sample, '--project', 'other').stderr, /不一致/);
  assert.match(run('做一个全新的女法师').stderr, /JSON 无效/);
  assert.equal(fs.existsSync(base), false);
});
