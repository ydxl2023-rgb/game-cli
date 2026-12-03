"""Read-only final integrity for an explicitly selected frozen review candidate."""
from pathlib import Path
import argparse
import datetime
import hashlib
import importlib.util
import json
import subprocess
import urllib.request


ROOT = Path(__file__).resolve().parents[3]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--start-evidence", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)
    events = []

    def cli(*arguments):
        result = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project", str(ROOT / "client"),
                                 "--format", "json", *arguments], capture_output=True, text=True, encoding="utf-8", timeout=30)
        events.append({"arguments": arguments, "exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr})
        (args.output / "unity.jsonl").write_text("".join(json.dumps(row)+"\n" for row in events), encoding="utf-8")
        assert result.returncode == 0, events[-1]
        response = json.loads(result.stdout)
        assert response["ok"], response
        return response["data"]

    manifest_sha = hashlib.sha256(args.manifest.read_bytes()).hexdigest()
    assert manifest_sha == args.manifest_sha
    manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
    start = json.loads(args.start_evidence.read_text(encoding="utf-8"))
    assert start["manifestSha256"] == manifest_sha and start["changed"] == []
    with urllib.request.urlopen("http://localhost:18091/api/studio/projects/p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3/unity-binding") as response:
        binding = json.load(response)
    identity = json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
    assert binding["status"] == "verified" and binding["projectId"] == identity["projectId"]
    assert binding["unityProjectId"] == identity["unityProjectId"] and Path(binding["path"]).resolve() == (ROOT / "client").resolve()
    status = cli("run", "status")
    assert not status["isPlaying"] and not status["isPlayingOrWillChangePlaymode"], status
    console = cli("console", "--type", "error", "--count", "100")
    protection_path = ROOT / "client/Library/GameCLI/ChapterTwo/active-protection.json"
    protection = json.loads(protection_path.read_text(encoding="utf-8"))
    assert protection["sha256"] == "f815e600d6a4e48ba3f1c9c80545ccc74913c35ee588cbfe0e68ccf25f85da5c"
    spec = importlib.util.spec_from_file_location("current_protection", ROOT / "tools/chapter-one-closeout/protect.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    native = module.verify(protection)
    changed = [row["path"] for row in manifest["files"] if not (ROOT / row["path"]).is_file()
               or hashlib.sha256((ROOT / row["path"]).read_bytes()).hexdigest() != row["sha256"]]
    backup_present = (ROOT / "client/Library/MW024-player-backup.json").exists()
    value = {"atUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
             "passed": not changed and not backup_present and console["totalCount"] == 0 and native["verified"],
             "binding": binding, "identity": identity, "candidateManifestSha256AtStart": start["manifestSha256"],
             "manifest": str(args.manifest.resolve()), "startEvidence": str(args.start_evidence.resolve()),
             "candidateManifestSha256AtEnd": manifest_sha, "files": len(manifest["files"]), "changed": changed,
             "currentUserProtection": str(protection_path), "native": native,
             "activeBackupPresent": backup_present, "stopped": status, "console": console,
             "productModifiedByAcceptance": False, "databaseUpdated": False, "committedPushedPublished": False}
    (args.output / "final-integrity.json").write_text(json.dumps(value, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
    assert value["passed"], value
    print(json.dumps({"passed": value["passed"], "files": value["files"], "changed": changed,
                      "native": native, "activeBackupPresent": backup_present}))


if __name__ == "__main__":
    main()
