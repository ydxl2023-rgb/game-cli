"""Read original material-dungeon resources and target identities without touching Unity or formal assets."""
from pathlib import Path
import hashlib
import json
import re
import sys
import struct
import yaml

ROOT=Path(__file__).resolve().parents[3]
OUT=Path(__file__).resolve().parent
CACHE=ROOT/"client/Library/GameCLI/NextCapabilityBatch/c-resource-preparation"
RECOVERY=CACHE/"recovery"
sys.path.insert(0,str(ROOT/"research/python-libs"))
import UnityPy

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def guid(path):
    meta=path if path.suffix==".meta" else path.with_suffix(path.suffix+".meta")
    match=re.search(r"^guid: (\w+)",meta.read_text(encoding="utf8"),re.M)
    return match[1]
def record(path):return dict(path=path.relative_to(ROOT).as_posix(),sha256=sha(path))
def documents(path):
    result={}
    for match in re.finditer(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=^---|\Z)",path.read_text(encoding="utf8"),re.M|re.S):
        data=next(iter(yaml.safe_load(match[3]).values()))
        result[int(match[2])]=dict(kind=int(match[1]),data=data,raw=match[3])
    return result

def main():
    CACHE.mkdir(parents=True,exist_ok=True)
    selected=CACHE/"selected-original-inputs"
    selected.mkdir(exist_ok=True)
    environments=[]
    files={}
    bundles=[]
    for path in sorted((RECOVERY/"research/downloaded-bundles").glob("*.bundle")):
        environment=UnityPy.load(str(path));environments.append(environment)
        for asset in environment.objects:files[asset.assets_file.name]=asset.assets_file
        provenance=json.loads(path.with_suffix(".bundle.provenance.json").read_text(encoding="utf8"))
        bundles.append(dict(**record(path),bytes=path.stat().st_size,url=provenance["url"],manifestSha256=provenance["manifest_sha256"],md5=provenance["md5"],crc=provenance["crc"],unityCrc=provenance["unity_crc"],expectedBytes=provenance["size"]))
    def resolve(file,pointer):
        if pointer["m_PathID"]==0:return None
        target=file
        if pointer["m_FileID"]:
            cab=file.externals[pointer["m_FileID"]-1].path.rsplit("/",1)[-1]
            target=files[cab]
        return target.objects[pointer["m_PathID"]]
    def identity(asset):
        payload=selected/(asset.assets_file.name+"-"+str(asset.path_id)+".serialized.bin")
        if not payload.exists():payload.write_bytes(asset.get_raw_data())
        return dict(cab=asset.assets_file.name,pathId=str(asset.path_id),type=asset.type.name,rawInput=record(payload))
    roots=[]
    for environment in environments:
        for bundle in environment.objects:
            if bundle.type.name!="AssetBundle":continue
            for location,entry in bundle.read_typetree()["m_Container"]:
                if location=="assets/data/models/room/map_11.prefab":
                    obj=resolve(bundle.assets_file,entry["asset"])
                    if obj.type.name=="GameObject":roots.append(obj)
    assert len(roots)==1
    root=roots[0];objects=root.assets_file.objects
    rootTransform=next(resolve(root.assets_file,row["component"]) for row in root.read_typetree()["m_Component"] if resolve(root.assets_file,row["component"]).type.name=="Transform")
    nodes=[];meshes={};materials={}
    def walk(transform,parent):
        data=transform.read_typetree();gameObject=resolve(transform.assets_file,data["m_GameObject"]);go=gameObject.read_typetree();path=parent+"/"+go["m_Name"]
        row=dict(path=path,gameObject=identity(gameObject),transform=identity(transform),position=data["m_LocalPosition"],rotation=data["m_LocalRotation"],scale=data["m_LocalScale"],active=go["m_IsActive"],components=[])
        for item in go["m_Component"]:
            component=resolve(gameObject.assets_file,item["component"])
            if component.type.name=="Transform":continue
            value=component.read_typetree();info=dict(**identity(component))
            if component.type.name=="MeshFilter":
                mesh=resolve(component.assets_file,value["m_Mesh"]);native=mesh.read_typetree();meshes[mesh.path_id]=dict(**identity(mesh),name=native["m_Name"],vertexCount=native["m_VertexData"]["m_VertexCount"],subMeshCount=len(native["m_SubMeshes"]),localBounds=native["m_LocalAABB"]);info["mesh"]={key:meshes[mesh.path_id][key] for key in ["cab","pathId","name"]}
            if component.type.name=="MeshRenderer":
                info["renderState"]={key:value.get(key) for key in ["m_Enabled","m_CastShadows","m_ReceiveShadows","m_SortingLayerID","m_SortingOrder"]};info["materials"]=[]
                for pointer in value["m_Materials"]:
                    material=resolve(component.assets_file,pointer);materials[material.path_id]=material;info["materials"].append(identity(material))
            row["components"].append(info)
        nodes.append(row)
        for child in data["m_Children"]:walk(resolve(transform.assets_file,child),path)
    walk(rootTransform,"")
    materialRows=[];textureRows=[];shaderRows=[]
    metaIndex={}
    for path in (ROOT/"client/Assets").rglob("*.meta"):
        try:metaIndex[guid(path)]=path.with_suffix("")
        except (UnicodeError,TypeError):continue
    for material in materials.values():
        value=material.read_typetree();shader=resolve(material.assets_file,value["m_Shader"]);shaderData=shader.read_typetree();row=dict(**identity(material),name=value["m_Name"],source=value,shader=identity(shader),textures=[])
        originalShader=ROOT/"extracted-resources/assets/data/shaders/uberlit.shader.json";old=json.loads(originalShader.read_text(encoding="utf8"));existingProgram=ROOT/"tools/first-battle/fidelity/exact/source-map-shader/index.json";previous=json.loads(existingProgram.read_text(encoding="utf8"))
        normalizedParsedForm=json.loads(json.dumps(shaderData["m_ParsedForm"]))
        shaderRows.append(dict(**identity(shader),name=shaderData["m_ParsedForm"]["m_Name"],originalExistingJson=record(originalShader),parsedFormMatchesExisting=old["m_ParsedForm"]==shaderData["m_ParsedForm"],jsonNormalizedParsedFormMatchesExisting=old["m_ParsedForm"]==normalizedParsedForm,parsedFormRepresentationNote="UnityPy exposes two shader tag pairs as tuples; the stored JSON exposes them as arrays. JSON normalization compares the same serialized values.",compressedBlobMatchesExisting=bytes(old["compressedBlob"])==bytes(shaderData["compressedBlob"]),existingProgramProof=record(existingProgram),sameKeywordsAsExistingMapPort=set(value["m_ValidKeywords"])==set(previous["material"]["data"]["m_ValidKeywords"]),reuseCandidate=record(ROOT/"client/Assets/Data/Scenes/FirstBattle/Effects/SourceMapUnlit.shader"),reuseCandidateGuid=guid(ROOT/"client/Assets/Data/Scenes/FirstBattle/Effects/SourceMapUnlit.shader"),claim="Static same original shader/program path only; map_11 material uniforms/render state and dynamic output not accepted."))
        for propertyName,tex in value["m_SavedProperties"]["m_TexEnvs"]:
            texture=resolve(material.assets_file,tex["m_Texture"])
            if texture is None:continue
            native=texture.read_typetree();sourceImage=ROOT/"extracted-resources/assets/data/models/room/textures"/(native["m_Name"]+".png");matches=[]
            for target in (ROOT/"client/Assets").rglob(native["m_Name"]+".png"):
                from PIL import Image
                a=Image.open(sourceImage).convert("RGBA");b=Image.open(target).convert("RGBA")
                matches.append(dict(**record(target),guid=guid(target),sameDecodedPixels=a.size==b.size and a.tobytes()==b.tobytes(),importer=record(target.with_suffix(".png.meta"))))
            textureRows.append(dict(**identity(texture),name=native["m_Name"],width=native["m_Width"],height=native["m_Height"],textureFormat=native["m_TextureFormat"],mipCount=native["m_MipCount"],colorSpace=native["m_ColorSpace"],sampler=native["m_TextureSettings"],existingOriginalImage=record(sourceImage),installedCandidates=matches))
            row["textures"].append(dict(property=propertyName,cab=texture.assets_file.name,pathId=str(texture.path_id),name=native["m_Name"],scale=tex["m_Scale"],offset=tex["m_Offset"]))
        materialRows.append(row)
    tables=ROOT/"research/config-study/tables"
    monster={x["ID"]:x for x in json.loads((tables/"tbmonster.json").read_text(encoding="utf8"))}
    originalPlay={x["ID"]:x for x in json.loads((tables/"tbskillplay.json").read_text(encoding="utf8"))}
    groups={x["ID"]:x for x in json.loads((tables/"tbmonstergroup.json").read_text(encoding="utf8"))}
    battle=next(x for x in json.loads((tables/"tbbattle.json").read_text(encoding="utf8")) if x["ID"]==201001)
    ids=[item["Id"] for gid in battle["NormalMonsterGroup"]+battle["EliteMonsterGroup"] for item in groups[gid]["Monster"]]+[battle["MonsterShow"]]
    nativeModels=json.loads((ROOT/"client/Assets/Data/Jsons/Excels/FightModelConfig.bytes").read_text(encoding="utf8"))["data"]
    nativePlays=json.loads((ROOT/"client/Assets/Data/Jsons/Excels/FightPlayConfig.bytes").read_text(encoding="utf8"))["data"]
    laneScriptGuid=guid(ROOT/"client/Assets/Scripts/Systems/BattleEntry/BattleLaneView.cs")
    roomDocs=documents(ROOT/"client/Assets/Data/Scenes/FirstBattle/map_0.prefab")
    lane=next(x["data"] for x in roomDocs.values() if x["data"].get("m_Script",{}).get("guid")==laneScriptGuid)
    for field in ["monsterIds","sourceEffectKeys"]:
        if isinstance(lane[field],str):lane[field]=[x[0]for x in struct.iter_unpack("<i",bytes.fromhex(lane[field]))]
    monsterRows=[];playRows=[]
    for mid in ids:
        model=monster[mid]["Model"][0].split("/")[0];folder=ROOT/"client/Assets/Data/Scenes/FirstBattle"/model;original=ROOT/"extracted-resources/assets/data/spines"/model
        aliases=[int(key) for key in nativeModels if int(key)in monster and monster[int(key)]["Model"]==monster[mid]["Model"]]
        monsterRows.append(dict(id=mid,sourceModel=monster[mid]["Model"],sourceAttackPlayId=monster[mid]["AttackPlayId"],sourceSkillIds=monster[mid]["Skill"],previewOnly=mid==battle["MonsterShow"],identityRegisteredInFightModel=str(mid)in nativeModels,identityRegisteredInCurrentRoom=mid in lane["monsterIds"],installedExactSkin=folder.exists(),existingAliases=aliases,originalPayloads=[record(original/(model+suffix)) for suffix in [".atlas.txt",".skel.bytes",".png"]],installedChain=[dict(**record(path),guid=guid(path)) for path in folder.glob("*") if path.is_file()and path.suffix!=".meta"]))
    for playId in sorted({monster[mid]["AttackPlayId"] for mid in ids}):
        index=lane["sourceEffectKeys"].index(playId) if playId in lane["sourceEffectKeys"] else None;effects={}
        for field in ["sourceCastEffects","sourceHitEffects","sourceProjectileEffects"]:
            ref=lane[field][index] if index is not None else {};target=metaIndex.get(ref.get("guid"));effects[field]=dict(reference=ref,target=record(target)if target else None)
        playRows.append(dict(id=playId,source=originalPlay[playId],formal=nativePlays.get(str(playId)),registeredSourceEffects=index is not None,effects=effects))
    scenePath=ROOT/"client/Assets/Scenes/Home.unity";home=documents(scenePath);gos={key:x["data"] for key,x in home.items() if "m_Component"in x["data"]};trs={key:x["data"] for key,x in home.items() if "m_Father"in x["data"]};originalScenePath=ROOT/"tools/main-scene/scene.json";originalScene=json.loads(originalScenePath.read_text(encoding="utf8"));tax=[]
    def nodePath(id):
        node=trs[id];parent=node["m_Father"]["fileID"];return (nodePath(parent)if parent in trs else "")+"/"+gos[node["m_GameObject"]["fileID"]]["m_Name"]
    for tid,transform in trs.items():
        go=gos[transform["m_GameObject"]["fileID"]]
        if go["m_Name"]not in ["TaxPoint1","TaxPoint2"]:continue
        incoming=[]
        for id,document in home.items():
            if re.search(r"\{fileID: "+str(tid)+r"\}",document["raw"]):incoming.append(dict(localFileId=str(id),classId=document["kind"],references=[line.strip()for line in document["raw"].splitlines()if "{fileID: "+str(tid)+"}"in line]))
        origin=next(x for x in originalScene["nodes"]if x["name"]==go["m_Name"])
        parents=[];parent=transform["m_Father"]["fileID"]
        while parent in trs:
            item=trs[parent];parents.append(dict(path=nodePath(parent),position=item["m_LocalPosition"],rotation=item["m_LocalRotation"],scale=item["m_LocalScale"]));parent=item["m_Father"]["fileID"]
        tax.append(dict(name=go["m_Name"],sceneGuid=guid(scenePath),gameObjectLocalFileId=str(transform["m_GameObject"]["fileID"]),transformLocalFileId=str(tid),path=nodePath(tid),localPosition=transform["m_LocalPosition"],ancestors=parents,originalNode=origin,originalScene=record(originalScenePath),incomingReferences=incoming,hasSerializedMonoBehaviourReference=any(x["classId"]==114 for x in incoming)))
    inputs=[tables/name for name in ["tbbattle.json","tbmonster.json","tbmonstergroup.json","tbskillplay.json"]]+[ROOT/"client/Assets/Data/Jsons/Excels/FightModelConfig.bytes",ROOT/"client/Assets/Data/Jsons/Excels/FightPlayConfig.bytes",ROOT/"client/Assets/Data/Scenes/FirstBattle/map_0.prefab"]
    result=dict(scope="Bounded offline C original input preparation only; no runtime, formal scene or economy implementation",inputs=[record(path)for path in inputs],bundles=bundles,root=dict(**identity(root),container="assets/data/models/room/map_11.prefab"),nodes=nodes,meshes=list(meshes.values()),materials=materialRows,textures=textureRows,shaders=shaderRows,sourceBattle=battle,monsters=monsterRows,plays=playRows,taxPoints=tax,homeScene=record(scenePath),homeSceneMeta=record(scenePath.with_suffix(".unity.meta")),restrictions=["No Unity operation or formal Assets/config write","Resource existence and static shader path are not 201001 runtime acceptance","No discovery/expiry/ticket commit/refund/wave allocation/gold distribution/tax rate/unknown Drop policy inferred"])
    (OUT/"material-dungeon-resource-inventory.json").write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    print(json.dumps(dict(nodes=len(nodes),meshes=len(meshes),materials=len(materialRows),textures=len(textureRows),shaderCount=len(shaderRows),originalBundles=len(bundles),monsterAppearances=len(monsterRows),plays=len(playRows),taxPoints=len(tax)),ensure_ascii=False))

if __name__=="__main__":main()
