"""Required independent code and architecture checks, serialized for their shared build directory."""
from pathlib import Path
import json
import os
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
environment = os.environ.copy()
environment["DOTNET_ROLL_FORWARD"] = "Major"
for name, options in (("code", ["verify", "code", "--project", "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3", "--system", "BattleEntry"]),
                      ("architecture", ["verify", "architecture", "--project", "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3"])):
    command = ["node", "../../../integrations/codex/cli/gamecli.mjs", *options]
    result = subprocess.run(command, cwd=ROOT, env=environment, capture_output=True, encoding="utf8", errors="replace")
    (HERE / (name + "-stdout.json")).write_text(result.stdout, encoding="utf8")
    (HERE / (name + "-stderr.txt")).write_text(result.stderr, encoding="utf8")
    (HERE / (name + "-command.json")).write_text(json.dumps({"command": command, "cwd": str(ROOT), "exit": result.returncode,
        "childOnlyEnvironment": {"DOTNET_ROLL_FORWARD": "Major"}}, indent=2), encoding="utf8")
    print(json.dumps({"check": name, "exit": result.returncode}), flush=True)
    assert result.returncode == 0, result.stdout + result.stderr
