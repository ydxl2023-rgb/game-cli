"""Recover the exact original building material programs and particle stream consumers."""
from pathlib import Path
import hashlib,json,sys
HERE=Path(__file__).resolve().parent
SOURCE=Path("D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow")
sys.path.insert(0,str(SOURCE/"research/python-libs"))
import UnityPy,lz4.block
from PIL import Image
from UnityPy.export.ShaderConverter import ShaderProgram
from UnityPy.streams import EndianBinaryReader
read=lambda p:json.loads(p.read_text(encoding="utf-8-sig"))
digest=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
selected={}
def walk(node,root,path=""):
 path+="/"+node["name"]
 if "material" in node:
  material=node["material"];name=material["m_Name"]
  row=selected.setdefault(name,dict(name=name,raw=material,textures=node.get("textures",{}),consumers=[]))
  assert row["raw"]==material
  row["consumers"].append(dict(effect=root,path=path,streams=node["renderer"]["m_VertexStreams"],particle=node.get("particles"),renderer=node["renderer"]))
 for child in node.get("children",[]):walk(child,root,path)
 if "trail" in node:walk(dict(name="@trail",**node["trail"]),root,path)
for node in read(HERE/"world-effects-source.json"):walk(node,node["name"])
assert len(selected)==5
bundles=[Path(row["path"]) for row in read(HERE/"world-effects-imports.json")["bundles"]]
bundles=[p if p.is_absolute() else SOURCE/p for p in bundles]
for path,row in zip(bundles,read(HERE/"world-effects-imports.json")["bundles"]):assert digest(path)==row["sha256"],str(path)
env=UnityPy.load(*map(str,bundles));materials=[o for o in env.objects if o.type.name=="Material"]
shader_path=SOURCE/"extracted-resources/assets/data/shaders/fxshader.shader.json"
shader=read(shader_path)
binary=lz4.block.decompress(bytes(shader["compressedBlob"]),uncompressed_size=shader["decompressedLengths"][0][0])
program=ShaderProgram(EndianBinaryReader(binary,endian="<"),(2022,3,61,1))
folder=HERE/"shader-source";folder.mkdir(exist_ok=True)
for row in selected.values():
 matches=[obj for obj in materials if json.loads(json.dumps(obj.read_typetree()))==row["raw"]]
 assert len(matches)==1,(row["name"],len(matches))
 obj=matches[0];pointer=row["raw"]["m_Shader"]
 row["identity"]=dict(cab=obj.assets_file.name,pathId=str(obj.path_id),shaderCab=str(obj.assets_file.externals[pointer["m_FileID"]-1].path),shaderPathId=str(pointer["m_PathID"]),rawSha256=hashlib.sha256(obj.get_raw_data()).hexdigest())
 assert pointer["m_PathID"]==6343347784163577601
 row["programs"]=[i for i,p in enumerate(program.m_SubPrograms) if set(p.m_Keywords)==set(row["raw"]["m_ValidKeywords"]) and bytes(p.m_ProgramCode).startswith(b"#ifdef VERTEX")]
 assert row["programs"]
 row["samplers"]=[]
 for key,ref in obj.read().m_SavedProperties.m_TexEnvs:
  if ref.m_Texture.path_id and key in row["textures"]:
   texture=ref.m_Texture.read_typetree()
   original=ref.m_Texture.read().image.convert("RGBA")
   native_path=SOURCE/"client"/row["textures"][key]
   recovered=Image.open(native_path).convert("RGBA")
   original_pixels=hashlib.sha256(original.tobytes()).hexdigest()
   recovered_pixels=hashlib.sha256(recovered.tobytes()).hexdigest()
   assert original.size==recovered.size and original_pixels==recovered_pixels,(row["name"],key)
   row["samplers"].append(dict(property=key,destination=row["textures"][key],settings=texture["m_TextureSettings"],textureFields={k:texture[k] for k in ("m_ColorSpace","m_MipCount","m_TextureFormat","m_AlphaIsTransparency") if k in texture},size=list(original.size),originalDecodedMip0RgbaSha256=original_pixels,recoveredPngMip0RgbaSha256=recovered_pixels,recoveredPngSha256=digest(native_path)))
 for index in row["programs"]:(folder/("program-"+str(index)+".glsl")).write_bytes(bytes(program.m_SubPrograms[index].m_ProgramCode))
report=dict(bundles=[dict(path=str(p),sha256=digest(p)) for p in bundles],effectsSourceSha256=digest(HERE/"world-effects-source.json"),portSha256=digest(HERE/"SourceBuildingParticle.shader"),source=str(shader_path),sourceSha256=digest(shader_path),shaderName=shader["m_ParsedForm"]["m_Name"],materials=list(selected.values()),selectedPrograms=sorted({i for r in selected.values() for i in r["programs"]}))
(HERE/"building-shader-audit.json").write_text(json.dumps(report,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
for row in selected.values():print(row["name"],row["programs"],row["raw"]["m_ValidKeywords"],sorted({tuple(c["streams"]) for c in row["consumers"]}))
