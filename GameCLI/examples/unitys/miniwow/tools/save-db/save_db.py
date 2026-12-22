"""Inspect Miniwow SQLite snapshots, back up a committed view or restore into a new sandbox."""
import argparse
import base64
import hashlib
import json
import os
from contextlib import closing, contextmanager
from pathlib import Path
import shutil
import sqlite3
import time

VILLAGE = "home.homeentity.village"
OPENING = "home.homeentity.opening"
TASK = "task.taskcollectionentity.chapterid"
FILE = "miniwow.db"


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def require(condition, message):
    if not condition:
        raise ValueError(message)


def fresh(path):
    path = path.resolve()
    personal = (Path.home() / "AppData/LocalLow/GameCLI/Miniwow").resolve()
    require(path != personal and personal not in path.parents, "Choose a separate test directory")
    path.mkdir(parents=True, exist_ok=False)
    return path


@contextmanager
def reader(path):
    uri = path.resolve(strict=True).as_uri() + "?mode=ro"
    with closing(sqlite3.connect(uri, uri=True, timeout=2)) as db:
        db.execute("PRAGMA query_only=ON")
        db.execute("BEGIN")
        require(db.execute("PRAGMA integrity_check").fetchall() == [("ok",)], "SQLite integrity check failed")
        require(not db.execute("PRAGMA foreign_key_check").fetchall(), "Broken foreign keys")
        names = tables(db)
        required = {"profile", "task", "reports", "village", "ledger_items", "ledger_receipts", "section"}
        require(required <= names, "Unknown save schema")
        require(db.execute("PRAGMA user_version").fetchone()[0] in (1, 2), "Unsupported version")
        profile = db.execute("SELECT slot,initialized FROM profile").fetchall()
        require(profile in ([(1, 1)], [(1, 2)]), "Missing or unknown profile")
        village = db.execute("SELECT hasVillage FROM profile").fetchone()[0]
        require(village == db.execute("SELECT count(*) FROM village").fetchone()[0], "Village identity mismatch")
        for kind, checksum, payload in db.execute("SELECT format,digest,payload FROM reports"):
            require(kind in (1, 2) and hashlib.sha256(payload).digest() == checksum, "Invalid battle report")
        yield db


def tables(db):
    return {row[0] for row in db.execute("SELECT name FROM sqlite_master WHERE type='table' "
                                        "AND name NOT LIKE 'sqlite_%'")}


def rows(db, table, columns):
    quoted = '"' + table.replace('"', '""') + '"'
    return db.execute(f"SELECT {columns} FROM {quoted}")


def describe(path):
    with reader(path) as db:
        identity = db.execute("SELECT initialized FROM profile WHERE slot=1").fetchone()[0]
        return dict(integrity="ok", isolated=identity == 2, version=db.execute("PRAGMA user_version").fetchone()[0],
                    journal=db.execute("PRAGMA journal_mode").fetchone()[0],
                    counts={t: rows(db, t, "count(*)").fetchone()[0] for t in sorted(tables(db))})


def duplicate(source, output):
    target = fresh(output) / FILE
    deadline = time.monotonic() + 30

    def progress(status, remaining, total):
        if remaining and time.monotonic() > deadline:
            raise TimeoutError("Backup timed out, discard this incomplete destination")

    with reader(source) as src, closing(sqlite3.connect(target)) as dst:
        src.backup(dst, pages=128, progress=progress, sleep=0.1)
        dst.execute("PRAGMA journal_mode=DELETE")
    return target, describe(target)


def backup(source, first, second):
    primary, metadata = duplicate(source, first)
    mirror = fresh(second) / FILE
    # Copy only the closed rollback-journal snapshot, never a live main file.
    with primary.open("rb") as src, mirror.open("xb") as dst:
        shutil.copyfileobj(src, dst)
        dst.flush()
        os.fsync(dst.fileno())
    sha = digest(primary)
    require(digest(mirror) == sha and describe(mirror) == metadata, "Mirror verification failed")
    return {"sha256": sha, "primary": str(primary), "mirror": str(mirror), **metadata}


def restore(primary, mirror, expected, output):
    require(not primary.samefile(mirror), "Independent files required")
    for path in (primary, mirror):
        require(not any(Path(str(path) + suffix).exists() for suffix in ("-wal", "-shm", "-journal")),
                "Expected a sealed backup without sidecars")
        require(digest(path) == expected, "Backup digest mismatch")
    target, metadata = duplicate(primary, output)
    if not metadata["isolated"]:
        with closing(sqlite3.connect(target)) as restored, restored:
            changed = restored.execute("UPDATE profile SET initialized=2 WHERE slot=1 AND initialized=1")
            require(changed.rowcount == 1, "Unable to bind the restored sandbox")
        metadata = describe(target)
        require(metadata["isolated"], "The restored file must be isolated")
    return {"restored": str(target), "source_sha256": expected, **metadata}


def stage(source, output, expected):
    raw = source.read_bytes()
    require(hashlib.sha256(raw).hexdigest() == expected, "Unexpected checkpoint")
    data = json.loads(raw)
    require(type(data) is dict and set(data) <= {VILLAGE, OPENING, TASK}, "Unknown checkpoint fields")
    files = {}
    for name, value in data.items():
        if value is None:
            continue
        if name == OPENING:
            require(type(value) is int, "Expected integer opening phase")
            files[name + ".txt"] = str(value)
        else:
            require(type(value) is str and type(json.loads(value)) is dict, "Expected JSON document")
            files[name + ".json"] = value
    require(files, "Missing checkpoint data")
    target = fresh(output)
    for name, value in files.items():
        with (target / name).open("xb") as stream:
            stream.write(value.encode("utf-8"))
    return {"MINIWOW_SAVE_DIR": str(target), "source_sha256": expected,
            "files": {name: digest(target / name) for name in files}}


def export(source, output):
    with reader(source) as db:
        db.row_factory = sqlite3.Row
        records = {name: [dict(row) for row in rows(db, name, "*")] for name in sorted(tables(db))}
        version = db.execute("PRAGMA user_version").fetchone()[0]
    with output.open("x", encoding="utf-8") as stream:
        json.dump({"version": version, "tables": records}, stream, ensure_ascii=False,
                  default=lambda value: {"base64": base64.b64encode(value).decode()})
    return {"path": str(output.resolve()), "sha256": digest(output)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="action", required=True)
    for name, arguments in dict(check="source", backup="source first second", export="source output",
                                restore="primary mirror expected output", stage="source output expected").items():
        sub = commands.add_parser(name)
        for arg in arguments.split():
            sub.add_argument(arg, type=str if arg == "expected" else Path)
    options = vars(parser.parse_args())
    functions = dict(check=lambda source: describe(source), backup=backup, restore=restore, stage=stage, export=export)
    print(json.dumps(functions[options.pop("action")](**options), indent=2))


if __name__ == "__main__":
    main()
