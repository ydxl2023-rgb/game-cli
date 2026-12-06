"""Recover only the source hero138 effects from the version-verified CDN into B's isolation root."""
import importlib.util
from pathlib import Path
import subprocess
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
names = ["skill/e_skill_fs_huoxipugong_fashe_1", "skill/e_skill_fs_huoxipugong_mingzhong_1",
         "skill/e_skill_fs_huoxipugong_zidan_1", "skill/e_skill_fs_pugong_mingzhong_1"]
spec = importlib.util.spec_from_file_location("source_recovery", ROOT / "tools/prebattle-fidelity/recover-assets.py")
recovery = importlib.util.module_from_spec(spec)
spec.loader.exec_module(recovery)
recovery.ROOT = HERE / "recovery"
sys.argv = [str(ROOT / "tools/prebattle-fidelity/recover-assets.py"),
    "--manifest", str(ROOT / "research/chapter-two-original/DefaultPackage_106.202611191278.bytes"),
    "--base-url", "https://res-xqsccc.hy11g.com/WeChat_106_Release",
    *["assets_data_effects_prefabs_" + name.replace("/", "_") + ".bundle" for name in names]]
recovery.main()
subprocess.run([sys.executable, str(ROOT / "tools/prebattle-fidelity/collect-effects.py"), *names,
    "--folder", "Assets/Data/Widgets/BattleEntry/RecoveredSkills", "--mesh-identity-paths",
    "--bundle-directory", str(HERE / "recovery/research/downloaded-bundles"),
    "--output-root", str(HERE / "recovery"),
    "--evidence-prefix", "tools/next-capability-batch/b/hero138-effects"], check=True)
