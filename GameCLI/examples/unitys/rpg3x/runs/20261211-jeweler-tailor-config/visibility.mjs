import fs from 'node:fs/promises';
import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const root='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const dir=`${root}/runs/20261211-jeweler-tailor-config`;
await fs.copyFile(`${root}/config/propFacility.xlsx`,`${dir}/before-visibility-Facility.xlsx`);
const book=await SpreadsheetFile.importXlsx(await FileBlob.load(`${root}/config/propFacility.xlsx`));
const s=book.worksheets.getItem('Facility');
if(s.getRange('A11').values[0][0]!==8)throw Error('Unexpected facility row');
s.getRange('G11:J11').values=[[5,0,43,90]];
await(await SpreadsheetFile.exportXlsx(book)).save(`${root}/config/propFacility.xlsx`);

