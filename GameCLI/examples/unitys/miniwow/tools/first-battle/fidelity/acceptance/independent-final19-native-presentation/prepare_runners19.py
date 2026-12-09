"""Adapt existing independently executed runtime runners to current external observer names."""
from pathlib import Path

HERE = Path(__file__).resolve().parent
OLD = HERE.parent / "independent-final18-speed-authoring"
expected = "21a86c46ee8bac0946c2845c84342f8364b1ffdb19104f2710f8fdeb02daa386"
author = (OLD / "run_authoring.py").read_text(encoding="utf8")
author = author.replace("CANDIDATE-native-final18", "CANDIDATE-native-final19")
author = author.replace("e7f92164c5d80b510ab81619a01ae45aeafba30a2c71a40e78efb7ca475d9834", expected)
author = author.replace('("hud-plan", "hud", "hud", "full-plan", "full", "full")',
                        '("presentation-plan", "presentation-native", "presentation-native", "hud-plan", "hud", "hud", "full-plan", "full", "full")')
author = author.replace('    if operation.endswith("-plan"):', '''    if operation.startswith("presentation-"):
        assert json.loads(raw)["dryRun"] == operation.endswith("-plan")
    elif operation.endswith("-plan"):''')
(HERE / "run_authoring.py").write_text(author, encoding="utf8")

replacements = (("IndependentRoomFlow17", "IndependentRoomFlow19"), ("IndependentHitAudit", "IndependentHitAudit19"),
                ("IndependentEntranceAudit16", "IndependentEntranceAudit19"), ("IndependentLoadingAudit16", "IndependentLoadingAudit19"),
                ("IndependentEffectOwner16", "IndependentEffectOwner19"), ("IndependentSpeedAudit18", "IndependentSpeedAudit19"),
                ("final18", "final19"))
for script in ("run.py", "run_boundaries.py"):
    source = (OLD / script).read_text(encoding="utf8")
    for before, after in replacements:
        source = source.replace(before, after)
    source = source.replace("import zipfile", "import zipfile\nimport protected19_helpers as safe")
    source = source.replace("assert r.cli('run','status')['isPlaying'] is False", "assert safe.quiescent(r)")
    source = source.replace('assert not r.cli("run", "status")["isPlaying"]', 'assert safe.quiescent(r)')
    source = source.replace("guard('native-before')", "safe.verify_frozen(r, 'frozen-before')\nguard('native-before')")
    source = source.replace('guard("native-before")', 'safe.verify_frozen(r, "frozen-before")\nguard("native-before")')
    source = source.replace("guard('native-after')", "safe.wait_stopped(r)\n  guard('native-after')\n  safe.verify_frozen(r, 'frozen-after')") if script == "run.py" else source
    if script == "run.py":
        source = source.replace("r.HERE=HERE", "r.HERE=HERE\nsafe.install_token_refresh(r)")
        source = source.replace(" r.start_play()\n started=True", " started=True\n r.start_play()")
        source = source.replace("shot('actual-1x')", "shot('actual-playback-early')").replace("shot('actual-2x')", "shot('actual-playback-stable')")
        source = source.replace(" capture=r.CLIENT/r.call('MiniwowBattleVisualCapture','Begin')", " r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentBossHud19.dll'))\n r.call('IndependentBossHud19','Begin')\n capture=r.CLIENT/r.call('MiniwowBattleVisualCapture','Begin')")
        source = source.replace("    speed_ended=json.loads", "    r.save('boss-hud-observer-end',json.loads(r.call('IndependentBossHud19','End',str(HERE))))\n    speed_ended=json.loads")
    else:
        source = source.replace('guard("native-after")', 'safe.wait_stopped(r)\n        guard("native-after")\n        safe.verify_frozen(r, "frozen-after")')
    compile(source, script, "exec")
    (HERE / script).write_text(source, encoding="utf8")
for script in ("check_speed.py", "check_passive_speed.py", "check_exported_curves.py", "analyze_room_flow.py", "encode_review.py"):
    source = (OLD / script).read_text(encoding="utf8")
    for before, after in replacements:
        source = source.replace(before, after)
    (HERE / script).write_text(source, encoding="utf8")
print("Prepared authoring, current canonical runtime/boundary and source comparison runners19.")
