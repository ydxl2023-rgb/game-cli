"""Prepare one existing hero's representative inn-consumer configuration without writing formal inputs."""
from io import BytesIO
import datetime
import hashlib
import json
from pathlib import Path

from openpyxl import load_workbook


ROOT = Path(__file__).resolve().parents[5]
HERE = Path(__file__).resolve().parent


def sha(data):
    return hashlib.sha256(data).hexdigest()


def workbook_values(raw):
    book = load_workbook(BytesIO(raw), data_only=False)
    values = {sheet.title: [list(row) for row in sheet.values] for sheet in book}
    book.close()
    return values


def records(values):
    names = values[1]
    return [dict(zip(names, row)) for row in values[3:] if row[0] is not None]


def main():
    relative = 'config/propExploreDispatch.xlsx'
    raw = (ROOT / relative).read_bytes()
    values = workbook_values(raw)
    heroes = records(values['ExploreDispatchHero'])
    assert values['ExploreDispatchHero'][1] == ['ID', 'ActorID', 'ReturnX', 'ReturnY', 'ReturnZ']
    assert len(values['ExploreDispatchHero']) == 6 and [row['ID'] for row in heroes] == [125, 129, 133]
    setting = next(row for row in records(values['ExploreDispatchSetting']) if row['ID'] == 1)
    assert setting['MaxHeroes'] == 6
    recruit_path = ROOT / 'config/propRecruit.xlsx'
    recruit = next(row for row in records(workbook_values(recruit_path.read_bytes())['RecruitHero']) if row['ID'] == 138)
    proposed = dict(ID=138, ActorID=recruit['ActorID'], ReturnX=recruit['EndX'],
                    ReturnY=recruit['EndY'], ReturnZ=recruit['EndZ'])
    assert proposed == dict(ID=138, ActorID=12, ReturnX=-19.59, ReturnY=35.3, ReturnZ=-5.33)
    assert recruit['InitialGold'] == 0
    ledger_path = ROOT / 'tools/dungeon-tax-batch/acceptance/NATURAL-C05-LEDGER.json'
    ledger = json.loads(ledger_path.read_text(encoding='utf8'))
    assert (ledger['hero138NetFromActualEntries'], ledger['hero138ActualWeaponPrice'],
            ledger['hero138FinalPersonalGold']) == (131, 113, 18)
    baseline_exports = {}
    for path in (ROOT / 'client/Assets/Data/Jsons/Excels').glob('*.bytes'):
        baseline_exports[path.name] = dict(sha256=sha(path.read_bytes()), bytes=path.stat().st_size)
    hero_export = ROOT / 'client/Assets/Data/Jsons/Excels/ExploreDispatchHeroConfig.bytes'
    exported = json.loads(hero_export.read_text(encoding='utf-8-sig'))
    assert {int(key) for key in exported['data']} == {125, 129, 133}
    generated = ROOT / 'client/Assets/Scripts/Config/client/ExploreDispatchHeroConfig.cs'
    cli = ROOT / 'client/Library/UnityCLI/UnityCLI.exe'
    command = [str(cli), '--project', str(ROOT / 'client'), '--format', 'json', 'excel', 'insert',
               '--file', str(ROOT / relative), '--sheet', 'ExploreDispatchHero', '--header-row', '2',
               '--values-json', json.dumps(proposed, separators=(',', ':'))]
    contract = dict(schemaVersion=1, preparedAtUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
        scope='One existing hero 138 as a necessary representative inn service consumer; not a complete exploration system',
        workbook=relative, sheet='ExploreDispatchHero', operation='insert', proposedRow=proposed,
        existingHeroIDs=[125,129,133], expectedHeroIDsAfter=[125,129,133,138], expectedSourceRowCount=7,
        baselineSourceSHA256=sha(raw), recruitSource=dict(path='config/propRecruit.xlsx', sha256=sha(recruit_path.read_bytes()),
            rowID=138, fieldMapping={'ActorID':'ActorID','ReturnX':'EndX','ReturnY':'EndY','ReturnZ':'EndZ'}, InitialGold=0),
        preserve=dict(MaxHeroes=6, nativeMapSlotCount=6, InitialPower=setting['InitialPower'],
            noSettingEdits=True, noWalletOrInventoryOrSeedEdits=True, noAdditionalHero139=True,
            noChapterConfiguration=True, soleNativeStamina='existing dispatch.stamina and staminaCapacity',
            solePersonalWallet='existing heroGoldById[138]',
            schemaUnchanged=True, oldSourceValuesUnchanged=True),
        lawfulLowGoldEvidence=dict(path=str(ledger_path.relative_to(ROOT)).replace('\\','/'), sha256=sha(ledger_path.read_bytes()),
            actualNetParts=[63,68], actualNet=131, actualWeaponPayment=113, actualPersonalGold=18,
            initialGold=0, level11FirstFoodPrice=22, grantOrFixtureWalletEditAllowed=False,
            limitation='This preserved historical legal-input evidence must be rechecked against the input actually used by R; this plan changes no save.'),
        requiredCompanion='A supplies only the existing map identity dictionary entry for 138; six native slots remain unchanged',
        baselineFormalExports=baseline_exports,
        generatedClass=dict(path=str(generated.relative_to(ROOT)).replace('\\','/'), sha256=sha(generated.read_bytes()),
                            expectedByteIdenticalAfterExport=True),
        execution=dict(dryRunCommand=command+['--dry-run'], applyCommand=command,
                       operatedBy='M only after R returns the shared Editor; B executed neither command'))
    # Keep a binary source copy and a full semantic baseline in this new workspace only.
    backup = HERE / 'propExploreDispatch-before.xlsx'
    if backup.exists():
        assert backup.read_bytes() == raw
    else:
        backup.write_bytes(raw)
    (HERE / 'source-values-before.json').write_text(json.dumps(values,ensure_ascii=False,indent=2),encoding='utf8')
    (HERE / 'hero-export-before.json').write_text(json.dumps(exported,ensure_ascii=False,indent=2),encoding='utf8')
    (HERE / 'contract.json').write_text(json.dumps(contract,ensure_ascii=False,indent=2),encoding='utf8')
    (HERE / 'cli-plan.json').write_text(json.dumps(dict(dryRun=command+['--dry-run'],write=command),indent=2),encoding='utf8')
    assert (ROOT / relative).read_bytes() == raw
    print(json.dumps(dict(prepared=True,formalWorkbookModified=False,cliExecuted=False,unityOperated=False,
                          proposedRow=proposed,sourceSHA256=sha(raw),MaxHeroesPreserved=6,nativeSlotsPreserved=6)))


if __name__ == '__main__':
    main()
