"""R final read-only guards and hash index; raw user namespaces remain in Library."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
LIBRARY = ROOT / "client/Library/GameCLI/RecruitStarterFix"
sys.path.insert(0, str(ROOT / "tools/equipment-purchase/acceptance"))
from run_current_chain import module


def sha(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        while block := stream.read(1024 * 1024):
            result.update(block)
    return result.hexdigest()


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def entry(path):
    return {"path": path.relative_to(ROOT).as_posix(), "bytes": path.stat().st_size, "sha256": sha(path)}


def final_state():
    protected = LIBRARY / "20261207-135844-recruit-current-user-protected"
    reference = read(protected / "full-native-namespace-stopped.json")
    current = module.namespace()
    assert current == reference, "Current user values changed; preserve newest source instead of restoring old data."
    command = [str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project", str(ROOT / "client"),
        "--format", "json", "run", "status"]
    process = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", timeout=60)
    value = json.loads(process.stdout)
    assert process.returncode == 0 and value["ok"]
    assert not any(value["data"][key] for key in ("isPlaying", "isPaused", "isPlayingOrWillChangePlaymode"))
    manifest = LIBRARY / "candidate01/manifest.json"
    candidate = module.check_manifest(manifest)
    assert candidate["sha256"] == "2ee0bdac9b8227e07c1e21219cf4eca28e311955f645ba1e7de29202d6c28e4f"
    assert candidate["fileCount"] == 6373 and not candidate["changed"]
    backup = read(protected / "protection.json")
    archives = [Path(backup[key]) for key in ("archive", "mirror")]
    assert all(sha(path) == backup["sha256"] for path in archives)
    assert not (ROOT / "client/Library/MW024-player-backup.json").exists()
    assert module.namespace() == reference
    raw_path = LIBRARY / "acceptance/final-native-namespace.json"
    raw_path.write_text(json.dumps(current, ensure_ascii=False, indent=2), encoding="utf-8")
    result = {"capturedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "independentReadOnlyFinalCheck": True, "candidate": candidate,
        "unityCLICommand": command, "unityCLIRawStdout": process.stdout, "unityCLIStderr": process.stderr,
        "stopped": True, "exactNativeNamespaceEqual": True, "nativeValues": len(current), "activeBackup": False,
        "userOriginalStillFiveHeroesFiveWhistles": True,
        "protectedSourceNamespace": entry(protected / "full-native-namespace-stopped.json"),
        "latestNativeRead": entry(raw_path), "dualArchives": [{"path": str(path), "sha256": sha(path)} for path in archives]}
    (HERE / "FINAL-STATE.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    return result


def build(accepted):
    final = read(HERE / "FINAL-STATE.json")
    if accepted:
        assert (HERE / "media-review/REPORT.md").is_file() and (HERE / "media-review/INDEX.json").is_file()
        assert read(ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-142515-party-recruit-starter-current-old-save/independent-whole-village-ledger-audit.json")["assertionsPassed"]
    runs = []
    for path in sorted((ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance").glob("20261207-*-party-recruit-starter-current-old-save")):
        restoration = read(path / "restoration-summary.json")
        assert restoration["exactNamespaceRestored"] and not restoration["activeBackup"]
        assert read(path / "full-native-namespace-restored.json") == read(LIBRARY / "acceptance/final-native-namespace.json")
        files = [source for source in sorted(path.iterdir()) if source.is_file() and not source.name.startswith("runner-")]
        runs.append({"run": path.relative_to(ROOT).as_posix(), "hasFailure": (path / "failure.json").exists(),
            "candidateBefore": read(path / "candidate-before.json"), "candidateAfter": read(path / "candidate-after.json"),
            "restoration": restoration, "evidence": [entry(source) for source in files],
            "runnerSources": [entry(source) for source in sorted((path / "starter-runner-sources-at-start").glob("*")) if source.is_file()]})
    verify = [LIBRARY / name for name in ("code-final.json", "architecture-final.json", "compile-author.json",
        "console-before-review.json", "setup-plan-native.json", "setup-apply-native.json")]
    product = [source for source in sorted((ROOT / "tools/recruit-starter-fix").glob("*"))
        if source.is_file() and source.suffix in (".json", ".md") and source.name != "DELIVERY.md"]
    reports = [source for source in sorted((HERE / "media-review").rglob("*")) if source.is_file()]
    result = {"sealedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "overallAccepted": accepted,
        "scope": "approved local starter-six pool repair, old count>=3 missing127, original probability/zero-marker UI, pending restart, original repeat fragments",
        "candidate": final["candidate"], "finalIndependentState": final,
        "realRoute": {"source": "current protected chapter5-2 user copy", "ownedHeroCounts": [5, 6, 6],
            "whistles": [5, 4, 3], "regularCounts": [3, 4, 5], "results": [127, 127],
            "fragments": [0, 10], "originalUserRestored": "five heroes/five whistles; next legitimate one-whistle draw yields127",
            "task60540": "unchanged Active2/6", "deploymentCount": 5},
        "inputProvenance": read(HERE / "INPUT-PROVENANCE.json"),
        "runs": runs, "implementationEvidence": [entry(source) for source in verify],
        "productReportsAtSeal": [entry(source) for source in product],
        "independentToolsAndReports": [entry(source) for source in sorted(HERE.iterdir())
            if source.is_file() and source.name != "RUN-INDEX.json"],
        "mediaReview": [entry(source) for source in reports],
        "limitations": ["No original server algorithm or fixed order of143/127 is claimed",
            "First139 and both next orders verified on detached actual transactions; not a new natural six-chapter run",
            "Actual UI runtime covers missing127 and complete pool; initial139/two-missing probabilities have detached API and shared binding/source review",
            "Old rule1/empty-receipt pending has detached JSON/rejection and unchanged production acknowledgement review; actual restart case is new rule2 result",
            "No new all-size matrix or whole Inspector visual audit; three source text geometry/fonts remain exact and current real1080x1920 was observed",
            "Existing127InitialGold500000 source/config unchanged; this repair adds no new wallet rule or purchased resources",
            "No task database, Git commit/push or release actions"],
        "toolFailures": "Retained failed141844 entry attempt, domain-token transitions, preparation compile reference limitation and M TOOL-FAILURES.json; none count as product passes",
        "rawUserNamespaceKeptOutsideTools": True}
    (HERE / "RUN-INDEX.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"overallAccepted": accepted, "runs": len(runs), "candidate": final["candidate"],
        "stopped": final["stopped"], "nativeValues": final["nativeValues"], "exactNativeNamespaceEqual": True,
        "activeBackup": False}, ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--capture-final", action="store_true")
    parser.add_argument("--accepted", action="store_true")
    args = parser.parse_args()
    if args.capture_final:
        final_state()
    build(args.accepted)
