"""List source references including frozen copies. Keep individual file hashes for audit."""
import csv
import hashlib
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DIRECT = re.compile(r"PlayerPrefs|home\.homeentity|task\.taskcollectionentity|HKCU|winreg|RegistryKey|MiniwowCheckpoint|MiniwowStore", re.I)
VIA = re.compile(r"CapturePreferences|RestoreUser|native_prefs_guard|MiniwowFirstBattleProbe|MiniwowBattleSessionProbe|MiniwowVillageProbe|MiniwowChapterProbe")
EXTENSIONS = ".cs .py .ps1 .bat .cmd .js .mjs .ts .sh .psm1 .csx".split()


def categorize(name, content):
    if name.startswith("client/Assets/Editor/"):
        return "editor-adapter" if "MiniwowCheckpoint" in content else "editor-inspect"
    if name.startswith("client/Assets/Scripts/"):
        return "runtime"
    if name.startswith(("tools/save-db/", "tools/sqlite-save/", "tools/save-memory/")):
        return "database-tools"
    live = {
        "tools/chapter-one-closeout/session.py", "tools/inn-system/acceptance/protect_current_user.py",
        "tools/hospital-system/acceptance/protect_current_user.py", "tools/shop-market-system/acceptance/runner.py",
        "tools/performance/VillagePerf.cs", "tools/performance/instrument.py", "tools/performance/sample.ps1", "tools/continuous-01-14/continuous.py",
        "tools/equipment-system/acceptance/equipment_batch.py",
    }
    if name in live:
        return "active-sqlite"
    if name.endswith("/verify_prefs.py"):
        return "native-protection"
    if any(part in name for part in ("/acceptance/", "/runs/", "/candidates/", "/evidence/",
                                     "/cache/", "/outputs/", "source-at-start", "-snapshot/", "/raw/")):
        return "frozen"
    if name.startswith("tools/chapter-one-closeout/protect.py"):
        return "native-protection"
    if name.startswith("tools/performance/"):
        return "legacy-performance"
    if VIA.search(content) and not DIRECT.search(content):
        return "probe-consumer"
    return "legacy-or-static"


def scan():
    for base in ("client/Assets/Editor", "client/Assets/Scripts", "tools"):
        for path in sorted((ROOT / base).rglob("*")):
            if path.suffix.lower() not in EXTENSIONS or not path.is_file() or path == Path(__file__).resolve():
                continue
            raw = path.read_bytes()
            content = raw.decode("utf-8-sig", errors="replace")
            direct, via = len(DIRECT.findall(content)), len(VIA.findall(content))
            if direct or via:
                name = path.relative_to(ROOT).as_posix()
                yield name, categorize(name, content), direct, via, hashlib.sha256(raw).hexdigest()


if __name__ == "__main__":
    import sys
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow(("path", "class", "direct", "via_probe", "sha256"))
    writer.writerows(scan())
