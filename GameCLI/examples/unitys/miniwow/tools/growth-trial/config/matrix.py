"""Rebuild the MW-040 condition and navigation audit from the supplied source tables."""
import csv

from configure import HERE, keyed, project

# Producer names describe the required input, not acceptance of those producers.
inputs = {
    'Login': ('MW-040', '活动期内的实际登录日，同日只计一次'),
    'ClearDesignatedDungeonChapter': ('MW-043', '圣印之塔 Param1 指定关卡胜利收据'),
    'ManorGatherResourceTimes': ('MW-048/049', '领地资源点采集结算，Param1=-1、Param2=0'),
    'AllStatueLevelTo': ('MW-045', '各圣印部位真实强化等级均达到 Param1'),
    'ManorReachLevel': ('MW-048', '领地升级提交后当前等级，原跳转指向 TurfWar'),
    'PVPTimes': ('MW-042/053', '竞技场有效挑战，独立于 CumulativePVPTimes'),
    'HaveRelicLevelNumber': ('MW-040 接入，藏品无独立工单', '实际拥有且等级达 Param1 的藏品数'),
    'HaveRelicQualityNumber': ('MW-040 接入，藏品无独立工单', '按藏品原品质 Param1 统计持有数量，不能用道具品质推算'),
    'HaveStatueNumber': ('MW-044', '按 Param1 阶级与 Param2 品质统计已装配圣印'),
    'ManorPlunderResourceTimes': ('MW-050', '领地抢夺资源结算，不能使用采集记录'),
    'TotalHeroRecruitmentCount': ('MW-070/040', '常规招募 regularCount 两处真实提交，ObserveGrowthTrial 只记录活动期增量'),
    'HeroBreakthrougCount': ('MW-035/069/040', 'HomeVillageEntity.CommitHero 的有效升星，排除初始星级与合成'),
    'HeroEquipmentLevel': ('MW-077/040', 'BlacksmithEntity.CountEquippedHeroes 按阶级、品质和部位对当前英雄去重'),
    'AssembleRandomBossTimes': ('MW-072/040', '随机副本实际扣费集结，排除更新同 attemptId，不要求胜场'),
    'AnyWorkerReachLevel': ('MW-040 接入，佣兵无独立工单', '领地佣兵实际升级后的最高等级')
}
tasks = keyed('task', 'TaskID')
guides = keyed('guidetask')
tables, texts = project()
days = {g: row['ID'] for row in tables['GrowthTrialTask'][1] for g in row['GroupIDs']}
with (HERE / 'consumers.csv').open('w', encoding='utf8', newline='') as stream:
    writer = csv.writer(stream, lineterminator='\n')
    writer.writerow(['day','group','title','taskID','sourceType','condition','shape','parameters','finish',
                     'description','rewards','guideID','guideEnd','lastAction','owner','requiredProducer'])
    for group in tables['GrowthTrialGroup'][1]:
        for key in group['TaskIDs']:
            task = tasks[key]
            args = task['FinishConditionValues']
            condition = task['FinishConditionType']
            root = task['JumpType']
            current, last, target = root, '', ''
            visited = set()
            while current > 0:
                assert current not in visited
                visited.add(current)
                step = guides[current]
                assert not step['FNextID']
                target = step['Action'] + '(' + ','.join(step['ActionParam']) + ')'
                last = current
                current = step['NextID']
            writer.writerow([days[group['ID']], group['Name'], texts[group['TitleTextID']], key, condition['value'],
                             condition['name'], args['$type'].split('.')[-1],
                             '/'.join(str(args[k]) for k in ('Param1','Param2','Param3') if k in args),
                             task['FinishValue'], task['TaskDescription'],
                             ' '.join(f"{r['Id']}×{r['Num']}" for r in task['Reward']),
                             root, last, target, *inputs[condition['name']]])
