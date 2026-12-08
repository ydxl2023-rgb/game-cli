"""Read the recovered reference tables; write research exports only."""
import csv
import hashlib
import html
import json
from collections import Counter
from pathlib import Path

OUT = Path(__file__).resolve().parent
SOURCE = OUT.parents[3] / 'miniwow/research/config-study/tables'
NAMES = ['tbtask', 'tbchaptertask', 'tbtaskunlock', 'tbguidetask',
         'tbguide', 'tbguidetrigger', 'tbopenstory', 'tbfeatureunlock']


def compact(value):
    if isinstance(value, (dict, list)):
        return json.dumps(value, ensure_ascii=False, separators=(',', ':'))
    return value


def save_json(name, value):
    (OUT / name).write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf-8')


def save_csv(name, rows):
    keys = list(dict.fromkeys(k for row in rows for k in row))
    with (OUT / name).open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=keys)
        writer.writeheader()
        writer.writerows({k: compact(v) for k, v in row.items()} for row in rows)


def table(rows):
    if not rows:
        return '<p>无。</p>'
    keys = list(rows[0])
    esc = lambda value: html.escape(str(compact(value)))
    return '<div class="scroll"><table><thead><tr>' + ''.join('<th>' + esc(k) + '</th>' for k in keys) + '</tr></thead><tbody>' + ''.join('<tr>' + ''.join('<td>' + esc(row.get(k, '')) + '</td>' for k in keys) + '</tr>' for row in rows) + '</tbody></table></div>'


data = {name: json.loads((SOURCE / (name + '.json')).read_text(encoding='utf-8-sig')) for name in NAMES}
manifest = []
for name, rows in data.items():
    path = SOURCE / (name + '.json')
    manifest.append({'table': name, 'rows': len(rows), 'source': str(path),
                     'sha256': hashlib.sha256(path.read_bytes()).hexdigest()})
    save_csv(name + '.csv', rows)
save_json('source-manifest.json', manifest)
tasks = {row['TaskID']: row for row in data['tbtask']}
guides = {row['ID']: row for row in data['tbguidetask']}
stories = {60001: 'GuideStoryController.Story1：取水10→交易行救火→商人感谢→任务栏领奖',
           60002: 'GuideStoryController.Story2：取水10→旅店用5→医院用5→任务完成',
           60003: 'GuideStoryController.Story3：清理横梁3秒→救人1秒→自动领取',
           60004: 'GuideStoryController.Story4：受伤英雄125→招募→关闭新英雄页面后领取',
           60101: 'GuideStoryController.Story5：牧师对话、场景恢复与主UI切换',
           60112: 'StoryManager剧情：吹哨', 60113: 'StoryManager剧情：免费招募129',
           60114: 'StoryManager剧情：免费招募133',
           60218: 'StoryManager剧情（见源方法）', 60219: 'StoryManager剧情（见源方法）'}
joined = []
missing = []
for chapter in data['tbchaptertask']:
    for order, task_id in enumerate(chapter['TaskId'], 1):
        task = tasks.get(task_id)
        if task is None:
            missing.append({'kind': 'chapter-task', 'from': chapter['ID'], 'to': task_id})
            continue
        joined.append({'Chapter': chapter['ID'], 'Order': order, 'TaskID': task_id,
                       'Name': task['TaskName'], 'Description': task['TaskDescription'],
                       'Condition': task['FinishConditionType']['name'],
                       'ConditionValue': task['FinishConditionType']['value'],
                       'Parameters': task['FinishConditionValues'], 'Target': task['FinishValue'],
                       'Rewards': task['Reward'], 'GuideID': task['JumpType'],
                       'Story': stories.get(task_id, '')})
save_csv('chapter-task-order.csv', joined)
first = [row for row in joined if row['Chapter'] == 1]
save_csv('chapter1.csv', first)
prebattle = first[:17]
save_json('prebattle-tasks.json', prebattle)

chains = []
for task in first:
    pending = [task['GuideID']] if task['GuideID'] else []
    visited = set()
    while pending:
        node_id = pending.pop(0)
        if node_id <= 0 or node_id in visited:
            continue
        visited.add(node_id)
        node = guides.get(node_id)
        if node is None:
            continue
        chains.append({'TaskID': task['TaskID'], **node})
        pending.extend([node['NextID'], node['FNextID']])
save_csv('chapter1-guide-nodes.csv', chains)

for task in tasks.values():
    if task['JumpType'] and task['JumpType'] not in guides:
        missing.append({'kind': 'task-guide', 'from': task['TaskID'], 'to': task['JumpType']})
for name in ['tbguidetask', 'tbguide']:
    ids = {row['ID'] for row in data[name]}
    for row in data[name]:
        for edge in ['NextID', 'FNextID']:
            if row[edge] > 0 and row[edge] not in ids:
                missing.append({'kind': name + '-' + edge, 'from': row['ID'], 'to': row[edge]})
save_json('reference-check.json', {'scope': '章节任务、任务导航入口、两种引导的正数成功/失败后继；未验证服务端、场景路径和UI资源',
                                  'chapterPositions': len(joined), 'missingReferences': missing,
                                  'actions': dict(Counter(row['Action'] for row in data['tbguidetask'])),
                                  'conditions': dict(Counter(row['FinishConditionType']['name'] for row in data['tbtask']))})

sections = [
    '<h1>小骑士冲冲冲：任务与引导配置整理</h1><p>2026-12-07 · 来源：miniwow 本地原作解码表与已恢复 HotUpdate 静态代码。用于 RPG3X 战斗前体验研究；未导入运行配置、未修改游戏代码，未作原作实机验证。</p>',
    '<h2>先做什么</h2><p>第一章18步，前17步为战斗前体验，第18步60111要求通关101001。建议分三段：60001–60004救火救人及招募；60101–60106医院、药剂、治疗与探索；60112–60114及60107–60110扩充队伍、旅店与食物。此分段是实现建议；具体顺序以原章节数组为准，不按ID排序。</p>',
    '<h2>配置清单</h2>' + table([{'表': m['table'], '行数': m['rows'], '导出': m['table'] + '.csv'} for m in manifest]),
    '<p>CSV为UTF-8 BOM，保留原字段、数值枚举及嵌套JSON。source-manifest.json记录来源和SHA256。chapter-task-order.csv联结全部章节任务，chapter1.csv为第一章，chapter1-guide-nodes.csv保留其可达导航节点的两个后继，prebattle-tasks.json包含前17步。</p>',
    '<h2>三类引导必须区分</h2><ol><li>场景剧情：StoryManager与GuideStoryController控制救火、救人、免费英雄等；前四任务JumpType=0是正常配置。</li><li>任务导航：tbtask.JumpType→tbguidetask→GuideManager；点击未完成任务执行导航、开界面、手指、对话等。</li><li>通用引导：tbguide与GuideSystem，另有tbguidetrigger；现有恢复代码中未确认业务入口，不直接当作当前新手主链。</li></ol>',
    '<h2>第一章顺序、条件与奖励</h2>' + table(first),
    '<h2>任务导航执行规则</h2><p>NextID是成功后继；失败使用FNextID（0转为结束）；后继≤0结束。NeedSave在CompleteStep中请求保存GroupID；StartGuide会跳过已保存组。失败路径也经过该保存检查。新导航可中止旧弱引导。引导结束不等于任务完成。下面按可达节点整理，分支不是唯一线性顺序。</p>' + table(chains),
    '<h2>任务解锁（原始6条）</h2>' + table(data['tbtaskunlock']),
    '<h2>通用引导触发配置（入口待验证）</h2>' + table(data['tbguidetrigger']),
    '<h2>开场与功能解锁</h2><p>当前静态入口为UIOpenStoryView播放startVideo.mp4，不是依次播放tbopenstory的4行。tbfeatureunlock的80条已另附CSV；关联任务不等于按钮立即可操作，仍需建筑/UI和服务端状态。</p>',
    '<h2>原始配置与miniwow适配的边界</h2><p>原配置保留Action和ActionParam；miniwow转换工具将其改为表达式（Navigation→Navigate，Conversation→ShowDialogue，建筑路径转ID），并增加ConditionExpression=true及本地TaskSetting。这些是适配规则，不是原作任务完成条件。本次不重新生成或覆盖miniwow配置，也未逐行核对其当前产物。</p>',
    '<h2>必须保留的行为细节</h2><ul><li>FinishTalk不只是对话：60001–60003包含救火、清理和救援，并请求服务端完成。</li><li>60003自动领取；60004在新英雄页面关闭时领取。不可统一强制手点任务栏。</li><li>前三项及60004空Reward不代表没有收益，英雄接收和场景变化走其他流程。</li><li>有待领奖任务时StoryManager暂不选择下一段剧情；不代表服务端停止累计其他进度。</li><li>水10→5→0及血条20/100是脚本演出参数，不证明服务端背包或最终英雄属性。</li><li>恢复需结合章节、完成/领取状态、引导组和英雄数据，不能只存一个递增引导步骤。</li></ul>',
    '<h2>静态引用检查</h2><p>仅检查章节任务、JumpType入口以及两种引导正数NextID/FNextID。未检查运行时场景对象、UI路径、服务端计数与ParallelID/SkipGroupID语义。异常保留原样，不自动修复。</p>' + table(missing),
    '<h2>复查入口</h2><p>miniwow/research/config-study/PLAYER-JOURNEY.md、CHAPTER-EXPERIENCE.md；research/code-study/managed/decompiled/HotUpdate/GuideManager.cs及Zombie/TaskProxy.cs、StoryManager.cs、GuideStoryController.cs、UIOpenStoryView.cs。原作计数与持久化依赖未取得的服务端，当前结论限于配置和静态消费代码。</p>',
]
links = '<p>' + ' · '.join('<a href="' + p.name + '">' + p.name + '</a>' for p in sorted(OUT.glob('*.csv'))) + '</p>'
(OUT / 'index.html').write_text('<!doctype html><html lang="zh-CN"><meta charset="utf-8"><title>小骑士任务与引导配置</title><style>body{font:15px/1.7 system-ui;margin:32px;color:#253243}h1,h2{color:#163b58}.scroll{overflow:auto;max-height:680px}table{border-collapse:collapse;font-size:13px}th,td{border:1px solid #ccd5dd;padding:8px;min-width:85px;max-width:420px;overflow-wrap:anywhere}th{background:#e8f0f5;position:sticky;top:0}p{max-width:1200px}a{color:#176eaa}</style>' + ''.join(sections) + links + '</html>', encoding='utf-8')
print(json.dumps({'tables': len(data), 'chapterPositions': len(joined), 'chapter1': len(first),
                  'prebattle': len(prebattle), 'guideNodesWithTask': len(chains), 'missingReferences': len(missing),
                  'report': str(OUT / 'index.html')}, ensure_ascii=True))
