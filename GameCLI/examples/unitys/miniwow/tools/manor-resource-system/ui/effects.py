"""Read native Manor animation streams and stage original emitters for Unity's prefab importer."""
from pathlib import Path
import hashlib
import json
import struct
import subprocess
import sys
import zlib

ROOT = Path(__file__).resolve().parents[3]
CACHE = ROOT / "client/Library/GameCLI/Continuous/cache106"
OUTPUT = ROOT / "client/Library/GameCLI/ManorSystem"
sys.path.insert(0, str(ROOT / "research/python-libs"))
import UnityPy


def effects():
    names = ["e_ui_zhufu_shengji_1", "e_scene_manor_ziyuanshuaxin_1",
             "e_ui_lingdishengji_1", "e_ui_lingdishengji_long_1"]
    subprocess.run([sys.executable, "tools/prebattle-fidelity/collect-effects.py", *names,
                    "--folder", "Assets/Data/Widgets/Manor/Effects", "--mesh-identity-paths",
                    "--bundle-directory", str(CACHE), "--output-root", str(OUTPUT / "staging"),
                    "--evidence-prefix", "client/Library/GameCLI/ManorSystem/fx"], cwd=ROOT, check=True)



def tracks(obj):
    row = obj.read_typetree()
    muscle = row["m_MuscleClip"]
    clip = muscle["m_Clip"]["data"]
    stream = clip["m_StreamedClip"]
    assert not clip["m_DenseClip"]["m_CurveCount"]
    data = struct.pack("<%dI" % len(stream["data"]), *stream["data"])
    raw = [[] for _ in range(stream["curveCount"])]
    pos = 0
    while pos < len(data):
        time, count = struct.unpack_from("<fi", data, pos)
        pos += 8
        for _ in range(count):
            index, a, b, c, value = struct.unpack_from("<i4f", data, pos)
            pos += 20
            if time < 0:
                raw[index].append((0, 0, 0, 0, value))
            else:
                if time == 0:
                    raw[index].clear()
                raw[index].append((time, a, b, c, value))
    paths = {zlib.crc32(name.encode()):name for name in ("res", "case", "", *map(str, range(1, 8)))}
    curves = []
    index = 0
    for binding in row["m_ClipBindingConstant"]["genericBindings"]:
        assert binding["typeID"] == 4
        attr = binding["attribute"]
        path = paths.get(binding["path"])
        for axis in "xyzw" if attr == 2 else "xyz":
            if path is not None and axis in "xy" and attr in (1, 3) and index < len(raw):
                keys = []
                for k, (t, a, b, c, value) in enumerate(raw[index]):
                    slope = c
                    if k:
                        start, a0, b0, c0, _ = raw[index][k-1]
                        dt = t - start
                        slope = (3 * a0 * dt + 2 * b0) * dt + c0
                    keys.append([t, value, slope, c])
                assert keys and keys[0][0] == 0
                curves.append(dict(path=path, kind=attr, axis=axis, keys=keys))
            elif path == "case" and axis in "xy" and attr == 3:
                value = clip["m_ConstantClip"]["data"][index-len(raw)]
                curves.append(dict(path=path, kind=attr, axis=axis, keys=[[0, value, 0, 0]]))
            index += 1
    assert index == len(raw) + len(clip["m_ConstantClip"]["data"])
    return dict(name=row["m_Name"], duration=muscle["m_StopTime"], curves=curves,
                id=str(obj.path_id), sha256=hashlib.sha256(obj.get_raw_data()).hexdigest())


def animation():
    paths = [next(CACHE.glob(glob + ".bundle")) for glob in
             ("assets_data_scenes_manor_466*", "assets_data_scenes_manor_textures_*",
              "assets_data_scenes_manor_anim_*", "share_assets_data_effects_anim_e_scene_manor_ziyuanxiru_1_*")]
    env = UnityPy.load(*map(str, paths))
    clips = {}
    lanes = {}
    textures = {}
    for obj in env.objects:
        if obj.type.name == "AnimationClip" and obj.peek_name() not in ("a_manor_dian_2", "a_manor_point_1"):
            clips[obj.peek_name()] = tracks(obj)
        if obj.type.name != "Transform":
            continue
        node = obj.read()
        name = node.m_GameObject.read().m_Name
        if name not in ["xian_"+str(i) for i in range(6)]:
            continue
        lane = []
        for i in range(3):
            line = node.m_Children[i].read()
            controller = line.m_GameObject.read().m_Component[1].component.read().m_Controller.read_typetree()
            dots = []
            for ref in line.m_Children:
                dot = ref.read()
                child, = dot.m_Children
                pic = child.read()
                sprite = pic.m_GameObject.read().m_Component[1].component.read().m_Sprite.read()
                key = sprite.m_Name
                if key not in textures:
                    path = OUTPUT / (key + ".png")
                    sprite.image.save(path)
                    textures[key] = hashlib.sha256(path.read_bytes()).hexdigest()
                dots.append(dict(name=dot.m_GameObject.read().m_Name, image=key,
                                 x=dot.m_LocalPosition.x, y=dot.m_LocalPosition.y,
                                 width=sprite.m_Rect.width/sprite.m_PixelsToUnits,
                                 height=sprite.m_Rect.height/sprite.m_PixelsToUnits,
                                 sx=pic.m_LocalScale.x, sy=pic.m_LocalScale.y,
                                 z=pic.m_LocalRotation.z, w=pic.m_LocalRotation.w))
            assert len(dots) == 7 and controller["m_Name"] == ("a_manor_dian_1" if i == 0 else "a_manor_dian_3")
            lane.append(dots)
        lanes[name] = lane
    assert len(lanes) == 6 and len(clips) == 10
    document = dict(clips=clips, lanes=lanes, textures=textures,
                    sources={path.name:hashlib.sha256(path.read_bytes()).hexdigest() for path in paths})
    (OUTPUT / "motion.json").write_text(json.dumps(document, allow_nan=False, indent=1), encoding="utf8")
    print("Animations", {k:len(v["curves"]) for k,v in clips.items()}, textures)


if __name__ == "__main__":
    effects()
    animation()

