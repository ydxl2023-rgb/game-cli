"""MW-079 development evidence. No Unity calls or project mutations."""
import argparse
import csv
import hashlib
import json
import os
import re
from collections import defaultdict
from pathlib import Path

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[3]
CLIENT = PROJECT / "client"
RUNS = CLIENT / "Library/GameCLI/RelicSystem"
RELIC = "miniwow_ui_relic"
COMMON = {"miniwow_ui_common", "miniwow_ui_guide", "miniwow_ui_rewards"}
GUID = re.compile(rb"guid: ([a-f0-9]{32})")
LABEL = re.compile(rb"(?m)^\s*assetBundleName: ([a-zA-Z0-9_]+)")
SERIALIZED = {".prefab", ".asset", ".mat", ".controller", ".anim", ".unity", ".overridecontroller",
              ".spriteatlas", ".playable", ".rendertexture", ".shadervariants"}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def save(name, value):
    (HERE / name).write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def table(name, columns, rows):
    with (HERE / name).open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(columns)
        writer.writerows(rows)


def closure(graph, root):
    reached = set()
    scan = list(graph[root])
    while scan:
        key = scan.pop()
        if key in reached:
            continue
        reached.add(key)
        scan.extend(graph.get(key, set()) - reached)
    return reached


def shared(name):
    return name in COMMON or name.startswith("miniwow_shared_")


def collect_assets():
    ids, labels, resources = {}, {}, []
    for key in ("Assets", "LocalPackages", "Library/PackageCache"):
        for directory, folders, files in os.walk(CLIENT / key, followlinks=False):
            folders[:] = [x for x in folders if not (Path(directory) / x).is_symlink()
                          and not getattr(Path(directory) / x, "is_junction", lambda: False)()]
            for name in files:
                if not name.endswith(".meta"):
                    continue
                meta = Path(directory) / name
                if meta.is_symlink():
                    continue
                body = meta.read_bytes()
                match = GUID.search(body)
                if not match:
                    continue
                relative = meta.relative_to(CLIENT).as_posix()[:-5]
                ids.setdefault(match[1], relative)
                label = LABEL.search(body)
                if label and key == "Assets":
                    labels[relative] = label[1].decode()
                if relative.startswith("Assets/Data/") and Path(relative).suffix.lower() in SERIALIZED:
                    resources.append(relative)
    return ids, labels, resources


def static():
    ids, labels, resources = collect_assets()
    folder = "Assets/Data/Widgets/Relic"
    original = labels.get(folder, "")
    if original and original != RELIC:
        raise ValueError(original)
    labels[folder] = RELIC

    def group(path):
        while path:
            if path in labels:
                return labels[path]
            path = path.rpartition("/")[0]
        return ""

    graph = {owner: set() for owner in labels.values()}
    sources, missing, edges = [], [], []
    for resource in sorted(resources):
        path = CLIENT / resource
        if path.is_symlink() or not path.is_file():
            continue
        content = path.read_bytes()
        owner = group(resource)
        references = set(GUID.findall(content))
        focus = resource.startswith(folder + "/") or resource.endswith("/UIStatue.prefab")
        if focus:
            sources.append([resource, owner, len(references), digest(path)])
        for guid in sorted(references):
            if guid.startswith(b"0000000000000000"):
                continue
            target = ids.get(guid)
            if not target:
                if focus:
                    missing.append([resource, guid.decode()])
                continue
            target_owner = group(target)
            if owner and target_owner and owner != target_owner:
                graph[owner].add(target_owner)
            if focus or target_owner == RELIC or (shared(owner) and target_owner and not shared(target_owner)):
                edges.append((resource, owner, target, target_owner, guid.decode()))
    table("references.csv", ["source", "sourceGroup", "target", "targetGroup", "guid"], edges)
    table("source-hashes.csv", ["asset", "group", "uniqueGuids", "sha256"], sources)
    table("serialized-edges.csv", ["parent", "child"],
          [(k, child) for k, children in sorted(graph.items()) for child in sorted(children)])
    reports = []
    for root in (CLIENT / "Library", PROJECT / "tools"):
        for path in root.rglob("bundle-dependencies.csv"):
            if HERE in path.parents or path.is_symlink():
                continue
            with path.open(encoding="utf-8-sig") as stream:
                rows = list(csv.DictReader(stream))
            reports.append([path.relative_to(PROJECT).as_posix(), digest(path), len(rows),
                            any(x["bundle"] == RELIC for x in rows)])
    table("prior-reports.csv", ["path", "sha256", "rows", "includesRelic"], sorted(reports))
    raw = {}
    with (PROJECT / "tools/relic-system/dependencies.csv").open(encoding="utf-8-sig") as stream:
        for row in csv.DictReader(stream):
            raw[row["bundle"]] = set(filter(None, row["dependencies"].split("|")))
    summary = {
        "scope": "Serialized GUID edges for labelled Assets/Data sources; implicit engine/packaging edges require build.",
        "existingLabel": original, "projectedLabel": RELIC, "sourceCount": len(resources),
        "inspected": len(sources), "references": len(edges), "missingFocus": missing,
        "direct": sorted(graph[RELIC]), "indirect": sorted(closure(graph, RELIC) - graph[RELIC]),
        "serializedCycles": sorted(k for k in graph if k in closure(graph, k)),
        "commonToBusiness": {k: sorted(x for x in closure(graph, k) if not shared(x))
                             for k in graph if shared(k) and any(not shared(x) for x in closure(graph, k))},
        "originalInventory": {"packages": len(raw), "cycles": [k for k in raw if k in closure(raw, k)],
                              "unknown": sorted(set().union(*raw.values()) - set(raw))}}
    save("static.json", summary)
    print(json.dumps(summary, ensure_ascii=False)[:2200])


def build(path):
    path = Path(path).resolve(strict=True)
    if path.parent != RUNS or not path.name.startswith("bundle-check-"):
        raise ValueError(path)
    result = json.loads((path / "result.json").read_text(encoding="utf-8-sig"))
    inp = json.loads((path / "inputs.json").read_text(encoding="utf-8-sig"))
    with (path / "bundle-dependencies.csv").open(encoding="utf-8-sig") as stream:
        rows = {x["bundle"]: x for x in csv.DictReader(stream)}
    graph = {name: set(filter(None, row["direct"].split(" | "))) for name, row in rows.items()}
    errors = []
    if not result["ok"] or set(rows) != set(inp["map"]) or RELIC not in rows or len(rows) != result["count"]:
        errors.append("Unsuccessful or incomplete build")
    if inp["target"] != "Android" or inp["options"] != "ChunkBasedCompression":
        errors.append("Unexpected build target or options")
    members = [asset for bundle in inp["map"].values() for asset in bundle]
    if len(members) != len(set(members)) or len(members) != inp["files"]:
        errors.append("Invalid membership")
    required = {"Assets/Data/Widgets/Relic/UIRelic" + page + ".prefab" for page in ("Album", "Draw")}
    if required.difference(inp["map"][RELIC]) or required.difference(inp["links"]):
        errors.append("Missing feature prefab or dependency list")
    verified = []
    for name, row in sorted(rows.items()):
        reach = closure(graph, name)
        if name in reach or row["cycle"]:
            errors.append([name, "cycle"])
        if set(filter(None, row["indirect"].split(" | "))) != reach - graph[name]:
            errors.append([name, "indirect"])
        if shared(name) and any(not shared(x) for x in reach):
            errors.append([name, "common to business"])
        actual = (path / "bundles" / name).stat().st_size
        if actual != int(row["fileBytes"]) or sum(int(rows[x]["fileBytes"]) for x in reach | {name}) != int(row["closureBytes"]):
            errors.append([name, "bytes"])
        with (path / "bundles" / name).open("rb") as stream:
            sha = hashlib.sha256()
            for block in iter(lambda: stream.read(1024 * 1024), b""):
                sha.update(block)
        verified.append([name, actual, row["closureBytes"], result["hashes"][name], len(reach), sha.hexdigest()])
    table("verified-build.csv", ["bundle", "bytes", "closure", "manifestHash", "dependencies", "sha256"], verified)
    for name in ("bundle-dependencies.csv", "inputs.json", "result.json"):
        (HERE / name).write_bytes((path / name).read_bytes())
    audit = {"dir": str(path), "target": inp["target"], "errors": errors, "count": len(rows),
             "files": len(members), "relicFiles": len(inp["map"][RELIC]),
             "totalBytes": sum(row[1] for row in verified),
             "inputLabel": inp["labels"], "elapsed": result["seconds"], "relic": rows[RELIC],
             "shared": [row for key, row in rows.items() if shared(key)]}
    save("audit.json", audit)
    print(json.dumps(audit, ensure_ascii=False)[:1650])
    if errors:
        raise SystemExit(1)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--build")
    args = parser.parse_args()
    build(args.build) if args.build else static()
