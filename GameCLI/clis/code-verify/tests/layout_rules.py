"""Regression tests for syntax-based layout rules; run after Release build."""
import json
import subprocess
import sys
from pathlib import Path

binary = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[1] / "bin/Release/net8.0/CodeVerify.dll"
cases = [
    ("inline lambda", "Run(x => { Use(x); });", {"OX032"}),
    ("parenthesized lambda", "Run((x, y) => { Use(x); });", {"OX032"}),
    ("anonymous delegate", "Run(delegate(int x) { Use(x); });", {"OX032"}),
    ("valid block lambda", "Run(x =>\n{\n    Use(x);\n});", set()),
    ("expression lambda", "Run(x => x + 1);", set()),
    ("inline if", "if (ok) return;", {"OX033"}),
    ("inline throw", "if (ok) throw new Exception();", {"OX033"}),
    ("inline foreach", "foreach(var x in xs) Use(x);", {"OX033"}),
    ("inline for", "for(;;) break;", {"OX033"}),
    ("inline while", "while(ok) Use();", {"OX033"}),
    ("inline else", "if(ok)\n    Use();\nelse Use();", {"OX033"}),
    ("valid else if", "if(ok)\n    Use();\nelse if(other)\n    Use();", set()),
    ("multiline condition", "if (ok\n    && other) Use();", {"OX033"}),
    ("inline control brace", "if(ok) { Use(); }", {"OX033"}),
    ("valid control", "if(ok)\n{\n    Use();\n}", set()),
    ("missing before call", "var result = 0;\nRun(x =>\n{\n    Use();\n});", {"OX034"}),
    ("missing after call", "Run(x =>\n{\n    Use();\n});\nUse();", {"OX034"}),
    ("grouped callback", "var result = 0;\n\nRun(x =>\n{\n    Use();\n});\n\nUse();", set()),
    ("comment does not replace gap", "Use();\n// step\nRun(x =>\n{\n    Use();\n});", {"OX034"}),
    ("literal and comment", 'var text = "x => { if(ok) return; }"; // if(ok) return;', set()),
]
for name, body, expected in cases:
    request = {"mode": "code", "files": [{"path": "LayoutCase.cs", "content": "class Sample { void RunCase() {\n" + body + "\n} }"}]}
    result = subprocess.run(["dotnet", str(binary)], input=json.dumps(request), text=True, encoding="utf-8", capture_output=True, check=True)
    issues = json.loads(result.stdout)["issues"]
    actual = {issue["rule"] for issue in issues if issue["rule"] in {"OX032", "OX033", "OX034"}}
    assert actual == expected, (name, expected, actual, issues)
    print("PASS", name)
print(f"PASS {len(cases)} layout cases")
