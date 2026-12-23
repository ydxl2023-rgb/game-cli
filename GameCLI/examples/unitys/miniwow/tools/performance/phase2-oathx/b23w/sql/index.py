"""Inventory all SQL attempts including the preserved failure and the separate injection case."""
from pathlib import Path
import csv
import json
import hashlib
import sys

here=Path(__file__).resolve().parent
catalog=Path('C:/MWB23w')

def rows():
    for folder in sorted(catalog.glob('sql*')):
        if not folder.is_dir():
            continue
        assert folder.name.isalnum() and folder.resolve()==folder
        assert (folder/'verified.json').exists()
        for side in ['before','after']:
            guard=here.parent/'raw'/(folder.name+side+'.json')
            assert json.loads(guard.read_bytes())['match']
            yield folder.name,'guard/'+guard.name,guard
        for file in sorted(folder.iterdir()):
            if file.is_file():
                assert file.resolve().parent==folder
                yield folder.name,file.name,file
    for file in sorted((here.parent/'raw/sql1').iterdir()):
        if file.is_file():
            yield 'sqltask','snapshot/'+file.name,file

if __name__=='__main__':
    assert not sys.flags.optimize
    output=[]
    for tag,name,path in rows():
        with path.open('rb') as stream:
            output.append([tag,name,path.stat().st_size,hashlib.file_digest(stream,'sha256').hexdigest()])
    with (here/'attempts.csv').open('x',newline='') as file:
        writer=csv.writer(file,lineterminator='\n')
        writer.writerow(['case','file','bytes','sha256'])
        writer.writerows(output)
    print(len(output),'files',sorted(set(row[0] for row in output)))
