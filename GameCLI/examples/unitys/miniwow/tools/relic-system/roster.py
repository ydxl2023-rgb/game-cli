"""Reconcile source identity, numerical runtime rows and actual presentation coverage."""
import csv
from collections import Counter, defaultdict
from hashlib import sha256
from pathlib import Path

from check import ROOT, check, exported, index, table

HERE = Path(__file__).resolve().parent


def read(name):
    with (HERE / name).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def audit():
    from labels import verify
    verify(exported("CommonText"), exported("Language"))
    definitions = exported("RelicDefinition")
    sources = index(table("relic"), "ID")
    fragments = index(table("item"), "Id")
    sets = index(table("relicset"), "ID")
    groups = defaultdict(list)
    language = defaultdict(list)
    for key, value in exported("Language").items():
        language[value].append(str(key))
    display = exported("TaskRewardDisplay")
    icons = index(read("icons.csv"), "id")
    rates = index([dict(row, key=(int(row["relic"]), row["branch"]))
                   for row in read("probabilities.csv") if row["relic"]], "key")
    check(definitions.keys(), sources.keys(), "source roster")
    check(len(definitions), 46, "roster size")
    check(len(rates), 92, "ownership and fragment rates")
    check(len({x["RelicName"] for x in sources.values()}), 46, "distinct names")
    installed_sets = exported("RelicSet")
    check(installed_sets.keys(), sets.keys(), "set roster")
    for sid, item in installed_sets.items():
        check(item["Members"], sets[sid]["NeedRelic"], sid)
        for rid in item["Members"]:
            check(rid in definitions, True, (sid, rid))
            groups[rid].append(str(sid))

    records = []
    for rid, definition in sorted(definitions.items()):
        source = sources[rid]
        fid = definition["FragmentID"]
        fragment = fragments[fid]
        name = source["RelicName"]
        description = source["RelicDes"]
        check(bool(name.strip() and description.strip()), True, rid)
        check(fragment["Name"], name + "碎片", fid)
        check(fragment["Icon"], source["Icon"], fid)
        check(source["FragNum"]["Id"], fid, rid)
        check(source["FragNum"]["Num"], definition["Synthesis"], rid)
        icon = icons[str(rid)]
        check(icon["fragment_id"], str(fid), rid)
        path = ROOT / icon["local_png"]
        check(path.stem, source["Icon"].rsplit("/", 1)[1], rid)
        check(sha256(path.read_bytes()).hexdigest(), icon["sha256"], rid)
        whole, pieces = rates[rid, "whole"], rates[rid, "fragment"]
        for row, output in ((whole, rid), (pieces, fid)):
            check(int(row["pool"]), definition["PoolID"], rid)
            check(int(row["quality"]), source["Quality"]["value"], rid)
            check(int(row["member_weight"]), definition["Weight"], rid)
            check(int(row["output"]), output, rid)
        records.append(dict(id=rid, pool=definition["PoolID"], quality=definition["Quality"],
                            name=name, name_text_id=definition["NameTextID"],
                            fragment_text_id=definition["FragmentNameTextID"],
                            conversion_text_id=definition["ConvertNameTextID"], description_length=len(description),
                            description_sha256=sha256(description.encode()).hexdigest(),
                            language_name_matches="|".join(language[name]),
                            language_description_matches="|".join(language[description]),
                            fragment_id=fid, fragment_quality=fragment["Quality"]["value"],
                            fragment_display_row=int(fid in display), synthesis=definition["Synthesis"],
                            conversion_id=definition["ConvertID"], set_ids="|".join(groups[rid]),
                            max_level=definition["MaxLevel"], max_star=definition["MaxStar"],
                            member_weight=definition["Weight"], whole_rate=whole["probability"],
                            fragment_rate=pieces["probability"], source_icon=source["Icon"],
                            source_png=icon["local_png"], icon_sha256=icon["sha256"]))
    with (HERE / "roster.csv").open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(records[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(records)
    print("Verified", len(records), "definitions and", len(sets), "sets")
    print("Pool membership", Counter(row["pool"] for row in records))
    for field in ["language_name_matches", "language_description_matches", "fragment_display_row", "set_ids"]:
        print(field, sum(bool(row[field]) for row in records))


if __name__ == "__main__":
    audit()
