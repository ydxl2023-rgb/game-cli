"""Scatter small clusters on legal verges. Seed only. The editable scene owns later adjustments."""
import random, json, math, base64
from pathlib import Path
rand=random.Random(121033)
route=json.loads(Path('client/Assets/Data/Levels/Chapter001/Route.bytes').read_text(encoding='utf-8-sig'))
t=route['terrain']
grid=bytearray(base64.b64decode(t['cells']))
def point(p):
    return (p['x'],p['z'])
posts=[point(t['start'])]
for s in route['stages']:
    c=s['camps'][0]
    posts += [point(c['entry'])]+[point(m['point']) for m in c['monsters']]
items=[]
def disk(r):
    return [(x,y) for x in range(-r,r+1) for y in range(-r,r+1) if x*x+y*y<=r*r]
def place(name,X,Z,r=1,yaw=None,resource=-1,spread=4):
    opts=disk(spread*2)
    opts.sort(key=lambda p:p[0]**2+p[1]**2)
    for i,j in opts:
        x,z=int(X*2)+i,int(Z*2)+j
        if not r+2<=x<=253-r or not r+2<=z<=253-r:continue
        if any((x-u)**2+(z-v)**2<(r+4)**2 for u,v in posts):continue
        if any(grid[x+a+256*(z+b)] not in (1,3,4,7) for a,b in disk(r+1)):continue
        if resource>=0 and not any(grid[x+a+256*(z+b)]==2 for a,b in disk(9)) and spread>5:continue
        for a,b in disk(r):grid[x+a+(z+b)*256]|=128
        items.append(dict(kind=name,x=x,z=z,r=r,yaw=rand.randrange(360) if yaw is None else yaw,id=resource))
        return
    print('no fit',name,X,Z)
# Purposeful clusters around the landmarks, out of the combat lanes.
for name,coords in {
 'HayBales':[(11,10,2,12),(13,22,2,-12),(6,29,2,13),(11,30,2,-4),(15,35,2,10)],
 'Fence':[(10,15,2,18),(9,18,2,18),(6,22,2,0),(33,43,2,83),(31,49,2,83)],
 'Signpost':[(22,6,1,-25),(30,34,1,-35),(13,50,1,-25),(45,80,1,-40),(81,65,1,-16),(96,38,1,5)],
 'FallenHall':[(34,12,4,-34),(8,41,4,26),(56,55,4,45),(24,99,4,6),(74,42,4,20),(107,83,4,-30),(84,111,4,29),(118,94,4,13)],
 'BrokenArch':[(39,18,4,-30),(43,64,4,19),(48,94,4,44),(72,69,4,12),(89,102,4,-19),(115,85,4,18)],
 'RuinedInn':[(46,49,6,21),(29,112,6,-22),(108,12,6,-50)],
 'RuinedShop':[(35,55,5,-21),(76,32,5,25),(77,97,5,18)],
 'RuinedTent':[(38,69,4,16),(103,87,4,-25),(116,45,4,24)],
 'Grave':[(25+i%3*2,91+i//3*2,1,10+i*4) for i in range(6)],
 'Deadwood':[(13,55,3),(17,53,2),(28,54,3),(34,61,2),(19,73,3),(24,88,3),(44,100,3),(82,106,3),(86,92,2),(110,89,3)],
 'CrystalOre':[(88,26,2),(86,24,1),(98,18,2),(110,21,2),(116,34,3),(114,36,2),(115,61,2),(100,56,2),(98,54,1),(90,34,1)],
 'Palisade':[(76,86,2,30),(80,91,2,-26),(88,91,2,-18),(91,91,2,-18),(96,85,2,65),(94,75,2,-40),(108,97,2,25),(114,98,2,25)],
 'Barrel':[(20,35),(29,37),(26,58),(47,96),(54,70),(70,70),(82,58),(83,56),(86,48),(108,62),(95,84),(99,115)],
 'Crate':[(14,26),(12,27),(29,67),(30,63),(83,48),(83,50),(86,56),(79,54),(110,65),(104,57),(99,88),(98,114)]
}.items():
    for pos in coords:place(name,*pos)
crops={'BerryLeaves':0,'Peacebloom':77001,'Silverleaf':81015,'Earthroot':81017,'Mageroyal':81019,'Briarthorn':81020,'Marigold':81021,'Mushroom':81003}
for name,coords in {
 'BerryLeaves':[(20,4),(27,19),(19,40),(27,53),(14,74),(46,75),(77,71),(91,48),(109,41),(99,93),(109,111)],
 'Peacebloom':[(13,6),(17,22),(29,42),(40,72),(82,62),(106,48)],
 'Silverleaf':[(14,44),(15,58),(48,83),(75,66),(79,37),(95,99)],
 'Earthroot':[(27,13),(22,49),(92,21),(104,39),(114,56)],
 'Mageroyal':[(31,75),(43,91),(83,75),(93,88),(108,102)],
 'Briarthorn':[(34,34),(26,73),(31,98),(80,84),(103,93)],
 'Marigold':[(12,14),(22,25),(40,41),(88,55),(99,68)],
 'Mushroom':[(18,47),(31,59),(18,70),(45,86),(86,33),(92,68)]
}.items():
    for pos in coords:place(name,*pos,1,None,crops[name],6)
for i in range(155):
    x=rand.randrange(3,253);z=rand.randrange(3,253)
    if grid[x+z*256]!=1:continue
    if i%2 and not any(grid[x+dx+256*(z+dz)]!=1 for dx,dz in disk(3)):continue
    place('Bush',x/2,z/2,rand.choice([1,2]),spread=1)
cover=[]
for i in range(1850):
    x,z=rand.randrange(7,249),rand.randrange(7,249)
    tile=grid[x+z*256]
    if tile not in (1,4):continue
    edge=any(grid[x+a+(z+b)*256]!=1 for a,b in disk(5))
    if not edge and rand.random()<.85:continue
    if any((x-p)**2+(z-q)**2<17 for p,q in cover):continue
    cover.append((x,z))
    kind='Rushes' if tile==4 else rand.choice(['Meadow','Fern','Meadow','Fern','Fern'])
    items.append(dict(kind=kind,x=x,z=z,r=0,yaw=rand.randrange(360),id=-1,scale=rand.uniform(.58,1.15)))
    if len(cover)>=320:break
Path('client/Library/GuardWork/placement.json').write_text(json.dumps(items))
from collections import Counter
print(Counter(x['kind'] for x in items))
