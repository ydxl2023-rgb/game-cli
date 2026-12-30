"""Local MW-079 inventory using Pillow and UnityPy. No downloads or Unity writes."""
import csv
import hashlib
import json
import os
import re
import stat
import struct
import zlib
from collections import defaultdict
from pathlib import Path

from PIL import Image
import UnityPy
from check import ROOT, table, index

HERE = Path(__file__).resolve().parent
ARCHIVE = ROOT / "extracted-resources"
PACKAGE = ARCHIVE / "game-cache/StreamingAssets/DefaultPackage_106.202611191278.bytes"


def write(name, columns, rows):
    with (HERE / name).open("w", encoding="utf-8-sig", newline="") as out:
        writer = csv.writer(out, lineterminator="\n")
        writer.writerow(columns)
        writer.writerows(rows)


def verify(row):
    path = ROOT / row["restored_path"]
    if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest() != row["sha256"]:
        raise ValueError(path)
    return path


def inspect_archive():
    records = json.loads((ARCHIVE / "path-manifest.json").read_text(encoding="utf8"))["files"]
    png = {}
    effects = []
    for r in records:
        name = r["restored_path"]
        if "/fairygui/" in name and name.endswith(".png"):
            png.setdefault("ui://" + name.split("/")[2] + "/" + Path(name).stem, []).append(r)
        if "/effects/anim/" in name and "relic" in name.lower():
            verify(r)
            effects.append(name)
        if name.lower().endswith(".mp4") and "relic" in name.lower():
            print("Video SHA256 checked", verify(r).name)
    print("Animation and controller archive files verified", len(effects))
    items = index(table("item"), "Id")

    def icon(url):
        record, = png[url]
        path = verify(record)
        with Image.open(path) as image:
            image.load()
            return [record["restored_path"], image.width, image.height, record["sha256"]]

    rows = []
    for row in table("relic"):
        frag = row["FragNum"]["Id"]
        if row["Icon"] != items[frag]["Icon"]:
            raise ValueError(f"Distinct fragment icon {frag}")
        rows.append([row["ID"], frag, *icon(row["Icon"])])
    for material in (190001, 190002, 190003, 190004, 190009):
        rows.append([material, "", *icon(items[material]["Icon"])])
    write("icons.csv", ["id", "fragment_id", "local_png", "width", "height", "sha256"], rows)
    print("Verified PNG rows", len(rows))


def regular_files():
    def visit(folder):
        with os.scandir(folder) as entries:
            for entry in entries:
                info = entry.stat(follow_symlinks=False)
                if getattr(info, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT:
                    continue
                if entry.is_dir(follow_symlinks=False):
                    if entry.name != ".git":
                        yield from visit(entry.path)
                elif entry.is_file(follow_symlinks=False):
                    yield entry.path, info.st_size
    prefix = chr(92)*2 + "?" + chr(92) if os.name == "nt" else ""
    yield from visit(prefix + str(ROOT))


def inspect_cache():
    raw = PACKAGE.read_bytes()
    # Same field order as tools/prebattle-fidelity/recover-assets.py.
    sizes = defaultdict(dict)
    pattern = (rb"(?:assets_data_[a-z0-9_]*relic[a-z0-9_]*|assets_data_effects_"
               rb"(?:materials|textures|models)|share_assets_data_effects_anim|unityshaders)\.bundle")
    for match in re.finditer(pattern, raw):
        if struct.unpack_from("<H", raw, match.start()-2)[0] != len(match.group()):
            raise ValueError(match.group())
        offset = match.end() + 4
        values = []
        for _ in range(2):
            length, = struct.unpack_from("<H", raw, offset)
            offset += 2
            values.append(raw[offset:offset+length].decode())
            offset += length
        size, = struct.unpack_from("<q", raw, offset)
        md5, crc = values
        sizes[size][md5] = [match.group().decode(), size, crc, []]
    if sum(map(len, sizes.values())) != 30:
        raise ValueError("Unexpected package inventory")
    for filename, size in regular_files():
        if size not in sizes:
            continue
        path = Path(filename)
        try:
            data = path.read_bytes()
        except PermissionError:
            print("Locked candidate", path)
            continue
        entry = sizes[size].get(hashlib.md5(data).hexdigest())
        if entry and struct.pack("<I", zlib.crc32(data)).hex() == entry[2]:
            entry[3].append(Path(*path.parts[len(ROOT.parts):]).as_posix())
    rows = sorted((name, size, len(found), "|".join(sorted(found)))
                  for group in sizes.values() for name, size, _, found in group.values())
    write("cache.csv", ["manifest_entry", "bytes", "verified_copies", "local_paths"], rows)
    print("Matching bundles", sum(bool(r[2]) for r in rows), "/", len(rows))
    available = {name for name, _, count, _ in rows if count}
    dependencies = []
    for name, _, count, paths in rows:
        if not count:
            raise FileNotFoundError(name)
        env = UnityPy.load(str(ROOT / paths.split("|")[0]))
        bundle, = [obj.read() for obj in env.objects if obj.type.name == "AssetBundle"]
        missing = set(bundle.m_Dependencies) - available
        if missing:
            raise ValueError((name, missing))
        entries = sorted(env.container.keys()) if "relic" in name else []
        if name == "assets_data_ui_atlas_relic.bundle":
            if {Path(k).name for k in entries} != {"relic_fui.bytes", "relic_atlas0.png"}:
                raise ValueError(entries)
        dependencies.append([name, "|".join(bundle.m_Dependencies), "|".join(entries)])
    write("dependencies.csv", ["bundle", "dependencies", "relic_container_entries"], dependencies)


if __name__ == "__main__":
    inspect_archive()
    inspect_cache()
