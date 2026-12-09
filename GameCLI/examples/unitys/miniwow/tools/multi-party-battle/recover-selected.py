"""Reuse the existing version-verified recovery parser in an isolated evidence root."""
import importlib.util
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
specification = importlib.util.spec_from_file_location(
    "existing_asset_recovery", ROOT / "tools/prebattle-fidelity/recover-assets.py")
recovery = importlib.util.module_from_spec(specification)
specification.loader.exec_module(recovery)
# Keep canonical exports untouched: same-name source Mesh/GameObject outputs are not trusted as root identity.
# Native installers consume original bundle containers/PathIDs after an explicit independent type check.
recovery.ROOT = ROOT / "client/Library/GameCLI/MultiPartyBattle/recovery"
sys.argv = [str(ROOT / "tools/prebattle-fidelity/recover-assets.py"), *sys.argv[1:]]
recovery.main()
