import sys,json,hashlib
from pathlib import Path
root=Path('client/Library/GameCLI/MW080')
label=sys.argv[1]
assert label in ('hero','land') and __debug__
p=root/('isolated-closeout-'+label)/'home.homeentity.village.json'
assert not (p.parent/'miniwow.db').exists()
raw=p.read_bytes()
v=json.loads(raw)
items=v['items']
assert len(sys.argv)>2
diff={}
for pair in sys.argv[2:]:
    key,amount=pair.split('=')
    assert key in ('83031','70062','70044','31125','31126') and int(amount)>0
    old=items.get(key,0)
    items[key]=old+int(amount)
    diff[key]=[old,items[key]]
out=json.dumps(v,separators=(',',':'),ensure_ascii=False).encode()
original=json.loads(raw)
original['items']=items
assert original==json.loads(out)
(root/(label+'-before-supply.json')).open('xb').write(raw)
(root/(label+'-supply.json')).write_text(json.dumps(dict(before=hashlib.sha256(raw).hexdigest(),after=hashlib.sha256(out).hexdigest(),items=diff)))
p.write_bytes(out)
print(diff)
