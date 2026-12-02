"""Narrow CLI token refresh and actual editor-stop observation for protected independent rounds."""
import time
import hashlib
import json

def install_token_refresh(r):
    original = r.cli

    def cli(*arguments):
        for attempt in range(2):
            try:
                return original(*arguments)
            except RuntimeError as error:
                if attempt or "unauthorized" not in str(error) or "Missing or invalid token" not in str(error):
                    raise
                # The explicit unauthorized response is issued before reflected action execution.
                # Original helper logs both raw responses; no other failure or timeout is retried.
                time.sleep(.2)
        raise RuntimeError("Unexpected token refresh loop exit")

    r.cli = cli

def quiescent(r):
    value = r.cli("run", "status")
    return not value["isPlaying"] and not value.get("isPlayingOrWillChangePlaymode", False)

def wait_stopped(r):
    deadline = time.monotonic() + 12
    while time.monotonic() < deadline:
        value = r.cli("run", "status")
        if not value["isPlaying"] and not value.get("isPlayingOrWillChangePlaymode", False):
            return value
        time.sleep(.1)
    raise RuntimeError("Editor did not finish Stop; do not begin another round.")

def verify_frozen(r, label):
    manifest = r.ROOT / "tools/first-battle/fidelity/exact/CANDIDATE-native-final19.json"
    expected = "21a86c46ee8bac0946c2845c84342f8364b1ffdb19104f2710f8fdeb02daa386"
    assert hashlib.sha256(manifest.read_bytes()).hexdigest() == expected
    candidate = json.loads(manifest.read_text(encoding="utf8"))
    changed = [row["path"] for row in candidate["files"] if not (r.ROOT / row["path"]).is_file()
               or hashlib.sha256((r.ROOT / row["path"]).read_bytes()).hexdigest() != row["sha256"]]
    r.save(label, {"manifestSha256": expected, "files": len(candidate["files"]), "changed": changed})
    assert not changed, changed
