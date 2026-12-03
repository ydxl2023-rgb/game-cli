"""Independently compare completed raw protection artifacts without touching Unity or registry."""
from pathlib import Path
import argparse
import json

ARCHIVE = "ebcf493b53daae801f8412944e06aa8e6b2eb882fa86150820f5398a1d22d965"
CANDIDATE = "6e26125ab9d715c23b837dd32166f778008f05ea65cd7459ee5e01e7fa27d829"


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--folders", nargs="+", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    checks = []
    failures = []
    for folder in args.folders:
        for path in sorted(folder.rglob("*native-after.json")):
            data = read(path)
            prefix = path.name[:-len("native-after.json")]
            scope = {"folder": str(path.parent.resolve()), "prefix": prefix,
                     "native": data.get("verified") is True and data.get("archiveSha256") == ARCHIVE}
            frozen = path.parent / (prefix + "frozen-after.json")
            if not frozen.exists():
                # Stopped marker-only authoring writes its numbered post-apply manifests.
                assert path.parent.name == "marker-authoring"
                frozen = path.parent / "2-after.json"
            state = read(frozen)
            scope["frozen"] = state["manifestSha256"] == CANDIDATE and state["files"] == 5290 and not state["changed"]
            backup = path.parent / (prefix + "backup-reference.json")
            if backup.exists():
                original = read(backup)
                restored = read(path.parent / (prefix + "restored-logical.json"))
                scope["typedFingerprint"] = restored == json.loads(original["fingerprint"])
                cache_path = path.parent / (prefix + "native-cache-comparison.json")
                if not cache_path.exists() and not prefix:
                    cache_path = path.parent / "natural-native-cache-comparison.json"
                cached = read(cache_path)
                scope["nativeCacheBeforeFixture"] = cached["passed"] and cached["archiveSha256"] == ARCHIVE
                stop_path = path.parent / (prefix + "stopped.json")
                if stop_path.exists():
                    stopped = read(stop_path)
                else:
                    events = [json.loads(line) for line in (path.parent / "unity.jsonl").read_text(encoding="utf-8").splitlines()]
                    event = next(row for row in reversed(events) if row["arguments"][:2] == ["run", "status"])
                    assert event["exit"] == 0
                    stopped = json.loads(event["stdout"])["data"]
                    scope["stopEvidence"] = "last successful run/status response in original unity.jsonl"
                scope["bothPlayFlagsFalse"] = not stopped["isPlaying"] and not stopped["isPlayingOrWillChangePlaymode"]
            else:
                scope["typedFixture"] = "not-applicable: stopped marker-only authoring"
            checks.append(scope)
            if any(value is False for value in scope.values()):
                failures.append(scope)
    assert checks, "No completed restoration artifacts supplied."
    result = {"passed": not failures, "completedProtectionCases": len(checks),
              "archiveSha256": ARCHIVE, "candidateSha256": CANDIDATE,
              "checks": checks, "failures": failures,
              "scope": "Current actual GameCLI/Miniwow user restored exactly in supplied completed cases. Historical49841 recovery is not established."}
    args.output.write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(json.dumps({"passed": result["passed"], "completedProtectionCases": len(checks), "failures": len(failures)}))


if __name__ == "__main__":
    main()
