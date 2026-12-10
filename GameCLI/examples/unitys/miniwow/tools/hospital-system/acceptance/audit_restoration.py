"""Independently audit preserved restoration evidence without calling Unity."""
import argparse
import base64
import hashlib
import json
from pathlib import Path


def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def audit(run, protection):
    contract = read(protection)
    expected = read(contract["completeNamespace"])
    actual = read(run / "full-native-after.json")
    typed = read(contract["typed"])
    mirrors = {}
    for first, second, hash_field in [("archive", "mirror", "sha256"),
            ("completeNamespace", "completeNamespaceMirror", "completeNamespaceSha256"),
            ("typed", "typedMirror", "typedSha256")]:
        raw = Path(contract[first]).read_bytes()
        mirrors[first] = {"byteEqual": raw == Path(contract[second]).read_bytes(),
            "sha256Equal": hashlib.sha256(raw).hexdigest() == contract[hash_field]}
    checks = []
    for key, expected_value in typed.items():
        found = [row for name, row in actual.items() if name.startswith(key + "_h")]
        assert len(found) == 1, key
        native = found[0]
        decoded = base64.b64decode(native["value"]).rstrip(b"\0").decode("utf-8") \
            if native["type"] == 3 else native["value"]
        checks.append({"key": key, "exact": decoded == expected_value})
    summary = read(run / "restoration-summary.json")
    editor = read(run / "final-editor-status.json")
    candidate = read(run / "candidate-after.json")
    canonical = hashlib.sha256(json.dumps(actual, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    passed = actual == expected and len(checks) == 3 and all(row["exact"] for row in checks) \
        and all(row["byteEqual"] and row["sha256Equal"] for row in mirrors.values()) \
        and canonical == contract["completeNamespaceCanonicalSha256"] \
        and not summary["activeBackup"] and not candidate["changed"] \
        and not any(editor[field] for field in ["isPlaying", "isPaused", "isPlayingOrWillChangePlaymode"])
    return {"passed": passed, "run": str(run.resolve()), "currentProtection": str(protection.resolve()),
        "nativeNameTypeValueExactlyEqual": actual == expected, "nativeValues": len(actual),
        "typedThreeValuesDecodedExactlyEqual": all(row["exact"] for row in checks), "typedChecks": checks,
        "mirrorChecks": mirrors, "canonicalActualSha256": canonical, "activeBackup": summary["activeBackup"],
        "finalEditor": editor, "candidateAfter": candidate, "unityCalled": False, "wholeSystemAccepted": False}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run", type=Path, required=True)
    parser.add_argument("--protection", type=Path, required=True)
    args = parser.parse_args()
    output = args.run / "independent-restoration-audit-r02.json"
    with output.open("x", encoding="utf-8") as stream:
        result = audit(args.run, args.protection)
        stream.write(json.dumps(result, indent=2) + "\n")
    print(json.dumps({key: result[key] for key in ["passed", "nativeValues",
        "typedThreeValuesDecodedExactlyEqual", "canonicalActualSha256", "activeBackup", "unityCalled"]}))
    raise SystemExit(0 if result["passed"] else 1)


if __name__ == "__main__":
    main()
