import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const root='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const dir=`${root}/runs/20261210-facility-config`;
const language=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/before-gold-language.xlsx`));
await (await SpreadsheetFile.exportXlsx(language)).save(`${root}/config/propLanguage.xlsx`);
const text=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/before-gold-id.xlsx`));
text.worksheets.getItem('CommonText').getRange('C45').values=[['2104579515']];
await (await SpreadsheetFile.exportXlsx(text)).save(`${root}/config/propCommonText.xlsx`);
