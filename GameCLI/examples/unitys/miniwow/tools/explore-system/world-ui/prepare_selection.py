"""Recover the original current-area effect into Library, never into the frozen candidate."""
from pathlib import Path
import argparse
import hashlib
import json
import struct
import subprocess
import sys
import zlib


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, required=True)
    args = parser.parse_args()
    root = args.project.resolve()
    here = Path(__file__).resolve().parent
    destination = here / "selection-inputs/research/downloaded-bundles"
    destination.mkdir(parents=True, exist_ok=True)
    manifest = root / "research/chapter-two-original/DefaultPackage_106.202611191278.bytes"
    raw = manifest.read_bytes()
    name = "assets_data_effects_prefabs_e_ui_tansuoditu_1.bundle"
    needle = name.encode()
    index = raw.index(struct.pack("<H", len(needle)) + needle) + 2 + len(needle)
    unity_crc = struct.unpack_from("<I", raw, index)[0]
    index += 4
    values = []
    for _ in range(2):
        size = struct.unpack_from("<H", raw, index)[0]
        index += 2
        values.append(raw[index:index + size].decode())
        index += size
    md5, crc = values
    size = struct.unpack_from("<q", raw, index)[0]
    filename = name.removesuffix(".bundle") + "_" + md5 + ".bundle"
    path = destination / filename
    url = "https://res-xqsccc.hy11g.com/WeChat_106_Release/StreamingAssets/" + filename
    if not path.exists():
        subprocess.run(["curl.exe", "--fail", "--silent", "--show-error", "--retry", "2",
                        "--max-time", "60", url, "--output", str(path)], check=True)
    data = path.read_bytes()
    if len(data) != size or hashlib.md5(data).hexdigest() != md5 or struct.pack("<I", zlib.crc32(data)).hex() != crc:
        raise ValueError("Original selection-effect bundle differs from the original manifest")
    provenance = dict(url=url, manifestSha256=hashlib.sha256(raw).hexdigest(), md5=md5,
                      crc=crc, unityCrc=unity_crc, size=size, sha256=hashlib.sha256(data).hexdigest())
    (destination / (filename + ".provenance.json")).write_text(json.dumps(provenance, indent=2), encoding="utf8")
    subprocess.run([sys.executable, str(root / "tools/prebattle-fidelity/collect-effects.py"),
                    "e_ui_tansuoditu_1", "--folder", "Assets/Data/Widgets/Explore/Selection",
                    "--bundle-directory", str(destination), "--output-root", str(here / "selection-inputs"),
                    "--evidence-prefix", str(here / "selection-effect")], check=True)


if __name__ == "__main__":
    main()
