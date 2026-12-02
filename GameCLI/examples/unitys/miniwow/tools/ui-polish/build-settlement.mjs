import fs from 'node:fs/promises';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath, pathToFileURL } from 'node:url';

const directory = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(directory, '../..');
const require = createRequire(path.join(root, 'client/Library/TaskConfigAuthor/author.cjs'));
const { SpreadsheetFile, FileBlob } = await import(pathToFileURL(require.resolve('@oai/artifact-tool')));
const source = JSON.parse(await fs.readFile(path.join(directory, 'settlement-source.json'), 'utf8'));
const file = path.join(root, 'config/propVillage.xlsx');
const book = await SpreadsheetFile.importXlsx(await FileBlob.load(file));
const sheet = book.worksheets.getOrAdd('HomeSettlement');
sheet.getRange(`A1:O${source.rows.length + 3}`).values = [
    source.columns.map(column => column[2]), source.columns.map(column => column[0]),
    source.columns.map(column => column[1]), ...source.rows
];
await (await SpreadsheetFile.exportXlsx(book)).save(file);
const languageFile = path.join(root, 'config/propCommonText.xlsx');
const languageBook = await SpreadsheetFile.importXlsx(await FileBlob.load(languageFile));
const languageSheet = languageBook.worksheets.getItem('CommonText');
const rows = languageSheet.getRange('A4:C600').values;
for (const [id, alias, text] of source.languages) {
    let index = rows.findIndex(row => row[1] === id);
    if (index >= 0 && rows[index][0] !== alias) throw new Error(`Language ID conflict: ${id}`);
    if (index < 0) index = rows.findIndex(row => !row[0]);
    if (index < 0) throw new Error('Language authoring range exhausted');
    rows[index] = [alias, id, text];
    languageSheet.getRange(`A${index + 4}:C${index + 4}`).values = [rows[index]];
}
await (await SpreadsheetFile.exportXlsx(languageBook)).save(languageFile);
console.log(`Authored ${source.rows.length} original settlement levels and their language references.`);
const buildingFile = path.join(root, 'config/propHomeBuilding.xlsx');
const buildings = await SpreadsheetFile.importXlsx(await FileBlob.load(buildingFile));
const levels = buildings.worksheets.getItem('HomeBuildingLevel');
const originals = JSON.parse(await fs.readFile(path.join(root,
    'research/config-study/tables/tbbuildinglevel.json'), 'utf8'));
const ids = levels.getRange('A4:A1000').values.map(row => row[0]).filter(Boolean);
levels.getRange(`J1:J${ids.length + 3}`).values = [
    ['原前往引导链'], ['JumpGuideID'], ['int'],
    ...ids.map(id => [originals.find(row => row.ID === id).JumpType])
];
await (await SpreadsheetFile.exportXlsx(buildings)).save(buildingFile);
