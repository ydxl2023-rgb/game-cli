import fs from 'node:fs/promises';
import path from 'node:path';
import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const root=path.resolve(import.meta.dirname,'../..');
const original=JSON.parse(await fs.readFile(path.join(root,'research/config-study/tables/tbconversation.json'),'utf8'));
const file=path.join(root,'config/propCommonText.xlsx');
const book=await SpreadsheetFile.importXlsx(await FileBlob.load(file));
const sheet=book.worksheets.getItem('CommonText');
const rows=sheet.getRange('A4:C3000').values;
const texts=[[30040,original.find(x=>x.ID===3044001).CharacterName],[30041,original.find(x=>x.ID===3044001).Content],
[30042,original.find(x=>x.ID===3045001).Content],[30043,'你握紧手中的退伍军饷\n做出了第一个决定'],[30044,'我需要进医院治疗一下！'],[30045,'石盾加伦'],[30046,'盾战'],[30047,'点击任意处关闭界面'],[30048,'沉重打击'],[30049,'坚韧之心'],[30050,'身强体壮'],[30051,'1级'],[30052,'2星解锁'],[30053,'3星解锁']];
for(const [id,text] of texts){let i=rows.findIndex(r=>r[1]===id);if(i<0)i=rows.findIndex(r=>!r[0]);rows[i]=[id,id,text];sheet.getRange(`A${i+4}:C${i+4}`).values=[[id,id,text]];}
await(await SpreadsheetFile.exportXlsx(book)).save(file);
const opening=path.join(root,'config/propOpening.xlsx');
const b=await SpreadsheetFile.importXlsx(await FileBlob.load(opening));
const s=b.worksheets.getItem('HomeOpening');
const fields=['RescuedNameTextID','RescuedDialogueTextID','AfterRecruitTextID','NarrationTextID','PatientBubbleTextID'];
s.getRange('U1:Y4').values=[fields,fields,['int','int','int','int','int'],texts.slice(0,5).map(x=>x[0])];
await(await SpreadsheetFile.exportXlsx(b)).save(opening);
const preview=await b.render({sheetName:'HomeOpening',range:'U1:Y4',scale:1.2});
await fs.writeFile(path.join(root,'tools/prebattle-fidelity/story-config.png'),new Uint8Array(await preview.arrayBuffer()));
console.log(JSON.stringify({texts,fields}));
