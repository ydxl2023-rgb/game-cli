"""Stage only approved historical checkpoints, shifting the trial calendar in copies."""
from datetime import date
import json
from pathlib import Path
import re
import sys
import runpy

tools = Path(__file__).resolve().parents[2]
previous = runpy.run_path(str(tools / "relic-system/closeout/trial/stage.py"))
store, overlay, root = (previous[k] for k in ("store", "overlay", "ROOT"))
output = Path(sys.argv[1]).resolve()
if (not __debug__ or output.parent != root.resolve() / "MW080Business"
        or not re.fullmatch("[a-f0-9]{32}", output.name)):
    raise ValueError("Unexpected staging destination")

early = ("assisted/20261215-070714-02693c75", "00011",
         "87f7347849911ebec7a46bf1d5a068c3b6152949bc2590792ae166fbe32b7f14")
land = ("Manor-R4/20261217-013855-5377188b", "00011",
        "8c919a61858b92913d2378d178101750473d0951ed9c6017a28d16991d57a360")
late = ("MW052-R3-113/20261218-100904-685f45d3", "00021", previous["HASH"])
cheer = ("Joint057-R3end/20261218-105636-d352a76a", "00003",
         "24e69a491204782061d5f8d872a0eb7d2ad457d885c97ff1974a01097909726c")
for phase, parent, day in (("day1", early, 1), ("day2", early, 2), ("day3", land, 3),
                            ("day4", land, 4), ("land", land, 5), ("seal", late, 7),
                            ("expired", late, 8), ("cheer", cheer, 5)):
    folder, file, sha = parent
    run = root / "Continuous" / folder
    proof = json.loads((run / "restoration.json").read_bytes())
    assert proof["exactNamespace"] and proof["exactTyped"] and not proof["backupActive"]
    path = run / "checkpoints" / (file + ".json")
    evidence = store.stage(path, output / phase, sha)
    staged = output / phase / "home.homeentity.village.json"
    raw = staged.read_bytes().decode()
    trial = json.loads(raw)["growthTrial"]
    shift = date.today().toordinal() - day - trial["period"]
    edited, changes = overlay(raw, shift, ["growthTrial"])
    (output / (phase + "-source.json")).write_bytes(raw.encode())
    staged.write_bytes(edited.encode())
    (output / (phase + "-staged.json")).write_bytes(edited.encode())
    evidence.update(source=str(path), changes=changes, staged=store.digest(staged))
    (output / (phase + "-provenance.json")).write_text(json.dumps(evidence, indent=2))
