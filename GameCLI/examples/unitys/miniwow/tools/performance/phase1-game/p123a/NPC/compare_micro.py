"""Audit two matching diagnostic directories. Reads only probe TSV output."""
import csv
import json
import sys
from pathlib import Path

QUERIES = (
    "control", "QueryEntity", "HasPurchase", "PendingTax", "HospitalVisit",
    "ReadMaxHealth", "ReadHealth", "ReadHealthPercent", "GetService", "GetServices"
)


def read_rows(path):
    with path.open(encoding="utf-8-sig", newline="") as source:
        return list(csv.DictReader(source, delimiter="\t"))


def read_run(directory):
    lines = (directory / "notes.tsv").read_text(encoding="utf-8-sig").splitlines()
    if any(x.startswith("FAIL ") for x in lines):
        raise ValueError(f"{directory}: FAIL in notes.tsv")
    actions = [line.split("\t")[1] for line in lines if line.startswith("action\t")
               and line.split("\t")[4] == "micro"]
    completed = [line.split("\t")[1:] for line in lines if line.startswith("micro\t")]
    if not actions or actions != [record[0] for record in completed]:
        raise ValueError(f"{directory}: incomplete actions")
    tests = []
    for step, mode, n in completed:
        path = directory / ("micro" + step + ".tsv")
        sample = read_rows(path)
        if [row["query"] for row in sample] != ["before", *QUERIES, "after"]:
            raise ValueError(f"{path}: invalid rows")
        for position in (0, -1):
            if int(sample[position]["bytes"]) != 4128:
                raise ValueError(f"{path}: sentinel failed")
        if int(sample[1]["bytes"]) != 0 or int(sample[2]["checksum"]) != 10000:
            raise ValueError(f"{path}: invalid control")
        values = {}
        for row in sample[1:-1]:
            count = int(row["n"])
            if count != 10000 or int(row["bytes"]) < 0 or int(row["hz"]) <= 0:
                raise ValueError(f"{path}: invalid sample {row}")
            values[row["query"]] = {
                "B_per_call": int(row["bytes"]) / count,
                "ns_per_call": 1e9 * int(row["ticks"]) / int(row["hz"]) / count,
                "gc": int(row["gc"]),
                "checksum": int(row["checksum"]),
            }
        heroes = read_rows(directory / ("heroes" + step + ".tsv"))
        services = read_rows(directory / ("services" + step + ".tsv"))
        if not services or len(heroes) != int(n) or len(set(h["id"] for h in heroes)) != int(n):
            raise ValueError(f"{path}: missing projections")
        tests.append((step, mode, values, heroes, services))
    return tests


def compare(first, second):
    before, after = read_run(first), read_run(second)
    if len(before) != len(after):
        raise ValueError("Mismatched repetition counts")
    results = []
    for a, b in zip(before, after):
        changes = {}
        for query in QUERIES:
            old = a[2][query]
            new = b[2][query]
            changes[query] = {
                "before": old, "after": new,
                "B_saved_per_call": old["B_per_call"] - new["B_per_call"],
                "checksum_matches": old["checksum"] == new["checksum"],
            }
        ha = {row["id"]: row for row in a[3]}
        hb = {row["id"]: row for row in b[3]}
        differences = {}
        for key in sorted(ha.keys() | hb.keys()):
            if key not in ha or key not in hb:
                differences[key] = ["missing"]
            elif ha[key] != hb[key]:
                differences[key] = [k for k in ha[key] if ha[key][k] != hb[key][k]]
        results.append({
            "steps": [a[0], b[0]], "modes": [a[1], b[1]], "queries": changes,
            "hero_count": [len(ha), len(hb)], "hero_order_matches": list(ha) == list(hb),
            "hero_field_differences": differences, "services_match": a[4] == b[4],
        })
    return {"before": str(first), "after": str(second), "repetitions": results}


if __name__ == "__main__":
    print(json.dumps(compare(Path(sys.argv[1]), Path(sys.argv[2])), indent=2))
