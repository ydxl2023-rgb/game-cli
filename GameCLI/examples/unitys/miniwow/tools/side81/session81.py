import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'joint5357'))
import window_run
window_run.work=window_run.base.parent/'Side81'
Run=window_run.Run
