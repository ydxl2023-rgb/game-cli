from pathlib import Path
import sys
here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parent))
from player import build, revision
revision.update(A6='F26', A3='F26Checks')
build('A6', True)
build('A3', True, False, here.parent/'trim23/widget_probe.inc')
