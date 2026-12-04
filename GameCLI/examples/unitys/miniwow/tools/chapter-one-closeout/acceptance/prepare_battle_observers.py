"""Derive current external observer sources without changing historical evidence or operating Unity."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
ORIGINAL = ROOT / "tools/first-battle/fidelity/acceptance/independent-final19-native-presentation"
NAMES = {
    "IndependentRoomFlow19": "AcceptanceRoomFlow",
    "IndependentHitAudit19": "AcceptanceHitAudit",
    "IndependentEffectOwner19": "AcceptanceEffectOwner",
    "IndependentLegacy19": "AcceptanceBattleInput",
    "IndependentLegacyLoad19": "AcceptanceLegacySave",
    "IndependentSpeedAudit19": "AcceptanceSpeedAudit",
    "IndependentBossHud19": "AcceptanceBossHud",
    "IndependentWorldBubbles19": "AcceptanceWorldMarkers",
    "IndependentLoadingAudit19": "AcceptanceLoadingAudit",
}


def main():
    destination = HERE / "observers"
    destination.mkdir(exist_ok=False)
    provenance = []
    for before, after in NAMES.items():
        source = ORIGINAL / (before + ".cs")
        contents = source.read_text(encoding="utf-8")
        for original, renamed in NAMES.items():
            contents = contents.replace(original, renamed)
        if after == "AcceptanceBattleInput":
            old = "normalizedInputJson = JsonConvert.SerializeObject(input);"
            assert contents.count(old) == 1
            contents = contents.replace(old, "normalizedInputJson = JsonConvert.SerializeObject(input.CapturePlayback());")
        target = destination / (after + ".cs")
        target.write_text(contents, encoding="utf-8")
        provenance.append({"source": str(source), "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                           "target": str(target), "targetSha256": hashlib.sha256(target.read_bytes()).hexdigest(),
                           "adaptation": "Independent type names; CapturePlayback comparison for legacy import" if after == "AcceptanceBattleInput"
                           else "Independent type names only"})
    (destination / "provenance.json").write_text(json.dumps(provenance, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"sources": len(provenance), "compiled": False, "unityOperated": False}))


if __name__ == "__main__":
    main()
