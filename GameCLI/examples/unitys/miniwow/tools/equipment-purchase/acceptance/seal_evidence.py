"""Read-only final status/candidate/native guard and retained-evidence index for R."""
import datetime
import hashlib
import json
from pathlib import Path
import subprocess
from run_current_chain import module, ROOT, HERE


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        while block := stream.read(1024 * 1024):
            digest.update(block)
    return digest.hexdigest()


def row(path):
    return {"path": path.relative_to(ROOT).as_posix(), "bytes": path.stat().st_size, "sha256": sha(path)}


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def capture_final():
    protection = ROOT / "client/Library/GameCLI/EquipmentPurchase/20261207-current-user-protected"
    target = read(protection / "full-native-namespace-stopped.json")
    native = module.namespace()
    assert native == target
    command = [str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project", str(ROOT / "client"),
        "--format", "json", "run", "status"]
    process = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", timeout=60)
    status = json.loads(process.stdout)
    assert process.returncode == 0 and status["ok"]
    assert not any(status["data"][key] for key in ("isPlaying", "isPaused", "isPlayingOrWillChangePlaymode"))
    manifest = ROOT / "client/Library/GameCLI/EquipmentPurchase/candidate04/manifest.json"
    candidate = module.check_manifest(manifest)
    assert candidate["fileCount"] == 6373 and not candidate["changed"]
    assert candidate["sha256"] == "bc8b2ebaa92f93acd8c2ca9764b6892fb23bd4a928d7924449dda7a7ae458d9c"
    original = read(protection / "protection.json")
    archives = [Path(original[key]) for key in ("archive", "mirror")]
    assert all(sha(path) == original["sha256"] for path in archives)
    assert not (ROOT / "client/Library/MW024-player-backup.json").exists()
    assert module.namespace() == target
    (HERE / "FINAL-NATIVE-NAMESPACE.json").write_text(json.dumps(native, ensure_ascii=False, indent=2), encoding="utf-8")
    result = {"capturedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "independentReadOnlyFinalCheck": True, "unityCLICommand": command,
        "unityCLIRawStdout": process.stdout, "unityCLIStderr": process.stderr,
        "candidate": candidate, "latestUserNamespaceEntries": len(native), "exactNativeNamespaceEqual": True,
        "typedSource": row(protection / "typed-after-normal-return.json"),
        "namespaceReference": row(protection / "full-native-namespace-stopped.json"),
        "dualProtectedArchives": [{"path": str(path), "sha256": sha(path)} for path in archives],
        "activeBackup": False, "stopped": True, "businessIntentReplayed": False}
    (HERE / "FINAL-STATE.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    return result


def index(accepted):
    final = read(HERE / "FINAL-STATE.json")
    base = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
    runs = []
    for run in sorted(base.glob("20261207-*equipment-purchase*")):
        files = [path for path in sorted(run.iterdir()) if path.is_file() and not path.name.startswith("runner-")]
        candidate = read(run / "candidate-before.json")
        restoration = read(run / "restoration-summary.json") if (run / "restoration-summary.json").exists() else None
        assert restoration and restoration["exactNamespaceRestored"] and not restoration["activeBackup"]
        assert read(run / "full-native-namespace-restored.json") == read(HERE / "FINAL-NATIVE-NAMESPACE.json")
        runs.append({"run": run.relative_to(ROOT).as_posix(), "candidate": candidate,
            "hasRetainedFailure": (run / "failure.json").exists(), "restoration": restoration,
            "scopeResults": {path.name: read(path) for path in files if
                ("result" in path.name or "audit" in path.name) and path.suffix == ".json"},
            "evidence": [row(path) for path in files],
            "frozenRunnerSources": [row(path) for path in sorted((run / "purchase-runner-source-at-start").glob("*"))
                if path.is_file()]})
    reports = [path for directory in (HERE / "legacy-review", HERE / "media-review")
        for path in sorted(directory.rglob("*")) if path.is_file() and path.suffix.lower() in
        (".md", ".json", ".txt", ".jpg", ".png")]
    result = {"sealedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "overallAccepted": accepted, "acceptanceScope": "original equipment purchase flow and explicitly bounded current-candidate regressions",
        "allProductFreshSixChaptersOnEquipment04Claimed": False, "taskDatabaseChangedByR": False,
        "candidate": final["candidate"], "finalIndependentState": final,
        "currentChainPosition": {"testChain": "chapter5 entrance tracked60437", "userSourceRestored": "originalchapter4-4"},
        "historicalSixChapterEvidence": "tools/dungeon-tax-batch/acceptance/REPORT.md retained; not rerun on equipment04",
        "legacyReuse": read(HERE / "legacy-review/INDEX.json"),
        "mediaReviewIndex": row(HERE / "media-review/INDEX.json"),
        "productEvidenceAtSeal": [row(path) for path in sorted((ROOT / "tools/equipment-purchase").glob("*"))
            if path.is_file() and path.suffix.lower() in (".json", ".md") and path.name != "DELIVERY.md"],
        "implementationVerificationEvidence": [row(ROOT / "client/Library/GameCLI/EquipmentPurchase" / name)
            for name in ("code-candidate04.json", "architecture-candidate04.json", "compile-candidate04.json",
                "console-candidate04-before-review.json", "candidate04/diff-from-03.json",
                "candidate03/diff-from-02.json", "candidate02/diff-from-01.json")
            if (ROOT / "client/Library/GameCLI/EquipmentPurchase" / name).exists()],
        "independentTools": [row(path) for path in sorted(HERE.iterdir()) if path.is_file()
            and path.suffix.lower() in (".cs", ".py", ".md", ".json") and path.name != "RUN-INDEX.json"],
        "independentSubreviews": [row(path) for path in reports], "runs": runs,
        "limitations": ["No new fresh six-chapter run; historical exact reuse only",
            "No fabricated server combat power; actual attack/health/armor shown",
            "Services retain existing Traveling/Healing granularity; no full hospital AI delivery",
            "Viewport safe margins are declared simulation, not physical device safeArea",
            "123534 has no per-size CanvasScaler capture;124957 capture proves its own current instant only",
            "Visual child toggle only; whole Shape disabled renderer/FX behavior is not claimed",
            "Detached invalid settlement candidates are not live mid-walk wallet/shelf mutation",
            "No full Inspector visual audit, Player build or remote server algorithm"]}
    (HERE / "RUN-INDEX.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"overallAccepted": accepted, "runs": len(runs), "candidate": final["candidate"],
        "stopped": final["stopped"], "exactNativeNamespaceEqual": final["exactNativeNamespaceEqual"],
        "activeBackup": final["activeBackup"]}, ensure_ascii=False))


if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser()
    parser.add_argument("--capture-final", action="store_true")
    parser.add_argument("--accepted", action="store_true")
    args = parser.parse_args()
    if args.capture_final:
        capture_final()
    index(args.accepted)
