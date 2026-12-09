"""Read-only source/formal-export/runtime boolean consistency check.

No source edits, export, Unity calls or acceptance verdict. This detects the
D060-CONFIG01 loss independently of resolver diagnostic inputs.
"""
import argparse
import hashlib
import json
from pathlib import Path
import warnings
import openpyxl
from s2_runner import ROOT


def review(runtime=None):
    warnings.filterwarnings("ignore", category=UserWarning, module="openpyxl")
    results, files, mismatches = [], [], []
    runtime = json.loads(runtime.read_text(encoding="utf-8-sig")) if runtime else None
    for source in sorted((ROOT / "config").glob("*.xlsx")):
        book = openpyxl.load_workbook(source, data_only=False)
        for sheet in book:
            if sheet.max_row < 4:
                continue
            headers = [cell.value for cell in sheet[1]]
            types = [cell.value for cell in sheet[3]]
            exported = ROOT / "client/Assets/Data/Jsons/Excels" / (sheet.title + "Config.bytes")
            if not exported.is_file() or "ID" not in headers or "bool" not in types:
                continue
            data = json.loads(exported.read_text(encoding="utf-8-sig")).get("data", {})
            if not isinstance(data, dict):
                continue
            for row in list(sheet)[3:]:
                identity = row[headers.index("ID")].value
                actual = data.get(str(identity))
                if actual is None:
                    continue
                for cell, field, type_ in zip(row, headers, types):
                    if type_ != "bool":
                        continue
                    value = cell.value
                    expected = str(value).lower() in ["true", "1"] if value is not None else False
                    observed = actual.get(field)
                    result = {"source": str(source.relative_to(ROOT)), "sheet": sheet.title,
                        "id": identity, "field": field, "cell": cell.coordinate,
                        "sourceCellType": cell.data_type, "sourceValue": value,
                        "expected": expected, "exported": observed}
                    if observed is not expected:
                        mismatches.append(result.copy())
                    group = {"FightModel": "models", "FightPlay": "plays"}.get(sheet.title)
                    if runtime is not None and group and str(identity) in runtime[group]:
                        result["actualFrozenRuntime"] = runtime[group][str(identity)][field]
                        if result["actualFrozenRuntime"] is not observed:
                            mismatches.append(result.copy())
                    results.append(result)
            for path in [source, exported]:
                item = {"path": str(path.relative_to(ROOT)), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
                if item not in files:
                    files.append(item)
    return {"readOnly": True, "unityOperated": False, "cellsChecked": len(results),
        "booleanConsistencyPassed": not mismatches, "mismatches": mismatches,
        "cells": results, "files": files,
        "scope": "Source bool semantics versus formal bytes and optional actual frozen runtime; not gameplay/UI/full-work-order acceptance."}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--runtime", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = review(args.runtime)
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps({key: result[key] for key in ["cellsChecked", "booleanConsistencyPassed", "mismatches"]}, ensure_ascii=False))
    if result["mismatches"]:
        raise SystemExit(1)
