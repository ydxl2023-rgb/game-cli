import fs from 'node:fs/promises';
import {FileBlob, SpreadsheetFile} from '@oai/artifact-tool';
const root='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const dir=`${root}/runs/20261210-building-expansion`;
const workbook=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/original.xlsx`));
const sheet=workbook.worksheets.getItem('Building');
sheet.getRange('A5:G6').values=[
 [100000,100000,1,'HomeWorldGeometry/Buildings/tent_building-60018-f7fdfe66a4d7d11f467f',1000,10,1],
 [99999,99999,1,'HomeWorldGeometry/Buildings/forgebase_building-60002-39e3cc643c9f9b0e5f63',1000,10,1]
];
sheet.getRange('A5:G6').format.font={name:'Arial',size:10};
sheet.getRange('A5:G6').format.rowHeight=20;
sheet.getRange('A5:G6').format.verticalAlignment='center';
sheet.getRange('A5:C6').setNumberFormat('0');
sheet.getRange('E5:G6').setNumberFormat('0');
const xlsx=await SpreadsheetFile.exportXlsx(workbook);
await xlsx.save(`${root}/config/propBuilding.xlsx`);
const preview=await workbook.render({sheetName:'Building',range:'A1:G6',scale:1,format:'png'});
await fs.writeFile(`${dir}/Building.png`,new Uint8Array(await preview.arrayBuffer()));
