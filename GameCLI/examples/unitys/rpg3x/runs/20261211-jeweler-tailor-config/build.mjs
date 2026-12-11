import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const root='G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x';
const dir=`${root}/runs/20261211-jeweler-tailor-config`;
const path='HomeWorldGeometry/Buildings/rubble_building-60003-83a4ac9a4dcd4df8bae3';
const effect='Assets/Data/Effects/FacilityRepair/FacilityRepair.prefab';
const facility=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/original-Facility.xlsx`));
const f=facility.worksheets.getItem('Facility');
f.getRange('C10').values=[['珠宝店']];
f.getRange('F10').values=[[23001]];
f.getRange('L10:Q10').values=[['Jeweler',62006,'Assets/Models/Miniwow/Repaired/jeweler_building-60016-6034b8473a1e7dfc69d3_repaired.prefab',effect,3,1]];
f.getRange('A11:Q11').copyFrom(f.getRange('A10:Q10'),'all');
f.getRange('A11:Q11').values=[[8,8,'裁缝店',99994,path,25001,1,0,46,180,2.5,'Tailor',62007,'Assets/Models/Miniwow/Repaired/tailor_building-60003-83a4ac9a4dcd4df8bae3_repaired.prefab',effect,3,1]];
const building=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/original-Building.xlsx`));
const b=building.worksheets.getItem('Building');
b.getRange('A11:G11').copyFrom(b.getRange('A10:G10'),'all');
b.getRange('A11:G11').values=[[99994,99994,1,path,1000,10,1]];
const task=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/original-Task.xlsx`));
const t=task.worksheets.getItem('Task');
for(let i=0;i<2;i++){
 t.getRange(`A${27+i}:J${27+i}`).copyFrom(t.getRange('A24:J24'),'all');
 t.getRange(`A${27+i}:J${27+i}`).values=[[62006+i,62006+i,6+i,`修复${i?'裁缝店':'珠宝店'}，恢复营业`,'RepairFacility',1,JSON.stringify({facilityId:7+i,costs:[{id:70001,number:10}],unlockFacilities:[7+i]}),0,'{70001,10}',1]];
}
task.worksheets.getItem('TaskChapter').getRange('C4').values=[['{62001,62002,62003,62004,62005,62006,62007}']];
for(const [name,book] of [['Facility',facility],['Building',building],['Task',task]])await(await SpreadsheetFile.exportXlsx(book)).save(`${root}/config/prop${name}.xlsx`);
