"""Compile independent MW-070 observers into Library only after the candidate and lease.

Reuses the established compiler invocation and exact prior geometry helpers; it does
not modify an old observer, the product Assets, its assemblies, or the video backend.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
CACHE = ROOT / "client/Library/GameCLI/HeroCompletion/independent-observers"


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def build(label):
    folder = CACHE / label
    assert folder.resolve().is_relative_to(CACHE.resolve())
    folder.mkdir(parents=True, exist_ok=False)
    prior = ROOT / "client/Library/GameCLI/RecruitStarterFix/acceptance/observer-preparation-r02/compile.json"
    base = json.loads(prior.read_bytes())["command"]
    command = [arg for arg in base if not arg.startswith("/out:") and not arg.endswith(".cs")]
    references = {arg[11:]: digest(ROOT / arg[11:]) for arg in command if arg.startswith("/reference:")}
    dll = folder / "CompletionReview.dll"
    command.append("/out:" + str(dll))
    originals = [ROOT / "tools/multi-party-battle/acceptance/PartyReviewObserver.cs",
        ROOT / "tools/multi-party-battle/acceptance/EquipmentReviewObserver.cs",
        ROOT / "tools/next-capability-batch/acceptance/StageListReviewObserver.cs",
        ROOT / "tools/hero-system/acceptance/HeroReviewObserver.cs",
        *sorted(HERE.glob("CompletionReviewObserver*.cs")), HERE / "CompletionPlaybackDriver.cs",
        HERE / "CompletionPlaybackDriver.Closing.cs", HERE / "ClosingNative.cs", HERE / "FrozenProjectileReplay.cs"]
    originals = list(dict.fromkeys(originals))
    sources = {}
    for source in originals:
        body = source.read_text(encoding="utf-8-sig")
        if source.name == "PartyReviewObserver.cs":
            body = body.replace("public static class PartyReviewObserver", "public static partial class PartyReviewObserver")
            a, b = body.index("public static string Gathering()"), body.index("public static string ClickMemberDetails()")
            body = body[:a] + body[a:b].replace("<BattlePassageView>", "<BattleGatheringView>") + body[b:]
            a = body.index("private static object Deliver(Button button)")
            body = body[:a] + body[a:].replace("Deliver(Button button)", "Deliver(Button button, Vector2? screen = null)", 1).replace(
                "var point = RectTransformUtility.", "var point = screen ?? RectTransformUtility.", 1)
        if source.name == "EquipmentReviewObserver.cs":
            body = body.replace("<HomeSafeArea>", "<ViewportSafeArea>")
            a, b = body.index("private static bool ScrollList("), body.index("var scroll =", body.index("private static bool ScrollList("))
            body = body[:a] + """public static bool ScrollList(string listName)
    {
        string owner = listName == "Heroes" || listName == "Entries" ? "UIBlacksmith" : "UIHero";
        var page = UnityEngine.Object.FindObjectsOfType<Oathx.Widget.IWidget>()
            .Single(widget => widget.GetType().Name == owner);
        """ + body[b:]
        target = folder / source.name
        target.write_text(body, encoding="utf-8")
        sources[source.relative_to(ROOT).as_posix()] = {"original": digest(source), "compiled": digest(target)}
        command.append(str(target))
    process = subprocess.run(command, cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace")
    result = {"command": command, "sources": sources, "references": references,
        "compilerTemplate": str(prior), "compilerTemplateSha256": digest(prior),
        "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
        "dll": str(dll), "sha256": digest(dll) if dll.exists() else None}
    (folder / "compile.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(process.stdout, process.stderr, str(dll), flush=True)
    process.check_returncode()
    return dll


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("label")
    parser.add_argument("--execute-under-transferred-lease", action="store_true")
    args = parser.parse_args()
    assert args.execute_under_transferred_lease, "Wait for frozen candidate and sole Unity lease."
    build(args.label)
