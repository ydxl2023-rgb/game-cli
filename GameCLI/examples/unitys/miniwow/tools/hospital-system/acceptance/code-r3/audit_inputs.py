"""Read-only independent checks of preserved language rows and reviewed source identities."""
import hashlib
import io
import json
from pathlib import Path
import subprocess
from datetime import datetime, timezone

from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def rows(book):
    return {sheet.title: list(sheet.values) for sheet in book.worksheets}


language = ROOT / 'config/propLanguage.xlsx'
old_data = subprocess.check_output(['git', 'show', 'HEAD:GameCLI/examples/unitys/miniwow/config/propLanguage.xlsx'], cwd=ROOT)
old = load_workbook(io.BytesIO(old_data), read_only=False, data_only=False)
new = load_workbook(language, read_only=False, data_only=False)
old_rows = rows(old)
new_rows = rows(new)
differences = []
checks = []
for sheet, before in old_rows.items():
    after = new_rows[sheet]
    after_by_id = {row[1]: row for row in after[3:]}
    for index, row in enumerate(before):
        current = after[index] if index < 3 else after_by_id.get(row[1], ())
        if tuple(row) != tuple(current):
            differences.append(dict(sheet=sheet, row=index + 1, before=row, after=current))
    checks.append(dict(sheet=sheet, oldRows=len(before) - 3, currentRows=len(after) - 3,
                       comparison='Exact header cells and every old stable NumID row, including all foreign columns'))
old.close()
new.close()

source_root = ROOT / 'client/Assets/Scripts/Systems'
reviewed = [
    *sorted((source_root / 'Hospital').rglob('*.cs')),
    source_root / 'Home/HomeVillageEntity.cs',
    source_root / 'Home/HomeVillageEntity.Hospital.cs',
    source_root / 'Home/HomeHospitalRuntime.cs',
    source_root / 'Home/Scene/HomeHospitalWorldView.cs',
    source_root / 'Hero/HeroEntity.cs',
    source_root / 'Hero/HeroCollectionEntity.cs',
    source_root / 'Explore/ExploreEntity.cs',
    source_root / 'Explore/ExploreEntity.Dispatch.cs',
    source_root / 'Home/HomeVillageRuntime.cs',
    source_root / 'Home/HomeTaxRuntime.cs',
    source_root / 'Home/HomeEquipmentPurchaseRuntime.cs',
    source_root / 'Home/HomeInnRuntime.cs',
    source_root / 'Inn/InnEntity.cs',
    source_root / 'Battle/BattleDeploymentEntity.cs',
    source_root / 'Task/VillageTaskObservations.cs',
    ROOT / 'client/Assets/Editor/MiniwowHospitalSystemSetup.cs',
    ROOT / 'client/Assets/Editor/MiniwowHospitalWorldSetup.cs',
]
result = dict(
    checkedUtc=datetime.now(timezone.utc).isoformat(),
    status='passed' if not differences else 'failed',
    language=dict(baseline='HEAD', baselineSha256=hashlib.sha256(old_data).hexdigest(),
                  currentSha256=sha(language), sheets=checks, differences=differences),
    reviewedSourceIdentities=[dict(path=str(p.relative_to(ROOT)), sha256=sha(p)) for p in reviewed],
    limits='Source identities do not prove execution; reading coverage and method boundaries are in REVIEW-R3.md.',
)
(OUT / 'preservation-and-sources.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps(dict(status=result['status'], language=checks, changedOldRows=len(differences), sourceCount=len(reviewed))))
