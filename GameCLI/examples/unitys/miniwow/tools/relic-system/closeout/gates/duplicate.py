"""Duplicate the sealed full map-eight checkpoint without modifying it."""
from pathlib import Path
import json
import shutil
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "save-db"))
import save_db

src, dst = map(Path, sys.argv[1:])
db = src / "miniwow.db"
sha = "569cbcab253a80ffc4c2f8683b58910729cecb777f07e22ad459745992d49159"
save_db.require(save_db.digest(db) == sha, "Map-eight evidence mismatch")
copy, _ = save_db.duplicate(db, dst)
for file in ("miniwow.db.initialized", "home.homeentity.opening.txt", "home.homeentity.village.json",
             "task.taskcollectionentity.chapterid.json"):
    shutil.copyfile(src / file, dst / file)
save_db.export(db, dst.parent / "source.json")
save_db.export(copy, dst.parent / "copy.json")
fields = save_db.digest(dst.parent / "source.json")
save_db.require(fields == save_db.digest(dst.parent / "copy.json"), "Field mismatch")
print(json.dumps(dict(source=str(src), sha256=sha, copiedFields=fields)))
