"""Read-only final candidate and user-namespace verification after R returns Unity."""
import argparse
import base64
import datetime
import hashlib
import json
import os
from pathlib import Path
import subprocess
import winreg


ROOT = Path(__file__).resolve().parents[3]
REGISTRY = r"Software\Unity\UnityEditor\GameCLI\Miniwow"


def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--final", type=Path,
        default=ROOT / "tools/hospital-system/acceptance/FINAL-ACCEPTANCE-R.json")
    args = parser.parse_args()
    final = read(args.final)
    assert final["status"] == "passed" and final["passedCount"] == 48
    manifest_path = ROOT / final["manifestPath"]
    assert digest(manifest_path.read_bytes()) == final["manifestSha256"]
    manifest = read(manifest_path)
    changed = []
    for row in manifest["files"] + manifest["policyDependencies"]:
        source = ROOT / row["path"]
        raw = source.read_bytes()
        if len(raw) != row["bytes"] or digest(raw) != row["sha256"]:
            changed.append(row["path"])
    assert not changed, changed
    protection = read(ROOT / final["restoration"]["protectionPath"])
    mirror_checks = []
    for first, second, expected_hash in [("archive", "mirror", "sha256"),
            ("completeNamespace", "completeNamespaceMirror", "completeNamespaceSha256"),
            ("typed", "typedMirror", "typedSha256")]:
        raw = Path(protection[first]).read_bytes()
        exact = raw == Path(protection[second]).read_bytes() and digest(raw) == protection[expected_hash]
        mirror_checks.append({"source": first, "byteAndHashExact": exact})
    assert all(item["byteAndHashExact"] for item in mirror_checks)
    actual = {}
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, REGISTRY, 0, winreg.KEY_READ) as key:
        for index in range(winreg.QueryInfoKey(key)[1]):
            name, value, kind = winreg.EnumValue(key, index)
            actual[name] = {"type": kind,
                "value": base64.b64encode(value).decode("ascii") if isinstance(value, bytes) else value}
    assert actual == read(protection["completeNamespace"])
    canonical = digest(json.dumps(actual, ensure_ascii=False, sort_keys=True,
        separators=(",", ":")).encode("utf-8"))
    assert canonical == protection["completeNamespaceCanonicalSha256"]
    typed = read(protection["typed"])
    for name, expected in typed.items():
        matches = [value for key, value in actual.items() if key.startswith(name + "_h")]
        assert len(matches) == 1
        value = matches[0]
        decoded = base64.b64decode(value["value"]).rstrip(b"\0").decode("utf-8") \
            if value["type"] == winreg.REG_BINARY else value["value"]
        assert decoded == expected, name
    assert len(actual) == 7 and len(typed) == 3
    environment = dict(os.environ, UNITYCLI_REQUEST_TIMEOUT_SECONDS="180")
    process = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project",
        str(ROOT / "client"), "--format", "json", "run", "status"],
        capture_output=True, text=True, encoding="utf-8", timeout=220, env=environment)
    response = json.loads(process.stdout)
    assert process.returncode == 0 and response["ok"], response
    editor = response["data"]
    assert not any(editor[field] for field in
        ["isPlaying", "isPaused", "isPlayingOrWillChangePlaymode"]), editor
    active_backup = ROOT / "client/Library/MW024-player-backup.json"
    assert not active_backup.exists(), "An active test backup remains installed."
    pending = []
    for directory in [ROOT / "client/Library/GameCLI/HospitalSystem",
            ROOT / "client/Library/GameCLI/HospitalWorld"]:
        if directory.exists():
            pending.extend(str(item) for item in directory.iterdir()
                if item.is_file() and (item.name.endswith(".request") or item.name.endswith(".pending")))
    assert not pending, pending
    result = {"status": "passed", "reviewer": "/root", "readOnly": True,
        "utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "candidate": final["candidate"], "manifestSha256": final["manifestSha256"],
        "independentFinalReportSha256": digest(args.final.read_bytes()),
        "frozenFilesChecked": len(manifest["files"]),
        "policyDependenciesChecked": len(manifest["policyDependencies"]), "changed": changed,
        "nativeNameTypeValueExact": True, "nativeValueCount": len(actual),
        "typedValueCount": len(typed), "typedValuesExact": True,
        "canonicalNamespaceSha256": canonical, "mirrorChecks": mirror_checks,
        "editorStatusResponse": response, "activeBackup": False, "pendingRequests": pending,
        "unityPlayInvoked": False, "playerStorageMutated": False}
    output = ROOT / "client/Library/GameCLI/HospitalSystem/acceptance/final-root-readonly-audit.json"
    with output.open("x", encoding="utf-8") as stream:
        stream.write(json.dumps(result, ensure_ascii=False, indent=2) + "\n")
    print(json.dumps({"output": str(output), "status": result["status"],
        "candidate": result["candidate"], "frozenFilesChecked": result["frozenFilesChecked"],
        "nativeValueCount": len(actual), "typedValueCount": len(typed)}))


if __name__ == "__main__":
    main()
