"""Read-only candidate and evidence integrity audit; never opens Unity or player data."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MANIFEST = ROOT / "client/Library/GameCLI/RecruitAutoDeploy/candidate-01/manifest.json"
EXPECTED = "8968d1a4b213fbc8a43b510a94cc9d69d67957c6151fb6e0269eca174a34ad4d"


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def audit():
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8-sig"))
    differences = []
    for row in manifest["files"]:
        path = ROOT / row["path"]
        actual = sha(path) if path.is_file() else None
        if actual != row["sha256"]:
            differences.append({"path": row["path"], "expected": row["sha256"], "actual": actual})
    return {
        "kind": "offline-integrity-only",
        "manifest": str(MANIFEST),
        "manifestSha256": sha(MANIFEST),
        "manifestMatchesHistoricalReport": sha(MANIFEST) == EXPECTED,
        "historicalFrozenFiles": len(manifest["files"]),
        "differences": differences,
        "unityOrPlayerDataAccessed": False,
        "runtimeAcceptanceClaimed": False,
    }


if __name__ == "__main__":
    print(json.dumps(audit(), indent=2))
