"""Offline build using current editor references and the existing native pointer observers."""
from pathlib import Path
import hashlib
import json
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
TOOLS = ROOT/'tools'
sys.path.insert(0, str(TOOLS/'equipment-system/acceptance'))
import equipment_batch as gear

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def build(label):
    gear.runner.CACHE = HERE/'cache'
    gear.compile_batch(label)
    stage = gear.runner.CACHE / (label+'-sources')
    source = (TOOLS/'hero-system/acceptance/HeroReviewObserver.cs').read_text(encoding='utf-8-sig')
    start = source.index('    public static string HeroBattleReturn(')
    end = source.index('\n    }', start)+6
    (stage/'BattleReturn.cs').write_text(source[:source.index('    /// <summary>')]+source[start:end]+'\n}\n', encoding='utf8')
    source=(TOOLS/'dungeon-tax-batch/acceptance/DungeonTaxReviewObserver.cs').read_text(encoding='utf-8-sig')
    start=source.index('    public static string ResumePreparedOpeningMovie')
    end=source.index('\n    }',start)+6
    (stage/'NativeMovie.cs').write_text(source[:source.index('    /// <summary>Reads the stable')]+source[start:end]+'\n}\n', encoding='utf8')
    for path in (HERE/'Stick.cs', TOOLS/'task-dialogue-guide-foundation/acceptance/Chapter076Observer.cs',
                 TOOLS/'hero-system/completion/acceptance/CompletionReviewObserver.UI.cs',
                 TOOLS/'growth-capability-batch/acceptance/GrowthReviewObserver.cs',
                 TOOLS/'random-dungeon-system/TaxDeliveryObserver.cs'):
        (stage/path.name).write_bytes(path.read_bytes())
    # Resolve the same UIInnHero binding as InnReviewObserver.ClickHero, keeping the native raycast.
    chapter=stage/'Chapter076Observer.cs'
    code=chapter.read_text(encoding='utf-8-sig')
    needle='if (id!=0 && name=="MaterialClick")'
    assert code.count(needle)==1
    code=code.replace(needle,'''if (id!=0 && name=="HeroRestClick")
            {
                var cell=button.GetComponentInParent<UIInnHero>();
                if(!cell || !cell.vm || cell.vm.heroId!=id)continue;
            }
            else '''+needle)
    chapter.write_text(code,encoding='utf8')
    dll = gear.compile_observer.build(label+'-route')
    data = json.loads(dll.with_name('compile.json').read_bytes())
    dll.with_name('review.json').write_text(json.dumps({
        'references':data['references'], 'dll':str(dll), 'sha256':digest(dll),
        'sources': {str(p.relative_to(ROOT)):digest(p) for p in stage.glob('*.cs')}
    },indent=2), encoding='utf8')

if __name__=='__main__':
    build(sys.argv[1])
