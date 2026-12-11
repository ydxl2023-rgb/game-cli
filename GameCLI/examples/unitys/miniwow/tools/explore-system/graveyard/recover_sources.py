"""Recover the exact original sanctuary UI bundle into an isolated evidence directory."""
import hashlib
import importlib.util
from pathlib import Path
import struct
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
MANIFEST = ROOT / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'
NAME = 'assets_data_ui_atlas_graveyard.bundle'


def main():
    raw = MANIFEST.read_bytes()
    encoded = NAME.encode()
    offset = raw.index(struct.pack('<H', len(encoded)) + encoded) + 2 + len(encoded) + 4
    size = struct.unpack_from('<H', raw, offset)[0]
    md5 = raw[offset + 2:offset + 2 + size].decode()
    filename = NAME.removesuffix('.bundle') + '_' + md5 + '.bundle'
    destination = HERE / 'recovery/research/downloaded-bundles' / filename
    destination.parent.mkdir(parents=True, exist_ok=True)
    if not destination.exists():
        subprocess.run(['curl.exe', '--fail', '--silent', '--show-error', '--retry', '2', '--max-time', '60',
                        'https://res-xqsccc.hy11g.com/WeChat_106_Release/StreamingAssets/' + filename,
                        '--output', str(destination)], check=True)
    assert hashlib.md5(destination.read_bytes()).hexdigest() == md5
    script = ROOT / 'tools/prebattle-fidelity/recover-assets.py'
    spec = importlib.util.spec_from_file_location('existing_selected_asset_recovery', script)
    recovery = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(recovery)
    recovery.ROOT = HERE / 'recovery'
    sys.argv = [str(script), '--manifest', str(MANIFEST), '--base-url',
                'https://res-xqsccc.hy11g.com/WeChat_106_Release', NAME]
    recovery.main()


if __name__ == '__main__':
    main()
