"""Prepare an independent settlement delta; never modifies the queued battle-source-plan."""
import hashlib
import json
from pathlib import Path
from read_source_workbook import read

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
TABLES = SOURCE / 'research/config-study/tables'


def load(name):
    return json.loads((TABLES / (name + '.json')).read_text(encoding='utf-8'))


def main():
    stages = load('tbbattle')
    areas = {row['ID']: row for row in load('tbbattlearea')}
    closure = json.loads((HERE / 'mainline-closure.json').read_text(encoding='utf-8'))
    # Include all fixed entry IDs supported by this delivery, including assembly-only source rows.
    wanted = {row['ID'] for row in closure['records']['tbbattle']} | set(range(101001, 101013)) | {201001,201002}
    languages = []
    allocation = 370499

    def text(value, alias=None):
        nonlocal allocation
        allocation += 1
        languages.append({'ID': alias or 'TEXT_BATTLE_SETTLEMENT_SOURCE_' + str(allocation), 'NumID': allocation, 'Context': value})
        return allocation

    tips = []
    unique = {}
    rows = []
    for stage in stages:
        if stage['ID'] not in wanted:
            continue
        tip_ids = []
        for tip in stage['FailTips']:
            key = json.dumps(tip, ensure_ascii=False, sort_keys=True)
            if key not in unique:
                condition = tip['Condition']
                identifier = len(tips) + 1
                unique[key] = identifier
                tips.append({'ID': identifier, 'TitleTextID': text(tip['Title']),
                             'IconPath': 'Battle/Settlement/' + tip['Icon'].split('/')[-1],
                             'ConditionType': condition['Type']['value'] if condition else 0,
                             'ConditionValue': condition['Value'] if condition else 0})
            tip_ids.append(unique[key])
        area = areas[stage['AreaId']]
        rows.append({'ID': stage['ID'], 'AreaID': area['ID'], 'FinalBossID': area['Boss'][-1],
                     'MapNameTextID': text(stage['SceneName']), 'StageNameTextID': text(stage['BattleName']),
                     'DefeatGuideID': load('tbglobal')[0]['DefeatGuideConversation'],
                     'FailTipIDs': '{' + ','.join(map(str, tip_ids)) + '}'})
    fixed = [('ID','int'), ('AreaID','int'), ('FinalBossID','int'), ('MapNameTextID','int'),
             ('StageNameTextID','int'), ('DefeatGuideID','int'), ('FailTipIDs','List<int>')]
    tip_fields = [('ID','int'), ('TitleTextID','int'), ('IconPath','string'), ('ConditionType','int'), ('ConditionValue','int')]
    for alias,value in {'RETURN':'返回','TRY':'再试一次','NEXT':'下一步','EMPTY':'一无所获','RANDOM_RETURN':'点击任意位置返回主城',
                        'GOLD':'全体获得','STAT_TITLE':'战斗统计','STAT_DAMAGE':'伤害','STAT_TAKEN':'承伤','STAT_HEAL':'治疗',
                        'STAT_NUMBER':'{0} <color=#ffa627>( {1}% )</color>'}.items():
        text(value,'TEXT_BATTLE_SETTLEMENT_' + alias)
    conversation = next(row for row in load('tbconversation') if row['ID']==304601)
    speaker = text(conversation['CharacterName'])
    content = text(conversation['Content'])
    result = {'sheets': [{'file':'propFight.xlsx', 'sheet':'FightSettlement', 'fields':fixed, 'rows':rows},
                         {'file':'propFight.xlsx', 'sheet':'FightFailureTip', 'fields':tip_fields, 'rows':tips},
                         {'file':'propTask.xlsx', 'sheet':'TaskGuide', 'fields':[], 'rows':[
                             {'ID':8000006,'NumID':8000006,'GroupID':8000,'TaskGuideType':'Strong','SourceGuideType':0,
                              'NeedSave':True,'ConditionExpression':'true','ActionExpression':'ShowDialogue(3046)',
                              'NextID':0,'FailureNextID':0}]},
                         {'file':'propRecruit.xlsx', 'sheet':'RecruitDialogue', 'fields':[], 'rows':[
                             {'ID':304601,'GroupID':3046,'SpeakerTextID':speaker,'ContentTextID':content,
                              'PortraitPath':'Battle/Settlement/Conversation_hero_20029','Direction':conversation['Direction']}]},
                         {'file':'propCommonText.xlsx', 'sheet':'CommonText',
                          'fields':[('ID','string'), ('NumID','int'), ('Context','string')], 'rows':languages}],
              'notes':['Independent delta only; original queued battle-source-plan remains frozen.',
                       'FailTip eligibility: original PlayerProxy.IsMeetCondition ChapterTask reads FinishedChapterTasks.Contains(Value).',
                       'All original selected FailTips have one scalar condition (type6, value60101).',
                       'Original unknown condition defaults true; target intentionally rejects unsupported conditions.',
                       'firstFailed server history is unavailable in old saves; unknown migration must not claim first failure.']}
    original_items = {row['Id']:row for row in load('tbitem')}
    current_items = read(SOURCE/'config/propHomeBuilding.xlsx')['HomeBuildingItem']['rows']
    item_ids = {int(row['values']['ID']) for row in current_items if row['values'].get('ID')} | {70047}
    quality_rows = [{'ID':identity,'Quality':original_items[identity]['Quality']['value']}
                    for identity in sorted(item_ids) if identity in original_items]
    result['sheets'].insert(-1, {'file':'propHomeBuilding.xlsx','sheet':'HomeBuildingItem',
                                'fields':[('Quality','int')],'rows':quality_rows})
    path = HERE / 'settlement-source-delta.json'
    path.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
                      'stages':len(rows),'tips':tips,'texts':len(languages)},ensure_ascii=False))


if __name__ == '__main__':
    main()
