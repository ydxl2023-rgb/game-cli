"""Require source-to-export equality before accepting village and upgrade UI data."""
from pathlib import Path
import json
ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).parent
source = json.loads((OUT/'settlement-source.json').read_text(encoding='utf8'))
exported = json.loads((ROOT/'client/Assets/Data/Jsons/Excels/HomeSettlementConfig.bytes').read_text(encoding='utf-8-sig'))['data']
original = {r['ID']: r for r in json.loads((ROOT/'research/config-study/tables/tbguildlevel.json').read_text(encoding='utf8'))}
assert len(source['rows']) == len(exported) == len(original) == 39
for row in source['rows']:
    actual = exported[str(row[0])]
    for column, expected in zip(source['columns'], row):
        assert actual[column[0]] == expected, (row[0], column[0], actual[column[0]], expected)
    cost = original[row[0]]['NeedItem']
    assert actual['Cost'] == (cost['Num'] if cost else 0)
    for key in ['NamePath','RankPath','RankLevelPath','Benefit1Path','Benefit2Path','Benefit3Path']:
        if actual[key]: assert (ROOT/'client'/actual[key]).is_file(), actual[key]
levels = json.loads((ROOT/'client/Assets/Data/Jsons/Excels/HomeBuildingLevelConfig.bytes').read_text(encoding='utf-8-sig'))['data']
original_levels = {r['ID']:r for r in json.loads((ROOT/'research/config-study/tables/tbbuildinglevel.json').read_text(encoding='utf8'))}
for row in levels.values():
    assert row['JumpGuideID'] == original_levels[row['ID']]['JumpType'], row['ID']
result = dict(passed=True, settlementLevels=len(exported), buildingGuideRows=len(levels),
              allFieldsRoundTrip=True, originalCosts=True, spriteFiles=True)
(OUT/'settlement-config-result.json').write_text(json.dumps(result,indent=2),encoding='utf8')
print(json.dumps(result))
