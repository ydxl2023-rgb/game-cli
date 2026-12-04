"""Capture and verify current native business preferences without replacing historical archives."""
import argparse
import base64
import datetime
import hashlib
import importlib.util
import json
import re
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[2]
SPEC = importlib.util.spec_from_file_location("native_guard", ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py")
GUARD = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(GUARD)
# The historical guard predates Android branding and points at DefaultCompany.
# Derive the actual Editor preference namespace from this verified product's settings.
SETTINGS = (ROOT / "client/ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8-sig")
COMPANY = re.search(r"^  companyName: (.+)$", SETTINGS, re.MULTILINE).group(1).strip()
PRODUCT = re.search(r"^  productName: (.+)$", SETTINGS, re.MULTILINE).group(1).strip()
assert COMPANY == "GameCLI" and PRODUCT == "Miniwow", "Review a product identity change before testing."
GUARD.REGISTRY_PATH = "Software\\Unity\\UnityEditor\\" + COMPANY + "\\" + PRODUCT


def capture():
    cli = ROOT / "client/Library/UnityCLI/UnityCLI.exe"
    result = subprocess.run([str(cli), "--project", str(ROOT / "client"), "--format", "json", "run", "status"],
                            capture_output=True, text=True, encoding="utf-8", check=True, timeout=30)
    status = json.loads(result.stdout)
    assert status["ok"] and not status["data"]["isPlaying"] and not status["data"]["isPlayingOrWillChangePlaymode"], status
    identity = json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
    data = {"purpose": "current-user-before-chapter-one-closeout", "identity": identity,
            "companyName": COMPANY, "productName": PRODUCT,
            "sid": GUARD.current_sid(), "registryPath": GUARD.REGISTRY_PATH,
            "capturedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "values": GUARD.values()}
    assert GUARD.values() == data["values"], "Preferences changed during capture."
    raw = (json.dumps(data, indent=2) + "\n").encode()
    token = datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    paths = [ROOT / "client/Library/GameCLI/ChapterOneCloseout" / token / "native-original.json",
             ROOT / "tools/chapter-one-closeout/local-backups" / token / "native-original.json"]
    for path in paths:
        path.parent.mkdir(parents=True, exist_ok=True)
        with path.open("xb") as output:
            output.write(raw)
    assert all(path.read_bytes() == raw for path in paths)
    return {"archive": str(paths[0]), "mirror": str(paths[1]), "sha256": hashlib.sha256(raw).hexdigest(),
            "capturedUtc": data["capturedUtc"], "nativeValuesStable": GUARD.values() == data["values"]}


def verify(record):
    raw = Path(record["archive"]).read_bytes()
    assert raw == Path(record["mirror"]).read_bytes()
    assert hashlib.sha256(raw).hexdigest() == record["sha256"]
    data = json.loads(raw)
    assert data["sid"] == GUARD.current_sid() and data["registryPath"] == GUARD.REGISTRY_PATH
    assert data["identity"] == json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
    assert data["companyName"] == COMPANY and data["productName"] == PRODUCT
    assert tuple(data["values"]) == GUARD.VALUE_NAMES
    assert data["values"] == GUARD.values(), "Native user preferences differ; stop further tests."
    return {"verified": True, "archiveSha256": record["sha256"]}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("capture", "verify"))
    parser.add_argument("record", type=Path)
    args = parser.parse_args()
    if args.action == "capture":
        result = capture()
        args.record.parent.mkdir(parents=True, exist_ok=True)
        with args.record.open("x", encoding="utf-8") as output:
            json.dump(result, output, indent=2)
    else:
        result = verify(json.loads(args.record.read_text(encoding="utf-8")))
    print(json.dumps(result))
