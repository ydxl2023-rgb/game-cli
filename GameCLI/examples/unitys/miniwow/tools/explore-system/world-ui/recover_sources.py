"""Recover only missing exploration assets through the existing verified downloader."""
from pathlib import Path
import importlib.util
import hashlib
import json
import struct
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("explore_recovery",
                                             ROOT / "tools/prebattle-fidelity/recover-assets.py")
recovery = importlib.util.module_from_spec(spec)
spec.loader.exec_module(recovery)
recovery.ROOT = HERE / "recovery"
names = ["assets_data_ui_background_map_" + str(index) + "_0.bundle" for index in range(3, 14)]
names += ["assets_data_models_ui_worldmap.bundle", "assets_data_models_room.bundle",
          "assets_data_models_room_material.bundle", "assets_data_models_room_mesh.bundle",
          "assets_data_models_room_textures.bundle", "assets_data_spines_caiji_cao.bundle",
          "assets_data_spines_caiji_kuang.bundle", "assets_data_spines_e_zhandou_somke_1.bundle"]
tables = ROOT / "research/config-study/tables"
monsters = {row["ID"]: row for row in json.loads((tables / "tbmonster.json").read_text(encoding="utf-8"))}
events = json.loads((tables / "tbadventureevent.json").read_text(encoding="utf-8"))
models = [monsters[row["TypeEffect"]["MonsterId"]]["Model"][0].split("/")[0]
          for row in events if row["EventType"]["value"] == 1]
names += ["assets_data_spines_" + name + ".bundle" for name in models]
names += ["assets_data_spines_e_tansuo_yun_1.bundle"]
names += ["assets_data_ui_atlas_mapicon.bundle"]
names += ["assets_data_models_explore" + suffix + ".bundle"
          for suffix in ("", "_material", "_mesh", "_textures")]
manifest = ROOT / "research/chapter-two-original/DefaultPackage_106.202611191278.bytes"
raw = manifest.read_bytes()
destination = recovery.ROOT / "research/downloaded-bundles"
destination.mkdir(parents=True, exist_ok=True)


def download(name):
    encoded = name.encode()
    offset = raw.index(struct.pack("<H", len(encoded)) + encoded) + 2 + len(encoded) + 4
    length = struct.unpack_from("<H", raw, offset)[0]
    md5 = raw[offset + 2:offset + 2 + length].decode()
    filename = name.removesuffix(".bundle") + "_" + md5 + ".bundle"
    path = destination / filename
    if not path.exists():
        subprocess.run(["curl.exe", "--fail", "--silent", "--show-error", "--retry", "2",
                        "--max-time", "60", "https://res-xqsccc.hy11g.com/WeChat_106_Release/StreamingAssets/"
                        + filename, "--output", str(path)], check=True)
    if hashlib.md5(path.read_bytes()).hexdigest() != md5:
        raise ValueError("Original manifest MD5 mismatch " + filename)


with ThreadPoolExecutor(max_workers=4) as pool:
    list(pool.map(download, names))
sys.argv = [str(ROOT / "tools/prebattle-fidelity/recover-assets.py"),
            "--manifest", str(ROOT / "research/chapter-two-original/DefaultPackage_106.202611191278.bytes"),
            "--base-url", "https://res-xqsccc.hy11g.com/WeChat_106_Release", *names]
recovery.main()
