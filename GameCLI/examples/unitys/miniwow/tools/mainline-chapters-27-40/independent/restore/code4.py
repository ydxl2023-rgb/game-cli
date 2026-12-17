"""Check R4 preloads and compare the analyzer's projections to raw sources without running Unity."""
from collections import Counter
import hashlib
from pathlib import Path

from ledger import ROOT, HERE, read, checksum, exported

assert __debug__
client=ROOT/'client'
tool=HERE.parents[1]
logs=client/'Library/GameCLI/MW056'
manifest=tool/'candidates/R4.json'
assert checksum(manifest)=='0951d9ccf37a13194d1a1abce83d9d792d5848cb53fb81847d19931526cab2df'
old=read(tool/'candidates/R3.json')['files']
new=read(manifest)['files']
assert all(checksum(ROOT/k)==v for k,v in new.items())
print('overlay',len(new))
for key in sorted(set(old)|set(new)):
    if old.get(key)!=new.get(key):
        print('change',key)

arch=read(logs/'check-1797510537838-architecture.json')
code=read(logs/'check-1797510537838-all.json')
print('code',code['status'],Counter((r['rule'],r['severity']) for r in code['issues']))
assert arch['status']=='incomplete' and len(arch['issues'])==9
assert all(r['rule']=='OXA_CONDITIONAL' for r in arch['issues'])
symbols=read(logs/'R4/symbols.json')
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

rewards=exported('TaskRewardDisplay')
tasks=exported('Task')
levels=exported('HomeBuildingLevel')
recipes=exported('BlacksmithRecipe')
formulas=exported('HomeBuildingFormula')
settlements=exported('HomeSettlement')
def check(label,paths):
    paths=set(paths)
    missing=[x for x in paths if not x or not (client/x).is_file()]
    print(label,len(paths),'missing',len(missing),missing[:4])
    assert not missing
addresses=[]
for i in range(1,41):
    for j in exported('TaskChapter')[str(i)]['TaskIDs']:
        for reward in tasks[str(j)]['Rewards']:
            row=rewards[str(reward['Id'])]
            addresses += [row[k] for k in ('IconPath','QualityFramePath') if row[k]]
check('reward sprites',addresses)
addresses=[]
for row in levels.values():
    if row['BuildingID'] not in (60002,60003,60016):
        continue
    following=levels.get(str(row['ID']+1))
    if not following:
        continue
    for i in set(following['NormalFormula'])-set(row['NormalFormula']):
        addresses.append(formulas[str(i)]['IconPath'])
        if str(i) in recipes:
            addresses.extend(recipes[str(i)][k] for k in ('IconPath','QualityFramePath'))
check('shop sprites',addresses)
check('settlement sprites',[row[k] for row in settlements.values() for k in ('RankPath','RankLevelPath','NamePath') if row[k]])
