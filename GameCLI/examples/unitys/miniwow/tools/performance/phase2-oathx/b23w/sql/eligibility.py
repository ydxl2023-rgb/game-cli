"""Read-only prerequisite screen. A match would require separate provenance checks before staging."""
from collections import Counter
from pathlib import Path
import hashlib
import json
import re
import sys

here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parents[3]/'save-db'))
import history

config=Path('D:/mwb23w/client/Assets/Data/Jsons/Excels')
files={}
def read(name):
    file=config/('Blacksmith'+name+'Config.bytes')
    files[file.name]=history.digest(file)
    return json.loads(file.read_bytes())['data']

def scan():
    setting=read('Setting')['60002']
    recipes=read('Recipe')
    levels=read('Enhance')
    required=setting['EnhanceMapID']
    assert required==7
    counts=Counter(files=0,unlocked=0,eligibleWorn=0,eligibleShelf=0,materials=0)
    candidates=[]
    for path in history.CONTINUOUS.glob('*/*/checkpoints/*.json'):
        counts['files']+=1
        with path.open('rb') as file:
            head=file.read(262144)
            # Skip only an unambiguous flat array of integer area IDs without the required ID.
            row=re.search(rb'unlockedAreas\\":(\[[0-9,]+\])',head)
            if row and required not in json.loads(row[1]):
                continue
            raw=head+file.read()
        village=json.loads(json.loads(raw)[history.VILLAGE])
        if required not in village['explore']['unlockedAreas']:
            continue
        counts['unlocked']+=1
        candidates.append(hashlib.sha256(raw).hexdigest())
        for slot in ['equipped','armor','rings','shelf']:
            parts=village['blacksmith'][slot]
            for item in parts.values() if isinstance(parts,dict) else parts:
                recipe=item['recipeId']
                number=recipe*100+item['level']
                following=levels.get(str(number+1))
                if not recipes[str(recipe)]['UpgradeLib'] or not following:
                    continue
                if following['RecipeID']!=recipe or following['Level']!=item['level']+1:
                    continue
                counts['eligibleShelf' if slot=='shelf' else 'eligibleWorn']+=1
                need=levels[str(number)]
                if all(village['items'].get(str(k),0)>=v for k,v in zip(need['NeedItems'],need['NeedAmounts'])):
                    counts['materials']+=1
    return dict(counts=counts,area=required,config=files,uniqueUnlocked=len(set(candidates)),
                unlockedFileSet=hashlib.sha256('\n'.join(sorted(candidates)).encode()).hexdigest())

if __name__=='__main__':
    assert not sys.flags.optimize
    result=scan()
    print(result)
    with (here/'eligibility.json').open('x') as output:
        json.dump(result,output,indent=2)
