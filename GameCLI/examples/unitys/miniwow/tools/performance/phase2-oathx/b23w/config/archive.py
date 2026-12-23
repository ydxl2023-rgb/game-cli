"""Archive whitelisted startup measurements only. Never copy saves or preferences."""
import csv
import hashlib
from pathlib import Path
import sys
import zipfile

from verify import batch,here,root


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def add(tag, folder):
    files = ('startup.tsv configuration.tsv foreground.tsv values.tsv cache13.tsv warm13.tsv '
             'steps.tsv notes.tsv game.log frames.bin system.csv launch.json verified.json provenance.json').split()
    if (folder/'pts.tsv').exists():
        files += ['pts.tsv']
    files += sorted(file.name for file in folder.glob('game*.mp4'))
    archive = batch/'raw/configArchive'/(tag+'.zip')
    with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED) as z:
        for name in files:
            z.write(folder/name,name)
            yield tag, (folder/name).relative_to(root).as_posix(), digest(folder/name)
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
    yield tag, archive.relative_to(batch).as_posix(), digest(archive)


if __name__=='__main__':
    (batch/'raw/configArchive').mkdir()
    with (here/'evidence.csv').open('x',newline='') as fp:
        output = csv.writer(fp)
        output.writerow(('tag','file','sha256'))
        for tag in sys.argv[1:]:
            folder = root/tag
            if (folder/'previous').is_dir():
                output.writerows(add(tag,folder/'previous'))
                output.writerows(add(tag+'hot',folder))
            else:
                output.writerows(add(tag,folder))
