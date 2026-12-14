from pathlib import Path
import sys
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
sys.path.insert(0,str(ROOT/'tools/hero-system/acceptance'))
import compile_observer
compile_observer.HERE=HERE
compile_observer.CACHE=ROOT/'client/Library/GameCLI/MW076'
compile_observer.build(sys.argv[1])
