"""Author the original village result through the installed UnityCLI asset commands."""
import argparse
import datetime
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[2]
CLIENT = ROOT / "client"
PREFAB = "Assets/Data/Widgets/Home/UIHomeSettlementUpgrade.prefab"
NAME = "UIHomeSettlementUpgrade"
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--layout", action="store_true", help="Regenerate only the new result page, never the existing main page.")
parser.add_argument("--animations", action="store_true")
args = parser.parse_args()
evidence = CLIENT / "Library/GameCLI/ChapterThree" / (datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-presentation")
evidence.mkdir(parents=True, exist_ok=False)


def cli(*arguments):
    process = subprocess.run([str(CLIENT / "Library/UnityCLI/UnityCLI.exe"), "--project", str(CLIENT),
        "--format", "json", *arguments], capture_output=True, text=True, encoding="utf-8", timeout=120)
    value = json.loads(process.stdout)
    with (evidence / "unity.jsonl").open("a", encoding="utf-8") as output:
        output.write(json.dumps({"args": arguments, "result": value}, ensure_ascii=False) + "\n")
    assert value["ok"], {"args": arguments, "result": value}
    return value["data"]


def modify(path, component, property_name, value):
    return cli("modify", "--asset", PREFAB, "--path", path, "--component", component,
        "--property", property_name, "--value", str(value))


def visit(node, parent=""):
    path = (parent + "/" if parent else "") + node["name"]
    if node["element"] in ["Image", "Text"]:
        component = "Image" if node["element"] == "Image" else "UnityEngine.UI.Text"
        modify(path, component, "m_RaycastTarget", "false")
        if node["element"] == "Text":
            modify(path, component, "m_FontData.m_Font", "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf")
    for child in node.get("children", []):
        visit(child, path)


assert cli("console", "--type", "error", "--count", "80")["totalCount"] == 0
if args.layout:
    subprocess.run(["python", str(Path(__file__).with_name("presentation-source") / "derive_global_layout.py")], check=True)
    arguments = ["ugui", NAME, "--json", str(Path(__file__).with_name(NAME + ".json")),
        "--manifest", str(Path(__file__).with_name(NAME + ".materials.json")), "--prefab", PREFAB, "--no-scene-replace"]
    cli(*arguments, "--dry-run")
    cli(*arguments)
    layout = json.loads(Path(__file__).with_name(NAME + ".json").read_text(encoding="utf-8"))
    visit(layout["nodes"][0])
    for path in [NAME, NAME + "/ResultCloseClick"]:
        for property_name, value in [("m_AnchorMin.x", 0), ("m_AnchorMin.y", 0), ("m_AnchorMax.x", 1),
            ("m_AnchorMax.y", 1), ("m_AnchoredPosition.x", 0), ("m_AnchoredPosition.y", 0),
            ("m_SizeDelta.x", 0), ("m_SizeDelta.y", 0)]:
            modify(path, "RectTransform", property_name, value)
    for property_name, value in [("m_AnchorMin.x", .5), ("m_AnchorMin.y", .5), ("m_AnchorMax.x", .5),
        ("m_AnchorMax.y", .5), ("m_AnchoredPosition.x", 0), ("m_AnchoredPosition.y", 0)]:
        modify(NAME + "/ResultContent", "RectTransform", property_name, value)
    for property_name, value in [("m_AnchorMin.y", 0), ("m_AnchorMax.y", 0), ("m_AnchoredPosition.y", 300)]:
        modify(NAME + "/ResultContent/CloseHint", "RectTransform", property_name, value)
    for property_name, value in [("m_Color.r", 0), ("m_Color.g", 0), ("m_Color.b", 0), ("m_Color.a", .8)]:
        modify(NAME + "/ResultCloseClick", "Image", property_name, value)
    cli("widget-metadata", NAME, "--vm", "VMHomeSettlementUpgrade", "--prefab", PREFAB, "--dry-run")
    cli("widget-metadata", NAME, "--vm", "VMHomeSettlementUpgrade", "--prefab", PREFAB)

if args.animations:
    subprocess.run(["python", str(Path(__file__).with_name("presentation-source") / "build_animation_inputs.py")], check=True)
    inputs = CLIENT / "Library/GameCLI/ChapterThree/animation-inputs"
    setup = json.loads((inputs / "native-setup.json").read_text(encoding="utf-8"))
    for asset in setup["assets"]:
        for kind, key, path in [("clip", "clipInput", asset["clipPath"]),
            ("controller", "controllerInput", asset["controllerPath"])]:
            arguments = ["animator", kind, "import-json", "--" + kind, path, "--json", str(inputs / asset[key])]
            cli(*arguments, "--dry-run")
            cli(*arguments)
        for host in asset["animatorHosts"]:
            path = NAME + ("/" + host if host else "")
            cli("components", "add", "--asset", PREFAB, "--path", path, "--component", "Animator")
            modify(path, "Animator", "m_Controller", asset["controllerPath"])
        print("Authored " + asset["key"], flush=True)
    for host in setup["canvasGroups"]:
        cli("components", "add", "--asset", PREFAB, "--path", NAME + "/" + host, "--component", "CanvasGroup")

# Original FunctionLabel_2 n11 uses the source's deep brown tint under its pale caption.
layout = json.loads(Path(__file__).with_name(NAME + ".json").read_text(encoding="utf-8"))
def tint(node, parent=""):
    path = (parent + "/" if parent else "") + node["name"]
    if node["name"] in ["Benefit1n11", "Benefit2n11", "Benefit3n11"]:
        for channel, value in [("r", 14 / 255), ("g", 10 / 255), ("b", 9 / 255)]:
            modify(path, "Image", "m_Color." + channel, value)
    for child in node.get("children", []):
        tint(child, path)
tint(layout["nodes"][0])
assert cli("console", "--type", "error", "--count", "80")["totalCount"] == 0
cli("save")
print(str(evidence), flush=True)
