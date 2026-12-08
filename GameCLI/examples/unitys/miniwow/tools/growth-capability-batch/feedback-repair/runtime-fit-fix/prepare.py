"""Prepare only the current candidate04 tip viewport/layer fix; do not write Unity assets."""
from pathlib import Path
import difflib
import hashlib
import json
import subprocess
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
REPO = ROOT.parents[2]
candidate = HERE / "candidate"
manifest_path = ROOT / "client/Library/GameCLI/GrowthCapability/candidate04/manifest.json"
frozen = json.loads(manifest_path.read_text(encoding="utf-8"))
expected = {row["path"]: row["sha256"] for row in frozen["files"]}
changes = {
    "client/Assets/Scripts/Common/GrowthFeedbackMotion.cs": [
        ("using UnityEngine;", "using Oathx.Widget;\nusing UnityEngine;"),
        ("""    /// <summary>Page-owned native playback, disabled with the actual feedback owner.</summary>""",
         """    /// <summary>Actual nested canvas assigned after the owning page has been attached and activated.</summary>
    [SerializeField]
    private Canvas layer;

    /// <summary>Page-owned native playback, disabled with the actual feedback owner.</summary>"""),
        ("""        gameObject.SetActive(true);
        motion.enabled = true;""",
         """        gameObject.SetActive(true);
        var rectangle = (RectTransform)transform;
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.pivot = new Vector2(.5f, .5f);
        var parent = (RectTransform)rectangle.parent;
        var viewport = (RectTransform)layer.rootCanvas.transform;
        Vector2 lower = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
        Vector2 upper = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
        rectangle.offsetMin = lower - parent.rect.min;
        rectangle.offsetMax = upper - parent.rect.max;

        motion.enabled = true;"""),
        ("""        motion.Update(0f);
    }""",
         """        motion.Update(0f);

        layer.overrideSorting = true;
        layer.sortingOrder = (int)WidgetLayer.topmost + 499;
    }"""),
    ],
    "client/Assets/Editor/MiniwowGrowthFeedbackSetup.cs": [
        ("""            SetReference(motion, "motion", animator);
            var widget = root.GetComponent<IWidget>();""",
         """            SetReference(motion, "motion", animator);
            SetReference(motion, "layer", canvas);
            var widget = root.GetComponent<IWidget>();"""),
    ],
}
rows = []
patch = []
for relative, replacements in changes.items():
    target = ROOT / relative
    before = target.read_bytes()
    assert hashlib.sha256(before).hexdigest() == expected[relative], (relative, "not candidate04")
    text = before.decode("utf-8-sig").replace("\r\n", "\n")
    for old, new in replacements:
        assert text.count(old) == 1, (relative, old)
        text = text.replace(old, new)
    after = text.encode("utf-8")
    staged = candidate / relative
    staged.parent.mkdir(parents=True, exist_ok=True)
    staged.write_bytes(after)
    rows.append({"target": relative, "staged": staged.relative_to(ROOT).as_posix(),
        "baseSha256": hashlib.sha256(before).hexdigest(), "newSha256": hashlib.sha256(after).hexdigest()})
    patch.extend(difflib.unified_diff([line + "\n" for line in before.decode("utf-8-sig").splitlines()],
        [line + "\n" for line in text.splitlines()], fromfile="a/" + relative, tofile="b/" + relative))

drift = subprocess.run([sys.executable, str(REPO / "skills/oathx/references/development/index_sources.py")],
    capture_output=True, text=True, encoding="utf-8", cwd=REPO)
(HERE / "source-drift.json").write_text(drift.stdout, encoding="utf-8")
sources = [
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UITipsBar.cs",
    "client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs",
    "client/LocalPackages/com.oathx.widget/Runtime/IWidget.cs",
    "client/LocalPackages/com.oathx.widget/Runtime/UIWidget.cs",
    "client/LocalPackages/com.oathx.widget/Runtime/Metadata/MetadataSyncFactory.cs",
    "client/Assets/Scripts/Common/SafeAreaLayout.cs",
    "client/Assets/Scripts/GamePlugin.cs",
    "client/Assets/Scripts/Systems/BattleEntry/BattleMapCellView.cs",
]
evidence = [
    "client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-205126-party-growth-presentation-hero139/027-actual-level-insufficient-after-actual-refusal.json",
    "client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-210209-party-growth-presentation-hero139/actual-forge-insufficient1100-real-feedback-lifecycle.json",
]
record = {"baseManifest": manifest_path.relative_to(ROOT).as_posix(),
    "baseManifestSha256": hashlib.sha256(manifest_path.read_bytes()).hexdigest(), "files": rows,
    "sourceHashes": {relative: hashlib.sha256((ROOT / relative).read_bytes()).hexdigest() for relative in sources},
    "failureEvidence": {relative: hashlib.sha256((ROOT / relative).read_bytes()).hexdigest() for relative in evidence},
    "nativeInputs": [{"path": (HERE / "prepare.py").relative_to(ROOT).as_posix(),
        "sha256": hashlib.sha256((HERE / "prepare.py").read_bytes()).hexdigest()}],
    "scope": "Actual viewport mapping and activation-time Top+499 for the five existing page-owned tips only.",
    "unchanged": ["Original four animation curves and native controller", "VMs and Metadata field definitions",
        "Existing economic entities, costs, receipts, task observers and transaction call order", "Popup backdrop and shared UI root/framework"],
    "sharedUnityOperated": False, "playerStorageOperated": False, "acceptancePassed": False}
(HERE / "manifest.json").write_text(json.dumps(record, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
(HERE / "runtime-fit.patch").write_text("".join(patch), encoding="utf-8", newline="\n")
print(json.dumps({"files": len(rows), "manifestSha256": hashlib.sha256((HERE / "manifest.json").read_bytes()).hexdigest(),
    "unityOperated": False, "driftStatus": json.loads(drift.stdout)["status"]}))
