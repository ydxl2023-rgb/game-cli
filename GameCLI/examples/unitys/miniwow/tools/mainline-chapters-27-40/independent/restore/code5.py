"""Check R5 preloads and compare the analyzer's projections to raw sources without running Unity."""
from collections import Counter
import hashlib
from pathlib import Path

from ledger import ROOT, HERE, read, checksum, exported

assert __debug__
client=ROOT/'client'
tool=HERE.parents[1]
logs=client/'Library/GameCLI/MW056'
manifest=tool/'candidates/R5.json'
assert checksum(manifest)=='947d562b986a0ac4b923b7be1eb59131942e3daea84fd28f42bb64001a7e570b'
old=read(tool/'candidates/R4.json')['files']
new=read(manifest)['files']
assert all(checksum(ROOT/k)==v for k,v in new.items())
print('overlay',len(new))
for key in sorted(set(old)|set(new)):
    if old.get(key)!=new.get(key):
        print('change',key)

arch=read(logs/'check-1797511720392-architecture.json')
code=read(logs/'check-1797511720392-Home.json')
print('code',code['status'],Counter((r['rule'],r['severity']) for r in code['issues']))
assert arch['status']=='incomplete' and len(arch['issues'])==9
assert all(r['rule']=='OXA_CONDITIONAL' for r in arch['issues'])
symbols=read(logs/'R5/symbols.json')
assert [p['symbols'] for p in symbols['profiles']]==[[],['UNITY_EDITOR'],['DEVELOPMENT_BUILD']]
count=0
for issue in arch['issues']:
    file=issue['file']
    lines=(client/file).read_bytes().splitlines(keepends=True)
    guards=[i for i,line in enumerate(lines) if line.strip().startswith(b'#if')]
    assert all(lines[i].strip()==b'#if UNITY_EDITOR || DEVELOPMENT_BUILD' for i in guards)
    count+=len(guards)
    hashes=[]
    for profile in symbols['profiles']:
        assert profile['statistics']==dict(files=661,systems=22) and not profile['issues']
        row,=[r for r in profile['changes'] if r['file']==file]
        assert row['guards']==len(guards) and row['original']==checksum(client/file)
        live=True
        projected=[]
        for line in lines:
            tag=line.strip()
            content=line.rstrip(b'\r\n')
            ending=line[len(content):]
            if tag.startswith(b'#if'):
                live=bool(profile['symbols'])
            elif tag==b'#else':
                live=not live
            elif tag==b'#endif':
                live=True
            elif live:
                projected.append(line)
                continue
            projected.append(ending)
        digest=hashlib.sha256(b''.join(projected)).hexdigest()
        assert digest==row['projected'], file
        hashes.append(digest)
    assert hashes[0]!=hashes[1]==hashes[2]
    print(file,len(guards),*[s[:12] for s in hashes])
print('guards',count,'profiles',len(symbols['profiles']))


settlements=exported("HomeSettlement")
for rank in (12,15):
    keys=["RankPath","RankLevelPath","NamePath"]
    current=settlements[str(rank)]
    fields=keys+["Benefit1Path","Benefit2Path"]+(["Benefit3Path"] if current["Benefit3TextID"] else [])
    paths=[current[k] for k in fields]+[settlements[str(rank+1)][k] for k in keys]
    assert all(path and (client/path).is_file() for path in paths)
    print("address check",rank,len(paths))
