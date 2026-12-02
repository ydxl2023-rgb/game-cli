// Create a new product configuration source using the established Explore workbook authoring mechanism.
import fs from 'node:fs/promises';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath, pathToFileURL} from 'node:url';
import crypto from 'node:crypto';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '../../../..');
const dependencies = process.env.CODEX_WORKSPACE_NODE_MODULES;
if (!dependencies) throw new Error('Set CODEX_WORKSPACE_NODE_MODULES to the bundled dependency path.');
const require = createRequire(path.join(dependencies, '../dispatch-author.cjs'));
const {Workbook, SpreadsheetFile} = await import(pathToFileURL(require.resolve('@oai/artifact-tool')));
const read = async relative => JSON.parse(await fs.readFile(path.join(root, relative), 'utf8'));
const global = (await read('research/config-study/tables/tbglobal.json'))[0];
const events = await read('research/config-study/tables/tbadventureevent.json');
const scene = await read('tools/main-scene/scene.json');
const village = (await read('client/Assets/Data/Jsons/Excels/VillageSettingConfig.bytes')).data['1'];
const recruits = (await read('client/Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes')).data;
const transfer = scene.nodes.find(node => node.name === 'TransferPoint').position;
const exit = scene.nodes.find(node => node.name === 'ExplorePoint').position;
const book = Workbook.create();
function table(name, columns, rows) {
    const sheet = book.worksheets.add(name);
    let number = columns.length;
    let end = '';
    while (number > 0) {
        number--;
        end = String.fromCharCode(65 + number % 26) + end;
        number = Math.floor(number / 26);
    }
    sheet.getRange(`A1:${end}${3 + rows.length}`).values = [
        columns.map(column => column[0]), columns.map(column => column[0]),
        columns.map(column => column[1]), ...rows];
    sheet.getRange(`A1:${end}3`).format.fill = '#DCE6F1';
    sheet.getRange(`A:${end}`).format.columnWidth = 20;
}
table('ExploreDispatchSetting', [['ID','int'],['RequiredTaskID','int'],['AreaID','int'],
    ['MaxHeroes','int'],['InitialPower','int'],['EventPowerCost','int'],['MapMoveSpeed','float'],
    ['MapReturnSpeed','float'],['ExitX','float'],['ExitY','float'],['ExitZ','float'],
    ['TransferX','float'],['TransferY','float'],['TransferZ','float']],
    [[1,60110,1,global.AreaMaxHeroNum,global.AdventureInitPower,1,15,100,
        exit.x,exit.y,exit.z,transfer.x,transfer.y,transfer.z]]);
table('ExploreDispatchHero', [['ID','int'],['ActorID','int'],['ReturnX','float'],
    ['ReturnY','float'],['ReturnZ','float']],
    [[village.HeroID,village.ActorID,village.HospitalX,village.HospitalY,village.HospitalZ],
        ...Object.values(recruits).map(hero => [hero.ID,hero.ActorID,hero.EndX,hero.EndY,hero.EndZ])]);
const supported = events.filter(event => event.AreaId === 1 && ['HerbPicking','Fishing','Mining'].includes(event.EventType.name));
table('ExploreDispatchEvent', [['ID','int'],['AreaID','int'],['EventType','int'],['Weight','int'],
    ['ExecuteSeconds','float']], supported.map(event => [event.ID,event.AreaId,event.EventType.value,
        event.Weight,global.AdventureEventExecuteTime[event.EventType.name] / 1000]));
const target = path.join(root, 'config/propExploreDispatch.xlsx');
try {
    await fs.access(target);
    throw new Error('The dispatch source already exists; edit existing values with UnityCLI.');
} catch (error) {
    if (error.code !== 'ENOENT') throw error;
}
await (await SpreadsheetFile.exportXlsx(book)).save(target);
const sources = ['research/config-study/tables/tbglobal.json','research/config-study/tables/tbadventureevent.json',
    'research/code-study/managed/decompiled/HotUpdate/ExploreSystem.cs','tools/main-scene/scene.json'];
const provenance = {};
for (const source of sources) provenance[source] = crypto.createHash('sha256').update(await fs.readFile(path.join(root,source))).digest('hex');
const record = {source: 'config/propExploreDispatch.xlsx', provenance,
    native: {capacity:global.AreaMaxHeroNum,power:global.AdventureInitPower,moveSpeed:15,returnSpeed:100,
        events:supported.map(event => ({id:event.ID,type:event.EventType.name,weight:event.Weight}))},
    offlineDifferences: [
        'Automatic multi-hero dispatch begins after the existing tutorial meal receipt60110.',
        'Local gathering-event response uses source relative weights among implemented herb/fishing/mining activities; passive Hunting is outside this first-stage delivery.',
        'One native power point is consumed per completed local gathering event. This is an explicit offline policy; original server cost implementation is absent.',
        'No passive material, currency or experience reward is fabricated.',
        'Legacy normalized primary inn energy converts to the five-point capacity; recruits initialize durable power from this source setting on their first actual dispatch.'
    ],
    existingWorkbooksModified:false, creationMechanism:'Existing tools/explore/build.mjs artifact workbook author; subsequent cell edits use UnityCLI'};
await fs.writeFile(path.join(here,'provenance.json'),JSON.stringify(record,null,2));
console.log(JSON.stringify(record));
