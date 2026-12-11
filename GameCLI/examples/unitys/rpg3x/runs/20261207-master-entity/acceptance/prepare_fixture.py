import sqlite3
from pathlib import Path
p=Path(__file__).parent
if not (p/'legacy-v2.db').exists():
    with sqlite3.connect(p/'legacy-v2.db') as c:
        c.executescript((p/'legacy-v2.sql').read_text())
