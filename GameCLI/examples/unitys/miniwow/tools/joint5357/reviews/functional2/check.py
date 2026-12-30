from pathlib import Path
import hashlib,json,csv
p=Path("tools/joint5357")
r1,r2=[json.loads((p/f"R{n}.json").read_bytes())["files"] for n in (1,2)]
sha=lambda f:hashlib.file_digest(open(f,"rb"),"sha256").hexdigest()
print(len(r1),len(r2),[f for f in r1 if r1[f]!=r2.get(f)])
assert len(r2)==5546
for f,h in r2.items():assert sha(f)==h,f
print('R2 hashes PASS')
for f,h in r1.items():
 if h==r2.get(f):continue
 src=[z for z in (p/'reviews').glob('*R1/**/'+Path(f).name) if sha(z)==h]
 print(f,src)
 assert src
print("R1 preserved")
