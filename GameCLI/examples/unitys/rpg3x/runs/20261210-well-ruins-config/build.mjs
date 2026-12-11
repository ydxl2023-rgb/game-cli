import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const root='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const dir=`${root}/runs/20261210-well-ruins-config`;
const rubble='HomeWorldGeometry/Buildings/rubble_building-60016-6034b8473a1e7dfc69d3';
const building=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/original-building.xlsx`));
const bs=building.worksheets.getItem('Building');
bs.getRange('A10:G10').copyFrom(bs.getRange('A9:G9'),'all');
bs.getRange('A10:G10').values=[[99995,99995,1,rubble,1000,10,1]];
await (await SpreadsheetFile.exportXlsx(building)).save(`${root}/config/propBuilding.xlsx`);
const facility=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/original-facility.xlsx`));
const fs=facility.worksheets.getItem('Facility');
fs.getRange('A9:M9').copyFrom(fs.getRange('A8:M8'),'all');
fs.getRange('A10:M10').copyFrom(fs.getRange('A8:M8'),'all');
fs.getRange('A9:M10').values=[
 [6,6,'水井',99998,'HomeWorldGeometry/Buildings/wellrim',25001,-14,0,18,0,2.5,'Well',0],
 [7,7,'废墟',99995,rubble,21001,-9,0,38,0,2.5,'Ruins',0]
];
await (await SpreadsheetFile.exportXlsx(facility)).save(`${root}/config/propFacility.xlsx`);
