"""Build the original battle model/effect inputs and shared Fight table plan in Library only."""
import hashlib
import inspect
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "client/Library/GameCLI/MysticBattle"
CACHE = ROOT / "client/Library/GameCLI/Continuous/cache106"
FX = "Assets/Data/Widgets/Battle/RecoveredSkills"
for folder in ["tools/random-dungeon-system", "tools/battle-system/assets", "tools/hero-system/completion"]:
    sys.path.insert(0, str(ROOT / folder))
from prepare_playback_config import original, exported, monster_speed
from prepare_area2 import model_row, digest
import UnityPy
import audit_shaders


def inputs():
    stages = {x["BattleId"] for x in original("mysticrealmscene").values() if x["BattleId"]}
    stages.update(x["NodeData"][4]["BattleId"] for x in original("mysticrealmresource").values())
    battles = original("battle")
    groups = original("monstergroup")
    monsters = original("monster")
    battle = {k: battles[k] for k in sorted(stages)}
    pools = {k: groups[k]["Monster"] for b in battle.values() for k in b["NormalMonsterGroup"] + b["EliteMonsterGroup"]}
    members = {x["Id"] for group in pools.values() for x in group}
    actors = {k: monsters[k] for k in sorted(members)}
    assert (len(battle), len(pools), len(actors)) == (400, 800, 2800)
    assert all(not x["Skill"] and len(x["Model"]) == 1 for x in actors.values())
    assert all(min(x["Num"] for x in pool) > 0 for pool in pools.values())
    return battle, pools, actors


def bundle(key):
    path, = CACHE.glob(key + "_" + "?" * 32 + ".bundle")
    assert hashlib.md5(path.read_bytes()).hexdigest() == path.stem.split("_")[-1], path
    return path


def extract(name):
    path = bundle("assets_data_spines_" + name)
    base = OUT / "extracted-resources/assets/data/spines" / name
    base.mkdir(exist_ok=True, parents=True)
    for obj in UnityPy.load(str(path)).objects:
        kind = obj.type.name
        if kind == "TextAsset":
            key = obj.peek_name()
            (base / (key + (".txt" if key.endswith(".atlas") else ".bytes"))).write_bytes(
                obj.read().m_Script.encode("utf8", "surrogateescape"))
        elif kind == "Texture2D":
            obj.read().image.save(base / (name + ".png"))
        elif kind == "MonoBehaviour" and obj.peek_name().endswith("_SkeletonData"):
            (base / (name + "_skeletondata.asset.json")).write_text(json.dumps(obj.read_typetree()))
        elif kind in ("GameObject", "Transform", "MeshRenderer"):
            dest = base / "_subassets" / kind / (str(obj.path_id) + "__source.json")
            if kind == "GameObject" and not obj.read().m_Component[0].component.read().m_Father.path_id:
                assert obj.peek_name() == name
                dest = base / (name + ".prefab.json")
            dest.parent.mkdir(exist_ok=True, parents=True)
            dest.write_text(json.dumps(obj.read_typetree()))
    if name == "moster_91_yezhu":
        # The source atlas and page use a shorter stem than the skeleton. ImportModel uses one prefix.
        atlas = (base/"moster_91_yezh.atlas.txt").read_bytes()
        assert atlas.count(b"moster_91_yezh.png") == 1
        (base/(name+".atlas.txt")).write_bytes(atlas.replace(b"moster_91_yezh.png", b"moster_91_yezhu.png"))
    return dict(bundle=path.name, sha256=digest(path))


def measure(names):
    reader = ROOT / "tools/multi-party-battle/b"
    probe = OUT / "measure"
    probe.mkdir(exist_ok=True)
    project = (reader / "NativeGeometry.csproj").read_text().replace("../../../client/", (ROOT/"client").as_posix()+"/")
    (probe / "NativeGeometry.csproj").write_text(project)
    source = (reader / "NativeGeometry.cs").read_text()
    array = "string[] models = { " + ", ".join(map(json.dumps, names)) + " };\n        "
    source = source[:source.index("string[] models")] + array + source[source.index("var records"):]
    source = source.replace("tools/multi-party-battle/b/native-bounds.json", "bounds.json")
    (probe / "NativeGeometry.cs").write_text(source)
    subprocess.run(["dotnet", "run", "--project", str(probe/"NativeGeometry.csproj"), "-c", "Release", "--",
                    str(OUT)], check=True)
    return {r["model"]: r for r in json.loads((OUT/"bounds.json").read_bytes())["models"]}


def model_inputs(actors, imports):
    names = {}
    for k, x in actors.items():
        names.setdefault(x["Model"][0].split("/")[0], k)
    assert len(names) == 120
    records = [extract(name) for name in names]
    (OUT/"models.json").write_text(json.dumps(records, indent=2))
    bounds = measure(names)
    scope = dict(model_row.__globals__, root=OUT)
    exec(inspect.getsource(model_row), scope)
    models = {name: scope["model_row"](k, actors[k], bounds[name], imports) for name, k in names.items()}
    result = []
    for k, x in actors.items():
        prototype = models[x["Model"][0].split("/")[0]]
        row = dict(prototype, id=k, column=x["Column"], monsterQuality=x["MonsterQuality"],
                   isElite=x["MonsterQuality"]["name"] == "Elite")
        if k != prototype["id"]:
            row["aliasFromModelId"] = prototype["id"]
        result.append(row)
    return result


def play_inputs(actors, imports):
    definitions = original("skillplay")
    plays = []
    effects = set()
    for k in sorted({x["AttackPlayId"] for x in actors.values()}):
        p = definitions[k]
        assert len(p["Particles"]) <= 1
        cast = p["Particles"][0]["Name"] if p["Particles"] else ""
        hit = (p["HitParticle"] or {}).get("Name", "")
        bullet = (p["BulletParam"] or {}).get("Particle", "")
        plays.append(dict(id=k, cast=cast, hit=hit, bullet=bullet, boss=False))
        effects.update(filter(None, (cast, hit, bullet)))
    for key in effects:
        bundle("assets_data_effects_prefabs_" + key.replace("/", "_"))
    subprocess.run([sys.executable, "-B", str(ROOT/"tools/prebattle-fidelity/collect-effects.py"), *sorted(effects),
                    "--folder", FX, "--bundle-directory", str(CACHE), "--mesh-identity-paths",
                    "--output-root", str(OUT/"staging"), "--evidence-prefix", str(OUT/"effects")], check=True)
    manifest = json.loads((OUT/"effects-imports.json").read_bytes())
    textures = [ROOT/b["path"] for b in manifest["bundles"]]
    env = UnityPy.load(*map(str, textures))
    samplers = {str(obj.path_id): obj.read_typetree()["m_TextureSettings"] for obj in env.objects
                if obj.type.name == "Texture2D" and str(obj.path_id) in {a["path_id"] for a in manifest["assets"]}}
    for asset in manifest["assets"]:
        path = OUT/"staging/client"/asset["destination"]
        assert asset["sha256"] == digest(path)
        row = dict(asset, source=str(path), kind=asset["type"])
        if asset["type"] == "Texture2D":
            row["sampler"] = samplers[asset["path_id"]]
        imports.append(row)
    scope = dict(vars(audit_shaders), HERE=OUT, SOURCE=ROOT)
    # Two bundles contain byte-identical copies of the built-in material. Validate both shaders as well.
    audit = inspect.getsource(audit_shaders.main).replace("assert len(matches) == 1", """if len(matches) > 1:
            row['duplicateSources'] = [v.assets_file.name for v in matches]
            assert row['name'] == 'Default-ParticleSystem' and len(matches) == 2
            assert len({(v.path_id, v.get_raw_data()) for v in matches}) == 1
            assert len({v.read().m_Shader.deref().get_raw_data() for v in matches}) == 1
            matches = matches[:1]
        assert len(matches) == 1""")
    exec(audit.replace("HERE / 'SourceBattleFoundationParticle.shader'",
         "SOURCE / 'client/Assets/Data/Widgets/Battle/SourceBattleFoundationParticle.shader'"), scope)
    scope["main"]()
    return plays


if __name__ == "__main__":
    assert __debug__
    OUT.mkdir(parents=True, exist_ok=True)
    battles, groups, actors = inputs()
    imports = []
    models = model_inputs(actors, imports)
    plays = play_inputs(actors, imports)
    for asset in imports:
        dest = ROOT/"client"/asset["destination"]
        if dest.exists():
            assert digest(dest) == asset["sha256"], dest
    (OUT/"bindings.json").write_text(json.dumps(dict(models=models, plays=plays, imports=imports)))
    print(len(models), len(plays), len(imports))
