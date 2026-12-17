"""Bind the chapter 33 brother conversation using the existing recruitment interaction."""
import datetime
import json
from pathlib import Path
import sys

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'tools/explore-system/configuration'))
from prepare_regions import read_sheet, read_source, apply_plan

assert __debug__
talk, = [r for r in read_source('tbtask') if r['TaskID'] == 63301]
assert talk['FinishConditionType']['name'] == 'FinishTalk' and talk['JumpType'] == 1000040
assert talk['BuildingType']['name'] == 'Bro' and talk['NPCTalkID'] == 3051
line, = [r for r in read_source('tbconversation') if r['GroupID'] == talk['NPCTalkID']]
assert line['ID'] == 3051001 and not line['ExImage']
previous, = [r for r in read_sheet('propRecruit.xlsx', 'RecruitStep') if r['ID'] == 62701]
step = dict(previous, ID=talk['TaskID'], RequiredTaskID=previous['ID'], DialogueGroupID=line['GroupID'])
assert step['BuildingID'] == 60021 and step['Kind'] == 1 and not step['AutoClaim']
portrait = 'Assets/Data/Widgets/Recruit/' + line['CharacterImg'].replace('Conversation_', 'conversation_') + '.png'
assert (root/'client'/portrait).is_file()
texts = [dict(ID=f"TEXT_CONVERSATION_{line['ID']}_{field.upper()}", NumID=number, Context=line[field])
         for field, number in [('CharacterName', 16100004), ('Content', 16100005)]]
dialogue = dict(ID=line['ID'], GroupID=line['GroupID'], SpeakerTextID=texts[0]['NumID'],
                ContentTextID=texts[1]['NumID'], PortraitPath=portrait, Direction=line['Direction'])
sheets = [
    dict(file='propCommonText.xlsx', sheet='CommonText', fields=[], rows=texts),
    dict(file='propRecruit.xlsx', sheet='RecruitStep', fields=[], rows=[step]),
    dict(file='propRecruit.xlsx', sheet='RecruitDialogue', fields=[], rows=[dialogue]),
]
for entry in sheets:
    for r in read_sheet(entry['file'], entry['sheet']):
        for row in entry['rows']:
            if r['ID'] == row['ID'] or ('NumID' in row and r['NumID'] == row['NumID']):
                assert r == row, r

if '--apply' in sys.argv:
    out = root/'client/Library/GameCLI/ManorPlunderCheer/dialogue'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    out.mkdir(parents=True)
    apply_plan(dict(sheets=sheets), out)
    print(out)

def installed(name):
    return json.loads((root/f'client/Assets/Data/Jsons/Excels/{name}Config.bytes').read_bytes())['data']

for entry in sheets:
    rows = read_sheet(entry['file'], entry['sheet'])
    for row in entry['rows']:
        assert rows.count(row) == 1, row
        if '--verify' in sys.argv:
            if entry['sheet'] == 'CommonText':
                key = installed('CommonText')[str(row['NumID'])]['Context']
                assert installed('Language')[key] == row['Context']
            else:
                assert installed(entry['sheet'])[str(row['ID'])] == row
print('Brother dialogue source and workbook match 63301 / 3051 / 3051001')
