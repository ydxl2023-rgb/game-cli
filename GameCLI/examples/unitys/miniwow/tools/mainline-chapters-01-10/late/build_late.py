"""Offline reuse of existing real raycast observers. No editor contact or product edits."""
from pathlib import Path
import json,sys,subprocess,hashlib
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
STAGE=ROOT/'client/Library/GameCLI/EquipmentSystem/observers/returning1'
TOOLS=ROOT/'tools'
def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()
def build(folder):
    base=json.loads((STAGE/'compile.json').read_bytes())
    args=[arg for arg in base['command'] if not arg.startswith('/out:') and not arg.endswith('.cs')]
    sources=[*sorted(STAGE.glob('*.cs')), TOOLS/'task-dialogue-guide-foundation/acceptance/Chapter076Observer.cs',
        TOOLS/'hero-system/completion/acceptance/CompletionReviewObserver.UI.cs',
        TOOLS/'growth-capability-batch/acceptance/GrowthReviewObserver.cs']
    folder.mkdir(exist_ok=False,parents=True)
    original=TOOLS/'hero-system/acceptance/HeroReviewObserver.cs'
    source=original.read_text(encoding='utf-8-sig')
    start=source.index('    public static string HeroBattleReturn(')
    end=source.index('\n    }',start)+6
    part=folder/'BattleReturn.cs'
    part.write_text(source[:source.index('    /// <summary>')]+source[start:end]+'\n}\n',encoding='utf8')
    sources.append(part)
    dll=folder/'HeroReview.dll'
    result=subprocess.run([*args, '/out:'+str(dll),*map(str,sources)],cwd=ROOT,capture_output=True)
    print(result.stdout.decode('utf8','replace'),result.stderr.decode('utf8','replace'))
    result.check_returncode()
    record={'sources':{str(f.relative_to(ROOT)):sha(f) for f in [original,*sources]},'dll':sha(dll),
            'references':{a[11:]:sha(ROOT/a[11:]) for a in args if a.startswith('/reference:')}}
    (folder/'build.json').write_text(json.dumps(record,indent=2),encoding='utf8')
    return dll
if __name__=='__main__':
    print(build(Path(sys.argv[1]).resolve()))
