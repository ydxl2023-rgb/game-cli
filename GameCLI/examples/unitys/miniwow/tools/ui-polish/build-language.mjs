import fs from 'node:fs/promises';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath, pathToFileURL } from 'node:url';

const directory = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(directory, '../..');
const require = createRequire(path.join(root, 'client/Library/TaskConfigAuthor/author.cjs'));
const { SpreadsheetFile, FileBlob } = await import(pathToFileURL(require.resolve('@oai/artifact-tool')));
const file = path.join(root, 'config/propCommonText.xlsx');
const book = await SpreadsheetFile.importXlsx(await FileBlob.load(file));
const sheet = book.worksheets.getItem('CommonText');
const rows = sheet.getRange('A4:C600').values;
const changes = JSON.parse(await fs.readFile(path.join(directory, 'languages.json'), 'utf8'));
for (const [id, alias, value] of changes) {
    let index = rows.findIndex(row => row[1] === id);
    if (index >= 0 && rows[index][0] !== alias) throw new Error(`Language ID already owned: ${id}`);
    if (index < 0) index = rows.findIndex(row => !row[0]);
    if (index < 0) throw new Error('CommonText range exhausted');
    rows[index] = [alias, id, value];
    sheet.getRange(`A${index + 4}:C${index + 4}`).values = [rows[index]];
}
await (await SpreadsheetFile.exportXlsx(book)).save(file);
console.log(`Authored ${changes.length} original consumable UI language entries.`);
