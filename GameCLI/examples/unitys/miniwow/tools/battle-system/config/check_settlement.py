"""Check settlement-owned C# conventions and exact source/schema/resource invariants offline."""
from pathlib import Path
import hashlib
import json
import re
import subprocess

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parents[2]
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    battle = PRODUCT/'client/Assets/Scripts/Systems/Battle'
    names = {'BattleOutcomeView.cs','BattlePassageView.cs','BattleSettlementProjection.cs',
             'BattleSettlementEntrance.cs','BattleSettlementViewport.cs','UIFight.cs'}
    prefixes = ('UIBattleRandom','VMBattleRandom','UIBattleStatistic','VMBattleStatistic',
                'UIBattleFailure','VMBattleFailure','UIBattleSettlement','VMBattleSettlement')
    files = sorted(path for path in battle.rglob('*.cs') if path.name in names or path.stem.startswith(prefixes))
    files.append(PRODUCT/'client/Assets/Editor/MiniwowBattleSettlementSetup.cs')
    request = {'files':[{'path':path.relative_to(PRODUCT/'client').as_posix(),
                         'content':path.read_text(encoding='utf8')} for path in files]}
    cli = SOURCE.parents[2]/'clis/code-verify/bin/Release/net8.0/CodeVerify.dll'
    result = subprocess.run(['dotnet','--roll-forward','Major',str(cli)],input=json.dumps(request),
                            capture_output=True,encoding='utf8',check=True)
    report = json.loads(result.stdout)
    (HERE/'settlement-code-check.json').write_text(result.stdout,encoding='utf8')
    checks = []

    def check(name, passed, evidence):
        checks.append({'name':name,'passed':bool(passed),'evidence':evidence})

    check('code-conventions',not [row for row in report['issues'] if row['severity']=='error'],report['issues'])
    source = json.loads((HERE/'settlement-ui-source.json').read_text(encoding='utf8'))
    components = {row['name']:row for row in source['components']}

    def node(component,path):
        current=components[component]
        for index,name in enumerate(path.split('/')):
            child=next(child for child in current['children'] if child['name']==name)
            if index<len(path.split('/'))-1: current=components[child['sourceName']]
        return child

    paths = {'GroupBattleHeroHead':['heroHead/n0','heroHead/icon/icon','heroHead/icon/n51','statusIcon','n32','n35','heroLevel/title'],
             'GroupBattleItem':['item/icon','item/border','item/title','n1'],
             'DataStatisticItem':['head/icon/icon','head/icon/n51','name','number','bar/bar'],
             'OverviewFailedTipsCom':['icon','title'],
             'TeamSettleCom':['n50','teamNameText','n52','n53','n65','n55','n56','n64','heroList','itemList','n66','n67','n68','n69','statisticBtn'],
             'RandomGroupBattleOverviewPage':['bg','mapNameText','goldText','n42','n61','n62','n49','n67','teamList'],
             'BattleDataStatisticPage':['BlurBG/BlackBack','heroList','closeBtn','typeList','title']}
    for component,values in paths.items():
        check('source-paths-'+component,all(node(component,path) for path in values),values)
    images=json.loads((HERE/'settlement-image-imports.json').read_text(encoding='utf8'))
    check('all-original-image-hashes',all(digest(Path(row['source']))==row['sourceSha256'] and
          digest(Path(row['output']))==row['outputSha256'] for row in images),len(images))
    check('no-unverified-rotated-sprites',all(not row.get('sprite',{}).get('rotated') for row in images),len(images))
    plan=json.loads((HERE/'settlement-source-delta.json').read_text(encoding='utf8'))
    sheets={row['sheet']:row for row in plan['sheets']}
    texts=sheets['CommonText']['rows']
    check('legal-language-aliases',all(re.fullmatch('[A-Z][A-Z0-9_]*',row['ID']) for row in texts),len(texts))
    check('unique-language-number',len({row['NumID'] for row in texts})==len(texts),len(texts))
    check('reserved-new-language-range',all(370500<=row['NumID']<=379999 for row in texts),len(texts))
    check('all-current-random-contexts',{201001,201002}.issubset({row['ID'] for row in sheets['FightSettlement']['rows']}),200)
    check('source-single-condition',all((row['ConditionType'],row['ConditionValue'])==(6,60101)
          for row in sheets['FightFailureTip']['rows']),sheets['FightFailureTip']['rows'])
    check('correct-task-guide-table',sheets['TaskGuide']['rows'][0]['ActionExpression']=='ShowDialogue(3046)'
          and sheets['RecruitDialogue']['rows'][0]['ID']==304601,'GuideManager.StartGuide uses TbGuideTask, not TbGuide')
    # Verify original controller identities rather than inferring them from graphic names.
    hero=components['GroupBattleHeroHead']
    check('captain-and-upgrade-original-controller',
          hero['controllers'][node('GroupBattleHeroHead','n32')['gears'][0]['controller']]['name']=='captain'
          and hero['controllers'][node('GroupBattleHeroHead','n35')['gears'][0]['controller']]['name']=='upgrade',
          'n32=captain/fight_icon_1; n35=upgrade/fight_icon_4')
    transition=next(row for row in components['RandomGroupBattleOverviewPage']['transitions'] if row['name']=='in')
    check('all-page-transition-types-supported',all(row['kind'] in [0,2,4] for row in transition['items']),
          sorted({row['kind'] for row in transition['items']}))
    check('all-page-transition-eases-supported',all(row.get('ease',0) in [0,5,17,26] for row in transition['items']),
          sorted({row.get('ease',0) for row in transition['items']}))
    evidence={'scope':'Offline development checks only; A formal Unity authoring and distinct R remain required',
              'checks':checks,'passed':sum(row['passed'] for row in checks),'failed':sum(not row['passed'] for row in checks),
              'files':{path.relative_to(PRODUCT).as_posix():digest(path) for path in files},
              'deltaSha256':digest(HERE/'settlement-source-delta.json')}
    (HERE/'settlement-offline-check.json').write_text(json.dumps(evidence,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
    print(json.dumps({'passed':evidence['passed'],'failed':evidence['failed'],'codeIssues':report['issues']},ensure_ascii=False))


if __name__=='__main__': main()
