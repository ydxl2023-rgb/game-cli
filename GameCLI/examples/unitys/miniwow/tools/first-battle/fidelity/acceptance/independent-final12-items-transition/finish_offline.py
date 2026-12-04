"""Preserve independent final12 offline checks and evidence hashes without Unity access."""
import hashlib
import io
import json
from pathlib import Path
import zipfile

import numpy as np
from PIL import Image

root = Path(__file__).resolve().parent
fidelity = root.parent.parent


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def digest(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(8 * 1024 * 1024), b""):
            result.update(block)
    return result.hexdigest()


older = {item["path"]: item["sha256"] for item in read(fidelity / "exact/CANDIDATE-native-final11.json")["files"]}
current = {item["path"]: item["sha256"] for item in read(fidelity / "exact/CANDIDATE-native-final12.json")["files"]}
paths = [
    "client/Assets/Scripts/Systems/BattleEntry/FightRuntime.cs",
    "client/Assets/Scripts/Systems/BattleEntry/FightReport.cs",
    "client/Assets/Scripts/Systems/BattleEntry/FightRuleSnapshot.cs",
    "client/Assets/Scripts/Systems/BattleEntry/BattleEntryEntity.cs",
    "client/Assets/Scripts/Systems/BattleEntry/BattleEntrySystem.cs",
    "client/Assets/Scripts/Systems/BattleEntry/BattleLaneView.cs",
    "client/Assets/Scripts/Systems/BattleEntry/BattleDeploymentEntity.cs",
    "client/Assets/Scripts/Systems/Task/TaskEntity.cs",
    "client/Assets/Scripts/Systems/Task/TaskCollectionEntity.cs",
    "client/Assets/Scripts/Systems/Task/TaskSystem.cs",
    "client/Assets/Scripts/Systems/Home/HomeVillageEntity.cs",
    "client/Assets/Data/Jsons/Excels/FightModelConfig.bytes",
]
dependencies = {}
for path in paths:
    assert path in current and path in older, path
    assert current[path] == older[path], path
    dependencies[path] = current[path]

images = {}
with zipfile.ZipFile(root / "frozen-reviewed-sources.zip") as archive:
    for name in ["common_bg_21", "common_bg_6_8", "shop_title_1"]:
        target = f"client/Assets/Data/Widgets/Common/Icons/{name}.png"
        source = f"tools/first-battle/fidelity/exact/map-item-assets/{name}.png"
        actual_bytes = archive.read(target)
        original_bytes = (fidelity.parents[2] / source).read_bytes()
        assert hashlib.sha256(original_bytes).hexdigest() == current[source], source
        source_copy = root / "visual-fit" / f"original-{name}.png"
        source_copy.write_bytes(original_bytes)
        actual = Image.open(io.BytesIO(actual_bytes)).convert("RGBA")
        original = Image.open(io.BytesIO(original_bytes)).convert("RGBA")
        assert actual.size == original.size, name
        actual_array = np.array(actual)
        original_array = np.array(original)
        different = np.any(actual_array != original_array, axis=2)
        visible = (actual_array[:, :, 3] > 0) | (original_array[:, :, 3] > 0)
        alpha_equal = np.array_equal(actual_array[:, :, 3], original_array[:, :, 3])
        visible_differences = int(np.count_nonzero(different & visible))
        assert alpha_equal and visible_differences == 0, name
        assert hashlib.sha256(actual_bytes).hexdigest() == current[target], target
        images[name] = {"size": actual.size, "allRgbaPixelsEqual": actual.tobytes() == original.tobytes(), "alphaIdentical": alpha_equal, "visiblePixelDifferences": visible_differences, "fullyTransparentRgbDifferences": int(np.count_nonzero(different & ~visible)), "deliveredSha256": current[target], "retainedSourceSha256": hashlib.sha256(original_bytes).hexdigest()}

captures = {}
for case in ["strong", "boundary", "strong-attempt-1"]:
    lines = (root / case / "frames.tsv").read_text().splitlines()
    captures[case] = {"rawFrames": len(lines), "lastSeconds": float(lines[-1].split("\t")[0]), "rawZipSha256": digest(root / case / "raw-frames.zip")}
    with zipfile.ZipFile(root / case / "raw-frames.zip") as archive:
        captures[case]["zipEntries"] = len(archive.namelist())
        jpg_names = [name for name in archive.namelist() if name.lower().endswith(".jpg")]
        assert len(jpg_names) == len(lines), case
        assert archive.read("frames.tsv").decode("utf-8-sig").splitlines() == lines, case

boundaries = {}
for phase in ["march", "focus", "fade"]:
    boundaries[phase] = read(root / "boundary" / f"boundary-{phase}-closed.json")
    assert boundaries[phase]["oldDestroyed"] is True, phase

summary = {
    "candidate": read(root / "candidate-before.json"),
    "candidateAfter": read(root / "candidate-after.json"),
    "wholeGoalAccepted": False,
    "currentRuntime": {"strongV2": "passed", "manual400AndDuplicate": "passed", "realFooterAndTaskAfterRegeneration": "passed", "threePreciseCancellationBoundaries": "passed"},
    "unchangedDependenciesFromFinal11": dependencies,
    "carryover": {"weakFailureRetry": "independent-final11-dispatch/weak", "legacyClaimedSave": "independent-final11-dispatch/legacy", "notNewlyReplayedInFinal12": True},
    "bossSingleLargeBar": {"sourceUnchanged": True, "independentSpecificRuntimeTestThisRound": False, "dedicatedDevelopmentEvidence": "dev-boss-single-bar-1"},
    "archivedOriginalImageComparison": images,
    "captures": captures,
    "boundaryCloseObservations": boundaries,
    "transitionFit": read(root / "visual-fit/fit.json"),
    "transitionVerdict": "consistent within retained sampling bounds; exact event-frame/pixel identity unproven",
    "incomplete": ["complete attack/hit/VFX equivalence", "external CurveSampler equality", "whole goal", "original village49841 recovery"],
    "nativeAfter": read(root / "native-after.json"),
    "windowAtHandback": read(root / "window-after.json"),
    "deliveryMutationsByReviewer": 0,
    "unityOwnershipReturnedBeforeOfflineAnalysis": True,
}
(root / "offline-summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

entries = {}
for path in sorted(root.rglob("*")):
    if path.is_file() and path.name not in {"sha256.json", "sha256.txt"}:
        entries[path.relative_to(root).as_posix()] = digest(path)
(root / "sha256.json").write_text(json.dumps(entries, indent=2) + "\n", encoding="utf-8")
(root / "sha256.txt").write_text("".join(f"{value}  {path}\n" for path, value in entries.items()), encoding="utf-8")
print(json.dumps({"indexedFiles": len(entries), "unchangedDependencies": len(dependencies), "images": images, "captures": captures}, ensure_ascii=False, indent=2))
