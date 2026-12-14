"""Stage the five completion-guide groups and verified native image inputs. No client writes."""
from pathlib import Path
import hashlib
import json
import openpyxl

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
TABLES = ROOT / 'research/config-study/tables'
STAGE = OUT / 'working'


def table(name):
    return json.loads((TABLES / (name + '.json')).read_bytes())


def hash_file(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def asset(src, destination, line=0):
    metadata = json.loads(src.with_suffix('.json').read_bytes())
    return dict(source=src.relative_to(ROOT).as_posix(), id=metadata['id'],
                destination=destination, sha256=hash_file(src), line=line)


def main():
    STAGE.mkdir(exist_ok=True)
    task_ids = {i for row in table('tbchaptertask') for i in row['TaskId']}
    guides = {row['ID']: row for row in table('tbguidetask')}
    groups = {}
    for row in table('tbtask'):
        if row['TaskID'] in task_ids and row['GuideConversationID']:
            guide = guides[row['GuideConversationID']]
            assert guide['Action'] == 'Conversation'
            groups[int(guide['ActionParam'][0])] = [row['TaskID'], guide['ID'], row['GuideConversationDelayTime']]
    assert len(groups) == 5
    book = openpyxl.load_workbook(ROOT / 'config/propRecruit.xlsx')
    lines = book['RecruitDialogue']
    texts = openpyxl.load_workbook(ROOT / 'config/propCommonText.xlsx')
    common = texts['CommonText']
    existing = {r[0]: r for r in list(lines.values)[3:] if r[0]}
    existing_text = {r[1]: r for r in list(common.values)[3:] if r[0]}
    languages = {r['ID']: r['SimpleChinese'] for r in table('tblanguage')}
    manifest = {'groups': groups, 'lines': [], 'assets': [], 'missing': [], 'reuse': {}}
    for row in table('tbconversation'):
        group = row['GroupID']
        key = row['ID']
        if key in existing and row['ExImage']:
            name = row['ExImage'].split('/')[-1] + '.png'
            src = ROOT / 'extracted-resources/fairygui/Guide/Images' / name
            if src.exists():
                manifest['assets'].append(asset(src, 'Assets/Data/Widgets/Recruit/Images/' + name, key))
            else:
                manifest['missing'].append(dict(line=key, source=row['ExImage']))
        if group not in groups and (key not in existing or group == 3046):
            continue
        name = row['CharacterImg'].split('/')[-1].lower() + '.png'
        src = ROOT / 'extracted-resources/assets/data/ui/fullbody' / name
        destination = 'Assets/Data/Widgets/Recruit/FullBody/' + name
        if not any(r['destination']==destination for r in manifest['assets']):
            manifest['assets'].append(dict(source=src.relative_to(ROOT).as_posix(), id=row['CharacterImg'],
                destination=destination, sha256=hash_file(src), line=0))
        if key in existing:
            current = existing[key]
            assert Path(current[4]).name.lower()==name
            index = next(r.row for r in lines['A'] if r.value==key)
            lines.cell(index,5).value=destination
            existing[key]=tuple(c.value for c in lines[index])
        if group not in groups:
            continue
        speaker = 10000000 + key * 2
        for offset, field in enumerate(('CharacterName', 'Content')):
            text_id = speaker + offset
            value = languages.get(row[field], row[field])
            entry = ('TEXT_CONVERSATION_' + str(key) + '_' + field.upper(), text_id, value)
            if text_id in existing_text:
                assert existing_text[text_id] == entry
            else:
                common.append(entry)
        record = (key, group, speaker, speaker + 1, destination, row['Direction'])
        if key in existing:
            assert existing[key] == record
        else:
            lines.append(record)
        manifest['lines'].append(record)
    assert len(manifest['lines']) == 6
    book.save(STAGE / 'propRecruit.xlsx')
    texts.save(STAGE / 'propCommonText.xlsx')
    (OUT / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2)+'\n',encoding='utf8')
    print(groups)


if __name__ == '__main__':
    main()
