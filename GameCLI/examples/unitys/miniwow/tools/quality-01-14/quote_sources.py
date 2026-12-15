"""Read only candidate grants and saved inventories. Does not mutate or replay any archive."""
import json
import re
from pathlib import Path

root = Path(__file__).resolve().parents[2] / 'client'
tables = root / 'Assets/Data/Jsons/Excels'


def rows(name):
    return json.loads((tables / (name + 'Config.bytes')).read_bytes())['data']


priced = {row['ID'] for row in rows('BlacksmithMaterial').values() if row['BuyoutPrice'] > 0}
recipes = {row['RecipeID'] for row in rows('BlacksmithCost').values() if row['ItemID'] in priced}
definitions = rows('BlacksmithRecipe')
shops = rows('BlacksmithShop')
papers = set()
for key in sorted(recipes):
    recipe = definitions[str(key)]
    building = recipe['BuildingID']
    paper = recipe['PaperID']
    assert paper and key in shops[str(building)]['TierFormula']
    papers.add(str(paper))
    print('recipe', key, 'shop', building, 'paper', paper)

pattern = re.compile(rb'(?<!\d)(?:' + '|'.join(sorted(papers)).encode() + rb')(?!\d)')
for table in sorted(tables.glob('*.bytes')):
    matches = set(pattern.findall(table.read_bytes()))
    if matches:
        print(table.stem, len(matches))

files = sorted((root / 'Library/GameCLI/Continuous').glob('**/checkpoints/*.json'))
villages = hits = 0
for file in files:
    raw = json.loads(file.read_bytes()).get('home.homeentity.village')
    if not raw:
        continue
    inventory = json.loads(raw)['items']
    villages += 1
    owned = sorted(key for key in papers if inventory.get(key, 0) > 0)
    if owned:
        print('requires provenance check', file.relative_to(root), owned)
        hits += 1
print('checkpoints', len(files), 'inventories', villages, 'positive', hits)
