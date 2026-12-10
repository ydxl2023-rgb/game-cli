"""Compile existing native review tools and the external hospital observer into Library only.

No Unity command, product source edit, asset import or runtime test is performed.
References are the supplied installed compiler invocation, rehashed for this candidate.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def frozen(path):
    if path is None:
        return None
    value = json.loads(path.read_text(encoding="utf-8-sig"))
    changed = [row["path"] for row in value["files"] if not (ROOT / row["path"]).is_file()
        or digest(ROOT / row["path"]) != row["sha256"]]
    assert not changed, changed
    return {"path": str(path), "sha256": digest(path), "fileCount": len(value["files"]), "changed": changed}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--prior", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--manifest", type=Path)
    args = parser.parse_args()
    destination = args.output.resolve()
    assert destination.is_relative_to((ROOT / "client/Library").resolve())
    before = frozen(args.manifest)
    prior = json.loads(args.prior.read_text(encoding="utf-8-sig"))["command"]
    command = [value for value in prior if not value.startswith("/out:") and not value.lower().endswith(".cs")]
    # Inn-specific scenarios are not hospital dependencies. The old hospital fixture
    # encoded a superseded primary-only API and is never invoked by this reviewer.
    excluded = {"EquipmentPurchaseHospitalFixture.cs", "EquipmentPurchaseBoundaryFixture.cs",
        "EquipmentPurchaseOrderBoundary.cs"}
    sources = [Path(value) for value in prior if value.lower().endswith(".cs")
        and "inn-system" not in value and Path(value).name not in excluded]
    sources.extend(HERE / name for name in ["HospitalReviewObserver.cs", "HospitalQuoteReview.cs",
        "HospitalRulesReview.cs", "HospitalPointerReview.cs", "HospitalSpriteReview.cs"])
    args.output.mkdir(parents=True, exist_ok=False)
    archive = destination / "source-at-compile"
    archive.mkdir()
    adaptations = {
        "DungeonTaxResourceBoundary.cs": [("            \"assets/data/widgets/battleentry/uibattleentry.prefab\"",
            "            \"assets/data/widgets/battleentry/uibattleentry.prefab\",\n"
            "            \"assets/data/widgets/common/icons/common_bg_23.png\"")],
        "ChapterReviewObserver.cs": [("HomeVillageRuntime.ReportProgress(home.village)",
            "VillageTaskObservations.ReportProgress(home.village)")],
        "EquipmentReviewObserver.cs": [("FindObjectsOfType<HomeSafeArea>()",
            "FindObjectsOfType<ViewportSafeArea>()")],
        "PartyReviewObserver.cs": [("        var field = owner.GetType().GetField(name, fields);\n        if (field == null)",
            "        var field = owner.GetType().GetField(name, fields);\n"
            "        if (field == null && owner is BattlePassageView)\n"
            "        {\n"
            "            foreach (string childName in new[] { \"gathering\", \"fightHud\", \"outcomeView\" })\n"
            "            {\n"
            "                var child = owner.GetType().GetField(childName, fields).GetValue(owner);\n"
            "                var moved = child.GetType().GetField(name, fields);\n"
            "                if (moved == null)\n"
            "                    continue;\n"
            "                owner = child;\n"
            "                field = moved;\n"
            "                break;\n"
            "            }\n"
            "        }\n"
            "        if (field == null && owner is BattleLaneView)\n"
            "        {\n"
            "            var child = owner.GetType().GetField(\"effects\", fields).GetValue(owner);\n"
            "            field = child.GetType().GetField(name, fields);\n"
            "            owner = child;\n"
            "        }\n"
            "        if (field == null)")]
    }
    compiled_sources = []
    for source in sources:
        raw = source.read_bytes()
        text = raw.decode("utf-8-sig").replace("\r\n", "\n")
        for previous, current in adaptations.get(source.name, []):
            assert text.count(previous) == 1, (source.name, previous)
            text = text.replace(previous, current)
        (archive / ("original-" + source.name)).write_bytes(raw)
        compiled = archive / source.name
        compiled.write_text(text, encoding="utf-8")
        compiled_sources.append(compiled)
    target = destination / "HospitalIndependentReview.dll"
    command.extend(["/out:" + str(target), *[str(source) for source in compiled_sources]])
    process = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
    result = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "command": command,
        "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
        "candidateBefore": before, "candidateAfter": frozen(args.manifest),
        "previewOnly": before is None, "unityOperated": False, "runtimeAcceptancePassed": False,
        "sources": [{"path": str(source), "sha256": digest(source)} for source in sources],
        "historicalObserverNameAdaptationsInLibraryOnly": adaptations,
        "compiledSources": [{"path": str(source), "sha256": digest(source)} for source in compiled_sources],
        "references": [{"path": value[len("/reference:"):], "sha256": digest(ROOT / value[len("/reference:"):])}
            for value in command if value.startswith("/reference:")]}
    if target.exists():
        result["observerSha256"] = digest(target)
    (destination / "compile.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({name: result[name] for name in ["exit", "stdout", "stderr", "previewOnly", "unityOperated"]}))
    raise SystemExit(process.returncode)


if __name__ == "__main__":
    main()
