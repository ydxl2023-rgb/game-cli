"""Independent cross-check. Read aggregate evidence and diagnostic binaries, never open save contents."""
import csv
from collections import Counter, defaultdict
from hashlib import sha256
import json
from pathlib import Path
import struct
import sys
import math
from statistics import median

sys.path.insert(0, 'D:/mwperf22/py')
import numpy as np

here = Path(__file__).resolve().parent
tag = sys.argv[1] if len(sys.argv) > 1 else "t113"
frames_only = '--frames-only' in sys.argv
root = Path("C:/MWPerf22") / tag
data = here.parent / "core/data" / tag
mapping = Path("D:/mwperf22/rewritten/map.tsv")
out = {}
errors = []


def csv_in(path):
    with path.open(encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))


def close(a, b, reason):
    if not math.isclose(float(a), float(b), abs_tol=.0000051):
        errors.append((reason, float(a), float(b)))


def digest(path):
    with path.open('rb') as stream:
        h = sha256()
        while chunk := stream.read(2 ** 20):
            h.update(chunk)
        return h.hexdigest()


def quantile(series, q):
    pos = (len(series)-1) * q
    lower = int(pos)
    return series[lower] + (series[math.ceil(pos)] - series[lower]) * (pos - lower)


def read_json(path):
    return json.loads(path.read_bytes())


source = read_json(root / "provenance.json")
chk = read_json(root / "verified.json")
launch = read_json(root / "launch.json")
case = next(row for line in (here.parents[3] / "outputs/save-db-20261222/chaptersA/manifest.jsonl").read_bytes().splitlines()
            if (row := json.loads(line))["case"] == launch[1])
assert source['source_sha256'] == case['sha256']
assert chk['integrity'] == 'ok' and chk['isolated']
assert root.resolve() == Path(source["MINIWOW_SAVE_DIR"]).resolve()
out["inputs"] = dict(case=launch[1], scenario=launch[2], source_sha256=source['source_sha256'], pid=launch[3])
raw = ['notes.tsv', 'steps.tsv', 'game.log', 'launch.json', 'system.csv', 'frames.bin', 'provenance.json', 'verified.json']
out["raw_hashes"] = {name:digest(root / name) for name in raw}
out["reviewed_outputs"] = {file.name:digest(file) for file in data.glob("*.csv")}
out["scripts"] = {name:digest(here.parent / "core" / name)
                  for name in ["AuditScope.cs","Alloc.c","Rewrite.cs","hot.py","report.py"]}
format_frame = struct.Struct("<iiddii28qdd")
frames = list(format_frame.iter_unpack((root/'frames.bin').read_bytes()))
assert all(f[0] == n+1 for n, f in enumerate(frames))
assert all(abs(f[2] - (frames[i-1][2] if i else 0) - f[3]/1000) < 1e-7 for i,f in enumerate(frames))
labels = ["begin"] + [x.split('\t')[1] for x in (root/'steps.tsv').read_text().splitlines()]
grouped = defaultdict(list)
for f in frames:
    grouped[f[1]].append(f)
reported = csv_in(data / 'steps.csv')
assert len(grouped) == len(reported)
for row in reported:
    step = int(row["step"])
    assert labels[step] == row["cmd"]
    group = grouped[step]
    ms = sorted(f[3] for f in group)
    first = group[0][0]
    counts = dict(n=len(ms), elapsed=sum(ms)/1000, fps=len(ms)*1000/sum(ms), max=max(ms),
                  gc=group[-1][5] - (frames[first-2][5] if first > 1 else group[0][5]))
    for key, field in [('alloc',13),('draw',14),('batches',15),('passes',16),('tris',17),('verts',18),('gpu',-2),('renderMs',-1)]:
        seq = [f[field] for f in group if f[field]>=0]
        if seq and (field >= 0 or any(f[field]>0 for f in frames)):
            counts[key] = sum(seq)/len(seq)
        else:
            assert row[key] == '', (step,key,row[key])
    for column, index in [('mono',7),('heap',8),('used',9),('reserved',10)]:
        counts[column] = group[-1][index]/2**20
        counts[column+"Peak"] = max(f[index] for f in group)/2**20
    for q in (50,95,99):
        counts[f"p{q}"] = quantile(ms, q/100)
    for limit in (50,100,500,1000):
        counts[f"gt{limit}"] = sum(x > limit for x in ms)
    for key, value in counts.items():
        close(row[key], value, f"step{step}:{key}")
assert [int(x['frame']) for x in csv_in(data / 'slow.csv')] == [f[0] for f in frames if f[0]>1 and f[3] > 50]
system = csv_in(root/'system.csv')
converted = csv_in(data/'system.csv')
assert len(system) == len(converted)
for raw_row, result in zip(system,converted):
    for col in ("ws","private"):
        assert abs(float(raw_row[col])/2**20 - float(result[col])) < .000051
out["frames"] = dict(n=len(frames),steps=len(grouped), elapsed=frames[-1][2],
    thresholds={n:sum(f[3]>n for f in frames) for n in (50,100,500,1000)},
    no_gpu_timing=sum(f[-2]<0 for f in frames), off_focus=sum(f[4]==0 for f in frames),
    os_foreground_samples=sum(int(row["foreground"])==launch[3] for row in system),os_samples=len(system))
out['checked_tables'] = []
for rank in ('cpu','gc','idlecpu','idlegc'):
    summary_path = data/(rank+'30.csv')
    if not summary_path.exists():
        continue
    summary = csv_in(summary_path)
    full = csv_in(data/(rank+'.csv'))
    assert len(summary)==min(30,len(full))
    for i, (row, original) in enumerate(zip(summary, full),1):
        assert int(row['序号']) == i
        for key, value in original.items():
            if row[key] != value:
                close(row[key],value,f"{rank}{i}:{key}")
    out['checked_tables'].append(rank)


def inspect_trace():
    trace = root / "calls.bin"
    out['raw_hashes']['calls.bin'] = digest(trace)
    out['map_sha256'] = digest(mapping)
    out["callback_check"] = (root/'calls.bin.test').read_text().strip()
    methods = {int(line.split('\t')[0]):line.split('\t')[1:] for line in mapping.read_text(encoding="utf-8-sig").splitlines()}
    paths = sorted({parts[0] for parts in methods.values()})
    primary = here.parents[3] / 'client'
    replica = Path("D:/mwperf22/client")
    changes = [file for file in paths if digest(primary / file) != digest(replica / file)]
    out['source_cross_check'] = dict(files=len(paths), altered=changes, instrumented_method_ids=len(methods))
    for variant in ("gc","cpu","idlecpu","idlegc"):
        for record in csv_in(data / (variant+'.csv'))[:30]:
            text = (primary / record["file"]).read_text(encoding="utf-8-sig")
            assert record["method"] in text.splitlines()[int(record["line"])-1]
    with trace.open('rb') as f:
        freq, = struct.unpack("<q", f.read(8))
    assert (trace.stat().st_size-8) % 40 == 0
    a = np.memmap(trace, mode='r', offset=8, dtype='<i4,<i4,<i8,<i8,<i8,<i8')
    markers = np.flatnonzero(a["f0"] <= 0)
    assert np.array_equal(a["f0"][markers], -np.arange(1,len(frames)+1))
    assert int(a['f0'].max()) <= max(methods)
    out["trace"] = dict(frequency=freq,records=len(a),markers=len(markers),pre_marker=int(markers[0]),
                        post_last=int(len(a)-markers[-1]-1),negative_self_time=int((a["f3"]<0).sum()),
                        negative_self_alloc=int((a["f5"]<0).sum()))
    windows = {"":(1,len(markers)-1)}
    wait = max(i for i in grouped if labels[i]=="wait")
    windows["idle"] = (grouped[wait][0][0]+2,grouped[wait][-1][0]-2)
    diagnostics = []
    for k, marker in enumerate(markers[:-1]):
        chunk = a[marker+1:markers[k+1]]
        fi = frames[k+1]
        if fi[3] > 50:
            cpu = np.bincount(chunk['f0'],weights=chunk['f3'])
            leader = int(cpu.argmax()) if len(cpu) else -1
            diagnostics.append(dict(frame=fi[0], ms=round(fi[3],4), main_last_ms=fi[11]/1e6, alloc_last=fi[13],
                next_main_ms=frames[k+2][11]/1e6, next_alloc=frames[k+2][13],
                sum_self_ms=round(sum(cpu)*1000/freq,4), sum_self_bytes=int(chunk['f5'].sum()),
                leading_method=methods[leader] if leader in methods else "", leading_self_ms=float(cpu.max()*1000/freq) if len(cpu) else 0))
    out['long_frames'] = diagnostics
    for name, (first, last) in windows.items():
        window = a[markers[first-1]:markers[last]]
        n = last-first+1
        elapsed = frames[last][2] - frames[first-1][2]
        metrics = {}
        ids = np.maximum(window['f0'],0)
        calls = np.bincount(ids)
        for column, k in [('selfB','f5'),('totalB','f4'),('selfUs','f3'),('totalUs','f2')]:
            metrics[column] = np.bincount(ids, weights=window[k]) * (1e6/freq if column.endswith('Us') else 1)
        focus = set()
        for key,order in [('gc','selfB'),('cpu','selfUs')]:
            ranked = csv_in(data/(name+key+'.csv'))
            assert {int(x['id']) for x in ranked} == set(np.flatnonzero(calls)[1:])
            assert all(float(y[order])<=float(x[order]) for x,y in zip(ranked,ranked[1:]))
            focus.update(int(r['id']) for r in ranked[:30])
            for row in ranked:
                mid = int(row['id'])
                assert [row[x] for x in ['file','line','class','method']] == methods[mid]
                computed = dict(calls=calls[mid], callsSec=calls[mid]/elapsed, callsFrame=calls[mid]/n,
                    meanUs=metrics["totalUs"][mid]/calls[mid], meanB=metrics["totalB"][mid]/calls[mid],
                    selfBcall=metrics["selfB"][mid]/calls[mid])
                for col, values in metrics.items():
                    computed[col] = values[mid]
                    if col == "totalB":
                        continue
                    computed[col+"Frame"] = values[mid]/n
                    computed[col+"Sec"] = values[mid]/elapsed
                    computed[col+"Pct"] = values[mid]*100/values.sum()
                for col, value in computed.items():
                    close(row[col], value, f"{name}{key}:{mid}:{col}")
        accepted = np.isin(ids,list(focus))
        compact = window[accepted]
        by_id = {int(x['id']):x for x in ranked}
        parent_rows = csv_in(data/(name+'parents.csv'))
        for mid in focus:
            group = compact[compact["f0"] == mid]
            duration = np.sort(group["f2"]) * (1e6/freq)
            p = by_id[mid]
            close(p["maxUs"],duration[-1],"maximum")
            for q in (50,95,99):
                close(p[f"p{q}Us"],quantile(duration,q/100),"percentile")
            hits = Counter(group["f1"].tolist())
            assert int(p['hits']) == max(hits.values())
            assert dict(hits) == {int(x['parent']):int(x['hits']) for x in parent_rows if int(x['id'])==mid}
        out[name+"rank"] = dict(first_interval_end=first+1,last_interval_end=last+1,n=n,elapsed=elapsed,
            calls=int(calls[1:].sum()),methods=len(ranked),validated_quantile_methods=len(focus),
            exclusive_bytes=int(metrics["selfB"].sum()),exclusive_ms=float(metrics["selfUs"].sum()/1000),
            recorder_alloc=sum(f[13] for f in frames[first:last+1]),
            recorder_alloc_shifted=sum(f[13] for f in frames[first+1:last+2]))
if (root/'calls.bin').exists() and not frames_only:
    inspect_trace()
out['frames_only'] = frames_only
out['errors'] = errors[:20]
out['error_count'] = len(errors)
(here/('review_'+tag+('_frames' if frames_only else '')+'.json')).write_text(json.dumps(out,ensure_ascii=False,indent=2),encoding="utf-8")
print(out["frames"],out.get("trace"),out.get("rank"),out.get("idlerank"),len(errors),errors[:2])
