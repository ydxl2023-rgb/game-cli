import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const root='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const book=await SpreadsheetFile.importXlsx(await FileBlob.load(`${root}/runs/20261210-facility-config/before-shop-position.xlsx`));
const sheet=book.worksheets.getItem('Facility');
if(sheet.getRange('A6').values[0][0]!==3)throw Error('Expected facility 3 at row 6');
sheet.getRange('G6:J6').values=[[1,0,14,0]];
await (await SpreadsheetFile.exportXlsx(book)).save(`${root}/config/propFacility.xlsx`);
