"""Summarize independent Mono samples using nearest-rank quantiles; require matching inputs."""
from collections import defaultdict
import csv
import json
from math import ceil
from pathlib import Path
import sys


def load(samples, inputs):
    signatures = {row["file"]: row["Hash"] for row in json.loads(Path(inputs).read_bytes())}
    grouped = defaultdict(list)
    with Path(samples).open(encoding="utf-8-sig") as stream:
        for row in csv.DictReader(stream):
            grouped[row["operation"]].append(row)
    for rows in grouped.values():
        if [int(row["iteration"]) for row in rows] != list(range(60)):
            raise ValueError("Unexpected repetition sequence")
    return signatures, grouped


def main():
    before, first = load(*sys.argv[1:3])
    after, second = load(*sys.argv[3:5])
    for key in ["home.homeentity.village.json", "Newtonsoft.Json.dll", "VillageBench.cs",
                "mono-2.0-sgen.dll", "mono64.py"]:
        if before[key] != after[key]:
            raise ValueError("Mismatched benchmark input " + key)
    out = csv.writer(sys.stdout, lineterminator="\n")
    out.writerow(["build", "operation", "n", "p50_ms", "p95_ms", "p99_ms", "max_ms", "p50_bytes", "gc"])
    for build, source in (("before", first), ("after", second)):
        for name, rows in source.items():
            times = sorted(1000 * int(r["ticks"]) / int(r["frequency"]) for r in rows)
            memory = sorted(int(r["bytes"]) for r in rows)
            out.writerow([build, name, len(rows), *(times[ceil(len(rows) * p) - 1] for p in (.5, .95, .99, 1)),
                          memory[ceil(len(rows) / 2) - 1], sum(int(r["gc"]) for r in rows)])


if __name__ == "__main__":
    main()
