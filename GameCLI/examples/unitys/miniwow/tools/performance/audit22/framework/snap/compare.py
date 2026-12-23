"""Conservation checks for local aggregate reports only. No raw heap fields are exported."""
from pathlib import Path
import csv
import json
import struct

base = Path(__file__).resolve().parent


def rows(folder, file):
    with (folder / file).open(encoding="utf-8-sig", newline="") as stream:
        yield from csv.DictReader(stream)


def verify(folder):
    sample = json.loads((folder / "summary.json").read_bytes())
    stats = sample["counts"]
    for filename in ("categories.csv", "managed_types.csv", "root_sets.csv"):
        entries = list(rows(folder, filename))
        assert sum(int(r["objects"]) for r in entries) == stats["managed_objects"], filename
        assert sum(int(r["shallow_bytes"]) for r in entries) == stats["managed_shallow_bytes"], filename
    assert sum(int(r["objects"]) for r in rows(folder,"native_types.csv")) == stats["native_objects"]
    assert sum(int(r["native_object_bytes"]) for r in rows(folder,"native_types.csv")) == stats["native_object_bytes"]
    edges = sum(int(r["non_null_references"]) for r in rows(folder,"reference_edges.csv"))
    assert edges == stats["instance_reference_edges"] + stats["static_references"] + stats["gc_handles_resolved"]
    memory = sample["memory"]
    groups = {x["source"]:int(x["reachable_shallow_bytes"]) for x in rows(folder,"reachability.csv")}
    print(folder.name, stats["managed_objects"],stats["managed_shallow_bytes"],"unattributed",
          memory["GcHeapUsedMemory"]-stats["managed_shallow_bytes"],"Config.Excel",groups["Config.Excel"],
          "heap sections minus reserved",stats["gc_section_bytes"]-memory["GcHeapReservedMemory"])
    return stats


if __name__ == "__main__":
    for folder in sorted(base.iterdir()):
        if (folder / "root_sets.csv").is_file():
            verify(folder)

    file = Path("C:/MWPerf22/GC113/frames.bin")
    layout = struct.Struct("<iiddii28qdd")
    raw = file.read_bytes()
    def frame(number):
        return layout.unpack_from(raw, (number-1) * layout.size)

    for index in (1203,1204,1594,1595,1596):
        values = frame(index)
        print("GC113",index, "ms", round(values[3],4), "collections",values[5], "used/reserved", values[7:9])
    print("GC intervention delta",frame(1594)[7]-frame(1595)[7])
