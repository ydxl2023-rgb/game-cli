"""Verify source repeats and summarize framework microbenchmarks, never as game-loop timings."""
import csv
import hashlib
import math
import statistics
from collections import defaultdict
from pathlib import Path

root = Path(__file__).resolve().parent
runs = [root / x for x in ("source", "source2", "source3")]


def read(file):
    with file.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def write(file, rows):
    with (root / file).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, rows[0])
        writer.writeheader()
        writer.writerows(rows)


def pct(series, p):
    return round(sorted(series)[math.ceil(len(series) * p / 100)-1], 3)


def time_us(row):
    return int(row["ticks"]) * 1e6 / int(row["frequency"])


for name in ("roots.csv", "types.csv", "hashes.csv", "listeners.csv"):
    assert len({(run / name).read_bytes() for run in runs}) == 1, name
for origin in read(runs[0] / "hashes.csv"):
    if Path(origin["Path"]).is_file():
        assert hashlib.sha256(Path(origin["Path"]).read_bytes()).hexdigest().upper() == origin["Hash"]
by_name = defaultdict(list)
for run in runs:
    for row in read(run / "calls.csv"):
        by_name[row["operation"]].append(row)
summary = []
for name, rows in by_name.items():
    assert len(rows) == 150 and all(int(x["calls"]) == 2000 for x in rows)
    values = [1000 * time_us(x) / int(x["calls"]) for x in rows]
    alloc = [int(x["thread_alloc_bytes"]) / int(x["calls"]) for x in rows]
    summary.append(dict(operation=name, n_batches=len(rows), calls_per_batch=2000, mean_B=statistics.mean(alloc),
                        mean_ns=round(statistics.mean(values), 3), p50_ns=pct(values, 50), p95_ns=pct(values, 95),
                        p99_ns=pct(values, 99), max_ns=pct(values, 100)))
write("call_summary.csv", summary)

roots = {r["field"]: r for r in read(runs[0] / "roots.csv")}
objects = read(runs[0] / "types.csv")
assert sum(int(x["objects"]) for x in objects) == sum(int(x["new_reachable_objects"]) for x in roots.values())
assert sum(int(x["shallow_bytes"]) for x in objects) == sum(int(x["new_reachable_bytes"]) for x in roots.values())
print("rows/objects/bytes", sum(int(x["rows"]) for x in roots.values()), sum(int(x["objects"]) for x in objects),
      sum(int(x["shallow_bytes"]) for x in objects))
tables = defaultdict(list)
for run in runs:
    rows = read(run / "config.csv")
    assert set(roots) == set(x["field"] for x in rows) and len(rows) == len(roots)
    print(run.name, sum(int(x["thread_alloc_bytes"]) for x in rows), round(sum(map(time_us, rows)) / 1000, 3))
    for row in rows:
        tables[row["field"]].append(row)
table_stats = []
for name, rows in tables.items():
    times = [time_us(x) / 1000 for x in rows]
    alloc = [int(x["thread_alloc_bytes"]) for x in rows]
    table_stats.append(dict(**roots[name], file_B=int(rows[0]["file_bytes"]), median_load_B=statistics.median(alloc),
                            median_load_ms=pct(times, 50), min_ms=round(min(times), 3), max_ms=round(max(times), 3)))
table_stats.sort(key=lambda x: int(x["new_reachable_bytes"]), reverse=True)
write("config_summary.csv", table_stats)
print("subscriptions", sum(r["operation"] == "Subscribe" and bool(r["event"]) for r in read(root / "subscriptions.csv")))
