"""Summarize every matched pair, retaining every unmatched trial in all0/all1."""
from pathlib import Path
import json,report,pandas as pd
base=Path(__file__).parent
out=['# 配对结果','',
     '普通包 A1→A6 用于帧时，诊断包 M1→M6 用于每帧主线程分配。每对使用同一第 113 章检查点、步骤、画面参数、首充处理与第 13 步缓存计数。按主窗 Unity 聚焦标志集合和启动后 OS 前台出现情况分层，详见 match.py。聚焦比例、调度和每帧 NPC 行为仍有差异。配对按执行次序贪心选取，全部保留。各值为各轮统计量的算术平均，最大列为所有轮次最大，长帧与 GC 为合计。CPU 列为 OS 样本推算的进程累计 CPU 毫秒/帧，含工作线程。','',
     '独立解码复核 20 个标签及 12 行汇总一致。入选主窗口 Unity 均标记聚焦，普通包仅 extra0p1 和 extra0p4 全轮 OS 前台采样为 64/65、63/64，其余入选轮均为零。进程 CPU 使用采样末端粗对齐。cold 排除 step 0 首段约 558–621 ms 的采样间隔，统计步骤 1–3，含固定等待、登录及首次存档导入。未清 OS 文件缓存。town 为 20 秒待机、6 秒移动、6 秒停止。pages 为开页、筛选、关闭。以各轮窗口计数，不按单次开页作平均。主线程实际 CPU 见独立长测。']
for i in range(2):
    match=json.loads((base/f'matched{i}.json').read_bytes())
    pairs=match['pairs']
    assert len(pairs)>=3
    df=pd.read_csv(base/f'all{i}.csv')
    tags=sum(pairs,[])
    out+=['','## '+['普通包','诊断包'][i],'','、'.join(' → '.join(pair) for pair in pairs),
          '',f'未配成的轮次为 {"、".join(k for k in match["keys"] if k not in tags) or "无"}。详见 [分层值](matched{i}.json) 和 [全量窗口](all{i}.csv)。','',
          '|窗口|版本|FPS|P50|P95|P99|最大|>50|>100|CPU|GC|B/帧|',
          '|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|']
    for name in ['town','pages','cold']:
        for j,subset in enumerate(zip(*pairs)):
            data=df[(df.step==-1)&(df.cmd==name)&df.tag.isin(subset)]
            assert len(data)==len(pairs)
            row=[name,('M' if i else 'A')+('6' if j else '1')]
            row+=[f'{data[k].mean():.3f}' for k in ['fps','p50','p95','p99']]
            row+=[f'{data["max"].max():.3f}',str(data.gt50.sum()),str(data.gt100.sum()),f'{data.processCpuMs.mean():.3f}',str(int(data.collections.sum())),f'{data.threadDelta.mean():.1f}' if i else '无']
            out.append('|'+'|'.join(row)+'|')
out+=['','## 退出后再次启动','','第 41 章完成同一任务动作后重启同一隔离库，以下为单轮观测，包含同样的固定等待。第 1–3 步独立计时，不能当作点击到首屏延迟。','','|版本|进程|秒|FPS|P50|P95|P99|最大|>50|>100|GC|','|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|']
for tag in ['before41','task5','after41']:
    for x in ['previous','']:
        if tag=='before41' and x:continue
        f,_=report.read(report.root/tag/x)
        r=report.summary(f[f.step.between(1,3)])
        out.append('|'+tag+'|'+('首次' if x or tag=='before41' else '重启')+'|'+'|'.join(f'{r[k]:.3f}' if k not in ['gt50','gt100','gc'] else str(int(r[k])) for k in ['elapsed','fps','p50','p95','p99','max','gt50','gt100','gc'])+'|')
(base/'PAIRS.md').write_text('\n'.join(out)+'\n',encoding='utf8')
