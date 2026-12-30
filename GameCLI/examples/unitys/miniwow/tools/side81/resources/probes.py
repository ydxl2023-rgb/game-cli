"""Derive both probes from the existing product checks, outside Assets."""
from pathlib import Path
import hashlib

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
OLD = ROOT / 'tools/relic-system/closeout/resources'
WORK = ROOT / 'client/Library/GameCLI/Side81'
PAGES = ['Actor/UIActorJoystick','Home/UIHome','Hero/UIHero','Shop/UIShopPurchase','Shop/UIMarketShop','Shop/UIMarketList',
         'Shop/UIMarketOffer','Relic/UIRelicDraw','Relic/UIRelicAlbum','Statue/UIStatue',
         'Task/UITaskGuideFinger']
ART = ['common_button_13'] + ['hub_title_' + str(i) for i in range(3, 8)]


def change(src, old, new):
    if src.count(old) != 1:
        raise RuntimeError('Reference changed: ' + old)
    return src.replace(old, new)


def generate():
    WORK.mkdir(exist_ok=True, parents=True)
    build = (OLD / 'RelicBundleCheck.cs').read_text(encoding='utf-8-sig')
    build = build[:build.index('    /// <summary>The editor session')] + (
        HERE / 'entry.txt').read_text(encoding='utf-8-sig') + build[build.index('    /// <summary>Do not follow'):]
    build = build[:build.index('    /// <summary>Make one new')] + build[build.index('    /// <summary>Require idle'):]
    build = build.replace('RelicBundleCheck', 'SideBundleCheck')
    begin = build.index('            var sources = paths.Where')
    end = build.index('            var links = sources.', begin)
    sources = ',\n'.join('                "Assets/Data/Widgets/' + page + '.prefab"' for page in PAGES)
    build = build[:begin] + '            var sources = new[] {\n' + sources + '\n            };\n' + build[end:]
    build = change(build, '            File.WriteAllText(Path.Combine(dir, "inputs.json")', '''
            foreach (string asset in sources)
            {
                if (!ownership.ContainsKey(asset) || !links[asset].Contains(asset))
                    throw new InvalidDataException("Missing prefab " + asset);
            }
            File.WriteAllText(Path.Combine(dir, "inputs.json")''')
    live = (OLD / 'RelicOwnershipCheck.cs').read_text(encoding='utf-8-sig').replace(
        'RelicOwnershipCheck', 'SideOwnershipCheck')
    live = change(live, 'Only include collection pages and the original mansion.', 'Include the business and shared paths.')
    live = change(live,'return name.IndexOf("UIRelic", StringComparison.OrdinalIgnoreCase) >= 0',
                  '''return name.IndexOf("/Common/", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("/TaskBar/", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("UIHome", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("UIHero", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("UIMarket", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("UIShop", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("UITask", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("UIRelic", StringComparison.OrdinalIgnoreCase) >= 0''')
    for name, source in [('SideOwnershipCheck', live), ('SideBundleCheck', build)]:
        file = WORK / (name + '.cs')
        file.write_text(source, encoding='utf8')
        print(file, hashlib.sha256(file.read_bytes()).hexdigest())


if __name__ == '__main__':
    generate()
