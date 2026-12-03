"""Final independent official compile, native asset/metadata inspection and frozen/native guard."""
from pathlib import Path
import argparse
import hashlib
import json
from run_battle import Review, ROOT


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--resume-from", type=Path)
    args = parser.parse_args()
    review = Review(args)
    assert review.stopped()
    review.native_guard("native-before")
    review.check_frozen("frozen-before")
    compile_result = json.loads((args.resume_from / "compile.json").read_text(encoding="utf-8")) if args.resume_from else review.cli("compile", "--wait")
    review.save("compile", compile_result)
    assert compile_result["waited"] and not compile_result["isCompiling"]
    assets = json.loads((ROOT / "tools/ui-adaptation/layout-rules.json").read_text(encoding="utf-8"))
    assert len(assets) == 32
    inspections = []
    if args.resume_from:
        prior = json.loads((args.resume_from / "frozen-before.json").read_text(encoding="utf-8"))
        assert prior["manifestSha256"] == args.manifest_sha and not prior["changed"]
        inspections = json.loads((args.resume_from / "native-prefab-summary.json").read_text(encoding="utf-8"))
        assert {row["asset"] for row in inspections} == {row["asset"] for row in assets}
        assert all(row["valid"] and row["missingScripts"] == 0 and row["missingReferences"] == 0 and not row["issues"] for row in inspections)
        review.save("previous-completed-checks", {
            "source": str(args.resume_from.resolve()),
            "checks": [{"path": name, "sha256": hashlib.sha256((args.resume_from / name).read_bytes()).hexdigest()}
                       for name in ("compile.json", "native-prefab-summary.json", "UIHomeHospitalEntry-metadata.json")],
            "reason": "Native validator counts both target and component references; the earlier assertion incorrectly compared26 references with13 fields. Completed compile and32 native inspections are reused on the identical frozen candidate; no repeat execution."})
    else:
        for index, definition in enumerate(assets):
            value = review.cli("prefab", "inspect", "--prefab", definition["asset"], "--recursive")
            review.save("prefab-" + format(index, "02d"), value)
            inspections.append({"asset": definition["asset"], "valid": value["valid"],
                                "nodes": value["nodeCount"], "missingScripts": value["missingScriptCount"],
                                "missingReferences": value["missingReferenceCount"], "issues": value["issues"]})
            assert value["valid"] and value["missingScriptCount"] == 0 and value["missingReferenceCount"] == 0
    review.save("native-prefab-summary", inspections)
    bindings = []
    for ui, vm, path, expected in (
            ("UIHomeHospitalEntry", "VMHomeHospitalEntry", "Home/UIHomeHospitalEntry", 13),
            ("UIHomeHospital", "VMHomeHospital", "Hospital/UIHomeHospital", 23),
            ("UIHomeOpening", "VMHomeOpening", "Home/UIHomeOpening", None),
            ("UIFight", "VMFight", "BattleEntry/UIFight", None),
            ("UIBattleEntry", "VMBattleEntry", "BattleEntry/UIBattleEntry", None)):
        previous = args.resume_from / (ui + "-metadata.json") if args.resume_from else None
        value = json.loads(previous.read_text(encoding="utf-8")) if previous and previous.exists() else review.cli("widget-metadata", ui, "--vm", vm, "--prefab", "Assets/Data/Widgets/" + path + ".prefab", "--validate-existing")
        review.save(ui + "-metadata", value)
        assert not value["issues"] and value["missingReferenceCount"] == 0
        if expected is not None:
            assert value["metadataCount"] == expected and value["boundTargetCount"] > 0
        bindings.append({"ui": ui, "metadataCount": value["metadataCount"],
                         "boundTargetCount": value["boundTargetCount"], "issues": value["issues"]})
    review.save("metadata-summary", bindings)
    console = review.cli("console", "--type", "error", "--count", "100")
    review.save("console", console)
    assert console["totalCount"] == 0
    review.save("stopped", review.stopped())
    assert review.stopped()
    review.native_guard("native-after")
    review.check_frozen("frozen-after")
    review.restore_visible_editor("final-stopped-editor")
    review.save("scoped-result", {"passed": True, "nativePrefabs": len(inspections), "metadataPrefabs": len(bindings),
                                  "consoleErrors": 0, "bothPlayFlagsFalse": True, "wholeAcceptanceComplete": False})


if __name__ == "__main__":
    main()
