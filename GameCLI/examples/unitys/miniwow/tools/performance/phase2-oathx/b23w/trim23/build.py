from pathlib import Path
import sys
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent))
from player import build,revision
revision.update(A6='R24',A3='R24Checks')
for mode in sys.argv[1:]:
 build(mode,True,mode=='V6',here/'widget_probe.inc','R24Film')
