"""Apply the staged chapter and original feature projection through the offline UnityCLI Excel provider."""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT/'tools/explore-system/configuration'))
from prepare_regions import read_sheet, read_source, apply_plan, encode

output = ROOT/'client/Library/GameCLI/TowerSystem/chapter'
output.mkdir(parents=True,exist_ok=True)
chapter = next(r for r in read_source('tbchaptertask') if r['ID']==15)['TaskId']
assert chapter == [61501,61502,61506,61507,61505]
before = next(r for r in read_sheet('propTask.xlsx','TaskChapter') if r['ID']==15)
assert before['TaskIDs'] in (encode(chapter[:2]),encode(chapter[:4]),encode(chapter)) and before['NextChapterID']==0
issued = chapter if before['TaskIDs']==encode(chapter) else chapter[:4]
feature = next(r for r in read_source('tbfeatureunlock') if r['ID']['name']=='RunesTower')
assert feature['ShowPopup'] and feature['ID']['value']==1040
gate, = feature['UnlockNeedCondition']
assert gate['Type']['name']=='ChapterTask' and gate['Value']==61506
icon = 'Assets/Data/Widgets/Home/Unlock/'+feature['Icon'].split('/')[-1]+'.png'
assert (ROOT/'client'/icon).is_file()
area = next(r for r in read_source('tbbattlearea') if r['ID']==2)
assert area['Boss'][0] == 102001 and not area['AreaDescNPC']
texts = [
    dict(ID='TEXT_TOWER_FEATURE',NumID=18510001,Context=feature['Name']),
    dict(ID='TEXT_BATTLE_AREA_DESCRIPTION_2',NumID=18510002,Context=area['AreaDesc']),
]
current = read_sheet('propCommonText.xlsx','CommonText')
for r in texts:
    assert all(t['ID']==r['ID'] for t in current if t['NumID']==r['NumID'])
sheets = [
    dict(file='propCommonText.xlsx',sheet='CommonText',fields=[],rows=texts),
    dict(file='propHomeBuilding.xlsx',sheet='HomeFeature',fields=[],rows=[
        dict(ID=feature['ID']['value'],RequiredTaskID=gate['Value'],NameTextID=texts[0]['NumID'],IconPath=icon)]),
    dict(file='propTask.xlsx',sheet='TaskChapter',fields=[],rows=[dict(ID=15,TaskIDs=issued)]),
]
if '--apply' in sys.argv:
    apply_plan(dict(sheets=sheets),output)
    for entry in sheets:
        table = {r['ID']:r for r in read_sheet(entry['file'],entry['sheet'])}
        for row in entry['rows']:
            assert all(table[row['ID']][k]==encode(v) for k,v in row.items()),row
print('Chapter 15:',issued, 'Feature:', feature['ID'])
