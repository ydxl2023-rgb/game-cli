"""Project the unpaid FirstRecharge profile and original reward rows into e2cs sources."""
from pathlib import Path
import json, hashlib, shutil, openpyxl

root = Path(__file__).resolve().parents[2]
config = root/'config'
def read(name):
    return json.loads((root/'research/config-study/tables'/('tb'+name+'.json')).read_bytes())

def insert(sheet, row, key=0):
    found = [v for v in list(sheet.values)[3:] if v[key]==row[key]]
    if not found:
        sheet.append(row)
    else:
        assert found == [tuple(row)], (found,row)

def create(book, name, fields, types, data):
    if name in book.sheetnames:
        assert list(book[name].values)==[tuple(row) for row in [fields, fields, types, *data]]
        return
    sheet = book.create_sheet(name)
    for row in [fields, fields, types, *data]:
        sheet.append(row)

books = {n:openpyxl.load_workbook(config/(n+'.xlsx')) for n in
         ['propTask','propFunctionSystem','propHomeBuilding','propCommonText','Home']}
entries = books['Home']['Entries']
assert {entries.cell(i,1).value for i in range(3,6)}=={102,103,104}
values = {r[0]:r for r in entries.values}
for i,k in enumerate((104,102,103),3):
    for j,v in enumerate(values[k],1):
        entries.cell(i,j).value=v
insert(books['propFunctionSystem'].active,[10015,10015,'FirstRechargeSystem',0,1])
unlock = next(r for r in read('featureunlock') if r['ID']['name']=='FirstRecharge')
condition, = unlock['UnlockNeedCondition']
assert condition['Type']['name']=='ChapterTask' and unlock['ShowPopup']
insert(books['propHomeBuilding']['HomeFeature'],[unlock['ID']['value'],condition['Value'],17001043, 'Assets/Data/Widgets/Home/Unlock/Function_1.png'])
texts=books['propCommonText']['CommonText']
for row in [('TEXT_FIRST_RECHARGE_FEATURE',17001043,unlock['Name']),
            ('TEXT_FIRST_RECHARGE_DAY',18000010,'第{0}天'),
            ('TEXT_FIRST_RECHARGE_PRICE',18000011,'￥{0}')]:
    insert(texts,row,1)
task=books['propTask']
days=read('firstrecharge')
assert [d['ID'] for d in days]==list(range(1,8))
def rewards(items):
    return ','.join('{%d,%d}'%(i['Id'],i['Num']) for i in items)
create(task,'FirstRecharge',['ID','Rewards'],['int','List<int:Id,long:Num>'],
       [[d['ID'],rewards(d['Reward'])] for d in days])
shine=read('global')[0]['FirstChargeHighLevelRewards']
pay=next(r for r in read('pay') if r['ID']==1001)
assert pay['Name']=='6元礼包' and pay['PayType']['name']=='FirstRecharge'
totems={r['ID']:r for r in read('totem')}
stats=[a['AttributeValue'] for a in totems[30408]['Attribute']]
extra=sum(totems[i]['AddNum'] for i in range(30400,30409))
for n,(key,v) in enumerate([('TIER','{0}阶'),('BASE','基础属性'),('EXTRA','附加属性'),('UNKNOWN','???'),
                            ('ATTACK','法师攻击'),('ARMOR','法师护甲'),('LIFE','法师生命'),('TIER_LABEL','品阶:'),('DISMISS','点击任意处关闭界面')],18000012):
    insert(texts,['TEXT_FIRST_RECHARGE_'+key,n,v],1)
create(task,'FirstRechargeSetting','ID FeatureID EntryID HeroID GoodsID PriceInCents OpenSystem ShineItems TotemAttributeTexts TotemValues TotemUnknownCount'.split(),
       ['int']*7+['List<int>']*3+['int'],[[1,unlock['ID']['value'],104,153,pay['ID'],600,4,'{'+','.join(map(str,shine))+'}','{18000016,18000017,18000018}','{'+','.join(map(str,stats))+'}',extra]])
display=task['TaskRewardDisplay']
lang={i['ID']:i['SimpleChinese'] for i in read('language')}
names={r[2]:r[1] for r in list(texts.values)[3:]}
def text(item,field,offset):
    v=lang.get(item[field],item[field])
    if not v:return 0
    if v not in names:
        n=18100000+item['Id']*2+offset
        insert(texts,[f"TEXT_TASK_ITEM_{item['Id']}_{field.upper()}",n,v],1)
        names[v]=n
    return names[v]
heroes={r['ID']:r['MaxAttribute'][:3] for r in read('hero')}
icons=Path('Assets/Data/Widgets/Common/Icons')
ids={i['Id'] for d in days for i in d['Reward']}
for item in read('item'):
    k=item['Id']
    if k not in ids:continue
    package,name=item['Icon'][5:].split('/')
    src,=(root/'extracted-resources/fairygui'/package).rglob(name+'.png')
    local=next((r[1] for r in display.values if r[0]==k),(icons/src.name).as_posix())
    dst=root/'client'/local
    from PIL import Image
    meta=json.loads(src.with_suffix('.json').read_bytes())
    sprite=meta['sprite']
    packed=Image.open(src).convert('RGBA')
    assert not sprite['rotated']
    canvas=Image.new('RGBA',sprite['original_size'])
    canvas.paste(packed,sprite['offset'])
    if not dst.exists() or dst.read_bytes()==src.read_bytes() and k in (70021,30153):
        canvas.save(dst)
    print(k,src.relative_to(root),local,hashlib.sha256(dst.read_bytes()).hexdigest())
    if any(r[0]==k for r in display.values):continue
    assert canvas.tobytes()==Image.open(dst).convert('RGBA').tobytes(),k
    hero=item['UseEffect'].get('HeroId',0)
    frame=icons/('common_bg_%d.png'%(21+item['Quality']['value']))
    assert (root/'client'/frame).exists()
    stats=[v['AttributeValue'] for v in heroes[hero]] if hero else [0]*3
    insert(display,[k,local,frame.as_posix(),item['Tier'],item['Star'],item['ShowType']['value'],
                    text(item,'Name',0),text(item,'Desc',1),hero,*stats])
assert ids.issubset({r[0] for r in display.values})
for n,b in books.items():
    b.save(config/(n+'.xlsx'))

