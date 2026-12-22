"""Verify packaged SQLite binaries for each requested ABI in an APK or base AAB."""
import hashlib
import json
from pathlib import Path
import sys
import zipfile

package = Path(__file__).resolve().parents[1]
manifest = json.loads((package / 'native-provenance.json').read_text())
expected = {Path(row['binary']).parent.name: row['binarySha256'] for row in manifest['android']['binaries']}
file = Path(sys.argv[1])
abis = sys.argv[2:] or list(expected)
prefix = 'base/lib/' if file.suffix.lower() == '.aab' else 'lib/'
required = {prefix + abi + '/liboathx_sqlite3.so': expected[abi] for abi in abis}
with zipfile.ZipFile(file) as archive:
    paths = [name for name in archive.namelist() if name.endswith('/liboathx_sqlite3.so')]
    if sorted(paths) != sorted(required):
        raise ValueError('SQLite library set mismatch ' + repr(paths))
    for path, digest in required.items():
        actual = hashlib.sha256(archive.read(path)).hexdigest()
        print(path, actual)
        if actual != digest:
            raise ValueError('Packaged SQLite hash mismatch ' + path)
print('PASS Android SQLite payload')
