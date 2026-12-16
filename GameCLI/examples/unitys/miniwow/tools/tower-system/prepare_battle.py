"""Project the complete enemy roster through the existing common combat asset collector."""
from pathlib import Path
import sys

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'tools/arena-system/battle'))
import prepare

prepare.WORK = root / 'client/Library/GameCLI/TowerSystem/battle'
# This mesh CAB is shared with the town and is referenced by the v106 skill prefabs.
mesh = prepare.CACHE / 'assets_data_scenes_building_sdc_mesh_c115dc5629e386e2cb5e5ea70d79a0ce.bundle'
prepare.prepare('dungeonheros', 'bossbattlescene', [mesh])
