"""Read-only evidence verification. Output is confined to this analysis folder."""
import csv
from collections import Counter
import hashlib
import io
import json
from pathlib import Path
import subprocess

OUT = Path(__file__).resolve().parent
BASE = OUT.parents[1]
LIB = BASE / 'client/Library/GameCLI'
C = LIB / 'Continuous'
M = BASE / 'tools/mainline-chapters-15-26'
Z = BASE / 'tools/mainline-chapters-27-40'
Q = BASE / 'tools/quality-01-14'
G = BASE / 'tools/full-game-gap-audit'
BRIDGE = '99e2b7c6e'


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def read(path):
    return json.loads(path.read_bytes())


def table(path):
    return list(csv.DictReader(io.StringIO(path.read_text('utf-8-sig'))))


def emit(name, rows):
    with (OUT / name).open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


def git(*args):
    return subprocess.check_output(['git', *args], cwd=BASE)


def tree(ref):
    return {path: meta.split()[-1] for meta,path in (
        line.split('\t',1) for line in git('ls-tree','-r',ref,'--','.').decode().splitlines())}


def blobs(keys):
    raw = io.BytesIO(subprocess.check_output(['git','cat-file','--batch'], cwd=BASE,
                    input=''.join(k+'\n' for k in keys).encode()))
    result = {}
    for key in keys:
        oid,kind,size=raw.readline().decode().split()
        assert key==oid and kind=='blob'
        result[key]=raw.read(int(size))
        assert raw.read(1)==b'\n'
    return result


def crlf(data):
    return data.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')


def diff(old, new, file):
    if old == new:
        return '相同'
    if crlf(old) == crlf(new):
        return '换行'
    if file.endswith('.xlsx'):
        import openpyxl
        def cells(data):
            book=openpyxl.load_workbook(io.BytesIO(data),read_only=True)
            result={sheet.title:list(sheet.values) for sheet in book}
            book.close()
            return result
        a,b=cells(old),cells(new)
        sheets=[s for s in sorted(set(a)|set(b)) if a.get(s)!=b.get(s)]
        return ('表格值 '+','.join(sheets)) if sheets else '工作簿序列化或格式，单元格值相同'
    x,y=(v.decode('utf-8-sig').replace('\r\n','\n') for v in (old,new))
    if x==y:
        return '编码标记或换行'
    if x.rstrip('\n')==y.rstrip('\n'):
        return '文件尾空行'
    if file.endswith(('.bytes','.json')):
        a,b=json.loads(x),json.loads(y)
        if file.endswith('.bytes') and 'data' in a and 'data' in b:
            a,b=a['data'],b['data']
        if a==b:
            return 'JSON序列化'
        if isinstance(a,dict) and isinstance(b,dict):
            return 'JSON值 +%d -%d ~%d'%(len(b.keys()-a.keys()),len(a.keys()-b.keys()),
                                     sum(a[k]!=b[k] for k in a.keys()&b.keys()))
        return 'JSON值'
    return '原生对象及绑定' if file.endswith('.prefab') else '逻辑或生成内容'


def frozen():
    path=Z/'candidates/R5.json'
    files=read(path)['files']
    assert len(files)==363 and sha(path.read_bytes())=='947d562b986a0ac4b923b7be1eb59131942e3daea84fd28f42bb64001a7e570b'
    drift=read(G/'history-check.json')['candidate_drift']
    assert len(drift)==6
    first,last=tree(BRIDGE),tree('HEAD')
    content=blobs(sorted({t[p] for t in (first,last) for p in files}))
    changes={p:[] for p in files}
    for line in git('log','--reverse','--relative','--format=@%h','--name-only',BRIDGE+'..HEAD','--','.').decode().splitlines():
        if line.startswith('@'):
            commit=line[1:]
        elif line in changes:
            changes[line].append(commit)
    r11,r12=[read(M/f'candidates/R{i}.json')['files'] for i in (11,12)]
    rows=[]
    for p,h in files.items():
        raw=(BASE/p).read_bytes()
        old,head=content[first[p]],content[last[p]]
        name=Path(p).name
        candidates=[old,crlf(old),old.replace(b'\r\n',b'\n'),raw]
        source='99e2b7c6e 或工作区字节核同'
        scope='沿用该文件对应旧证据'
        if name=='LanguageConfig.cs':
            lines=old.splitlines(keepends=True)
            embedded=set()
            for i,line in enumerate(lines):
                if b'/// <summary>' in line:
                    start=i
                if b'/// </summary>' in line:
                    embedded.update(range(start+2,i-1))
            candidates.append(b''.join(line if i in embedded else crlf(line) for i,line in enumerate(lines)))
            source='生成器正文 LF、模板 CRLF，按注释行还原核同'
        if p.endswith('task-config/verify.py'):
            mapping={line.replace(b'\r\n',b'\n'):line for line in raw.splitlines(keepends=True)}
            candidates.append(b''.join(mapping.get(line,crlf(line)) for line in old.splitlines(keepends=True)))
        if p in drift:
            if name=='UIBattleEntry.prefab':
                candidates=[(LIB/'MW056/bridge'/name).read_bytes()]
                source='MW056/bridge 原件；R11 反馈坐标 Y 72.5→185.25'
                assert sha(old)==r12[p] or sha(crlf(old))==r12[p]
            elif name.startswith('TaskSystem'):
                assert r11[p]==h and r12[p] in (sha(old),sha(crlf(old)))
                scope='任务页预热、目标跳转与恢复'
                if name=='TaskSystem.cs':
                    candidates=[crlf(old).replace(b', task: task.configuration',b'')]
                    source='R11 同哈希；对 R12 逆去 Start 任务上下文，逐字节命中'
                else:
                    source='R11 同哈希；R12 预热下一章；旧正文未找回，无法逐行证明'
            else:
                candidates=[b+b'\r\n'*n for b in candidates for n in (1,2)]
                source='bridge/git-check.txt；补回末尾空行核同'
                scope='工具空行，无产品影响'
        origin=next((b for b in candidates if sha(b)==h),None)
        assert origin is not None or name=='TaskSystem.Chapter.cs',p
        if first[p]!=last[p]:
            scope=('工具校验及引用' if p.startswith('tools/') else
                   '地图、集结、首通预览及返回' if name=='UIBattleEntry.prefab' else
                   '章节共用文案与语言引用' if 'Text' in name or 'Language' in name else
                   '招募资源及绑定' if 'Recruit' in name else '战斗资源、关卡引用与结算接口')
        local=diff(head,raw,p)
        if local not in ('相同','换行','编码标记或换行','文件尾空行'):
            scope+='；本批主线接口、HUD 或文案'
        rows.append(dict(path=p,R5=h,previousSix=int(p in drift),source=source,
            toBridge=diff(origin,old,p) if origin else '旧正文不可恢复',bridgeBlob=first[p],
            laterCommits=' '.join(changes[p]),toHead=diff(old,head,p),headBlob=last[p],
            working=local,current=sha(raw),equal=int(h==sha(raw)),scope=scope))
    emit('frozen-diff.csv',rows)
    return dict(r5=sha(path.read_bytes()),files=len(rows),previousSix=len(drift),
                byteMismatch=sum(1-r['equal'] for r in rows),head=git('rev-parse','HEAD').decode().strip(),
                bridge=Counter(r['toBridge'] for r in rows),headChanges=sum(r['bridgeBlob']!=r['headBlob'] for r in rows),
                work=Counter(r['working'] for r in rows))

def checked(path, expected):
    assert sha(path.read_bytes()) == expected, path
    return path


def snapshot(path):
    raw = read(path)
    return json.loads(raw['task.taskcollectionentity.chapterid']), json.loads(raw['home.homeentity.village'])


def task(data, identifier):
    value, = [t for t in data['tasks'] if t['id']==identifier]
    return value


def replays():
    result={}
    for name,index in [('MW055',M/'matrix/MW055-repairs.csv'),('MW056',Z/'evidence/R5.csv')]:
        records=table(index)
        added=[]
        deltas=[]
        for row in records:
            run=C/row['case']/row['run']
            video=run/'recordings-000001/clip-000001/window-video'
            checked(video/'capture.mp4',row['mp4'])
            checked(video/'video-timestamps.tsv',row['pts'])
            restored=read(checked(run/'restoration.json',row['restore']))
            assert restored['exactTyped'] and restored['exactNamespace'] and not any(
                restored[k] for k in ['errors','recordingPids','backupActive'])
            assert not any(restored['editor'][k] for k in ('isPlaying','isPaused'))
            branches=run/'branches.jsonl'
            roots={0:read(run/'source.json')}
            if branches.exists():
                roots.update({r['offset']:r for r in map(json.loads,branches.read_text('utf8').splitlines())})
            assert [r['sha256'] for r in roots.values()]==(row.get('sources') or row.get('source')).split()
            steps=(run/'transactions.jsonl').read_text('utf8').splitlines()
            assert len(steps)==int(row['checkpoints'])
            diff=[]
            for index,line in enumerate(map(json.loads,steps)):
                if index in roots:
                    previous=roots[index]['sha256']
                    first,old=snapshot(checked(Path(roots[index]['path']),previous))
                    prior,start=old,first
                assert line['parent']==previous
                previous=line['sha256']
                path=Path(line['path'])
                assert path.parent==run/'checkpoints'
                last,new=snapshot(checked(path,previous))
                step=Counter(new['receipts'])-Counter(prior['receipts'])
                assert not (Counter(prior['receipts'])-Counter(new['receipts']))
                for key in step:
                    assert task(start,key)['status']==1 and task(last,key)['status']==2
                diff.extend(step.elements())
                prior,start=new,last
            assert previous==row['last']
            assert diff==list(map(int,row.get('receipts','').split()))
            added.extend(diff)
            if row['case']=='MW055-R12-62202':
                assert task(first,62202)['progress']==2
                assert task(last,62202)==dict(id=62202,progress=3,status=1)
            if row.get('task')=='63825':
                assert all(task(t,63825)['status']==2 and t['chapterId']==40 for t in (first,last))
                for f in ('005-initial-first','006-initial-again'):
                    assert len([t for t in read(run/(f+'.json'))['rows'] if t['claimed'] and not t['jump'] and not t['claim']])==4
            deltas.append(dict(case=row['case'],end=row['last'],added=list(diff),complete=row.get('completed','True')))
        result[name]=dict(checked=len(records),unique=len(set(added)),repeats=len(added)-len(set(added)),runs=deltas)
    assert result['MW055']['unique']==16 and result['MW056']['unique']==0
    return result


def receipts():
    records=table(M/'matrix/MW055-summary10.csv')
    end=C/'MW055-R10/20261216-135621-c287b33f/checkpoints/00034.json'
    tasks,home=snapshot(checked(end,'40b02fae1d6b0bd4448196b60102e41c89729fd3ea2b1fc6a987b98e08a47895'))
    keys={int(r['任务']) for r in records}
    assert len(records)==len(keys)==88
    assert all(task(tasks,k)['status']==2 and home['receipts'].count(k)==1 for k in keys)
    cli=table(Z/'evidence/cli.csv')
    for row in cli:
        checked(LIB/row['relativePath'],row['sha256'])
    delivery=table(Z/'evidence/delivery.csv')
    assert len({row['task'] for row in delivery})==len(delivery)==145
    for row in delivery:
        where=C/row['case']/row['run']/'checkpoints'
        key=int(row['task'])
        old,before=snapshot(checked(where/(row['pending']+'.json'),row['before_sha256']))
        new,after=snapshot(checked(where/(row['claimed']+'.json'),row['after_sha256']))
        assert task(old,key)['status']==1 and task(new,key)['status']==2
        assert before['receipts'].count(key)==0 and after['receipts'].count(key)==1
        assert Counter(before['receipts'])+Counter([key])==Counter(after['receipts'])
        for reward in row['rewards'].split():
            item,amount=reward.split('x')
            assert after['items'].get(item,0)-before['items'].get(item,0)==int(amount),row['task']
        if key==63501:
            assert before['explore']['areaLevels']['4']>=5 and task(old,key)['progress']==5
        if key==63825:
            assert new['chapterId']==40 and after['items']['70001']==1118466
    return dict(MW055=len(keys),MW056=Counter(r['receiptStatus'] for r in delivery),cli=len(cli))


def matrix():
    refs={r['id']:r for r in table(G/'legacy-issues.csv')}
    rows=[]
    def add(issue,owner,kind,summary,basis,action):
        assert kind in 'ABCDEFGHI' and owner in refs
        rows.append(dict(issue=issue,owner=owner,classification=kind,priorRounds=refs[owner]['rounds'],
                         finding=summary,evidence=basis,decision=action))
    quality='tools/quality-01-14/'
    names=['每日背板','宝箱箭头','试炼飞包','试炼未达标按钮','地图掉落占位','等待者彼此重叠','首充标题',
           '装备首开','集市切页','真实图纸补料报价','每日收款防重','九宫格','成交额和挂点','地图首开底图',
           '预约服务分支','招募候选预览','掉落名与数字','每日奖励首帧','装备材料首帧','预约提示',
           '招募开窗切镜','60005右侧标题及1100价格','箭头方向','技能名品质','医院入口提前消失','医院原料首帧缺图']
    special={
        6:('F','20261216-home-guide-gm.md','逐人按 tipsPoint 持续发言，允许相互重叠'),
        10:('E','R5-REPORT.md','图纸110321单件隔离补给，检查76079×12单价100、取消、确认及重载。合法自然来源另缺'),
        22:('C','R5-REPORT.md','已改 UIHome 与 UIGraveyardEntry，复核四档、活动和功能列、移动途中'),
        26:('C','R5-REPORT.md','已改 UIHospital.Prepare，冷开与重入核对材料数量和图标首帧')}
    for i,name in enumerate(names,1):
        kind,doc,action=special.get(i,('B' if i in (5,8,14,17,19,25) else 'A',
            'R5-REPORT.md' if i in (13,20,24,25) else 'BATCH-REPORT.md',
            '保留旧判据，随变动页面复核相关路径' if i in (5,8,14,17,19,25) else '沿用原通过样本及原覆盖限制'))
        add(f'Q{i:02}','MW-078',kind,name,quality+doc,action)
    add('Q06-HUD','MW-078','E','HUD、收益穿过发言',quality+'R5-REPORT.md','等待规则更新后需有同屏触发，授权仅限发言之间')
    add('60980-paid','MW-054','A','已付费出发的后续同尝试胜利','tools/continuous-01-14/results/ECONOMY.md','沿用同 attempt 单收据，禁止重新集结')
    add('60980-pointer','MW-054','D','历史采样窗口未命中首射线','tools/mainline-chapters-11-14/DELIVERY.md','复用受保护等待及打点，检查地图及任务前往')
    add('60980-natural','MW-054','I','47/96，绿武器2/3，76005存3需8','tools/continuous-01-14/results/ECONOMY.md','待自然材料与真实第三人购买，辅助96/96单列')
    add('055-88','MW-055','A','88个已领状态与唯一收据','history-check.json','R10终档，辅助来源分层')
    add('055-16','MW-055','A','16个缺片任务已补领核证','history-check.json','24次记录含中断，18次实领按ID去重，沿用原独立结论')
    add('62202','MW-055','A','Bags/2定位和2→3待领','tools/mainline-chapters-15-26/REPAIRS.md','保持R12圣印修复')
    add('056-145','MW-056','A','78历史辅助+67接续实领','history-check.json','逐对待领、已领、奖励、收据')
    add('63501','MW-056','F','原文幽暗沼泽，参数4环形山脉，等级5','tools/mainline-chapters-27-40/evidence/delivery.csv','用户本批批准仅改本地文案；复验实际显示')
    add('63825','MW-056','B','末项实领与第40章重载','tools/mainline-chapters-27-40/evidence/R5.csv','保留末章实领，复验涉及HUD变化的空追踪状态。后续章节未发')
    add('056-bridge','MW-056','B','历史六个字节差异中五个已定位原始字节','frozen-diff.csv','任务页、跳转、地图与集结接口')
    add('056-source','MW-056','E','TaskSystem.Chapter.cs R5原始正文未恢复','frozen-diff.csv','R11哈希与R12变更交叉佐证，旧行级差异保留缺证')
    for owner,kind,scope in [
        (34,'G','31项打造观察成功件数，跨店负向交易另验'),
        (36,'G','查看礼包独立动态，425项无支付条件'),
        (37,'G','7类每日观察及60/90宝箱不属于425项条件'),
        (39,'I','签到周期按真实服务器日另验'),
        (40,'G','成长试炼奖励和安全区按独立玩法推进'),
        (42,'C','修复榜单填充，复核64226、胜负与重载'),
        (46,'B','64221按批准口径复验地区品质及成功结算，付费搜索外围另验')]:
        key=f'MW-{owner:03}'
        add(key,key,kind,refs[key]['finding'],refs[key]['reference'],scope)
    add('042-mask','MW-042','A','安全区和遮罩已修','tools/arena-system/ROUNDS.md','沿用原样本')
    add('042-period','MW-042','I','真实跨期、独立进程和胜场历史','tools/arena-system/ROUNDS.md','等待真实周期及独立证据，不改时钟')
    add('Android','MW-078','E','旧包触摸超时，真机回归缺证',quality+'20261216-home-guide-gm.md','Editor与Android结论隔离')
    emit('historical-issues.csv',rows)
    return Counter(r['classification'] for r in rows)


if __name__=='__main__':
    assert __debug__
    summary=dict(frozen=frozen(),receipts=receipts(),media=replays(),classification=matrix())
    (OUT/'history-check.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
    print(summary['frozen'],summary['receipts'],summary['classification'])
