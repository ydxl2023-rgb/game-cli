"""Prepare external historical acceptance inputs; never writes Unity files or player prefs."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[4]
ACCEPTANCE = HERE.parent
OUT = HERE / "fixtures"
OUT.mkdir(exist_ok=True)

def sha(data):
    return hashlib.sha256(data).hexdigest()

rows = []
sources = {
    "legacy-actions": PROJECT / "client/Library/MW024-legacy.json",
    "pre19-strong": ACCEPTANCE / "independent-final18-speed-authoring/strong-2x/strong-2x-report.json",
    "pre19-weak": ACCEPTANCE / "independent-final18-speed-authoring/boundary/boundary-weak-report.json",
}
for name, source in sources.items():
    raw = source.read_bytes()
    target = OUT / (name + ".json")
    target.write_bytes(raw)
    report = json.loads(raw)
    participants = []
    for lane in report.get("formation", []):
        participants.append(lane["hero"])
        for encounter in lane["encounters"]:
            participants.extend(encounter["enemies"])
    rows.append({
        "name": name, "source": str(source), "sourceSha256": sha(raw),
        "fixture": str(target.relative_to(HERE)), "fixtureSha256": sha(raw),
        "attemptId": report["attemptId"], "formatVersion": report.get("formatVersion"),
        "ruleVersion": report["ruleVersion"], "flatActions": len(report.get("actions", [])),
        "newFieldsAbsent": all(all(field not in p for field in ("column", "isElite", "maxHealth")) for p in participants),
        "heroes": [{"modelId": lane["hero"]["modelId"], "openingHealth": lane["hero"]["health"]}
                   for lane in report.get("formation", [])],
        "provenance": "Historical generated test evidence, not an original player archive.",
    })
    if participants:
        for participant in participants:
            for field in ("column", "isElite", "maxHealth", "isBoss"):
                participant.pop(field, None)
        derivative = (json.dumps(report, indent=2, ensure_ascii=False) + "\n").encode("utf8")
        path = OUT / (name + "-all-optional-absent.json")
        path.write_bytes(derivative)
        rows.append({"name": name + "-all-optional-absent", "parent": name,
                     "fixture": str(path.relative_to(HERE)), "fixtureSha256": sha(derivative),
                     "transformation": "Remove only participant column/isElite/maxHealth/isBoss fields; preserve all identity, HP and action data.",
                     "provenance": "Explicit derivative of historical generated report; not an untouched original archive."})
(OUT / "provenance.json").write_text(json.dumps(rows, indent=2, ensure_ascii=False) + "\n", encoding="utf8")
print(json.dumps({"fixtures": len(rows), "manifest": str(OUT / "provenance.json")}, indent=2))
