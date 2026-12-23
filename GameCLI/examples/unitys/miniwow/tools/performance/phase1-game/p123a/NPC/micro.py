"""Compose the isolated diagnostic probe. The source Player project is never edited here."""
from pathlib import Path

HERE = Path(__file__).resolve().parent


def patch(probe):
    method = "    private void Act(string cmd)"
    idle = 'case "wait":return;'
    if probe.count(method) != 1 or probe.count(idle) != 1 or "RunQueryMicro" in probe:
        raise ValueError("Unexpected or already patched AuditProbe source")
    if "MWPhase123a" not in probe or "MiniwowStore.isolated" not in probe:
        raise ValueError("Expected Phase 1 sandbox guard")
    extra = (HERE / "QueryMicro.cs.inc").read_text(encoding="utf-8-sig")
    return probe.replace(method, extra + "\n" + method).replace(
        idle, '#if AUDIT_ALLOC\n            case "micro":RunQueryMicro();return;\n#endif\n            ' + idle
    )


if __name__ == "__main__":
    src = (HERE.parent / "AuditProbe.cs").read_text(encoding="utf-8-sig")
    dst = HERE / "AuditProbe.cs"
    generated = patch(src)
    dst.write_text(generated, encoding="utf-8")
    print(dst)
