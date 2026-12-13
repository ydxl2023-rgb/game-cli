"""Compile only independent test observers into Library against the current editor assemblies."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CACHE = ROOT / "client/Library/GameCLI/HeroSystem"


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def build(label):
    folder = CACHE / label
    assert folder.resolve().is_relative_to(CACHE)
    folder.mkdir(parents=True, exist_ok=False)
    prior = ROOT / "client/Library/GameCLI/RecruitStarterFix/acceptance/observer-preparation-r02/compile.json"
    base = json.loads(prior.read_bytes())["command"]
    command = [arg for arg in base if not arg.startswith("/out:") and not arg.endswith(".cs")]
    references = {arg[11:]: digest(ROOT / arg[11:]) for arg in command if arg.startswith("/reference:")}
    dll = folder / "HeroReview.dll"
    command.append("/out:" + str(dll))
    sources = {}
    for source in [ROOT / "tools/multi-party-battle/acceptance/PartyReviewObserver.cs",
                   ROOT / "tools/multi-party-battle/acceptance/EquipmentReviewObserver.cs",
                   ROOT / "tools/next-capability-batch/acceptance/StageListReviewObserver.cs", *HERE.glob("*.cs")]:
        text = source.read_text(encoding="utf-8-sig")
        if source.name == "PartyReviewObserver.cs":
            # Reuse the exact current raycast, joystick and march probes. MW-068 moved the camp fields.
            text = text.replace("public static class PartyReviewObserver", "public static partial class PartyReviewObserver")
            a = text.index("public static string Gathering()")
            b = text.index("public static string ClickMemberDetails()")
            text = text[:a] + text[a:b].replace("<BattlePassageView>", "<BattleGatheringView>") + text[b:]
            # The confirmation background is covered at its centre. Keep the original raycast and event path.
            a = text.index("private static object Deliver(Button button)")
            text = text[:a] + text[a:].replace("Deliver(Button button)", "Deliver(Button button, Vector2? screen = null)", 1).replace(
                "var point = RectTransformUtility.", "var point = screen ?? RectTransformUtility.", 1)
        if source.name == "EquipmentReviewObserver.cs":
            text = text.replace("<HomeSafeArea>", "<ViewportSafeArea>")
            a = text.index("private static bool ScrollList(")
            b = text.index("var scroll =", a)
            text = text[:a] + """public static bool ScrollList(string listName)
    {
        var page = UnityEngine.Object.FindObjectsOfType<Oathx.Widget.IWidget>()
            .Single(widget => widget.GetType().Name == "UIHero");
        """ + text[b:]
        path = folder / source.name
        path.write_text(text, encoding="utf-8")
        sources[str(source.relative_to(ROOT))] = {"original": digest(source), "compiled": digest(path)}
        command.append(str(path))
    process = subprocess.run(command, cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace")
    result = {"command": command, "sources": sources, "references": references, "exit": process.returncode,
              "stdout": process.stdout, "stderr": process.stderr, "dll": str(dll),
              "sha256": digest(dll) if dll.exists() else None}
    (folder / "compile.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(process.stdout, process.stderr, str(dll), flush=True)
    process.check_returncode()
    return dll


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("label")
    build(parser.parse_args().label)

