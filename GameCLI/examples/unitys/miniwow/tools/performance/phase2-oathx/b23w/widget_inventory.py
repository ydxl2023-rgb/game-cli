"""Compare only Widget and its direct callers against this batch's read-only source mirror."""
from pathlib import Path
import csv
import hashlib
import difflib

here = Path(__file__).resolve().parent
unity = here.parents[4]
game = {'WidgetSpritePath', 'UIManorCampaign', 'ShopSystem', 'HomeEquipmentPurchaseView',
        'HomeTaxRuntime', 'HomeRewardView'}
def sha(src):
    return hashlib.sha256(src.read_bytes()).hexdigest()

def inventory():
    for project, tag in [('miniwow', 'project'), ('development', 'maintenance')]:
        root = unity / project / 'client'
        mirror = here / 'raw/mirror' / tag
        candidates = list(root.glob('LocalPackages/com.oathx.widget*/Runtime/**/*.cs'))
        if tag == 'project':
            candidates += [p for p in root.glob('Assets/Scripts/Systems/**/*.cs') if p.stem in game]
        for src in sorted(candidates):
            key = src.relative_to(root).as_posix()
            old = mirror / key
            assert old.exists(), old
            if sha(old) == sha(src):
                continue
            lines = list(difflib.unified_diff(old.read_text(encoding='utf-8-sig').splitlines(),
                                              src.read_text(encoding='utf-8-sig').splitlines(), n=0))
            added = [x[1:] for x in lines[2:] if x.startswith('+')]
            removed = [x[1:] for x in lines[2:] if x.startswith('-')]
            for code in added:
                if len(code.expandtabs(4)) > 120 and not code.strip().startswith('//'):
                    print('Long line:', src.name, code)
                if code.rstrip() != code:
                    print('Trailing whitespace:', src.name, code)
            yield [project, key, sha(old), sha(src), len(added), len(removed)]
if __name__ == '__main__':
    with (here/'widget_files.csv').open('w', newline='') as f:
        writer = csv.writer(f)
        writer.writerow(['project','path','before','after','added','removed'])
        writer.writerows(inventory())
