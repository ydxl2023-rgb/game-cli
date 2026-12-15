from pathlib import Path
import sys,shutil
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'tools/hero-system/acceptance'))
import compile_observer as compiler
compiler.CACHE=root/'client/Library/GameCLI/MW037'
compiler.HERE=compiler.CACHE/(sys.argv[1]+'-sources')
compiler.HERE.mkdir(exist_ok=False)
for name in ('FirstRechargeObserver.cs','Chapter076Observer.cs'):
    shutil.copyfile(root/'client/Library/GameCLI/MW036/formal2b'/name,compiler.HERE/name)
shutil.copyfile(Path(__file__).with_name('DailyObservation.cs'),compiler.HERE/'DailyObservation.cs')
compiler.build(sys.argv[1])
