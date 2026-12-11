"""Reuse the established native observer compiler; write only a new ignored Library directory.

No Unity command, Editor import, runtime call, product source or archive mutation.
The prior record supplies compiler/reference arguments; all references and source
copies are rehashed. Historical percentage-only rule tests are excluded.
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
    manifest = json.loads(path.read_text(encoding="utf-8-sig"))
    changed = [row["path"] for row in manifest["files"] if not (ROOT / row["path"]).is_file()
        or digest(ROOT / row["path"]) != row["sha256"]]
    assert not changed, changed
    return {"path": str(path.resolve()), "sha256": digest(path), "files": len(manifest["files"]), "changed": changed}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--prior", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--manifest", type=Path)
    parser.add_argument("--purpose", choices=["development-observation", "independent-acceptance"],
        default="independent-acceptance")
    args = parser.parse_args()
    destination = args.output.resolve()
    assert destination.is_relative_to((ROOT / "client/Library").resolve())
    before = frozen(args.manifest)
    prior = json.loads(args.prior.read_text(encoding="utf-8-sig"))["command"]
    command = [value for value in prior if not value.startswith("/out:") and not value.lower().endswith(".cs")]
    prior_sources = [Path(value) for value in prior if value.lower().endswith(".cs")
        and Path(value).name != "HospitalRulesReview.cs"]
    sources = prior_sources + [HERE / "ExploreReviewObserver.cs", HERE / "ExploreRulesReview.cs"]
    destination.mkdir(parents=True, exist_ok=False)
    archive = destination / "source-at-compile"
    archive.mkdir()
    adaptations = []
    compiled = []
    for source in sources:
        raw = source.read_bytes()
        value = raw.decode("utf-8-sig").replace("\r\n", "\n")
        replacements = []
        if source.name == "HospitalReviewObserver.cs":
            replacements = [
                ('observed["healthUnit"] = "integer-percent";',
                    'observed["healthUnit"] = visit.recoveredHealthUnit == HospitalRecoveryUnit.LegacyPercent '
                    '? "legacy-percentage-points" : "original-attribute-integer-hp";', 1),
                ('healthUnit = "integer-percent",',
                    'healthUnit = visit.recoveredHealthUnit == HospitalRecoveryUnit.LegacyPercent '
                    '? "legacy-percentage-points" : "original-attribute-integer-hp",', 1),
                ('observed["healthCapacity"] = 100;',
                    'observed["healthCapacity"] = visit.recoveredHealthUnit == HospitalRecoveryUnit.LegacyPercent '
                    '? 100 : HeroEntity.ReadMaxHealth(saved, visit.heroId);', 1),
                ('healthCapacity = 100',
                    'healthCapacity = visit.recoveredHealthUnit == HospitalRecoveryUnit.LegacyPercent '
                    '? 100 : HeroEntity.ReadMaxHealth(saved, visit.heroId)', 1),
                ('            world = World(),',
                    '            world = World(),\n'
                    '            explorationReview = JObject.Parse(ExploreReviewObserver.ExploreState(saved)),', 1)]
        if source.name == "GrowthReviewObserver.cs":
            replacements = [('            saved.healthPercent,',
                '            saved.healthPercent,\n            saved.healthPoints,', 1)]
        if source.name == "EquipmentPurchaseReviewObserver.cs":
            replacements = [('            economy = new\n',
                '            completeVillage = JObject.FromObject(saved),\n'
                '            utcTicks = DateTime.UtcNow.Ticks,\n            economy = new\n', 1)]
        for old, new, expected in replacements:
            assert value.count(old) == expected, (source.name, old, value.count(old), expected)
            value = value.replace(old, new)
            adaptations.append({"source": str(source), "old": old, "new": new, "matches": expected})
        (archive / ("original-" + source.name)).write_bytes(raw)
        target = archive / source.name
        target.write_text(value, encoding="utf-8")
        compiled.append(target)
    target = destination / "ExploreIndependentReview.dll"
    command.extend(["/out:" + str(target), *[str(path) for path in compiled]])
    references = [{"path": str((ROOT / value[len("/reference:"):]).resolve()),
        "sha256": digest(ROOT / value[len("/reference:"):])} for value in command
        if value.startswith("/reference:")]
    process = subprocess.run(command, cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace")
    result = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "purpose": args.purpose,
        "command": command, "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
        "candidateBefore": before, "candidateAfter": frozen(args.manifest), "references": references,
        "sources": [{"path": str(source.resolve()), "sha256": digest(source)} for source in sources],
        "compiledSources": [{"path": str(path), "sha256": digest(path)} for path in compiled],
        "libraryOnlyObserverAdaptations": adaptations, "unityCalled": False,
        "productOrUserArchiveWrites": False, "runtimeAcceptancePassed": False}
    if target.is_file():
        result["dllSha256"] = digest(target)
    (destination / "compile.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
        "dll": str(target), "runtimeAcceptancePassed": False, "unityCalled": False}, ensure_ascii=False))
    raise SystemExit(process.returncode)


if __name__ == "__main__":
    main()
