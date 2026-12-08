"""Prepare the inn MapId text contract; M alone applies after the current R run ends.

Default writes only this tools directory. --apply edits source workbooks using
the existing UnityCLI writer; it does not export, compile, or run Unity gameplay.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import re
import shutil
import sys
from xml.sax.saxutils import escape
from zipfile import ZipFile
import xml.etree.ElementTree as ET

from openpyxl import load_workbook
from openpyxl.utils import get_column_letter


ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'configuration'))
from merge_source import execute, prepare, read_snapshot, verify_preserved
from collect_contract import workbook_records


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read_original(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_text(encoding='utf8'))


def collect_contract():
    areas = {row['ID']: row for row in read_original('tbbattlearea')}
    levels = [row for row in read_original('tbbuildinglevel') if row['ID'] // 1000 == 60017]
    book = load_workbook(ROOT / 'config/propCommonText.xlsx', data_only=True)
    current = workbook_records(book, 'CommonText')
    by_number = {row['NumID']: row for row in current}
    by_alias = {row['ID']: row for row in current}
    book.close()
    descriptions = []
    texts = []
    references = []
    for level in levels:
        for order, condition in enumerate(level['BuildingUpCondition'], 1):
            if condition['Type']['name'] != 'MapId':
                continue
            area_id = condition['Value']
            alias = 'TEXT_BUILDING_AREA_REQUIREMENT_' + str(area_id)
            number = by_alias[alias]['NumID'] if alias in by_alias else 30531 + area_id - 6
            assert number not in by_number or by_number[number]['ID'] == alias, (number, alias)
            text = '到达' + areas[area_id]['Name']
            descriptions.append(dict(ID=level['ID'] * 10 + order, DescriptionTextID=number))
            texts.append(dict(ID=alias, NumID=number, Context=text))
            references.append(dict(conditionID=level['ID'] * 10 + order, targetLevel=level['Level'],
                                   conditionType=condition['Type']['value'], areaID=area_id,
                                   originalAreaName=areas[area_id]['Name'], descriptionTextID=number,
                                   descriptionAlias=alias, description=text))
    assert len(descriptions) == 15 and {row['areaID'] for row in references} == set(range(6, 21))
    sources = [ROOT / 'research/config-study/tables/tbbattlearea.json',
               ROOT / 'research/config-study/tables/tbbuildinglevel.json',
               ROOT / 'research/code-study/managed/decompiled/HotUpdate/Zombie/PlayerProxy.cs',
               ROOT / 'research/code-study/managed/decompiled/HotUpdate/Zombie/LevelProxy.cs']
    return dict(schemaVersion=1, scope='Inn MapId condition text; no area unlock state or gameplay acceptance',
                files={'HomeBuildingCondition': 'propHomeBuilding.xlsx', 'CommonText': 'propCommonText.xlsx'},
                appendColumns={'HomeBuildingCondition': [['DescriptionTextID', 'int']]},
                sheets={'HomeBuildingCondition': descriptions, 'CommonText': texts},
                sourceReferences=references,
                sources=[dict(path=str(path.relative_to(ROOT)).replace('\\', '/'), sha256=sha(path)) for path in sources])


def append_description_schema(path, output):
    book = load_workbook(path, data_only=True)
    sheet = book['HomeBuildingCondition']
    names = list(sheet.values)[1]
    if 'DescriptionTextID' in names:
        assert list(sheet.values)[2][names.index('DescriptionTextID')] == 'int'
        book.close()
        return
    assert list(names) == ['ID', 'OwnerKind', 'OwnerID', 'Type', 'Value']
    column = get_column_letter(len(names) + 1)
    row_count = sheet.max_row
    book.close()
    with ZipFile(path) as archive:
        ns = {'x': 'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
        workbook = ET.fromstring(archive.read('xl/workbook.xml'))
        sheets = workbook.find('x:sheets', ns)
        index = next(i + 1 for i, entry in enumerate(sheets) if entry.attrib['name'] == 'HomeBuildingCondition')
        entry = f'xl/worksheets/sheet{index}.xml'
        original = archive.read(entry).decode('utf8')
        modified = original
        for row, value in enumerate(['Localized condition description', 'DescriptionTextID', 'int'], 1):
            pattern = re.compile(r'<(?P<tag>(?:[A-Za-z_][\w.-]*:)?row)\b[^>]*\br="' + str(row)
                                 + r'"[^>]*>.*?</(?:[A-Za-z_][\w.-]*:)?row>', re.DOTALL)
            matches = list(pattern.finditer(modified))
            assert len(matches) == 1, row
            match = matches[0]
            prefix = match.group('tag')[:-3]
            coordinate = column + str(row)
            assert 'r="' + coordinate + '"' not in match.group(0), coordinate
            cell = (f'<{prefix}c r="{coordinate}" t="inlineStr"><{prefix}is>'
                    f'<{prefix}t>{escape(value)}</{prefix}t></{prefix}is></{prefix}c>')
            closing = '</' + match.group('tag') + '>'
            replacement = match.group(0)[:-len(closing)] + cell + closing
            modified = modified[:match.start()] + replacement + modified[match.end():]
        dimension = re.compile(r'(<(?:[A-Za-z_][\w.-]*:)?dimension\b[^>]*\bref=")[^"]*(")')
        modified, count = dimension.subn(r'\g<1>A1:' + column + str(row_count) + r'\g<2>', modified)
        assert count == 1
        temporary = output / 'propHomeBuilding-schema-only.xlsx'
        with ZipFile(temporary, 'w') as destination:
            for info in archive.infolist():
                destination.writestr(info, modified.encode('utf8') if info.filename == entry
                                     else archive.read(info.filename))
    # Avoid the previous openpyxl save normalization of unrelated empty strings.
    shutil.copy2(temporary, path)
    (output / 'description-schema.json').write_text(json.dumps(dict(
        sheet='HomeBuildingCondition', addedColumn=column, headersOnly=True,
        mechanism='Localized XLSX header XML append preserves all preexisting cells',
        beforeWorksheetSHA256=hashlib.sha256(original.encode('utf8')).hexdigest(),
        afterWorksheetSHA256=hashlib.sha256(modified.encode('utf8')).hexdigest()), indent=2), encoding='utf8')


def verify_export(contract, directory):
    table = json.loads((directory / 'HomeBuildingConditionConfig.bytes').read_text(encoding='utf-8-sig'))['data']
    common = json.loads((directory / 'CommonTextConfig.bytes').read_text(encoding='utf-8-sig'))['data']
    language = json.loads((directory / 'LanguageConfig.bytes').read_text(encoding='utf-8-sig'))['data']
    for reference in contract['sourceReferences']:
        condition = table[str(reference['conditionID'])]
        assert (condition['OwnerKind'], condition['OwnerID'], condition['Type'], condition['Value']) == (
            2, reference['conditionID'] // 10, 1, reference['areaID'])
        assert condition['DescriptionTextID'] == reference['descriptionTextID']
        context = str(common[str(condition['DescriptionTextID'])]['Context'])
        assert language[context] == reference['description']
    return dict(status='passed', descriptions=15, localizedOriginalAreaNames=15,
                scope='Configuration text only; absent exploration unlock input must remain locked')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--verify-output', type=Path)
    args = parser.parse_args()
    contract = collect_contract()
    if args.verify_output:
        result = verify_export(contract, args.verify_output / 'json')
        (HERE / 'export-validation.json').write_text(json.dumps(result, indent=2), encoding='utf8')
        print(json.dumps(result))
        return
    actions = prepare(contract)
    if not args.apply:
        (HERE / 'contract.json').write_text(json.dumps(contract, ensure_ascii=False, indent=2), encoding='utf8')
        (HERE / 'planned-actions.json').write_text(json.dumps(actions, ensure_ascii=False, indent=2), encoding='utf8')
        print(json.dumps(dict(mode='tools-only plan', actions=len(actions), descriptions=15,
                             sourceWorkbooksModified=False, frozenInnContractModified=False)))
        return
    output = ROOT / 'client/Library/GameCLI/InnSystem/condition-description' / datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    output.mkdir(parents=True, exist_ok=False)
    files = sorted(set(contract['files'].values()))
    baseline = {file: read_snapshot(file) for file in files}
    for file in files:
        shutil.copy2(ROOT / 'config' / file, output / file)
    (output / 'before-values.json').write_text(json.dumps(baseline, ensure_ascii=False, indent=2), encoding='utf8')
    (output / 'planned-actions.json').write_text(json.dumps(actions, ensure_ascii=False, indent=2), encoding='utf8')
    (output / 'contract.json').write_text(json.dumps(contract, ensure_ascii=False, indent=2), encoding='utf8')
    append_description_schema(ROOT / 'config/propHomeBuilding.xlsx', output)
    execute(actions, output)
    changes = verify_preserved(contract, baseline)
    (output / 'preservation-result.json').write_text(json.dumps(dict(
        untargetedExistingValuesPreserved=True, approvedExistingFieldChanges=changes,
        sourceSHA256={file: sha(ROOT / 'config' / file) for file in files}),
        ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(applied=True, actions=len(actions), receipts=str(output))))


if __name__ == '__main__':
    main()
