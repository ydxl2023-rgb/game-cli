const test = require('node:test');
const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');
const { join } = require('node:path');

test('从其他目录读取完整、有序的步骤', () => {
  const output = execFileSync(process.execPath, [join(__dirname, '../cli.cjs'), 'steps'],
    { cwd: __dirname, encoding: 'utf8' });
  const ids = Array.from(output.matchAll(/^\| (\d+) \|/gm), m => Number(m[1]));
  assert.deepEqual(ids, Array.from({ length: 15 }, (_, i) => i + 1));
});

test('加载 Spine、Canvas、PNG 和 CSV 依赖', async () => {
  for (const name of Object.keys(require('../package.json').dependencies)) await import(name);
});
