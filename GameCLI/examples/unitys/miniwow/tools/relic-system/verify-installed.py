"""Audit every installed numeric row and emit exact rational probabilities and reset differences."""
import csv
from collections import Counter
from fractions import Fraction
from pathlib import Path

import openpyxl
from check import ROOT, check, exported
from configure import SOURCE, cell, projection

HERE = Path(__file__).resolve().parent


def write(name, columns, rows):
    with (HERE / name).open("w", newline="", encoding="utf-8-sig") as stream:
        output = csv.writer(stream, lineterminator="\n")
        output.writerow(columns)
        output.writerows(rows)


def tables():
    source = projection()
    data = {}
    book = openpyxl.load_workbook(SOURCE, read_only=True)
    try:
        check(book.sheetnames, list(source), "sheets")
        for name, rows in source.items():
            sheet = book[name]
            values = iter(sheet.values)
            check(next(values), tuple(rows[0]), name)
            check(next(values), tuple(rows[0]), name)
            check(next(values), tuple("List<int>" if isinstance(v, list) else "int" for v in rows[0].values()), name)
            data[name] = exported(name)
            check(len(data[name]), len(rows), name)
            check(sheet.max_row, len(rows) + 3, name)
            for row in rows:
                key = row["ID"]
                check(next(values), tuple(cell(v) for v in row.values()), (name, key, "source"))
                check(data[name][key], row, (name, key, "runtime"))
            for folder, suffix in [("Scripts/Config/client", ".cs"), ("Data/Jsons/Excels", ".bytes")]:
                target = ROOT / "client/Assets" / folder / (name+"Config"+suffix)
                check(target.is_file() and Path(str(target)+".meta").is_file(), True, target)
    finally:
        book.close()
    print("Verified source workbook, runtime exports and metadata:", sum(map(len, data.values())), "rows")
    return data


def probabilities(data):
    rows = []
    settings = data["RelicSetting"][1024]
    for pool in data["RelicPool"].values():
        key = pool["ID"]
        whole, fragments = pool["WholeWeights"], pool["FragmentWeights"]
        total = sum(whole + fragments + pool["MaterialWeights"])
        check(total, 10002, key)
        members = [r for r in data["RelicDefinition"].values() if r["PoolID"] == key]
        check(len(members), 23, key)
        mass = Fraction()
        for i, quality in enumerate(pool["Qualities"]):
            tier = [r for r in members if r["Quality"] == quality]
            subtotal = sum(r["Weight"] for r in tier)
            for r in tier:
                for kind, weight, output, amount in [
                    ("whole", whole[i], r["ID"], 1),
                    ("fragment", fragments[i], r["FragmentID"], settings["FragmentAmount"])
                ]:
                    probability = Fraction(weight * r["Weight"], total * subtotal)
                    mass += probability
                    rows.append([key, kind, r["ID"], output, amount, r["Synthesis"] if kind == "whole" else "",
                                 quality, weight, total, r["Weight"], subtotal, str(probability),
                                 f"{float(100*probability):.9f}"])
        for item, rate in zip(pool["MaterialIDs"], pool["MaterialWeights"]):
            probability = Fraction(rate, total)
            mass += probability
            rows.append([key, "material", "", item, settings["MaterialAmount"], "", "", rate, total,
                         "", "", str(probability), f"{float(100*probability):.9f}"])
        check(mass, Fraction(1), key)
        print("Pool", key, "exact probability sum", mass)
    write("probabilities.csv", ["pool", "branch", "relic", "output", "amount", "duplicate_fragments",
          "quality", "outer_weight", "outer_total", "member_weight", "tier_total", "probability", "percent"], rows)


def progression(data):
    differences = []
    for r in data["RelicDefinition"].values():
        costs = Counter()
        for level in range(r["MaxLevel"] + 1):
            row = data["RelicLevel"][r["ID"]*1000 + level]
            check(row["Level"], level, row["ID"])
            for item, amount in zip(row["CostIDs"], row["CostAmounts"]):
                costs[item] += amount
            refunds = Counter()
            for item, amount in zip(row["RefundIDs"], row["RefundAmounts"]):
                refunds[item] += amount
            for item in costs.keys() | refunds.keys():
                if refunds[item] != costs[item]:
                    differences.append([r["PoolID"], r["ID"], level, item, costs[item], refunds[item],
                                        refunds[item] - costs[item]])
        for star in range(r["MaxStar"] + 1):
            row = data["RelicStar"][r["ID"]*1000 + star]
            check(row["Star"], star, row["ID"])
    approved = [[1, r["ID"], n, 190003, 220, 270, 50] for r in data["RelicDefinition"].values()
                if r["PoolID"] == 1 for n in range(11, 31)]
    check(sorted(differences), sorted(approved), "approved 2026-12-30 reset differences")
    check(len(differences), 460, "first pool differences")
    write("reset-differences.csv", ["pool", "relic", "level", "item", "paid", "refund", "difference"], differences)
    print("Confirmed", len(differences), "approved reset differences and no others")


if __name__ == "__main__":
    config = tables()
    probabilities(config)
    progression(config)
