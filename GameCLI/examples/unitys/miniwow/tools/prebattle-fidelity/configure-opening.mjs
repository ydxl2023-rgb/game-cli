import fs from 'node:fs/promises';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath, pathToFileURL} from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const dependencies = process.env.CODEX_WORKSPACE_NODE_MODULES;
if (!dependencies) throw new Error('Load the bundled workspace dependencies first.');
const require = createRequire(path.join(dependencies, 'author.cjs'));
const {FileBlob, SpreadsheetFile} = await import(pathToFileURL(require.resolve('@oai/artifact-tool')));
const file = path.join(root, 'config/propOpening.xlsx');
const workbook = await SpreadsheetFile.importXlsx(await FileBlob.load(file));
const sheet = workbook.worksheets.getItem('HomeOpening');
const before = sheet.getRange('A1:N4').values;
const fields = ['CarrySpeedMultiplier', 'ResourceFlyCount', 'ResourceFlyInterval',
    'ResourceFlyDuration', 'ResourceArcHeight', 'ResourceActorHeight'];
sheet.getRange('O1:T4').values = [fields, fields,
    ['float', 'int', 'float', 'float', 'float', 'float'], [0.7, 5, 0.1, 0.25, 2, 1]];
sheet.getRange('O1:T3').format.fill = '#DCE6F1';
sheet.getRange('O:T').format.columnWidth = 26;
sheet.getRange('O1:T3').format.wrapText = true;
if (JSON.stringify(before) !== JSON.stringify(sheet.getRange('A1:N4').values))
    throw new Error('Opening base configuration changed unexpectedly.');
await (await SpreadsheetFile.exportXlsx(workbook)).save(file);
const preview = await workbook.render({sheetName:'HomeOpening', range:'O1:T4', scale:1.5});
await fs.writeFile(path.join(root, 'tools/prebattle-fidelity/opening-parameters.png'),
    new Uint8Array(await preview.arrayBuffer()));
await fs.writeFile(path.join(root, 'tools/prebattle-fidelity/opening-parameters.json'),
    JSON.stringify({source:'BuildingPlayer.SetWaterState / ReceiveResAnim / FlyItemAnim',
        fields, values:[0.7,5,0.1,0.25,2,1], preservedBase:true}, null, 2));
const textPath = path.join(root, 'config/propCommonText.xlsx');
const textBook = await SpreadsheetFile.importXlsx(await FileBlob.load(textPath));
const textSheet = textBook.worksheets.getItem('CommonText');
const textRows = textSheet.getRange('A4:C1000').values;
const taskRow = textRows.findIndex(row => row[1] === 30018);
if (taskRow < 0) throw new Error('Opening task language row is missing.');
textSheet.getRange(`C${taskRow + 4}`).values = [['{0} ({1}/{2})']];
const countdownRow = textRows.findIndex(row => row[1] === 30028);
if (countdownRow < 0) throw new Error('Original opening countdown language row is missing.');
textSheet.getRange(`C${countdownRow + 4}`).values = [['剩余 {0:0.0} 秒']];
let operationRow = textRows.findIndex(row => row[1] === 30030);
if (operationRow < 0) operationRow = textRows.findIndex(row => !row[0]);
textSheet.getRange(`A${operationRow + 4}:C${operationRow + 4}`).values =
    [['TEXT_OPENING_OPERATION_SECONDS', 30030, '{0}s']];
await (await SpreadsheetFile.exportXlsx(textBook)).save(textPath);
