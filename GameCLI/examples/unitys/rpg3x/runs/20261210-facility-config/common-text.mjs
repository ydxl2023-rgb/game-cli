import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const root='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const book=await SpreadsheetFile.importXlsx(await FileBlob.load(`${root}/runs/20261210-facility-config/before-common-text.xlsx`));
const sheet=book.worksheets.getItem('CommonText');
if(sheet.getRange('A4:B44').values.some(r=>r.includes(70001)))throw Error('Duplicate 70001');
sheet.getRange('A45:C45').copyFrom(sheet.getRange('A44:C44'),'all');
sheet.getRange('A45:C45').values=[[70001,70001,'金币']];
await (await SpreadsheetFile.exportXlsx(book)).save(`${root}/config/propCommonText.xlsx`);
