"""Prepare exact source changes and original tip curves without touching the Unity project."""
from pathlib import Path
import difflib
import hashlib
import json
import shutil

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CANDIDATE = HERE / "candidate"


def change(relative, old, new):
    source = ROOT / relative
    staged = CANDIDATE / relative
    staged.parent.mkdir(parents=True, exist_ok=True)
    if not staged.exists():
        staged.write_bytes(source.read_bytes())
    text = staged.read_text(encoding="utf-8-sig")
    assert text.count(old) == 1, (relative, old)
    staged.write_text(text.replace(old, new), encoding="utf-8", newline="\n")


widgets = {
    "level": "client/Assets/Scripts/Systems/Explore/UI/UIExploreLevel.cs",
    "horn": "client/Assets/Scripts/Systems/Explore/UI/UIExploreHorn.cs",
    "forge": "client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs",
    "hospital": "client/Assets/Scripts/Systems/Hospital/UI/UIHomeHospital.cs",
    "confirm": "client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmithConfirm.cs",
}
for relative in [*widgets.values(), "client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs"]:
    staged = CANDIDATE / relative
    staged.parent.mkdir(parents=True, exist_ok=True)
    staged.write_bytes((ROOT / relative).read_bytes())
field = """    /// <summary>Original transient refusal bar, owned and cancelled with this actual page.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

"""
for relative in widgets.values():
    if relative == widgets["level"]:
        needle = "public sealed class UIExploreLevel : UIWidget<VMExploreLevel>\n{\n"
    elif relative == widgets["horn"]:
        needle = "public sealed class UIExploreHorn : UIWidget<VMExploreHorn>\n{\n"
    elif relative == widgets["forge"]:
        needle = "public sealed class UIBlacksmith : UIWidget<VMBlacksmith>\n{\n"
    elif relative == widgets["hospital"]:
        needle = "public sealed class UIHomeHospital : UIWidget<VMHomeHospital>\n{\n"
    else:
        needle = "public sealed class UIBlacksmithConfirm : UIWidget<VMBlacksmithConfirm>\n{\n"
    change(relative, needle, needle + field)

change(widgets["level"],
    "        vm.Feedback = string.Format(CommonText.Get(textId), itemName);",
    "        vm.TransientFeedback = string.Format(CommonText.Get(textId), itemName);\n"
    "        feedbackMotion.Play();")
change(widgets["horn"],
    """        vm.Feedback = status == ExploreHornStatus.Applied
            ? string.Format(CommonText.Get(textId), setting.OnceBuyNum, itemName)
            : string.Format(CommonText.Get(textId), itemName);
        if (status == ExploreHornStatus.Applied || status == ExploreHornStatus.AlreadyApplied)
            purchaseId = Guid.NewGuid().ToString("N");""",
    """        string content = status == ExploreHornStatus.Applied
            ? string.Format(CommonText.Get(textId), setting.OnceBuyNum, itemName)
            : string.Format(CommonText.Get(textId), itemName);
        if (status == ExploreHornStatus.Applied || status == ExploreHornStatus.AlreadyApplied)
        {
            vm.Feedback = content;
            purchaseId = Guid.NewGuid().ToString("N");
        }
        else
        {
            vm.Feedback = string.Empty;
            vm.TransientFeedback = content;
            feedbackMotion.Play();
        }"""
)
change(widgets["forge"],
    "    /// <summary>Plays only the actual original successful-upgrade particle hierarchy.</summary>",
    """    /// <summary>Shows only a rejected building upgrade through the original transient TipsBar.</summary>
    /// <returns>Whether the actual page displayed its current rejection.</returns>
    public bool ShowUpgradeRejected()
    {
        if (!vm)
            return false;

        vm.TransientFeedback = CommonText.Get(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
        feedbackMotion.Play();

        return true;
    }

    /// <summary>Plays only the actual original successful-upgrade particle hierarchy.</summary>"""
)
change("client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs",
    """        if (message.buildingId == 60002 && UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
            page.ShowFeedback(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);""",
    """        if (message.buildingId == 60002 && UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
            page.ShowUpgradeRejected();"""
)
change(widgets["hospital"],
    """        vm.Feedback = CommonText.Get(succeeded
            ? Config.Excel.TEXT_BUILDING_UPGRADE_SUCCESS : Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
        if (succeeded)
            presentation.PlayUpgrade();""",
    """        if (succeeded)
        {
            vm.Feedback = CommonText.Get(Config.Excel.TEXT_BUILDING_UPGRADE_SUCCESS);
            presentation.PlayUpgrade();
        }
        else
        {
            vm.Feedback = string.Empty;
            vm.TransientFeedback = CommonText.Get(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
            feedbackMotion.Play();
        }"""
)
change(widgets["hospital"],
    "    /// <summary>Reports the actual upgrade outcome through this page's existing feedback region.</summary>",
    "    /// <summary>Projects a committed upgrade or plays the original transient rejection.</summary>")
change(widgets["confirm"],
    """    public void ShowFeedback(int textId)
    {
        vm.Feedback = CommonText.Get(textId);
    }""",
    """    public void ShowFeedback(int textId)
    {
        if (action == BlacksmithAction.Forge && textId == Config.Excel.TEXT_BLACKSMITH_NO_MATERIAL)
        {
            vm.TransientFeedback = CommonText.Get(textId);
            feedbackMotion.Play();
        }
        else
            vm.Feedback = CommonText.Get(textId);
    }"""
)
for relative in [
    "client/Assets/Scripts/Systems/Explore/VM/VMExploreLevel.cs",
    "client/Assets/Scripts/Systems/Explore/VM/VMExploreHorn.cs",
    "client/Assets/Scripts/Systems/Blacksmith/VM/VMBlacksmith.cs",
    "client/Assets/Scripts/Systems/Hospital/VM/VMHomeHospital.cs",
    "client/Assets/Scripts/Systems/Blacksmith/VM/VMBlacksmithConfirm.cs",
]:
    source = ROOT / relative
    staged = CANDIDATE / relative
    staged.parent.mkdir(parents=True, exist_ok=True)
    before = source.read_text(encoding="utf-8-sig").rstrip()
    assert before.endswith("}")
    after = before[:-1].rstrip() + """

    /// <summary>Actual refusal text shown by the original transient TipsBar presentation.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;
}
"""
    staged.write_text(after, encoding="utf-8", newline="\n")

bridge = "client/Assets/Editor/MiniwowGrowthBattleSetup.cs"
staged = CANDIDATE / bridge
staged.parent.mkdir(parents=True, exist_ok=True)
staged.write_bytes((ROOT / bridge).read_bytes())
change(bridge,
    '                : scope == "backdrop" ? MiniwowGrowthBackdropSetup.Repair(dryRun)\n',
    '                : scope == "backdrop" ? MiniwowGrowthBackdropSetup.Repair(dryRun)\n'
    '                : scope == "feedback" ? (dryRun ? MiniwowGrowthFeedbackSetup.Preview()\n'
    '                    : MiniwowGrowthFeedbackSetup.Apply((string)input["planSha256"]))\n')
for old, new in [
    ('        var source = JObject.Parse(File.ReadAllText(sourcePath));\n        var evidence = new JObject',
     '        var source = JObject.Parse(File.ReadAllText(sourcePath));\n\n        var evidence = new JObject'),
    ('            var targets = new Dictionary<string, RectTransform>',
     '\n            var targets = new Dictionary<string, RectTransform>'),
]:
    text = staged.read_text(encoding="utf-8")
    if old in text:
        staged.write_text(text.replace(old, new), encoding="utf-8", newline="\n")

source = json.loads((HERE / "tips-ui-source.json").read_text(encoding="utf-8"))
tips = next(item for item in source["components"] if item["name"] == "TipsBar")
transition = next(item for item in tips["transitions"] if item["name"] == "in")
tracks = {}
for item in transition["items"]:
    assert item["ease"] == 5 and item["repeat"] == 0 and not item["yoyo"] and not item["path"]
    target = "Backing" if item["name"] == "n4" else "TransientFeedback"
    if item["kind"] == 4:
        component, property = "UnityEngine.UI.Image" if target == "Backing" else "UnityEngine.UI.Text", "m_Color.a"
        start, end = item["from"], item["to"]
    else:
        assert item["kind"] == 0 and not item["from"]["xEnabled"] and item["from"]["yEnabled"]
        component, property = "UnityEngine.RectTransform", "m_AnchoredPosition.y"
        start, end = -item["from"]["y"] * 1.5, -item["to"]["y"] * 1.5
    time, duration = item["time"], item["duration"]
    slope = 2 * (end - start) / duration
    frames = tracks.setdefault((target, component, property), [])
    frames.extend([(time, start, 0, slope), (time + duration, end, 0, 0)])

curves = []
for (path, component, property), frames in sorted(tracks.items()):
    curves.append({"path": path, "component": component, "property": property,
        "preWrapMode": 8, "postWrapMode": 8,
        "keys": [{"time": time, "value": value, "inSlope": in_slope, "outSlope": out_slope,
            "inWeight": 0, "outWeight": 0, "weightedMode": 0, "tangentMode": 0}
            for time, value, in_slope, out_slope in sorted(frames)]})
clip = {"schemaVersion": "animation-clip/1", "frameRate": 60, "loop": False, "curves": curves}
(HERE / "GrowthFeedbackIn.animation.json").write_text(json.dumps(clip, indent=2) + "\n", encoding="utf-8")
assets = HERE / "assets"
assets.mkdir(exist_ok=True)
original_image = ROOT / "extracted-resources/fairygui/Common/images/common_title_25_1.png"
shutil.copyfile(original_image, assets / original_image.name)

manifest = []
patch = []
for staged in sorted(CANDIDATE.rglob("*.cs")):
    relative = staged.relative_to(CANDIDATE).as_posix()
    target = ROOT / relative
    before = target.read_bytes() if target.exists() else b""
    after = staged.read_bytes()
    manifest.append({"target": relative, "staged": staged.relative_to(ROOT).as_posix(),
        "baseSha256": hashlib.sha256(before).hexdigest() if target.exists() else None,
        "newSha256": hashlib.sha256(after).hexdigest()})
    patch.extend(difflib.unified_diff([line + "\n" for line in before.decode("utf-8-sig").splitlines()],
        [line + "\n" for line in after.decode("utf-8-sig").splitlines()],
        fromfile="a/" + relative if target.exists() else "/dev/null", tofile="b/" + relative))
evidence_paths = [
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UITipsBar.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/StartGame.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIForgeView.cs",
    "extracted-resources/assets/data/ui/atlas/common/common_fui.bytes",
    "extracted-resources/fairygui/Common/images/common_title_25_1.png",
    "extracted-resources/fairygui/Common/images/common_title_25_1.json",
    "client/LocalPackages/com.oathx.widget/Runtime/UIWidget.cs",
    "client/LocalPackages/com.oathx.widget/Runtime/IWidget.cs",
    "client/LocalPackages/com.oathx.widget/Runtime/Metadata/MetadataSyncFactory.cs",
    "client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs",
    "client/LocalPackages/com.oathx.unitycli/Editor/Services/UnityCliAnimatorService.cs",
    "client/Assets/WidgetGenerator.dll",
    "client/Assets/WidgetGenerator.dll.meta",
    "client/LocalPackages/com.oathx.widget/WidgetGenerator~/WidgetGenerator/WidgetGenerator.cs",
    "tools/first-battle/fidelity/battle-text-source/independent-public/Tween-EaseType.cs.txt",
    "tools/first-battle/fidelity/battle-text-source/independent-public/Tween-EaseManager.cs.txt",
    "tools/first-battle/fidelity/exact/Transition.reference.cs.txt",
]
report = {"files": manifest, "sourceHashes": {path: hashlib.sha256((ROOT/path).read_bytes()).hexdigest()
    for path in evidence_paths}, "assets": [{"source": (assets/original_image.name).relative_to(ROOT).as_posix(),
        "destination": "Assets/Data/Widgets/Common/Icons/common_title_25_1.png",
        "sha256": hashlib.sha256(original_image.read_bytes()).hexdigest()}],
    "nativeInputs": [{"path": path.relative_to(ROOT).as_posix(), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
        for path in [HERE/"tips-ui-source.json", HERE/"GrowthFeedbackIn.animation.json", HERE/"author.py",
            HERE/"prepare_release.py", HERE/"read_source.py"]],
    "sharedPatchNote": "MiniwowGrowthBattleSetup changes only the feedback branch in OnUpdate; preserve M's other native scopes.",
    "sharedUnityOperated": False, "playerStorageOperated": False,
    "generatedSourcesEdited": False, "acceptancePassed": False}
(HERE / "manifest.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
(HERE / "feedback.patch").write_text("".join(patch), encoding="utf-8", newline="\n")
print(json.dumps({"sourceFiles": len(manifest), "animationCurves": len(curves), "originalSeconds": max(
    item["time"] + item["duration"] for item in transition["items"]), "unityOperated": False}))
