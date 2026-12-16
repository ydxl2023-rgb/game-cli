"""Project the paid refresh feature separately from the automatic discovery gate."""
import json,sys
from pathlib import Path
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'tools/explore-system/configuration'))
from prepare_regions import read_sheet,read_source,apply_plan
feature,=[r for r in read_source('tbfeatureunlock') if r['ID']['name']=='EventRefresh']
gate,=feature['UnlockNeedCondition']
assert feature['ShowPopup'] and gate['Type']['name']=='ChapterTask' and gate['Value']==62101
icon='Assets/Data/Widgets/Home/Unlock/'+feature['Icon'].split('/')[-1]+'.png'
assert (root/'client'/icon).is_file()
key=feature['ID']['value']
text=dict(ID='TEXT_EVENT_REFRESH_FEATURE',NumID=17000000+key,Context=feature['Name'])
assert all(r['ID']==text['ID'] for r in read_sheet('propCommonText.xlsx','CommonText') if r['NumID']==text['NumID'])
sheets=[
    dict(file='propCommonText.xlsx',sheet='CommonText',fields=[],rows=[text]),
    dict(file='propHomeBuilding.xlsx',sheet='HomeFeature',fields=[],rows=[
        dict(ID=key,RequiredTaskID=gate['Value'],NameTextID=text['NumID'],IconPath=icon)]),
    dict(file='propExplore.xlsx',sheet='ExploreSearch',fields=[['FeatureID','int']],rows=[dict(ID=1,FeatureID=key)])]
work=root/'client/Library/GameCLI/MineExpansion/search'
work.mkdir(exist_ok=True,parents=True)
(work/'plan.json').write_text(json.dumps(dict(sheets=sheets),ensure_ascii=False,indent=2),encoding='utf8')
if '--apply' in sys.argv:
    apply_plan(dict(sheets=sheets),work)
if '--verify' in sys.argv:
    for entry in sheets:
        actual={r['ID']:r for r in read_sheet(entry['file'],entry['sheet'])}
        for row in entry['rows']:
            assert all(actual[row['ID']][k]==v for k,v in row.items())
