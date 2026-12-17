"""Insert the runtime labels through the established offline Excel CLI."""
from pathlib import Path
import sys
root = Path(__file__).resolve().parents[3]
sys.path.insert(0,str(root/'tools/explore-system/configuration'))
from prepare_regions import read_sheet, read_source, apply_plan
labels = dict(COLLECT='采集', ADJUST='调整阵容', FREE='闲: {0}', TOTAL='总: {0}',
              LIMIT='上阵佣兵上限: {0}/{1}', LEVEL='{0}级', RECALL='召回该资源的所有佣兵吗?',
              FATIGUE='疲劳值: {0}', REFRESH='刷新闲置资源点', BUSY='采集中', FULL='已满级',
              DETAIL='资源详情', QUEUE='搬运队列', UP='领地升级', REFRESH_TITLE='资源刷新',
              CALL='召回', RECOVER='恢复疲劳', WORKER='佣兵', REJECT='操作失败，请检查可用资源和佣兵状态',
              LOCK='领地达到{0}级解锁', INFO='等级详情', POP='人口购买次数', CAP='佣兵等级上限',
              OWNER='我', ADD='人口增加', TITLE='领地', TRAIN='升级', CLOSE='关闭', COST='消耗: {0} × {1}')
total = {r['ID']['value']:r for r in read_source('tbtotalattribute')}
attrs = {r['ID']:total.get(r['AttributeType']['value']) for r in read_source('tbattribute')}
for k in read_source('tbglobal')[0]['AuraAttrs']:
    labels['ATTR_'+str(k)] = attrs[k]['Name']
for r in read_source('tblanguage'):
    if r['ID'] in ('Manor_LvDesc_1','Manor_LvDesc_2'):
        labels[r['ID'].upper()] = r['SimpleChinese'].replace('[img]ui://Manor/dot[/img]','•')
labels.update(RECOVER_NUM='减少疲劳: {0}', RECOVER_NOW='当前疲劳: {0}', RECOVER_LACK='至少使用一个药水',
              SINGLE='该佣兵正在自己的领地采集{0}，是否召回并选择？', REMAIN='剩余时间: {0}',
              PERSON='占用人口：{0}', GROW='成长：{0}', DEPLOY='上阵战力：{0}', LV='等级:{0}',
              BUY='消耗{0}{1}购买一个人口', BOUGHT='已购买{0}次', WORKER_MAX='佣兵数量达到上限')
for r in read_source('tblanguage'):
    if r['ID'] in ('Manor_NormalRefresh','Manor_SuperRefresh','Buy_Woker_Limit'):
        labels[r['ID'].upper()] = r['SimpleChinese']
labels.update(DELIVERED='<color=#a506bd>{0}</color>采集完成！')
for r in read_source('tblanguage'):
    if r['ID']=='Manor_LvDesc_3':
        labels['MANOR_LVDESC_3'] = r['SimpleChinese'].replace('[img]ui://Manor/dot[/img]','•')
    if r['ID']=='Manor_WasteSuperCard':
        labels['WASTE'] = r['SimpleChinese']
labels.update(STONE_NORMAL='正常', STONE_MORE='概率增加{0}%', STONE_LESS='概率降低{0}%',
              YOURS='你的领地', SPEED='采集速度为: {0}%', TIRED='疲劳：{0}/{1}',
              LACK_TAX='{0}不足，请前往税收获取', LACK_GATHER='{0}不足，请前往领地采集资源',
              BOSS='领地战役达到{0}关后可升级')
rows = [dict(ID='TEXT_MANOR_'+k,NumID=18531000+i,Context=v) for i,(k,v) in enumerate(labels.items(),1)]
book = 'propCommonText.xlsx'
sheet = 'CommonText'
for r in read_sheet(book,sheet):
    assert all(t==r for t in rows if r['ID']==t['ID'] or r['NumID']==t['NumID']),r
if '--apply' in sys.argv:
    output=Path(__file__).resolve().parent/'cache/labels-extra'
    output.mkdir(exist_ok=True,parents=True)
    apply_plan(dict(sheets=[dict(file=book,sheet=sheet,fields=[],rows=rows)]),output)
    current=read_sheet(book,sheet)
    assert all(r in current for r in rows)
print(len(rows))


