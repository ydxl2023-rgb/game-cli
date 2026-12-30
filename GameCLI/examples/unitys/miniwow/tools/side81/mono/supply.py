"""Supply only missing forging inputs on the hash-verified, staged legacy copy."""
from hashlib import sha256
import json
from pathlib import Path
import sys

root = Path(sys.argv[1]).resolve()
profile = root / "checkpoint"
path = profile / "home.homeentity.village.json"
assert root.parent == (Path(__file__).resolve().parents[3] / "client/Library/GameCLI/Side81/mono").resolve()
assert not (profile / "miniwow.db").exists()
provenance = json.loads((root / "provenance.json").read_bytes())
assert path.resolve() == path and sha256(path.read_bytes()).hexdigest() == provenance['files'][path.name]
source = json.loads(path.read_bytes())
def config(name):
    return json.loads((Path("Assets/Data/Jsons/Excels") / (name+"Config.bytes")).read_bytes())['data']

heroes = [int(x) for x in sys.argv[2].split(',')] if len(sys.argv)>2 and sys.argv[2] else [source['heroId']]
inputs = {}
recipes = config("BlacksmithRecipe")
costs = config("BlacksmithCost")
for hero in heroes:
    trade = config('BlacksmithHero')[str(hero)]['Trade']
    recipe, = [r for r in recipes.values() if r['Slot']==1 and r['Trade']==trade and r['Quality']==4 and r['UpgradeLib'] and r['Tier']==6]
    key = str(recipe['PaperID'])
    inputs[key] = inputs.get(key,0)+1
    for cost in costs.values():
        if cost["RecipeID"] == recipe["ID"]:
            key = str(cost['ItemID'])
            inputs[key] = inputs.get(key,0)+cost["Amount"]
delta = {}
for key, amount in inputs.items():
    have = source['items'].get(key,0)
    if have < amount:
        delta[key] = [have, amount]
        source['items'][key] = amount
path.write_text(json.dumps(source,ensure_ascii=False,separators=(',',':')),encoding='utf8')
assert json.loads(path.read_bytes()) == source
for name,digest in provenance['files'].items():
    if name != path.name:
        assert sha256((profile / name).read_bytes()).hexdigest() == digest
print(json.dumps(dict(heroes=heroes,inputs=delta,after=sha256(path.read_bytes()).hexdigest())))
