"""Read the authored references without writing Unity assets."""
from pathlib import Path
import json, re, struct, hashlib

root=Path(__file__).resolve().parents[2]
client=root/"client"
work=client/"Library/GameCLI/RandomDungeonSystem/assets"
def read(path):
    return path.read_text(encoding="utf8")
def data(name):
    return json.loads(read(work/(name+".json")))
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
def guid(path):
    return re.search(r"^guid: (\w+)$",read(Path(str(path)+".meta")),re.M)[1]
def lines(source,name):
    return re.search(r"^  "+name+r":\n((?:  - [^\n]+\n)+)",source,re.M)[1].splitlines()
def keys(source,name):
    values=[k[0] for k in struct.iter_unpack("<i",bytes.fromhex(re.search(r"^  "+name+r": ([\da-f]+)$",source,re.M)[1]))]
    assert len(set(values))==len(values)
    return values
def verify():
    room=data("room-source")
    bindings=data("bindings")
    target=client/room["rooms"][0]["destination"]
    prefab=read(target)
    sizes={}
    for key,arrays in [
        ("monsterIds",["monsterModels"]),
        ("textModelIds",["textPoints","buffPoints","footPoints","upPoints"]),
        ("nativeModelIds",["nativeMeshPositions","nativeMeshRotations","nativeMeshScales"]),
        ("sourceEffectKeys",["sourceCastEffects","sourceHitEffects","sourceProjectileEffects"])]:
        ids=keys(prefab,key)
        sizes[key]=len(ids)
        for array in arrays:
            values=lines(prefab,array)
            assert len(ids)==len(values),(array,len(ids),len(values))
        for row in bindings["plays" if key=="sourceEffectKeys" else "models"]:
            idx=ids.index(row["id"])
            if key=="monsterIds":
                skeleton=client/"Assets/Data/Scenes/FirstBattle"/row["model"]/"Skeleton.asset"
                assert guid(skeleton) in values[idx]
            if key=="sourceEffectKeys":
                for field,name in zip(arrays,["cast","hit","bullet"]):
                    value=lines(prefab,field)[idx]
                    ref=guid(client/"Assets/Data/Widgets/Battle/RecoveredSkills"/(row[name]+".prefab")) if row[name] else "fileID: 0"
                    assert ref in value,(row["id"],field,value)
    hud=read(client/"Assets/Data/Widgets/Battle/UIFight.prefab")
    idx=lines(hud,"roomPaths").index("  - "+target.relative_to(client).as_posix())
    assert guid(target) in lines(hud,"stageRooms")[idx]
    entry=read(client/"Assets/Data/Widgets/Battle/UIBattleEntry.prefab")
    assert keys(entry,"previewStageIds")==[201001,201002,201003,202001]
    assert len(lines(entry,"qualityPreviews"))==4 and "m_Name: PreviewMonster91004" in entry
    for row in bindings["imports"]:
        assert digest(client/row["destination"])==row["sha256"]
    payload=dict(stage=202001,room=room["rooms"][0]["sourceIdentity"],guid=guid(target),sizes=sizes,
        roomBundles=[dict(name=Path(r["path"]).name,sha256=r["sha256"]) for r in room["bundles"]],
        effectBundles=data("effects-imports")["bundles"],models=bindings["models"],plays=bindings["plays"],
        imports=[dict(path=r["destination"],sha256=r["sha256"]) for r in bindings["imports"]],
        scope="Static serialized references and source identity only")
    Path(__file__).with_name("area2-refs.json").write_text(json.dumps(payload,ensure_ascii=False,indent=2),encoding="utf8")
    print(sizes)
if __name__=="__main__":
    verify()
