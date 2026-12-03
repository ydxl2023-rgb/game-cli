"""Apply the unchanged final12 fit method to the native1080 capture's original named CLI log."""
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
sys.argv = [__file__, str(ROOT / 'tools/first-battle/fidelity/acceptance/dev-native1080-route')]
source = (HERE / 'verify_transition.py').read_text(encoding='utf8')
source = source.replace("CURRENT / 'items.jsonl'", "CURRENT / 'native1080.jsonl'")
exec(compile(source, str(HERE / 'verify_transition.py'), 'exec'), {'__file__': str(HERE / 'verify_transition.py')})
