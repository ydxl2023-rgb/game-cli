"""Reproduce and check the Android SQLite binaries on Windows with NDK r23b."""
import hashlib
import io
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import urllib.request
import zipfile

ROOT = Path(__file__).resolve().parent
URL = 'https://www.sqlite.org/2026/sqlite-amalgamation-3540100.zip'
SHA256 = '0a9c8e34352dad46006aa82836d5383bff9dc6bc9ce5a60553c05aa30e6ad1f9'
TARGETS = {'armeabi-v7a': 'armv7a-linux-androideabi23', 'arm64-v8a': 'aarch64-linux-android23'}
NAME = 'liboathx_sqlite3.so'


def build(ndk, archive):
    if 'Pkg.Revision = 23.1.7779620' not in (ndk / 'source.properties').read_text():
        raise ValueError('Use Android NDK r23b')
    tools = ndk / 'toolchains/llvm/prebuilt/windows-x86_64/bin'
    if hashlib.sha256(archive).hexdigest() != SHA256:
        raise ValueError('SQLite archive digest mismatch')
    symbols = set(re.findall(r'EntryPoint = "(sqlite3_\w+)"',
                             (ROOT.parent / 'Runtime/SqliteNative.cs').read_text()))
    with tempfile.TemporaryDirectory() as temp:
        folder = Path(temp)
        src = zipfile.ZipFile(io.BytesIO(archive)).read('sqlite-amalgamation-3540100/sqlite3.c')
        (folder / 'sqlite3.c').write_bytes(src)
        for abi, target in TARGETS.items():
            subprocess.run([tools / 'clang.exe', '--target=' + target, '-shared', '-fPIC', '-O2',
                            '-DSQLITE_THREADSAFE=1', '-DSQLITE_OMIT_LOAD_EXTENSION=1',
                            '-Wl,-z,max-page-size=16384', '-Wl,-z,common-page-size=16384',
                            '-Wl,-z,relro,-z,now,--no-undefined,-Bsymbolic,-soname,' + NAME,
                            '-Wl,--build-id=sha1', '-s', 'sqlite3.c', '-lm', '-o', NAME],
                           cwd=folder, check=True)
            output = subprocess.check_output([tools / 'llvm-readelf.exe', '-W', '-l', '-d',
                                              '--dyn-syms', NAME], cwd=folder, text=True)
            exports = set(re.findall(r'GLOBAL\s+DEFAULT\s+\d+\s+(sqlite3_\w+)', output))
            if not symbols or symbols - exports:
                raise ValueError('Missing SQLite exports ' + str(symbols - exports))
            segments = [line.split() for line in output.splitlines() if line.strip().startswith('LOAD ')]
            if not segments or any(int(row[-1], 16) < 16384 for row in segments):
                raise ValueError('Expected ELF alignment >= 16 KiB')
            linked = re.findall(r'Shared library: \[(.*?)\]', output)
            if set(linked) - {'libc.so', 'libdl.so', 'libm.so'}:
                raise ValueError(linked)
            data = (folder / NAME).read_bytes()
            destination = ROOT / abi / NAME
            destination.parent.mkdir(exist_ok=True)
            if destination.exists() and data != destination.read_bytes():
                raise ValueError('Rebuild differs from ' + str(destination))
            if not destination.exists():
                destination.write_bytes(data)
            print(abi, len(data), hashlib.sha256(data).hexdigest(), len(symbols), 'exports verified',
                  linked, 'alignment', [row[-1] for row in segments])


if __name__ == '__main__':
    build(Path(sys.argv[1]), Path(sys.argv[2]).read_bytes() if len(sys.argv) > 2
          else urllib.request.urlopen(URL, timeout=90).read())
