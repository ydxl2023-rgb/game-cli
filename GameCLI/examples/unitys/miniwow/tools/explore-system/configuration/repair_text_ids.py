"""Repair only this delivery's colliding new text IDs, retaining every baseline alias and translation."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil

from openpyxl import load_workbook

from prepare_regions import ROOT, apply_plan, read_sheet


def full_rows(path, name):
    book = load_workbook(path, read_only=False, data_only=True)
    page = book[name]
    fields = [cell.value for cell in page[2]]
    result = [dict(zip(fields, row)) for row in list(page.values)[3:] if row[0] is not None]
    book.close()
    return result


def entry(file, name, rows):
    return dict(file=file, sheet=name, fields=[], rows=rows)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)
    baseline_path = ROOT / 'client/Library/GameCLI/ExploreSystem/configuration/before-regions-source/propCommonText.xlsx'
    baseline = {row['ID']: row for row in full_rows(baseline_path, 'CommonText')}
    current = full_rows(ROOT / 'config/propCommonText.xlsx', 'CommonText')
    for row in current:
        if row['ID'] in baseline:
            assert row == baseline[row['ID']], ('Existing source text changed', row['ID'])
    assert set(baseline).issubset({row['ID'] for row in current})
    added = [row for row in current if row['ID'] not in baseline]
    assert len(added) == 101, len(added)
    maximum = max(row['NumID'] for row in baseline.values())
    assignments = {row['ID']: maximum + index + 1 for index, row in enumerate(added)}
    old_ids = {row['ID']: row['NumID'] for row in added}
    rows = [dict(ID=alias, NumID=number) for alias, number in assignments.items()]
    id_plan = dict(sheets=[entry('propCommonText.xlsx', 'CommonText', rows)])
    (args.output / 'new-text-id-plan.json').write_text(json.dumps(dict(
        baselineSHA256=hashlib.sha256(baseline_path.read_bytes()).hexdigest(), oldIDs=old_ids,
        newIDs=assignments, plan=id_plan), ensure_ascii=False, indent=2), encoding='utf8')
    for file in ['propCommonText.xlsx', 'propExplore.xlsx', 'propHomeBuilding.xlsx', 'propLanguage.xlsx']:
        shutil.copy2(ROOT / 'config' / file, args.output / ('before-repair-' + file))
    if not args.apply:
        print(json.dumps(dict(planned=True, newAliases=len(added), output=str(args.output))))
        return

    assert len(read_sheet('propCommonText.xlsx', 'CommonText')) == len(current), 'Use full worksheet reading first.'
    id_output = args.output / 'ids'
    id_output.mkdir()
    apply_plan(id_plan, id_output)
    references = []
    for name, prefix in [('ExploreArea', 'TEXT_EXPLORE_AREA_NAME_'), ('ExploreStage', 'TEXT_EXPLORE_STAGE_NAME_')]:
        refs = [dict(ID=row['ID'], NameTextID=assignments[prefix + str(row['ID'])])
                for row in read_sheet('propExplore.xlsx', name)]
        references.append(entry('propExplore.xlsx', name, refs))
    refs = []
    for row in read_sheet('propHomeBuilding.xlsx', 'HomeBuildingItem'):
        alias = 'TEXT_EXPLORE_ITEM_NAME_' + str(row['ID'])
        if alias in assignments:
            refs.append(dict(ID=row['ID'], NameTextID=assignments[alias],
                             DescriptionTextID=assignments['TEXT_EXPLORE_ITEM_DESC_' + str(row['ID'])]))
    references.append(entry('propHomeBuilding.xlsx', 'HomeBuildingItem', refs))
    references.append(entry('propHomeBuilding.xlsx', 'HomeBuilding', [dict(ID=60005,
        NameTextID=assignments['TEXT_GRAVEYARD_TITLE'], NpcNameTextID=assignments['TEXT_GRAVEYARD_NPC'])]))
    refs = []
    for row in read_sheet('propHomeBuilding.xlsx', 'HomeBuildingCondition'):
        if row['OwnerKind'] == 1 and row['OwnerID'] == 1041:
            refs.append(dict(ID=row['ID'], DescriptionTextID=assignments['TEXT_GRAVEYARD_LOCKED']))
        elif row['OwnerKind'] == 2 and row['OwnerID'] // 1000 == 60005:
            refs.append(dict(ID=row['ID'], DescriptionTextID=assignments[
                'TEXT_GRAVEYARD_GUILD_REQUIREMENT_' + str(row['Value'])]))
    references.append(entry('propHomeBuilding.xlsx', 'HomeBuildingCondition', refs))
    reference_plan = dict(sheets=references)
    (args.output / 'reference-plan.json').write_text(json.dumps(reference_plan, indent=2), encoding='utf8')
    ref_output = args.output / 'references'
    ref_output.mkdir()
    apply_plan(reference_plan, ref_output)
    final = full_rows(ROOT / 'config/propCommonText.xlsx', 'CommonText')
    assert len({row['NumID'] for row in final}) == len(final)
    for row in final:
        if row['ID'] in baseline:
            assert row == baseline[row['ID']], row['ID']
    for book in ['propLanguage.xlsx']:
        assert (ROOT / 'config' / book).read_bytes() == (args.output / ('before-repair-' + book)).read_bytes()
    report = dict(repaired=True, oldAliasesPreserved=len(baseline), newAliases=len(added),
                  uniqueNumericIDs=len(final), translationWorkbookUnchanged=True, output=str(args.output))
    (args.output / 'result.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print(json.dumps(report))


if __name__ == '__main__':
    main()
