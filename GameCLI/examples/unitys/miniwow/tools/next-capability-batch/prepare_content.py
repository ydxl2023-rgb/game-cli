"""Prepare source-backed dialogue and continuous chapter requests without modifying workbooks."""
import json
from pathlib import Path
from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent


def native(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_text(encoding='utf8'))


def rows(file, sheet):
    book = load_workbook(ROOT / 'config' / file, read_only=True, data_only=True)
    table = book[sheet]
    table.reset_dimensions()
    values = list(table.values)
    result = [dict(zip(values[1], row)) for row in values[3:] if row and row[0] is not None]
    book.close()
    return result


def prepare():
    tasks = {row['TaskID']: row for row in native('tbtask')}
    chapters = {int(row['ID']): row for row in rows('propTask.xlsx', 'TaskChapter')}
    steps = []
    dialogue = []
    language = []
    occupied = {int(row['NumID']) for row in rows('propCommonText.xlsx', 'CommonText')}
    index = 309500
    for task_id, chapter_id, building_id, required_level in [(60432, 4, 60002, 1), (60644, 5, 60004, 0)]:
        task = tasks[task_id]
        ordered = [int(value) for value in chapters[chapter_id]['TaskIDs'].strip('{}').split(',')]
        position = ordered.index(task_id)
        previous = ordered[position - 1] if position else 60329
        steps.append({'ID': task_id, 'Kind': 1, 'BuildingID': building_id, 'RequiredTaskID': previous,
                      'DialogueGroupID': task['NPCTalkID'], 'HeroID': 0, 'CostItemID': 0, 'CostCount': 0,
                      'AutoClaim': 0, 'RequiredBuildingLevel': required_level})
        for row in native('tbconversation'):
            if row['GroupID'] != task['NPCTalkID']:
                continue
            record = {'ID': row['ID'], 'GroupID': row['GroupID'], 'Direction': row['Direction'],
                      'PortraitPath': 'Assets/Data/Widgets/Recruit/Portraits/' + row['CharacterImg'].split('/')[-1] + '.png'}
            for source, field in [('CharacterName', 'SpeakerTextID'), ('Content', 'ContentTextID')]:
                assert index not in occupied
                alias = 'TEXT_CONVERSATION_' + str(row['ID']) + '_' + field.upper()
                language.append({'ID': alias, 'NumID': index, 'Context': row[source]})
                record[field] = index
                index += 1
            dialogue.append(record)
    existing = rows('propRecruit.xlsx', 'RecruitStep')
    request = {'addColumns': [{'file': 'config/propRecruit.xlsx', 'sheet': 'RecruitStep', 'fields': [
        {'name': 'RequiredBuildingLevel', 'type': 'int', 'comment': 'Constructed facility level required by this interaction'}]}],
        'mergeRows': [
            {'file': 'config/propRecruit.xlsx', 'sheet': 'RecruitStep', 'rows': [
                {'ID': int(row['ID']), 'RequiredBuildingLevel': 0} for row in existing] + steps},
            {'file': 'config/propRecruit.xlsx', 'sheet': 'RecruitDialogue', 'rows': dialogue},
            {'file': 'config/propTask.xlsx', 'sheet': 'TaskChapter', 'rows': [
                {'ID': 4, 'NextChapterID': 5}, {'ID': 5, 'NextChapterID': 6}]}], 'lang': language}
    (OUT / 'source-request-content.json').write_text(json.dumps(request, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    print(json.dumps({'steps': len(steps), 'dialogueRows': len(dialogue), 'languageRows': len(language),
                      'workbooksWritten': False}))


if __name__ == '__main__':
    prepare()
