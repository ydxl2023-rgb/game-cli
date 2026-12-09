"""Read-only final candidate, native-user, binding and stopped-Editor checks."""
from pathlib import Path
import datetime
import hashlib
import importlib.util
import json
import subprocess
import urllib.request

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


def main():
    events = []

    def cli(*arguments):
        result = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project", str(ROOT / "client"),
                                 "--format", "json", *arguments], capture_output=True, text=True, encoding="utf-8", timeout=30)
        events.append({"arguments": arguments, "exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr})
        (HERE / "final-integrity-unity.jsonl").write_text("".join(json.dumps(row)+"\n" for row in events), encoding="utf-8")
        response = json.loads(result.stdout)
        assert response["ok"], response
        return response["data"]

    status = cli("run", "status")
    assert not status["isPlaying"] and not status["isPlayingOrWillChangePlaymode"], status
    console = cli("console", "--type", "error", "--count", "100")
    with urllib.request.urlopen("http://localhost:18091/api/studio/projects/p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3/unity-binding") as response:
        binding = json.load(response)
    identity = json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
    assert binding["status"] == "verified" and binding["projectId"] == identity["projectId"]
    assert binding["unityProjectId"] == identity["unityProjectId"] and Path(binding["path"]).resolve() == (ROOT / "client").resolve()
    protection = json.loads((ROOT / "client/Library/GameCLI/ChapterTwo/active-protection.json").read_text(encoding="utf-8"))
    spec = importlib.util.spec_from_file_location("current_protection", ROOT / "tools/chapter-one-closeout/protect.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    native = module.verify(protection)
    manifest_path = ROOT / "tools/chapter-two/candidate-review-01.json"
    manifest_sha = hashlib.sha256(manifest_path.read_bytes()).hexdigest()
    assert manifest_sha == "573d8a56c9cda9befa433f4dc7d1c49f4ca88e856816e29820eb306ba94097bd"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    start_record = json.loads((HERE / "legacy-02/frozen-before.json").read_text(encoding="utf-8"))
    assert start_record["manifestSha256"] == manifest_sha and start_record["changed"] == []
    changed = [row["path"] for row in manifest["files"] if not (ROOT / row["path"]).is_file()
               or hashlib.sha256((ROOT / row["path"]).read_bytes()).hexdigest() != row["sha256"]]
    backup_present = (ROOT / "client/Library/MW024-player-backup.json").exists()
    value = {"atUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
             "passed": not changed and not backup_present and console["totalCount"] == 0 and native["verified"],
             "binding": binding, "identity": identity, "candidateManifestSha256AtStart": start_record["manifestSha256"],
             "startEvidence": "tools/chapter-two/acceptance/legacy-02/frozen-before.json",
             "candidateManifestSha256AtEnd": manifest_sha, "files": len(manifest["files"]), "changed": changed,
             "currentUserProtection": "client/Library/GameCLI/ChapterTwo/active-protection.json", "native": native,
             "activeBackupPresent": backup_present, "stopped": status, "console": console,
             "productModifiedByAcceptance": False, "databaseUpdated": False, "committedPushedPublished": False}
    (HERE / "final-integrity.json").write_text(json.dumps(value, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
    assert value["passed"], value
    print(json.dumps({"passed": value["passed"], "files": value["files"], "changed": changed,
                      "native": native, "activeBackupPresent": backup_present}))


if __name__ == "__main__":
    main()
