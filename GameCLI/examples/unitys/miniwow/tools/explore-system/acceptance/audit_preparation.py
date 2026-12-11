"""Read-only MW-066 input and protection audit; never calls Unity or writes saves."""
import argparse
import base64
import datetime
import hashlib
import json
from pathlib import Path
import winreg

ROOT = Path(__file__).resolve().parents[3]


def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def namespace():
    result = {}
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER,
            r"Software\Unity\UnityEditor\GameCLI\Miniwow") as key:
        for index in range(winreg.QueryInfoKey(key)[1]):
            name, value, kind = winreg.EnumValue(key, index)
            result[name] = {"type": kind, "value": base64.b64encode(value).decode("ascii")
                if isinstance(value, bytes) else value}
    return result


def audit(protection):
    contract = read(protection)
    native = read(contract["completeNamespace"])
    typed = read(contract["typed"])
    mirrors = []
    for first, second, field in [("archive", "mirror", "sha256"),
            ("completeNamespace", "completeNamespaceMirror", "completeNamespaceSha256"),
            ("typed", "typedMirror", "typedSha256")]:
        mirrors.append({"source": contract[first], "mirror": contract[second],
            "byteEqual": Path(contract[first]).read_bytes() == Path(contract[second]).read_bytes(),
            "sha256": sha(contract[first]), "expectedSha256": contract[field],
            "hashEqual": sha(contract[first]) == contract[field]})
    typed_checks = []
    for key, expected in typed.items():
        found = [row for name, row in native.items() if name.startswith(key + "_h")]
        assert len(found) == 1, key
        row = found[0]
        actual = base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8") \
            if row["type"] == winreg.REG_BINARY else row["value"]
        typed_checks.append({"key": key, "equal": actual == expected})
    canonical = hashlib.sha256(json.dumps(native, ensure_ascii=False, sort_keys=True,
        separators=(",", ":")).encode("utf-8")).hexdigest()
    live = namespace()
    inputs = []
    for row in read(ROOT / "tools/growth-capability-batch/NEXT-INPUTS.json")["inputs"]:
        path = ROOT / row["path"]
        inputs.append({"key": row["key"], "path": str(path), "exists": path.is_file(),
            "bytes": path.stat().st_size if path.is_file() else None,
            "expectedBytes": row["bytes"], "sha256": sha(path) if path.is_file() else None,
            "expectedSha256": row["sha256"], "verified": path.is_file()
                and path.stat().st_size == row["bytes"] and sha(path) == row["sha256"],
            "origin": row["origin"]})
    hospital = ROOT / "tools/hospital-system/acceptance/FINAL-ACCEPTANCE-R.json"
    report = read(hospital)
    result = {"schemaVersion": "miniwow-explore-independent-preparation/1",
        "reviewer": "R /root/reviewer", "utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "unityCalled": False, "userSaveWritten": False, "wholeSystemAccepted": False,
        "protectionPath": str(protection), "protectionSha256": sha(protection),
        "nativeValues": len(native), "typedValues": len(typed), "mirrorChecks": mirrors,
        "typedChecks": typed_checks, "canonicalNamespaceSha256": canonical,
        "canonicalMatchesProtection": canonical == contract["completeNamespaceCanonicalSha256"],
        "liveNativeNameTypeValueExactlyEqual": live == native,
        "changedLiveNativeNames": sorted(name for name in set(live) | set(native)
            if live.get(name) != native.get(name)),
        "lawfulInputs": inputs,
        "hospitalHistoricalSignoff": {"path": str(hospital), "sha256": sha(hospital),
            "candidate": report["candidate"], "status": report["status"],
            "passedCount": report["passedCount"], "requiredCount": report["requiredCount"],
            "reuseLimit": "Old percentage-HP acceptance does not sign MW-066 actual-HP changes."},
        "tools": {"unityCliExists": (ROOT / "client/Library/UnityCLI/UnityCLI.exe").is_file(),
            "formalGamecliEntryExists": (ROOT.parents[2] /
                "integrations/codex/cli/gamecli.mjs").is_file(),
            "currentProjectIdentity": read(ROOT / "client/ProjectSettings/GameCLIProject.json")}}
    result["protectionVerified"] = len(native) == 7 and len(typed) == 3 \
        and all(row["byteEqual"] and row["hashEqual"] for row in mirrors) \
        and all(row["equal"] for row in typed_checks) and result["canonicalMatchesProtection"] \
        and result["liveNativeNameTypeValueExactlyEqual"]
    result["allIndexedLawfulInputsVerified"] = all(row["verified"] for row in inputs)
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--protection", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    arguments = parser.parse_args()
    audited = audit(arguments.protection.resolve())
    arguments.output.parent.mkdir(parents=True, exist_ok=True)
    with arguments.output.open("x", encoding="utf-8") as stream:
        stream.write(json.dumps(audited, ensure_ascii=False, indent=2) + "\n")
    print(json.dumps({key: audited[key] for key in ["protectionVerified", "nativeValues", "typedValues",
        "canonicalNamespaceSha256", "allIndexedLawfulInputsVerified", "unityCalled", "userSaveWritten"]}))
    raise SystemExit(0 if audited["protectionVerified"] and audited["allIndexedLawfulInputsVerified"] else 1)
