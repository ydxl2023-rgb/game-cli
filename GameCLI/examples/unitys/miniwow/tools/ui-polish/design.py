"""Restore recovered component geometry in formal UGUI inputs; never edit prefab YAML."""
from pathlib import Path
import json
import hashlib

ROOT = Path(__file__).resolve().parents[2]
CATALOG = {}
for path in (ROOT / 'extracted-resources/fairygui').rglob('*.json'):
    value = json.loads(path.read_text(encoding='utf8'))
    if path.with_suffix('.png').exists():
        CATALOG[value['name']] = (path.with_suffix('.png'), value)


def node(name, kind, x, y, w, h, children=None):
    return dict(id=name, name=name, element=kind,
                rect=dict(x=x, y=y, width=w, height=h), children=children or [])


def label(name, x, y, w, h, size=30, content=''):
    value = node(name, 'Text', x, y, w, h)
    value['text'] = dict(content=content, fontSize=size, alignment='center', color='#3E2C1E')
    return value


def walk(value):
    yield value
    for child in value.get('children', []):
        yield from walk(child)


def restore(folder, name, change):
    directory = ROOT / 'tools' / folder
    path = directory / (name + '.json')
    data = json.loads(path.read_text(encoding='utf8'))
    materials = json.loads(path.with_suffix('.materials.json').read_text(encoding='utf8'))
    root = data['nodes'][0]
    bindings = change(root)
    if name == 'UIBlacksmithEntry':
        data['referenceResolution'] = dict(width=236, height=338)
    targets = {target for values in bindings.values() for target in values}
    for asset in materials['assets']:
        asset['usedBy'] = [value for value in asset['usedBy'] if value not in targets]
    materials['assets'] = [a for a in materials['assets'] if a['usedBy']]
    destination = {'shop-ui':'Shop','blacksmith-ui':'Blacksmith','recruit':'BattleEntry'}.get(folder,'Hospital/Resources')
    imports_path = directory / 'imports.json'
    imports = json.loads(imports_path.read_text(encoding='utf8'))
    for resource, uses in bindings.items():
        source, metadata = CATALOG[resource]
        asset_path = f'Assets/Data/Widgets/{destination}/{resource}.png'
        if destination in ['Shop', 'Blacksmith', 'BattleEntry']:
            asset_path = f'Assets/Data/Widgets/{destination}/Images/{resource}.png'
        materials['assets'].append(dict(id=resource, file='../../' + source.relative_to(ROOT).as_posix(),
                                       path=asset_path, usedBy=uses))
        imports.append(dict(source=source.relative_to(ROOT).as_posix(), destination=asset_path,
                            sourceAssetID=metadata['id'], sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
                            uses=uses))
    # Repeated restoration must not create duplicate IDs or unused import records.
    merged = {}
    for asset in materials['assets']:
        if asset['id'] in merged:
            merged[asset['id']]['usedBy'] += asset['usedBy']
        else:
            merged[asset['id']] = asset
    valid = {n['name'] for n in walk(root)}
    for asset in merged.values():
        asset['usedBy'] = list(dict.fromkeys(n for n in asset['usedBy'] if n in valid))
    materials['assets'] = [a for a in merged.values() if a['usedBy']]
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding='utf8')
    path.with_suffix('.materials.json').write_text(json.dumps(materials, ensure_ascii=False, indent=2), encoding='utf8')
    grouped = {}
    for record in imports:
        key = (record['source'], record['destination'])
        if key in grouped:
            record['uses'] = list(dict.fromkeys(grouped[key].get('uses', []) + record.get('uses', [])))
        grouped[key] = record
    imports_path.write_text(json.dumps(list(grouped.values()), ensure_ascii=False, indent=2), encoding='utf8')


def purchase(root):
    # FGUI ShopBuyPage: centered 677x681 panel; 720x1560 design adapted to 1080x1920.
    def n(name, kind, x, y, w, h, children=None):
        return node(name, kind, x*1.5, y*1.5-210, w*1.5, h*1.5, children)
    def t(name, x, y, w, h, size=28, content=''):
        value = n(name, 'Text', x, y, w, h)
        value['text'] = dict(content=content, fontSize=int(size*1.5), alignment='center', color='#3E2C1E')
        return value
    root['children'] = [node('Shade', 'Image', 0, 0, 1080, 1920),
        n('Panel','Image',21,437,677,681), n('TitleFrame','Image',155,440,408,66),
        t('PopupTitle',200,448,320,49,32), n('ItemPanel','Image',109,527,502,204),
        n('ItemFrame','Image',119,526,123,126), n('Icon','Image',119,526,123,126),
        t('Name',269,527,333,42), t('Description',269,577,333,102,22),
        n('QuantityBack','Image',252,680,220,37), t('QuantityLabel',259,676,77,42,24,'数量'),
        t('Quantity',336,676,126,42), n('MinusClick','Button',114,741,62,65),
        n('PlusClick','Button',549,741,62,65),
        n('QuantitySlider','Container',179,742,367,64,[n('SliderBack','Image',179,762,367,24),
            n('SliderFillArea','Container',179,764,367,20,[n('SliderFill','Image',179,764,367,20)]),
            n('SliderHandleArea','Container',202,742,321,64,[n('SliderHandle','Image',179,742,46,64)])]),
        n('QuickPanel','Image',109,818,503,69),
        n('ResetQuantity','Button',181,827,105,52,[t('ResetLabel',181,827,105,52,24,'重置')]),
        n('AddOne','Button',308,827,105,52,[t('OneLabel',308,827,105,52,24,'+1')]),
        n('AddTen','Button',435,827,105,52,[t('TenLabel',435,827,105,52,24,'+10')]),
        n('ConfirmClick','Button',220,916,280,111,[t('BuyLabel',255,925,210,45,36),
            n('Currency','Image',317,975,38,38), t('Total',360,970,90,45,28)]), t('Feedback',109,1040,502,50,22),
        n('CancelClick','Button',320,1118,80,85),
        t('Stock',0,0,1,1,1), t('Owned',0,0,1,1,1)]
    root['children'] = [root['children'][0], node('PopupContent', 'Container', 0, 0, 1080, 1920,
                                                root['children'][1:])]
    return {'common_bg_9_1':['Panel'], 'common_title_21':['TitleFrame'],
            'common_bg_6':['ItemPanel','QuickPanel'], 'common_bg_5':['QuantityBack'],
            'common_bg_21':['ItemFrame'], 'common_button_15':['MinusClick'],
            'common_button_16':['PlusClick'], 'shop_bg_4':['SliderBack'],
            'shop_bg_3':['SliderFill'], 'common_icon_23':['SliderHandle'],
            'common_button_17':['ResetQuantity','AddOne','AddTen'],
            'common_button_4':['ConfirmClick'], 'small_gold':['Currency'], 'common_button_1':['CancelClick']}


def facility_task(root):
    for parent in walk(root):
        parent['children'] = [child for child in parent.get('children', [])
                              if child['name'] not in ['TaskText', 'ClaimVisible', 'TaskVisible']]
    x, y, scale = 33, 720, 1.275
    root['children'].append(node('TaskVisible','Image',x,y,367*scale,70*scale,[
        node('TaskIcon','Image',x+17*scale,y+13*scale,36*scale,39*scale),
        label('TaskText',x+63*scale,y+18*scale,284*scale,29*scale,26),
        node('ClaimVisible','Container',x,y,367*scale,70*scale,[
            node('ClaimClick','Button',x,y,367*scale,70*scale,[label('ClaimLabel',x,y,1,1,1)]),
            node('CompletedTaskIcon','Image',x+17*scale,y+13*scale,36*scale,39*scale),
            node('TaskCompleteIcon','Image',x+26*scale,y+26*scale,37*scale,31*scale)])]))
    return {'common_bg_13_2':['TaskVisible'], 'hub_button_14_0':['TaskIcon','CompletedTaskIcon'],
            'common_bg_13_4':['ClaimClick'], 'common_icon_4':['TaskCompleteIcon']}


def shop(root):
    nodes = {n['name']: n for n in walk(root)}
    nodes['Room']['rect']['height'] = 845
    positions = {'Header':845, 'MarketPanel':925, 'SaleTitle':960, 'LeftLine':978,
                 'RightLine':978, 'TierClick':1018, 'LogClick':955, 'Offers':1275,
                 'TierVisible':1070}
    for name, y in positions.items():
        delta = y - nodes[name]['rect']['y']
        for child in walk(nodes[name]):
            child['rect']['y'] += delta
    return facility_task(root)


def consumable(root):
    previous = {n['name']: n for n in walk(root)}
    for name, y in {'Header':650, 'BonusPanel':780, 'ProductPanel':960, 'MaterialPanel':1535}.items():
        delta = y - previous[name]['rect']['y']
        for child in walk(previous[name]):
            child['rect']['y'] += delta
    root['children'] = [n for n in root['children'] if n['name'] not in
                        ['ProductDetails','CraftProgress','InfoClick','Information','PageBase']]
    for parent in walk(root):
        parent['children'] = [n for n in parent.get('children', [])
                              if n['name'] not in ['EmptyLeft','EmptyRight','MaterialCountBack','BonusDivider',
                                                   'PriceIncrease','CapacityIncrease']]
    nodes = {n['name']: n for n in walk(root)}
    nodes['Title']['text']['alignment'] = 'left'
    nodes['ProductsVisible']['children'] = [
        node('ProductClick','Button',150,1030,184.5,264,[
            node('ProductFrame','Image',162,1045,162,162),
            node('ProductIcon','Image',144,1030,196.5,199.5),
            label('ProductStock',165,1157,154.5,51,28),
            node('ProductPriceBack','Image',168,1229,193.5,55.5),
            node('ProductCurrency','Image',150,1222,48,48),
            label('ProductPrice',204,1226,114,49.5,28)])]
    nodes['ProductsVisible']['rect'].update(height=264)
    nodes['ProductPanel']['rect'].update(height=350)
    # Original single-item list is centered; the video icon is about 91 px at 720 px width.
    for item in walk(nodes['ProductsVisible']['children'][0]):
        rect = item['rect']
        rect.update(x=475 + (rect['x'] - 150) * 0.7,
                    y=1030 + (rect['y'] - 1030) * 0.7,
                    width=rect['width'] * 0.7, height=rect['height'] * 0.7)
        if 'text' in item:
            item['text']['fontSize'] = 24
    nodes['ProductsVisible']['rect'].update(x=27,width=1020)
    nodes['ProductPanel']['rect'].update(x=27,width=1020)
    nodes['BonusPanel']['rect'].update(x=31.5,width=1014)
    nodes['ProductTab']['rect'].update(x=22.5)
    nodes['ProductTitle']['rect'].update(x=30)
    nodes['AutoCraftClick']['rect'].update(x=819)
    nodes['AutoLabel']['rect'].update(x=870)
    nodes['MaterialTab']['rect'].update(x=24)
    nodes['MaterialTitle']['rect'].update(x=32)
    # Pin upper sections together; long screens add space above the bottom material tray.
    def move(name, y):
        delta = y - nodes[name]['rect']['y']
        for child in walk(nodes[name]):
            child['rect']['y'] += delta
    nodes['Room']['rect']['height'] = 845
    nodes['NpcTitle']['rect']['y'] = 350
    move('Header', 845)
    header = nodes['Header']
    header['children'] = [n for n in header['children'] if n['name'] not in
                          ['UpgradeAvailable','UpgradeRequirement','UpgradeGo']]
    for name in ['RevenueIcon','Revenue','UpgradeClick']:
        header['children'] = [n for n in header['children'] if n['name'] != name]
    header['children'] += [node('UpgradeAvailable','Container',0,845,1080,80,
                               [nodes[n] for n in ['RevenueIcon','Revenue','UpgradeClick']]),
        label('UpgradeRequirement',463.5,860,417,64,33),
        node('UpgradeGo','Button',907.5,851,135,84,[label('GoLabel',907.5,851,135,84,51)])]
    move('BonusPanel', 950)
    nodes['BonusPanel']['rect']['height'] = 270
    for name, x in [('PriceIcon',60),('TimeIcon',397.5),('CapacityIcon',736.5)]:
        nodes[name]['rect'].update(x=x,y=1020,width=72,height=72)
    for name, x in [('PriceBonus',145.5),('TimeBonus',483),('CapacityBonus',822)]:
        nodes[name]['rect'].update(x=x,y=1035,width=135,height=48)
        nodes[name]['text'].update(fontSize=33,alignment='left')
    nodes['UpgradeHint']['rect'].update(x=114,y=1140,width=800,height=48)
    nodes['UpgradeHint']['text'].update(alignment='left')
    nodes['BonusPanel']['children'] += [node('PriceIncrease','Image',91.5,1053,39,43.5),
                                        node('CapacityIncrease','Image',775.5,1057.5,28.5,31.5)]
    move('ProductPanel', 1227)
    for child in walk(nodes['ProductsVisible']['children'][0]):
        child['rect']['y'] += 29
    move('MaterialPanel', 1448)
    root['children'].insert(0, node('PageBase','Image',0,0,1080,1920))
    root['children'] += [
        node('ProductDetails','Image',120,1325,835,175,[
            label('ProductName',150,1340,760,45,30), label('Detail',150,1385,760,100,27)]),
        node('CraftProgress','Image',348,271.5,385.5,37.5,[
            node('CraftFill','Image',351,274.5,379.5,31.5)]),
        node('InfoClick','Button',970.5,145,66,70.5),
        node('Information','Container',0,0,1080,1920,[
            node('InfoShade','Image',0,0,1080,1920),
            node('InfoPanel','Image',31.5,319.5,1015.5,1218),
            node('InfoTitleBack','Image',232.5,324,612,99),
            label('InfoTitle',260,331.5,560,73.5,42),
            node('InfoBody','Image',168,463.5,742.5,925.5),
            label('InfoText',198,484.5,699,885,32),
            node('InfoCloseClick','Button',480,1536,120,127.5)])]
    nodes['EmptyVisible']['children'] += [node('EmptyLeft','Image',300,1369,40,12),
                                         node('EmptyRight','Image',740,1369,40,12)]
    nodes['EmptyText']['rect'].update(x=355,width=380)
    nodes['CraftClick']['children'].insert(1,node('MaterialCountBack','Image',492,1533,95,35))
    nodes['BonusPanel']['children'].append(node('BonusDivider','Image',45,1100,990,4))
    bindings = facility_task(root)
    bindings.update({'small_person':['CapacityIcon'], 'common_bg_6_6':['ProductFrame'],
            'common_icon_3_2':['PriceIncrease'], 'common_icon_5_2':['CapacityIncrease'],
            'common_bg_5':['ProductPriceBack'], 'small_gold':['ProductCurrency'],
            'cons_bg_7':['MaterialCountBack'], 'common_bg_8_0':['ProductDetails'],
            'cons_bg_2':['CraftProgress'], 'cons_bg_3':['CraftFill'],
            'common_line_2':['EmptyRight'], 'common_line_3':['EmptyLeft'],
            'common_line_1':['BonusDivider'],'common_button_10':['InfoClick'],
            'common_bg_9_1':['InfoPanel'],'common_title_21':['InfoTitleBack'],
            'common_bg_6':['InfoBody'],'common_button_1':['InfoCloseClick']})
    return bindings


def forge(root):
    old = {n['name']:n for n in walk(root)}
    def translated(name, x, y, w, h):
        value = old[name]
        value['rect'].update(x=x,y=y,width=w,height=h)
        return value
    root['children'] = [node('InputBlock','Image',0,0,1080,1920),
        translated('Gold',72,142,160,48), node('GoldIcon','Image',25,145,45,45),
        node('Background','Image',0,650,1080,1270),
        node('Header','Image',0,650,1080,80,[translated('Title',20,657,500,60),
            node('CollectClick','Button',690,662,190,55,[node('RevenueIcon','Image',690,667,48,48),
                translated('Revenue',742,664,135,50)])]),
        node('Recommendation','Image',0,730,1080,234),
        node('CatalogVisible','Container',0,964,1080,791,[
            node('CatalogPanel','Image',34.5,1043.5,1012.5,711.5),
            label('CatalogTitle',426,964,231,63,36),
            node('LeftLine','Image',279,991,114,22.5),node('RightLine','Image',687,991,114,22.5),
            node('Entries','Container',52.5,1058.5,984,685,[
                node('Viewport','Container',52.5,1058.5,984,685,[
                    node('Content','Container',52.5,1058.5,984,685)])])]),
        node('HeroVisible','Container',34.5,1043.5,1012.5,711.5,[
            node('HeroCard','Image',52.5,1058.5,979.5,241.5),
            translated('HeroText',260,1080,710,70),translated('EquipmentText',260,1170,710,80)]),
        old['RepairVisible'], translated('Feedback',100,1690,880,55),
        node('Footer','Image',0,1755,1080,165,[node('CloseClick','Button',20,1780,110,95)]),
        node('RecipesClick','Button',175.5,1755,172.5,165,[
            node('RecipeIcon','Image',213,1767,90,96),translated('RecipesLabel',183,1860,157.5,54)]),
        node('ShelfClick','Button',363,1755,172.5,165,[
            node('ShelfIcon','Image',400.5,1767,90,96),translated('ShelfLabel',370.5,1860,157.5,54)]),
        node('HeroClick','Button',550.5,1755,172.5,165,[
            node('HeroIcon','Image',588,1767,90,96),translated('HeroLabel',558,1860,157.5,54)])]
    for name in ['Title','Gold','Revenue','RecipesLabel','ShelfLabel','HeroLabel']:
        old[name]['text'].update(fontSize=28,color='#F7E7C4')
    old['HeroLabel']['text']['content'] = '交易'
    old['RecipesLabel']['text']['content'] = '图纸'
    old['Title']['text'].update(fontSize=36,alignment='left',color='#FFDC00')
    return {'common_bg_18':['Background'], 'shop_bg_1':['Header'], 'shop_bg_9':['Recommendation'],
            'common_bg_8':['CatalogPanel'], 'common_bg_11':['HeroCard'],
            'small_gold':['GoldIcon','RevenueIcon'], 'hub_bg_7':['Footer'],
            'common_button_7':['CloseClick'], 'hub_bg_8_0':['RecipesClick','ShelfClick','HeroClick'],
            'shop_button_6':['RecipeIcon'], 'shop_button_7':['ShelfIcon'], 'hub_button_4':['HeroIcon'],
            'common_line_2':['LeftLine','RightLine']}


def forge_card(root):
    root['rect'].update(width=235.5,height=337.5)
    root['children'] = [node('SelectClick','Button',0,0,235.5,337.5,[
        node('ItemFrame','Image',12,16.5,211.5,211.5),node('Icon','Image',12,16.5,211.5,211.5),
        label('Title',12,241.5,211.5,48,30),label('Detail',12,291,211.5,36,23),
        label('ActionText',0,0,1,1,1)])]
    return {'common_bg_11_0':['SelectClick'], 'common_bg_21':['ItemFrame']}


def battle(root):
    nodes = {n['name']:n for n in walk(root)}
    stage = nodes['StageVisible']
    stage['children'] = [n for n in stage['children'] if n['name'] not in
                         ['SelectClick','StageScroll','Rewards','PowerIcon','RewardLabel']]
    area = json.loads((ROOT/'research/config-study/tables/tbbattlearea.json').read_text(encoding='utf8'))[0]
    battles = {b['ID']:b for b in json.loads((ROOT/'research/config-study/tables/tbbattle.json').read_text(encoding='utf8'))}
    rows = []
    locks = []
    backs = []
    for index, identity in enumerate(area['Boss']):
        y = 486 + index*186
        name = 'SelectClick' if index == 0 else f'Stage{identity}'
        title = 'StageName' if index == 0 else f'StageTitle{identity}'
        back = f'StageBack{identity}'
        backs.append(back)
        children = [node(back,'Image',202.5,y+16.5,673.5,147),
                    label(title,330,y+45,450,73.5,36,battles[identity]['BattleName'])]
        if index:
            lock = f'StageLock{identity}'
            locks.append(lock)
            children.append(node(lock,'Image',702,y+52.5,40.5,58.5))
        else:
            children.append(node('SelectedFrame','Image',184.5,y,706.5,180))
        rows.append(node(name,'Button' if index == 0 else 'Container',109.5,y,853.5,180,children))
    stage['children'] += [node('StageScroll','Container',109.5,486,853.5,838.5,[
        node('StageViewport','Container',109.5,486,853.5,838.5,[
            node('StageContent','Container',109.5,486,853.5,len(rows)*186,rows)])]),
        node('Rewards','Container',327,1366.5,570,130,[
            node('RewardFrame','Image',327,1366.5,127,130),
            node('RewardIcon','Image',327,1366.5,127,130),label('RewardCount',337,1450,107,40,27,'3')]),
        label('RewardLabel',150,1390,160,50,28,'掉落'),
        node('PowerIcon','Image',523.5,1527,40,40)]
    nodes['Power']['rect'].update(x=571.5,width=280)
    return {'expl_bg_2':backs,'expl_bg_4':['SelectedFrame'],'common_icon_16':locks,
            'common_bg_23':['RewardFrame'],'big_whistle':['RewardIcon'],'common_icon_19':['PowerIcon']}


def forge_confirmation(root):
    root['children'] = [node('Shade','Image',0,0,1080,1920),
        node('Panel','Image',33,243,1014,1378.5),label('PopupTitle',330,270,420,73.5,54),
        node('PaperFrame','Image',195,411,231,235.5),node('PaperIcon','Image',208.5,418.5,210,210),
        node('ResultFrame','Image',628.5,411,231,235.5),node('EquipmentIcon','Image',640.5,418.5,210,210),
        label('Title',570,660,350,60,32),node('Arrow','Image',513,496.5,55.5,96),
        node('MaterialBack','Image',96,708,888,378),label('MaterialTitle',110,720,861,64.5,32,'消耗材料'),
        node('Materials','Container',115.5,735,847.5,319.5,[
            node('MaterialViewport','Container',115.5,735,847.5,319.5,[
                node('MaterialContent','Container',115.5,735,847.5,319.5)])]),
        node('QuantityVisible','Container',87,1100,880,200,[
            label('QuantityLabel',340,1108.5,210,63,32,'打造数量'),label('Quantity',586.5,1108.5,120,63,36),
            node('QuantitySlider','Container',87,1174.5,730,96,[
                node('SliderBack','Image',87,1204.5,730,36),
                node('SliderFillArea','Container',87,1207.5,730,30,[
                    node('SliderFill','Image',87,1207.5,730,30)]),
                node('SliderHandle','Image',87,1174.5,69,96)]),
            node('MaximumClick','Button',858,1173,109.5,97.5,[label('MaximumLabel',858,1173,109.5,97.5,30,'最大')])]),
        label('Feedback',130,1305,820,70,30),
        node('ConfirmClick','Button',330,1359,420,166.5,[label('ConfirmText',350,1395,380,80,32)]),
        node('CancelClick','Button',481.5,1638,120,127.5),
        label('Cost',160,800,760,210,38)]
    formula_names = {'MaterialTitle', 'Materials', 'PaperFrame', 'PaperIcon', 'Arrow'}
    formula = [child for child in root['children'] if child['name'] in formula_names]
    buyer = [child for child in root['children'] if child['name'] == 'Cost']
    root['children'] = [child for child in root['children']
                        if child['name'] not in formula_names and child['name'] != 'Cost']
    root['children'].append(node('ForgeVisible','Container',0,0,1080,1920,formula))
    root['children'].append(node('SaleVisible','Container',0,0,1080,1920,buyer))
    return {'common_bg_9':['Panel'],'common_bg_21':['PaperFrame','ResultFrame'],
            'common_bg_6':['MaterialBack'],'common_icon_5_5':['Arrow'],
            'shop_bg_4':['SliderBack'],'shop_bg_3':['SliderFill'],'common_icon_23':['SliderHandle'],
            'common_button_3':['ConfirmClick'],'common_button_17':['MaximumClick'],'common_button_1':['CancelClick']}


def forge_material(root):
    root['rect'].update(width=181.5,height=319.5)
    root['children'] = [node('Frame','Image',0,63,181.5,181.5),node('Icon','Image',8,71,165.5,165.5),
                        label('Amount',0,273,181.5,43.5,27)]
    return {'common_bg_21':['Frame']}


restore('shop-ui', 'UIShopPurchase', purchase)
restore('shop-ui', 'UIShop', shop)
restore('hospital-ui', 'UIHomeHospital', consumable)
restore('blacksmith-ui', 'UIBlacksmith', forge)
restore('blacksmith-ui', 'UIBlacksmithEntry', forge_card)
material_path = ROOT/'tools/blacksmith-ui/UIBlacksmithMaterial.json'
if not material_path.exists():
    material_path.write_text(json.dumps(dict(schemaVersion='1',uiName='UIBlacksmithMaterial',
        referenceResolution=dict(width=182,height=320),nodes=[node('UIBlacksmithMaterial','Container',0,0,181.5,319.5)])),encoding='utf8')
    material_path.with_suffix('.materials.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIBlacksmithMaterial',assets=[])),encoding='utf8')
restore('blacksmith-ui', 'UIBlacksmithMaterial', forge_material)
restore('blacksmith-ui', 'UIBlacksmithConfirm', forge_confirmation)
restore('recruit', 'UIBattleEntry', battle)
print('Restored purchase, consumable and equipment page formal UGUI definitions.')
