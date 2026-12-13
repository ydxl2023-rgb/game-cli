import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const root='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const book=await SpreadsheetFile.importXlsx(await FileBlob.load(`${root}/runs/20261210-facility-config/before-inn-position.xlsx`));
const sheet=book.worksheets.getItem('Facility');
if(sheet.getRange('A4').values[0][0]!==1)throw Error('Expected facility 1 at row 4');
sheet.getRange('G4:J4').values=[[-15,0,-2,0]];
await (await SpreadsheetFile.exportXlsx(book)).save(`${root}/config/propFacility.xlsx`);
