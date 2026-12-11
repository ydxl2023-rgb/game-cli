import fs from 'node:fs/promises';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath, pathToFileURL} from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const target = path.join(root, 'config/propRecruitResult.xlsx');
try { await fs.access(target); process.exit(0); } catch {}
const require = createRequire(path.join(root, 'client/Library/GameCLI/ChapterTwo/authoring/author.cjs'));
const {Workbook, SpreadsheetFile} = await import(pathToFileURL(require.resolve('@oai/artifact-tool')));
const book = Workbook.create();
const sheet = book.worksheets.add('RecruitResult');
const fields = ['ID', 'InitialStar', 'ChipID', 'StarCost'];
// Native CLI insert on a wholly empty table otherwise starts at its type row.
sheet.getRange('A1:D4').values = [fields, fields, ['int', 'int', 'int', 'int'], [0, 0, 0, 0]];
sheet.getRange('A1:D3').format.fill = '#DCE6F1';
sheet.getRange('A:D').format.columnWidth = 20;
await (await SpreadsheetFile.exportXlsx(book)).save(target);
console.log('Created source-table schema only; populate original values through UnityCLI.');
