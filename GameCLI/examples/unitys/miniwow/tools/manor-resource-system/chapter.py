"""Stage the original brother dialogue and feature before releasing chapter 27."""
import argparse
import datetime
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'tools/explore-system/configuration'))
from prepare_regions import read_sheet, read_source, apply_plan, encode

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--apply', action='store_true', help='Install dialogue and unlock rows only.')
parser.add_argument('--open', action='store_true', help='Install rows and enable the two playable tasks.')
args = parser.parse_args()
assert __debug__
chapters = {r['ID']: r['TaskId'] for r in read_source('tbchaptertask')}
chapter = chapters[27]
assert chapter == list(range(62701, 62709)) and chapters[26][-1] == 62610
tasks = {r['TaskID']: r for r in read_source('tbtask')}
talk, gather = [tasks[i] for i in chapter[:2]]
assert talk['FinishConditionType']['name'] == 'FinishTalk' and talk['JumpType'] == 1000040
assert gather['FinishConditionType']['name'] == 'ManorHasGatheredResource' and gather['JumpType'] == 1058001
line, = [r for r in read_source('tbconversation') if r['GroupID'] == talk['NPCTalkID']]
assert line['ID'] == 3050001 and line['GroupID'] == 3050
previous = next(r for r in read_sheet('propRecruit.xlsx', 'RecruitStep') if r['ID'] == 61501)
step = dict(previous, ID=talk['TaskID'], RequiredTaskID=previous['ID'], DialogueGroupID=line['GroupID'])
assert step['BuildingID'] == 60021 and step['Kind'] == 1 and not step['AutoClaim']
portrait = 'Assets/Data/Widgets/Recruit/' + line['CharacterImg'].replace('Conversation_', 'conversation_') + '.png'
assert (root/'client'/portrait).is_file()
texts = [dict(ID=f"TEXT_CONVERSATION_{line['ID']}_{field.upper()}", NumID=number, Context=line[field])
         for field, number in [('CharacterName', 16100002), ('Content', 16100003)]]
dialogue = dict(ID=line['ID'], GroupID=line['GroupID'], SpeakerTextID=texts[0]['NumID'],
                ContentTextID=texts[1]['NumID'], PortraitPath=portrait, Direction=line['Direction'])
features = {r['ID']['value']: r for r in read_source('tbfeatureunlock')}
manor = features[1058]
assert manor['ShowPopup'] and not features[1022]['ShowPopup']
gate, = manor['UnlockNeedCondition']
assert [gate] == features[1022]['UnlockNeedCondition'] and gate['Type']['name'] == 'ChapterTask'
assert gate['Value'] == step['ID']
icon = 'Assets/Data/Widgets/Home/Unlock/' + manor['Icon'].split('/')[-1] + '.png'
assert (root/'client'/icon).is_file()
texts.append(dict(ID='TEXT_MANOR_FEATURE', NumID=17001058, Context=manor['Name']))
feature = dict(ID=1058, RequiredTaskID=gate['Value'], NameTextID=texts[-1]['NumID'], IconPath=icon)
for r in read_sheet('propCommonText.xlsx', 'CommonText'):
    for text in texts:
        if r['NumID'] == text['NumID'] or r['ID'] == text['ID']:
            assert r == text
sheets = [
    dict(file='propCommonText.xlsx', sheet='CommonText', fields=[], rows=texts),
    dict(file='propRecruit.xlsx', sheet='RecruitStep', fields=[], rows=[step]),
    dict(file='propRecruit.xlsx', sheet='RecruitDialogue', fields=[], rows=[dialogue]),
    dict(file='propHomeBuilding.xlsx', sheet='HomeFeature', fields=[], rows=[feature]),
]
before = {r['ID']: r for r in read_sheet('propTask.xlsx', 'TaskChapter')}
assert before[26]['TaskIDs'] == encode(chapters[26]) and before[26]['NextChapterID'] in (0, 27)
extended = before[27]['NextChapterID'] == 28
if extended:
    assert chapters[28] == list(range(62801,62816))
    assert before[26]['NextChapterID'] == 27 and before[27]['TaskIDs'] == encode(chapter)
    assert before[28]['TaskIDs'] == encode(chapters[28][:10]) and before[28]['NextChapterID'] == 0
else:
    assert before[27]['NextChapterID'] == 0
    assert before[27]['TaskIDs'] == encode(chapter[:2]) or (
        before[27]['TaskIDs'] == encode(chapter) and before[26]['NextChapterID'] == 0)
if args.open and not extended:
    sheets.append(dict(file='propTask.xlsx', sheet='TaskChapter', fields=[],
                       rows=[dict(ID=27, TaskIDs=chapter[:2]), dict(ID=26, NextChapterID=27)]))
if args.apply or args.open:
    out = root/'client/Library/GameCLI/ManorResource/chapter'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    out.mkdir(parents=True)
    apply_plan(dict(sheets=sheets), out)
    for entry in sheets:
        installed = {r['ID']: r for r in read_sheet(entry['file'], entry['sheet'])}
        for row in entry['rows']:
            assert all(installed[row['ID']][k] == encode(v) for k,v in row.items()), row
    print(out)
print('Chapter 27 source', chapter, 'requested release', args.open)
