"""Recover only hero157's original delegate representative into Library; never install Assets or write Excel."""
import hashlib
import argparse
import json
import sys
from pathlib import Path

import prepare_resources as common


PRODUCT = common.ROOT
OUTPUT = PRODUCT / "client/Library/GameCLI/HeroSystem/completion/delegate"


def digest(path):
    readable = path if str(path).startswith("\\\\?\\") else Path("\\\\?\\" + str(path))
    return hashlib.sha256(readable.read_bytes()).hexdigest()


def main(request_path=None):
    request_path = request_path or OUTPUT / "resource-request.json"
    output = request_path.parent
    request = json.loads(request_path.read_bytes())
    recovery = Path(request["recoveryCache"])
    work = Path(request["outputRoot"])
    work.mkdir(parents=True, exist_ok=True)
    tool = common.module("delegate_resource_recovery", PRODUCT / "tools/prebattle-fidelity/recover-assets.py")
    tool.ROOT = Path("\\\\?\\" + str(recovery))
    sys.argv = ["recover-assets.py", "--manifest", request["manifest"], "--base-url", request["baseUrl"],
                *request["bundles"]]
    loader = common.UnityPy.load

    def load_verified(*paths):
        environment = loader(*[Path(path).read_bytes() for path in paths])
        seen = set()
        while set(environment.cabs) - seen:
            for key, cab in list(environment.cabs.items()):
                if key not in seen and hasattr(cab, "container"):
                    cab.container.parse_preload_table()
                seen.add(key)
        return environment

    common.UnityPy.load = load_verified
    try:
        tool.main()
    finally:
        common.UnityPy.load = loader
    folder = recovery / "research/downloaded-bundles"
    models = []
    for model in request["models"]:
        name = model["name"]
        bundle = next(folder.glob("assets_data_spines_"+name+"_*.bundle"))
        item = common.native(bundle, model["container"])
        item.update(name=name, heroId=model["heroId"], imports=[])
        for suffix in [".png", ".atlas.txt", ".skel.bytes"]:
            path = recovery / "extracted-resources/assets/data/spines" / name / (name + suffix)
            assert path.is_file(), path
            item["imports"].append(dict(source=str(path), sha256=digest(path),
                destination="Assets/Data/Scenes/FirstBattle/"+name+"/" + path.name))
        skeleton = recovery / "extracted-resources/assets/data/spines" / name / (name+"_skeletondata.asset.json")
        item.update(skeletonScale=json.loads(skeleton.read_bytes())["scale"],
                    skeletonSourceSha256=digest(skeleton), column=0)
        models.append(item)
    collector = PRODUCT / "tools/prebattle-fidelity/collect-effects.py"
    # Retain the successful previous recovery's absolute temporary-file evidence boundary.
    code = collector.read_text(encoding="utf8").replace(
        "path=path.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(path.read_bytes()).hexdigest()",
        "path=str(path), sha256=hashlib.sha256(path.read_bytes()).hexdigest()")
    sys.argv = [str(collector), *request["particles"], "--folder", "Assets/Data/Widgets/Battle/RecoveredSkills",
                "--mesh-identity-paths", "--bundle-directory", str(folder), "--output-root", str(work / "staging"),
                "--evidence-prefix", str(work / "effects")]
    exec(compile(code, str(collector), "exec"), {"__file__": str(collector), "__name__": "__main__"})
    imports = json.loads((work / "effects-imports.json").read_bytes())
    for row in imports["assets"]:
        row["source"] = str(work / "staging/client" / row["destination"])
        assert digest(Path(row["source"])) == row["sha256"]
        installed = PRODUCT / "client" / row["destination"]
        assert not installed.exists() or digest(installed) == row["sha256"], row["destination"]
    provenance = []
    for name in request["bundles"]:
        path = next(folder.glob(name.removesuffix(".bundle") + "_*.bundle"))
        record = Path(str(path) + ".provenance.json")
        source = json.loads(Path("\\\\?\\" + str(record)).read_bytes())
        provenance.append(dict(bundle=str(path), sha256=digest(path), provenance=str(record),
            provenanceSha256=digest(record), md5=source["md5"], crc=source["crc"],
            unityCrc=source["unity_crc"], size=source["size"], manifestSha256=source["manifest_sha256"]))
    report = dict(models=models, plays=request["plays"], particles=request["particles"],
        effectImports=imports, effectSource=str(work / "effects-source.json"),
        effectSourceSha256=digest(work / "effects-source.json"), bundleProvenance=provenance,
        reusedBuffPlays=request.get("reusedBuffPlays", []), reusedHit=request.get("reusedHit"),
        reusedSound=request.get("reusedSound"), reusedEffects=request.get("reusedEffects", {}),
        limits=request.get("limits", request.get("scope")), installed=False, acceptanceClaimed=False)
    (output / "resources-delta.json").write_text(json.dumps(report, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    print(json.dumps(dict(output=str(output / "resources-delta.json"), models=len(models),
        effects=len(request["particles"]), imports=len(imports["assets"]), installed=False)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--request", type=Path)
    main(parser.parse_args().request)
