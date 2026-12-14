from pathlib import Path
import json, hashlib, sys
root = Path(__file__).resolve().parents[2]
out = root / "client/Library/GameCLI/RandomDungeonSystem/assets"
sys.path.insert(0,str(root / "research/python-libs"))
import UnityPy


def read(path):
    return path.read_text(encoding="utf-8")


def source(name):
    return {r["ID"]:r for r in json.loads(read(root / "research/config-study/tables" / ("tb"+name+".json")))}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def one(paths):
    path, = paths
    return path


def transform(folder, obj):
    key = obj["m_Component"][0]["component"]["m_PathID"]
    return json.loads(read(one((folder/"Transform").glob(str(key)+"__*.json"))))


def model_row(identity, row, bounds, imports):
    name = row["Model"][0].split("/")[0]
    base = root/"extracted-resources/assets/data/spines"/name
    folder = base/"_subassets"
    objects = [json.loads(read(path)) for path in (folder/"GameObject").glob("*.json")]
    renderer_path = one((folder/"MeshRenderer").glob("*.json"))
    renderer_id = int(renderer_path.name.split("__")[0])
    mesh = transform(folder, one(obj for obj in objects if any(
        part["component"]["m_PathID"]==renderer_id for part in obj["m_Component"])))
    children = {i["m_PathID"] for i in transform(folder,json.loads(read(base/(name+".prefab.json"))))["m_Children"]}
    assert children=={obj["m_Component"][0]["component"]["m_PathID"] for obj in objects}
    mounts = {obj["m_Name"]: transform(folder,obj)["m_LocalPosition"] for obj in objects}
    assert bounds["binarySha256"] == digest(base/(name+".skel.bytes"))
    assert {"attack","battle_idle","hit","run"} <= {anim["name"] for anim in bounds["clips"]}
    for suffix in [".png",".atlas.txt",".skel.bytes"]:
        path = base/(name+suffix)
        imports.append(dict(source=str(path),destination="Assets/Data/Scenes/FirstBattle/"+name+"/"+path.name,
                            kind="Spine",sha256=digest(path)))
    return dict(id=identity,model=name,aliasFromModelId=0,mesh=dict(position=mesh["m_LocalPosition"],
        scale=mesh["m_LocalScale"],rotation=mesh["m_LocalRotation"], components=[dict(type="MeshRenderer",
        tree=dict(m_SortingOrder=json.loads(read(renderer_path))["m_SortingOrder"]))]),
        skeletonScale=bounds["scale"],displayHeight=bounds["bounds"][3]*mesh["m_LocalScale"]["y"],
        text=mounts["Text"],center=mounts["hit_2"],foot=mounts["hit_1"],up=mounts["hit_3"],
        column=row["Column"],isElite=row["MonsterQuality"]["name"]=="Elite",isBoss=False)


def main():
    battle=source("battle")
    stage=battle[202001]
    monsters=source("monster")
    groups=source("monstergroup")
    skills=source("skillplay")
    ids=[r["Id"] for key in ("NormalMonsterGroup","EliteMonsterGroup") for j in stage[key]
         for r in groups[j]["Monster"]]
    assert len(ids)==7 and monsters[stage["MonsterShow"]]["Model"]==monsters[ids[0]]["Model"]
    bounds={r["model"]:r for r in json.loads(read(Path(__file__).parent/"native-bounds-202001.json"))["models"]}
    scenery=json.loads(read(out/"room-source.json"))
    assert scenery["rooms"][0]["name"]==stage["Scene"]
    imports=scenery["imports"]
    models=[model_row(i,monsters[i],bounds[monsters[i]["Model"][0].split("/")[0]],imports) for i in ids]
    plays=[]
    for identity in ids:
        p=skills[monsters[identity]["AttackPlayId"]]
        assert len(p["Particles"])<=1
        plays.append(dict(id=p["ID"],cast=p["Particles"][0]["Name"] if p["Particles"] else "",
                          hit=(p["HitParticle"] or {}).get("Name",""),bullet=(p["BulletParam"] or {}).get("Particle","")))
    effects=json.loads(read(out/"effects-imports.json"))
    tex=one(root.glob("research/downloaded-bundles/assets_data_effects_textures_*.bundle"))
    env=UnityPy.load(str(tex))
    samplers={str(obj.path_id):obj.read_typetree()["m_TextureSettings"] for obj in env.objects
              if obj.type.name=="Texture2D" and str(obj.path_id) in {a["path_id"] for a in effects["assets"]}}
    for asset in effects["assets"]:
        path=out/"effect-staging/client"/asset["destination"]
        assert asset["sha256"]==digest(path)
        if (root/"client"/asset["destination"]).is_file():
            assert asset["sha256"]==digest(root/"client"/asset["destination"])
            continue
        imports.append(dict(asset,source=str(path),kind="Texture2D",sampler=samplers[asset["path_id"]]))
    data=dict(models=models,plays=plays,imports=imports,buffs=[],existingRooms=[dict(path="Assets/Data/Scenes/Battle/map_14.prefab")],
              preview=stage["MonsterShow"],offset=(stage["Transform"][0]-battle[201001]["Transform"][0])*1.5,
              scale=stage["Transform"][1]/battle[201001]["Transform"][1])
    (out/"bindings.json").write_text(json.dumps(data,indent=2),encoding="utf-8")
    print(len(imports),len(models),len(plays))


if __name__=="__main__":
    main()
