"""Reuse the existing stage/route, hero return and viewport observers without running chapter cases."""
import hashlib,json,subprocess
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[1]
out=root/'client/Library/GameCLI/IdleProduction/observer3'
out.mkdir(parents=True,exist_ok=True)
stage=root/'client/Library/GameCLI/EquipmentSystem/observers/returning1'
base=json.loads((stage/'compile.json').read_bytes())
args=[x for x in base['command'] if not x.startswith('/out:') and not x.endswith('.cs')]
original=root/'tools/hero-system/acceptance/HeroReviewObserver.cs'
s=original.read_text(encoding='utf-8-sig')
start=s.index('    public static string HeroBattleReturn(')
part=out/'BattleReturn.cs'
part.write_text(s[:s.index('    /// <summary>')]+s[start:s.index('\n    }',start)+6]+'\n}\n',encoding='utf8')
sources=[*sorted(stage.glob('*.cs')),part,here/'IdleObserver.cs']
dll=out/'IdleReview.dll'
subprocess.run([*args,'/out:'+str(dll),*map(str,sources)],cwd=root,check=True)
(out/'build.json').write_text(json.dumps({str(p.relative_to(root)):hashlib.sha256(p.read_bytes()).hexdigest()
    for p in [original,*sources,dll]},indent=2),encoding='utf8')
