import fs from 'node:fs/promises';
import {FileBlob, SpreadsheetFile} from '@oai/artifact-tool';
const root = 'G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const dir = `${root}/runs/20261210-interactive-buildings`;
const workbook = await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/original.xlsx`));
const sheet = workbook.worksheets.getItem('Building');
if (process.argv[2] === 'inspect') {
    const preview = await workbook.render({sheetName:'Building',range:'A1:G6',scale:1,format:'png'});
    await fs.writeFile(`${dir}/before.png`,new Uint8Array(await preview.arrayBuffer()));
    console.log(JSON.stringify(sheet.getRange('A1:G6').values));
} else {
    sheet.getRange('A7:G7').copyFrom(sheet.getRange('A6:G6'),'all');
    sheet.getRange('A8:G8').copyFrom(sheet.getRange('A6:G6'),'all');
    sheet.getRange('A9:G9').copyFrom(sheet.getRange('A6:G6'),'all');
    sheet.getRange('A7:G9').values = [
        [99998,99998,1,'HomeWorldGeometry/Buildings/wellrim',1000,10,1],
        [99997,99997,1,'HomeWorldGeometry/Buildings/gryphon_1286',1000,10,1],
        [99996,99996,1,'HomeWorldGeometry/Buildings/pavilion_building-60019-6ee9c9e9301a0aa97d23',1000,10,1]
    ];
    sheet.getRange('A7:G9').format.rowHeight = 20;
    workbook.recalculate();
    const output = await SpreadsheetFile.exportXlsx(workbook);
    await output.save(`${root}/config/propBuilding.xlsx`);
    const saved = await SpreadsheetFile.importXlsx(await FileBlob.load(`${root}/config/propBuilding.xlsx`));
    const preview = await saved.render({sheetName:'Building',range:'A1:G9',scale:1,format:'png'});
    await fs.writeFile(`${dir}/after.png`,new Uint8Array(await preview.arrayBuffer()));
    await fs.writeFile(`${dir}/values.json`,JSON.stringify(saved.worksheets.getItem('Building').getRange('A1:G9').values,null,2));
}
