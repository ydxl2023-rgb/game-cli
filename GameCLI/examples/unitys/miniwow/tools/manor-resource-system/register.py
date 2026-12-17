"""Register the login-managed system through the existing offline UnityCLI Excel provider."""
import json
import shutil
import sys
import tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root/'tools/statue-system/config'))
from prepare import read, run_provider, digest

book = root/'config/propFunctionSystem.xlsx'
original = digest(book)
sheet = 'FunctionSystem'
rows = read(book, sheet)
row = dict(ID=10022, NumID=10022, ClassType='ManorSystem', InstallOnStartup=0, Active=1)
assert tuple(row) == rows[1]
if tuple(row.values()) not in rows:
    assert not any(10022 in r or 'ManorSystem' in r for r in rows)
    work = Path(tempfile.mkdtemp(dir=root/'client/Library/GameCLI',prefix='ManorRegister'))
    shutil.copyfile(book, work/book.name)
    plan = dict(sheets={sheet:dict(file=book.name, replace=False, first=len(rows)+1,rows=[row])})
    (work/'plan.json').write_text(json.dumps(plan), encoding='utf8')
    run_provider(work)
    assert read(work/book.name,sheet)==rows+[tuple(row.values())]
    assert digest(book)==original
    shutil.copyfile(work/book.name,book)
    print(work)
