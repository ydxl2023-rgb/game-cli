"""Compile the retained native pointer/joystick helpers and this candidate's probes once."""
import sys
from pathlib import Path
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'hero-system/acceptance'))
import compile_observer as compiler
compiler.HERE=here
compiler.CACHE=compiler.ROOT/'client/Library/GameCLI/RandomDungeon/observers'
compiler.build(sys.argv[1])
