"""Read-only check of Oathx reports, generated asset index and importer labels."""
from pathlib import Path
import argparse
import csv
import hashlib
import json
import re
import yaml
from scan import predict

here = Path(__file__).resolve().parent
project = here.parents[4] / "client"
setup = Path("Assets/Editor/MiniwowAndroidBuildSetup.cs")


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as fp:
        return list(csv.DictReader(fp))


def check_csv(path):
    rows = read_csv(path)
    report = {r["bundle"]: r for r in rows}
    assert report and len(report) == len(rows)
    direct = {k: set(row["direct"].split(" | ")) - {""} for k, row in report.items()}
    for k, row in report.items():
        pending = list(direct[k])
        seen = set()
        while pending:
            node = pending.pop()
            if node not in seen:
                seen.add(node)
                pending.extend(direct[node])
        assert bool(row["cycle"]) == (k in seen), k
        seen.discard(k)
        assert sum(int(report[d]["fileBytes"]) for d in seen | {k}) == int(row["closureBytes"]), k
        assert seen - direct[k] == set(row["indirect"].split(" | ")) - {""}, k
        row["closure"] = seen
    return report


def inspect_labels(client, out):
    source = here / setup.name
    assert (client/setup).read_text(encoding="utf8") == source.read_text(encoding="utf8")
    labels = predict(project/"Assets/Data", source.read_text(encoding="utf8"))
    pattern = re.compile(rb"^  assetBundleName: *(\w*) *$", re.M)
    audit = []
    additions = []
    for path, expected in sorted(labels.items()):
        asset = "Assets/Data/" + path
        name = asset + ".meta"
        base, updated = project/name, client/name
        a = base.read_bytes().replace(b"\r\n", b"\n")
        b = updated.read_bytes().replace(b"\r\n", b"\n")
        old = pattern.findall(a)
        assert len(old) == 1, name
        assert pattern.findall(b) == [expected.encode()], name
        if pattern.sub(b"", a) != pattern.sub(b"", b):
            assert path in {"Widgets/Task/Images/" + file + ".png"
                            for file in ["ef_tex_glow_04", "ef_tex_aperture_05", "e_ui_shouzhi_1"]}, name
            first, last = yaml.safe_load(a), yaml.safe_load(b)
            original = first["TextureImporter"]["platformSettings"]
            updated_settings = last["TextureImporter"]["platformSettings"]
            assert [x["buildTarget"] for x in original] == ["DefaultTexturePlatform", "Standalone", "Android"]
            assert original == updated_settings[:3] and original[0]["overridden"] == 0
            assert updated_settings[3:] == [dict(original[0], buildTarget=t) for t in ["iPhone", "WebGL"]]
            assert sha(project/asset) == sha(client/asset)
            additions.append(dict(path=name, pngSha256=sha(project/asset), defaults=original[0],
                                  appended=updated_settings[3:], existingTargetsUnchanged=True))
            last["TextureImporter"]["platformSettings"] = original
            last["TextureImporter"]["assetBundleName"] = first["TextureImporter"]["assetBundleName"]
            assert first == last, name
        guid = re.search(rb"^guid: (\w+)", b, re.M)[1].decode()
        audit.append([name, guid, old[0].decode(), expected, sha(base), sha(updated)])
    (out/"platforms.json").write_text(json.dumps(additions, indent=2), encoding="utf8")
    with (out/"labels.csv").open("x", encoding="utf8", newline="") as fp:
        w = csv.writer(fp)
        w.writerow(["path", "guid", "old", "new", "sourceSha256", "candidateSha256"])
        w.writerows(audit)
    return {("assets/data/" + path).lower(): name for path, name in labels.items()}


def verify_sheet(client, current, labels, out):
    sheet = client/"Assets/Resources/xbundlesheet.bytes"
    entries = [e for e in json.loads(sheet.read_bytes())["entrys"] if e["name"].startswith("miniwow_")]
    assert len(entries) == len(current) and {e["name"] for e in entries} == set(current)
    files = {}
    with (out/"files.csv").open("x", encoding="utf8", newline="") as fp:
        w = csv.writer(fp)
        w.writerow(["path", "bundle", "sourceFileBytes"])
        for entry in entries:
            k = entry["name"]
            assert set(entry["dependencies"] or []) == current[k]["closure"], k
            bundle = client/"Assets/StreamingAssets"/k
            assert bundle.stat().st_size == entry["size"] == int(current[k]["fileBytes"]), k
            for f in entry["files"]:
                path = f["file"].lower()
                assert path not in files, path
                scope = path
                while scope and scope not in labels:
                    scope = scope.rpartition("/")[0]
                assert labels.get(scope) == k, (path, k)
                assert (project/path).stat().st_size == f["size"], path
                files[path] = k
                w.writerow([path, k, f["size"]])
    pages = {row["path"].lower() for row in read_csv(here.parents[2]/"audit22/ui/pages.csv")}
    assert pages <= set(files), pages - set(files)
    expected = {p.relative_to(project).as_posix().lower() for p in (project/"Assets/Data").rglob("*")
                if p.is_file() and p.suffix != ".meta" and not p.name.startswith(".")}
    assert expected == set(files), sorted(expected ^ set(files))[:10]
    return dict(sheetSha256=sha(sheet), paths=len(files), auditedPages=len(pages))


def summarize(graph):
    return dict(bundles=len(graph), cycles=sum(bool(r["cycle"]) for r in graph.values()),
                fileBytes=sum(int(r["fileBytes"]) for r in graph.values()),
                loginDependencies=len(graph["miniwow_ui_login"]["closure"]),
                loginClosureBytes=int(graph["miniwow_ui_login"]["closureBytes"]))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("original", type=Path)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("client", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.mkdir(exist_ok=False)
    before, after = check_csv(args.original), check_csv(args.candidate)
    assert not any(r["cycle"] for r in after.values())
    shared = {k for k in after if k.startswith("miniwow_shared_")} | {"miniwow_ui_common"}
    for k in shared | {"miniwow_ui_login"}:
        assert after[k]["closure"] <= shared, k
    with (args.output/"comparison.csv").open("x", encoding="utf8", newline="") as fp:
        w = csv.writer(fp)
        fields = ["fileBytes", "closureBytes", "direct", "indirect", "cycle"]
        w.writerow(["bundle"] + [version + "_" + f for version in ("before", "after") for f in fields])
        for k in sorted(set(before) | set(after)):
            w.writerow([k] + [g.get(k, {}).get(f, "") for g in (before, after) for f in fields])
    labels = inspect_labels(args.client, args.output)
    info = verify_sheet(args.client, after, labels, args.output)
    info.update(originalSha256=sha(args.original), candidateSha256=sha(args.candidate),
                before=summarize(before), after=summarize(after), shared=sorted(shared))
    result = json.dumps(info, indent=2)
    (args.output/"result.json").write_text(result, encoding="utf8")
    print(result)
