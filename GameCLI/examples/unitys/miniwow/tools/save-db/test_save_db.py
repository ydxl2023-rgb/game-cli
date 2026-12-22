"""Exercise online backup and sealed restore against a disposable WAL database."""
import hashlib
import json
import sqlite3
import tempfile
import unittest
from pathlib import Path

from save_db import FILE, OPENING, VILLAGE, backup, describe, digest, export, restore, stage


class SaveTools(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        self.source = self.root / FILE
        self.writer = sqlite3.connect(self.source)
        self.addCleanup(self.writer.close)
        self.writer.executescript("""
            PRAGMA user_version=2;
            PRAGMA journal_mode=WAL;
            PRAGMA wal_autocheckpoint=0;
            CREATE TABLE profile(slot INTEGER, initialized INTEGER, hasVillage INTEGER);
            INSERT INTO profile VALUES (1,1,0);
            CREATE TABLE village(slot INTEGER);
            CREATE TABLE ledger_items(id INTEGER PRIMARY KEY, amount INTEGER);
            CREATE TABLE ledger_receipts(id INTEGER PRIMARY KEY);
            CREATE TABLE section(name TEXT);
            CREATE TABLE task(id INTEGER);
            CREATE TABLE reports(format INTEGER, digest BLOB, payload BLOB);

            INSERT INTO ledger_items VALUES(1,9223372036854775807);
        """)
        self.writer.execute("INSERT INTO reports VALUES (2,?,x'00ff')", (hashlib.sha256(b"\x00\xff").digest(),))
        self.writer.commit()
        self.first = self.root / "first"
        self.second = self.root / "second"
        self.target = self.root / "restored"

    def test_online_wal_and_recovery(self):
        self.writer.execute("UPDATE ledger_items SET amount = 42")
        result = backup(self.source, self.first, self.second)
        self.writer.commit()
        restore(self.first / FILE, self.second / FILE, result["sha256"], self.target)
        exported = self.root / "ledger.json"
        export(self.target / FILE, exported)
        rows = json.loads(exported.read_text())["tables"]
        self.assertEqual(rows["ledger_items"][0]["amount"], 2 ** 63 - 1)
        self.assertEqual(rows["reports"][0]["payload"], {"base64": "AP8="})
        self.assertEqual(self.writer.execute("SELECT amount FROM ledger_items").fetchone(), (42,))
        self.assertEqual(describe(self.target / FILE)["version"], 2)
        self.assertTrue(describe(self.target / FILE)["isolated"])
        self.assertFalse(describe(self.source)["isolated"])
        self.assertEqual(digest(self.first / FILE), result["sha256"])
        self.assertEqual(digest(self.second / FILE), result["sha256"])
        with self.assertRaises(FileExistsError):
            backup(self.source, self.first, self.second)

    def test_isolated_roundtrip(self):
        self.writer.execute("UPDATE profile SET initialized=2")
        self.writer.commit()
        result = backup(self.source, self.first, self.second)
        self.assertTrue(result["isolated"])
        restored = restore(self.first / FILE, self.second / FILE, result["sha256"], self.target)
        self.assertTrue(restored["isolated"])
        self.writer.execute("UPDATE profile SET initialized=0")
        self.writer.commit()
        with self.assertRaises(ValueError):
            describe(self.source)

    def test_corrupt_mirror_and_unknown_version(self):
        result = backup(self.source, self.first, self.second)
        (self.second / FILE).write_bytes(b"fault")
        with self.assertRaises(ValueError):
            restore(self.first / FILE, self.second / FILE, result["sha256"], self.target)
        self.assertFalse(self.target.exists())
        self.writer.execute("PRAGMA user_version=999")
        with self.assertRaises(ValueError):
            describe(self.source)

    def test_report_modified(self):
        self.writer.execute("UPDATE reports SET payload=x'00ee'")
        self.writer.commit()
        with self.assertRaisesRegex(ValueError, "Invalid battle report"):
            describe(self.source)

    def test_checkpoint_identity(self):
        checkpoint = self.root / "input.json"
        checkpoint.write_text(json.dumps({VILLAGE: "{}", OPENING: 0}))
        with self.assertRaises(ValueError):
            stage(checkpoint, self.target, "wrong")
        stage(checkpoint, self.target, digest(checkpoint))
        self.assertEqual((self.target / (OPENING + ".txt")).read_text(), "0")
        self.assertEqual((self.target / (VILLAGE + ".json")).read_text(), "{}")
        with self.assertRaises(FileExistsError):
            stage(checkpoint, self.target, digest(checkpoint))


if __name__ == "__main__":
    unittest.main(verbosity=2)
