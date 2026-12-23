from pathlib import Path
base=Path(__file__).parent
def save(name,items):
    (base/(name+'.tsv')).write_text(''.join(f'{delay}\t{cmd}\n' for delay,cmd in items))
pages=[
('Hero','route Heroes','ReqHeroClose'),('BattleDeployment','ReqHeroDeploy','ReqBattleDeploymentClose'),
('Inn','InnOpenRequested','ReqInnClose'),('Shop','ShopOpenRequested','ReqShopClose'),
('Hospital','ReqHospitalVisit','ReqHospitalClose'),('Recruit','RecruitOpenRequested','ReqRecruitClose'),
('ChapterTask','ReqChapterTaskOpen','ReqChapterTaskClose'),('DailyTask','route Task','ReqDailyClose'),
('GrowthTrial','route GrowthTrial','ReqGrowthTrialClose'),('SevenDaySign','route SevenDayLogin','ReqSevenDaySignClose'),
('Blacksmith','SystemActive','ReqBlacksmithClose'),('Manor','route World','ReqManorClose'),
('Arena','route PlayMode','ReqArena'),('Tower','ReqTowerOpen','ReqTower'),
('BattleEntry','map','mapclose'),('ExploreBigMap','ReqExploreAreaOpen','ReqExploreAreaClose')]
def ui(n):
    out=[(2,'count')]
    for title,start,end in pages:
        parent={'BattleDeployment':('route Heroes','ReqHeroClose'),'Tower':('route PlayMode','ReqArena'),'ExploreBigMap':('map','mapclose')}.get(title)
        if parent:out.append((1.5,parent[0]))
        for i in range(n):
            out.extend([(1.5 if not i else .65,start),(.08,'check '+title)])
            if not i:
                out.append((.4,'count'))
                if title=='BattleDeployment':out.append((.4,'filters'))
            out.extend([(.7,end),(.05,'check '+title)])
            if i in (0,9,19,29):out.append((.5,'count'))
        if parent:out.append((1,parent[1]))
    return out
save('pilot',ui(1))
save('pages',ui(30)+[(65,'wait'),(2,'full')])
save('snap',[(2,'full'),(12,'snap'),(2,'route Heroes'),(2,'check Hero'),(2,'full'),(1,'ReqHeroClose'),(3,'ReturnToLogin'),(1,'check Login'),(2,'full'),(9,'login'),(2,'home'),(2,'full')])
save('focus',[(15,'game'),(15,'scene'),(15,'game'),(12,'attach'),(12,'detach'),(3,'full'),(12,'snap')])
save('fight',[(2,'route PlayMode'),(1,'check Arena'),(2,'ReqTowerOpen'),(1,'check Tower'),(1,'full')]+[(3,'challenge'),(5,'count'),(16,'wait'),(1,'tower'),(2,'count')]*3+[(1,'ReqTower'),(2,'ReqArena'),(2,'full'),(2,'upgrade'),(2,'claim')])
save('trade',[(2,'wallet'),(3,'SystemActive'),(1,'check Blacksmith'),(20,'trade'),(2,'wallet'),(12,'ReqBlacksmithClose'),(2,'wallet'),(1,'full')])
save('trace',[(5,'wait'),(3,'left'),(1,'stop'),(2,'route Heroes'),(1,'ReqHeroDeploy'),(1,'filters'),(1,'ReqBattleDeploymentClose'),(1,'ReqHeroClose'),(2,'route World'),(1,'ReqManorClose')])
# Run on the non-Development player. Separate product gates have independent source checkpoints.
def repeated(blocks,n=30):
    out=[(2,'count')]
    for title,start,end in blocks:
        parent={'BattleDeployment':('route Heroes','ReqHeroClose'),'Tower':('route PlayMode','ReqArena'),'ExploreBigMap':('map','mapclose'),'ManorDungeonStart':('route World','ReqManorClose'),'ExploreLevel':('map','mapclose')}.get(title)
        if parent:out.append((2,parent[0]))
        for i in range(n):
            t=1.65 if not i else .65
            if title=='Hospital':t=9 if not i else 1.3
            if title=='RecruitCall':t=2 if not i else .95
            out.extend([(t,start),(.06,'check '+title)])
            if not i:
                out.append((.5,'count'))
                if title=='BattleDeployment':out.append((.6,'filters'))
            out.extend([(.72,end),(.06,'check '+title)])
            if i in (0,9,19,29):out.append((.55,'count'))
        if parent:out.append((1,parent[1]))
    return out
custom=[p for p in pages if p[0] not in ('Recruit','GrowthTrial','Hospital')]
custom.extend([('ExploreLevel','level','levelclose'),('ManorDungeonStart','dungeon','dungeonclose'),('RecruitCall','RecruitOpenRequested','callclose'),('Hospital','ReqHospitalVisit','ReqHospitalClose')])
save('cycles',repeated(custom)+[(65,'wait'),(2,'full'),(4,'ReturnToLogin'),(2,'check Login'),(2,'full')])
save('trial',[(4,'trial'),(2,'ReqChapterTaskClose')]+repeated([('GrowthTrial','route GrowthTrial','ReqGrowthTrialClose')])+[(1,'full')])
save('deal',[(1,'status'),(1,'equipment'),(1,'wallet'),(3,'SystemActive'),(1,'check Blacksmith'),(20,'trade'),(1,'wallet'),(12,'ReqBlacksmithClose'),(1,'wallet'),(1,'equipment'),(2,'route Heroes'),(1,'check Hero'),(3,'enhance'),(1,'equipment'),(1,'ReqHeroClose'),(1,'status'),(1,'count')])
save('battles',[(1,'status'),(2,'route PlayMode'),(1,'check Arena'),(2,'ReqTowerOpen'),(1,'check Tower'),(1,'count')]+[(2,'challenge'),(5,'count'),(2,'tower'),(5,'skip'),(1,'tower'),(1,'count')]*3+[(2,'ReqTower'),(2,'ReqArena'),(1,'check Home'),(1,'count'),(3,'upgrade'),(3,'claim'),(2,'status'),(1,'full')])
save('history',[(1,'status'),(2,'route PlayMode'),(1,'check Arena'),(3,'replay'),(10,'count'),(15,'wait'),(1,'count'),(2,'ReqArena'),(2,'check Home'),(1,'full')])
save('quick',[(8,'wait'),(3,'left'),(3,'stop'),(2,'status'),(1,'count')])
save('routes',[(1,'status'),(1,'count')]+[(14,'wait'),(1,'status')]*6+[(1,'count')])
save('opening',[(15,'wait'),(1,'count'),(10,'wait'),(1,'check Home'),(1,'count')])
save('focus',[(2,'count'),(15,'game'),(15,'scene'),(15,'game'),(12,'attach'),(12,'detach'),(3,'full'),(12,'snap')])
save('income',[(1,'production'),(2,'tax'),(2,'collectTax'),(1,'production'),(2,'taxclose')]+[(12,'wait'),(1,'production')]*5+[(1,'count'),(1,'status'),(2,'map'),(1,'check BattleEntry'),(2,'search'),(2,'random'),(1,'status'),(2,'count')])
save('event',[(1,'status'),(2,'map'),(1,'check BattleEntry'),(2,'random'),(1,'status'),(2,'count'),(15,'wait'),(1,'status')])
