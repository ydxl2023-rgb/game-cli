"""Read the original data and current product exports without Unity or database writes."""
from collections import Counter
from hashlib import sha256
from io import BytesIO
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[3]
CODE = ROOT / 'research/code-study/managed/decompiled/HotUpdate'
hashes = {}


def read(path):
    path = ROOT / path
    data = path.read_bytes()
    hashes[path.relative_to(ROOT).as_posix()] = sha256(data).hexdigest()
    return data


def table(name):
    return json.loads(read(f'research/config-study/tables/tb{name}.json'))


def config(name):
    return json.loads(read(f'client/Assets/Data/Jsons/Excels/{name}Config.bytes'))['data']


def compare(source, actual, key):
    if source != actual:
        raise ValueError(f'{key}: {source!r} != {actual!r}')


def verify_binary(rows):
    # CfgGuideTask(ByteBuf) and tools/config-study/LubanReader.cs, including signed -1.
    stream = BytesIO(read('extracted-resources/config-tables/tbguidetask.bytes'))

    def integer():
        head = stream.read(1)[0]
        n = sum(head >= boundary for boundary in (128, 192, 224, 240))
        tail = stream.read(n)
        compare(n, len(tail), stream.tell())
        return int.from_bytes(tail, 'big', signed=n == 4) + ((head & (127 >> n)) << (8*n) if n < 4 else 0)

    def string():
        return stream.read(integer()).decode('utf8')

    compare(len(rows), integer(), 'binary length')
    for row in rows:
        record = [integer(), integer(), integer(), stream.read(1)[0], string(),
                  [string() for _ in range(integer())], integer(), integer()]
        compare([row['ID'], row['GroupID'], row['GuideType']['value'], int(row['NeedSave']),
                 row['Action'], row['ActionParam'], row['NextID'], row['FNextID']], record, row['ID'])
    compare(b'', stream.read(), 'trailing bytes')


def items(raw):
    return [{k: row[k] for k in ('Id', 'Num')} for row in raw]


def guides_for(task, guides, product, missing):
    seen = {}

    def visit(node, chain=()):
        if node <= 0:
            return
        if node in chain:
            raise ValueError(f'cycle {chain} -> {node}')
        if node in seen:
            return
        row = guides[node]
        local = product[str(node)]
        action = row['Action']
        args = row['ActionParam']
        expression = action + '(' + ','.join(x if action == 'Wait' else json.dumps(x) for x in args) + ')'
        compare([row['GroupID'], row['GuideType']['value'], row['NeedSave'], expression, row['NextID'], row['FNextID']],
                [local[k] for k in ('GroupID','SourceGuideType','NeedSave','ActionExpression','NextID','FailureNextID')], node)
        seen[node] = (expression, row['NextID'], row['FNextID'])
        for key in ('NextID', 'FNextID'):
            dest = row[key]
            if dest > 0 and dest not in guides:
                compare(False, str(dest) in product, dest)
                missing.append((task['TaskID'], node, key, dest))
            else:
                visit(dest, chain + (node,))

    visit(task['JumpType'])
    visit(task['GuideConversationID'])
    return seen


def verify():
    sys.dont_write_bytecode = True
    sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
    import decode_ui
    for package in ('common', 'main'):
        pid = decode_ui.load_package(package)
        for row in decode_ui.ITEMS[pid].values():
            if row['name'] in ('MainPage', 'SideTaskCom', 'SideTaskButton', 'TaskFinishTips'):
                component = decode_ui.component(row)
                for child in component['children']:
                    if row['name'] != 'MainPage' or child['name'] == 'SideTaskCom':
                        print(row['name'], child)
                if row['name'] == 'TaskFinishTips':
                    print(row['name'], component['transitions'])
    rows = table('guidetask')
    verify_binary(rows)
    guides = {g['ID']: g for g in rows}
    compare(len(rows), len(guides), 'guide IDs')
    tasks = {t['TaskID']: t for t in table('task')}
    unlocks = [u for u in table('taskunlock') if u['TaskType']['name'] == 'SideTask']
    local, gates, steps, lang = map(config, ['Task','TaskUnlock','TaskGuide','Language'])
    compare(6, len(unlocks), 'side count')
    compare((1026001,1031001), (tasks[62202]['JumpType'], local['62202']['GuideID']), 'approved difference')
    missing = []
    for gate in unlocks:
        tid = gate['TaskId']
        source, target, unlocked = tasks[tid], local[str(tid)], gates[str(gate['ID'])]
        cond = [{'Type': c['Type']['value'], 'Value': c['Value']} for c in gate['UnlockCondition']]
        compare([tid,gate['TaskType']['value'],cond,items(gate['TriggerReward'])],
                [unlocked[k] for k in ('TaskID','SourceTaskType','Conditions','TriggerRewards')], tid)
        for key in ('FinishValue','ShowTips','NPCTalkID','Priority','TipsDelayTime','GuideConversationDelayTime','GuideConversationID'):
            compare(source[key], target[key], (tid,key))
        compare([source['FinishConditionType']['value'],source['JumpType'],items(source['Reward']),source['TaskDescription']],
                [target['SourceConditionType'],target['GuideID'],target['Rewards'],lang[target['Description']]], tid)
        for key in ('Param1','Param2','Param3'):
            compare(source['FinishConditionValues'].get(key,0), target[key], (tid,key))
        print(tid, source['TaskDescription'], cond, target['SourceConditionType'], target['Param1'],
              target['FinishValue'], unlocked['TriggerRewards'], target['Rewards'])
        for key, data in guides_for(source, guides, steps, missing).items():
            print(' ',key,*data)
    print('Missing edges (task, origin, actual field, destination)', missing)
    compare([(150005,1028007,'NextID',1028008)], missing, 'known source gap')
    shop = table('shop')
    print('Shop types', sorted(Counter(i['ShopType']['value'] for i in shop).items()))
    goods = config('ShopGoods')
    kind = tasks[150006]['FinishConditionValues']['Param1']
    gold = [i for i in shop if i['ShopType']['value'] == kind]
    compare({i['Id'] for i in gold}, {i['ID'] for i in goods.values() if i['ShopType'] == kind}, 'shop IDs')
    for row in gold:
        item = goods[str(row['Id'])]
        compare([row['Goods']['Id'], row['Goods']['Num'], row['Limit'], row['RepeatType']['value'],
                 [p['Id'] for p in row['Price']], [p['Num'] for p in row['Price']]],
                [item[k] for k in ('ItemID','Amount','Limit','RepeatType','CurrencyIDs','Prices')], row['Id'])
    inventory = json.loads(read('tools/home-ui/inventory.json'))
    main = next(c for c in inventory['sources'] if c['package']=='Main')
    compare(main['sha256'],sha256(read('extracted-resources/assets/data/ui/atlas/main/main_fui.bytes')).hexdigest(),'Main_fui')
    sprites = {s['url']:s for s in inventory['resources']}
    for c in inventory['components']:
        if c['name'] in ('Main/SideTaskCom','Main/SideTaskButton'):
            for child in c['children']:
                image = sprites.get(child.get('sourceUrl'), {})
                if image.get('imagePath'):
                    compare(image['sha256'],sha256(read(image['imagePath'])).hexdigest(),image['name'])
                print(c['name'], child['name'], child['position'], image.get('name',''))
    pattern = re.compile(r'SideTask|RequestTaskAccept|TriggerReward|TbTaskUnlock')
    for path in sorted(CODE.rglob('*.cs')):
        source = path.read_text(encoding='utf-8-sig')
        if pattern.search(source):
            read(path)
            print(path.relative_to(CODE),[n for n,s in enumerate(source.splitlines(),1) if pattern.search(s)])
    for name in ['GuideManager','Zombie/PlayerProxy','Zombie/LevelProxy','Zombie/UIGuideFingerView','Zombie/BuildingGameMode',
                 'Zombie/UIEquipmentStrengthDetailView','Zombie/HeroProxy','Zombie/UIRelicDrawCom',
                 'Zombie/RelicProxy','Zombie/UIShopBuyView','Zombie/ShopProxy']:
        read(CODE / (name+'.cs'))
    for bundle in sorted((ROOT / 'client/Library/GameCLI/Continuous/cache106').glob('*e_ui_zhixianrenwu_*.bundle')):
        read(bundle)
    for path, digest in sorted(hashes.items()):
        print(digest, path)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf8')
    verify()
