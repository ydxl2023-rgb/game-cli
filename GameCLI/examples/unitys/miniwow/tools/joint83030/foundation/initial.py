"""Label every observed field of the blank local save and projected Home profile."""
from pathlib import Path
import csv,json
here=Path(__file__).resolve().parent
save=json.loads(next(s[8:] for s in (here/'check.log').read_text(encoding='utf-8-sig').splitlines() if s.startswith('initial=')))
home=json.loads((here.parents[2]/'client/Assets/Data/Config/Home.json').read_text(encoding='utf-8-sig'))['profile']
owners={
    'items.70001':'Home.xlsx → Home.json profile.gold → HomeEntity → HomeVillageEntity(initialGold), VillageSetting[1].GoldID',
    'items.70049':'ShopEntity.Advance → ShopSetting[60019].RefreshItemID, RefreshLimit',
    'settlementLevel':'HomeVillageEntity → HomeSettlement 最小键',
    'createdDay':'HomeVillageEntity → HomeVillageSave.dailyDay，实时时钟',
    'fixedFailureSeen':'HomeVillageEntity 新档标记',
    'innEnergyInitialized':'HomeVillageEntity → HomeInnSetting[60017]',
    'energyPercent':'HomeInnSetting[60017].InitialEnergyPercent',
    'inn':'HomeVillageEntity → InnEntity.Migrate / InnSave 默认值',
    'hospital':'HomeVillageEntity → HospitalEntity.Migrate / HospitalSave 默认值',
    'graveyard':'HomeVillageEntity → GraveyardSave 默认值',
    'explore':'ExploreEntity.InitializeAreas / ExploreSave 默认值',
    'shop':'ShopEntity.Advance / ShopLedgerSave 默认值',
}
def leaves(prefix,value):
    if isinstance(value,dict) and value:
        for k,v in value.items():
            yield from leaves(f'{prefix}.{k}' if prefix else k,v)
    else:
        yield prefix,json.dumps(value,ensure_ascii=False)
with (here/'initial.csv').open('w',encoding='utf-8-sig',newline='') as f:
    out=csv.writer(f)
    out.writerow(['字段','新档实际值','证据性质','赋值与归属'])
    for key,val in leaves('',save):
        out.writerow(['village.'+key,val,'本项目离线持久状态',owners.get(key,owners.get(key.split('.')[0],'HomeVillageSave 及嵌套模型本地默认值'))])
    for key,val in leaves('',home):
        out.writerow(['profile.'+key,val,'本项目界面预设','Home.xlsx → Home.json，只有 gold 作为初始资产传入村庄'])
    out.writerows([
        ['opening.phase','0 Movie','本项目本地存档','MiniwowStore.Opening 旧键缺省 0，Opening/HomeOpening 构造，原作 Story1'],
        ['opening.water','0','本项目本地存档','HomeOpening 构造，首阶段不携水'],
        ['tasks.chapterId','1','本项目启动设置','TaskSetting[1].InitialChapterID'],
        ['tasks.tasks','18 Active','原表顺序与本地派发','tbchaptertask[1].TaskId → TaskCollectionEntity.OpenChapter，见 references.log'],
        ['tasks.guideGroups / pendingDialogues','[]','本项目本地存档','TaskCollectionEntity 空集合'],
    ])
