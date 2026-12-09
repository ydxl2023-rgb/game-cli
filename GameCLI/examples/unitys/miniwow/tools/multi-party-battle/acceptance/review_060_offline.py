"""Record offline development provenance; does not sign a battle or operate Unity."""
import datetime
import hashlib
import json
import re
from pathlib import Path
from s2_runner import ROOT, CLIENT, read_json


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


v7 = read_json(ROOT / "tools/multi-party-battle/b/candidate-060-v7-files.json")
v8 = {row["path"]: row for row in read_json(ROOT / "tools/multi-party-battle/b/candidate-060-style-v8-files.json")}
patch = (ROOT / "tools/multi-party-battle/b/MW-060-style-v8.patch").read_text(encoding="utf8")
style_verified = []
for section in patch.split("--- a/")[1:]:
    path = section.splitlines()[0]
    current = Path(v8[path]["source"]).read_text(encoding="utf8")
    reconstructed = current
    for hunk in reversed(re.split(r"^@@[^\n]*\n", section, flags=re.M)[1:]):
        lines = hunk.splitlines(keepends=True)
        before = "".join(line[1:] for line in lines if line[:1] in [" ", "-"])
        after = "".join(line[1:] for line in lines if line[:1] in [" ", "+"])
        assert reconstructed.count(after) == 1
        reconstructed = reconstructed.replace(after, before, 1)
    assert hashlib.sha256(reconstructed.encode()).hexdigest() == v8[path]["beforeLfSha256"]
    without_docs = lambda text: re.sub(r"\s+", "", re.sub(r"^\s*///.*$", "", text, flags=re.M))
    assert without_docs(current) == without_docs(reconstructed)
    assert sha(Path(v8[path]["source"])) == v8[path]["afterRawSha256"]
    style_verified.append({"path": path, "v7ReconstructedHash": v8[path]["beforeLfSha256"],
                           "currentRawHash": sha(Path(v8[path]["source"])), "onlyReviewedStyleChanges": True})

sources = []
for row in v7:
    source = Path(row["source"])
    actual = sha(source)
    expected = v8[row["path"]]["afterRawSha256"] if row["path"] in v8 else row["sha256"]
    sources.append({"path": row["path"], "source": str(source), "sha256": actual,
        "v7DeclaredHash": row["sha256"], "v8ExpectedHash": expected,
        "matchesV7OrReviewedStyleV8": actual == expected})
checks = read_json(ROOT / "tools/multi-party-battle/b/resolver-check/results.json")
assert len(checks) == 21 and all(row["passed"] for row in checks)
evidence = []
for name in ["Program.cs", "results.json", "run.log", "ResolverCheck.csproj", "HeroAttributes.json",
             "FightRule.json", "FightModel.json", "FightLane.json", "FightWave.json", "FightPlay.json"]:
    path = ROOT / "tools/multi-party-battle/b/resolver-check" / name
    evidence.append({"path": str(path.relative_to(ROOT)), "sha256": sha(path)})
result = {"generatedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
    "scope": "R offline development provenance/method review; zero independent product/UI battle cases passed",
    "sourceFiles": sources, "reviewedStyleV8": style_verified,
    "developerCheckCount": len(checks), "developerCheckNames": [row["name"] for row in checks],
    "developerEvidence": evidence, "independentUnityOperated": False,
    "diagnosticLedgerTool": "check_party_report.py dry-read all three developer four-member sample HP ledgers and explicit approved opening normalization; no player/UI verdict",
    "sourceReviewCoverage": "Actual selected deploy/gather/projectile/hit/particle/CharacterTeam/resolver/runtime methods read; no inventory-as-full-source-review claim",
    "pending": "Final integrated source/export/resource manifest and063 actual button/API identities; all real playback, natural I01,33/U1-U6 gates. Native installer v9 repair still belongs to M/B, not signed here."}
target = CLIENT / "Library/GameCLI/MultiPartyBattle/acceptance/offline-060-v7-v8-review.json"
target.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
print(json.dumps({"sourceFiles": len(sources), "matchedV7OrReviewedV8": sum(row["matchesV7OrReviewedStyleV8"] for row in sources),
                  "independentStylePatchVerifications": len(style_verified), "developerChecks": 21,
                  "independentProductBattlePassed": 0}))
