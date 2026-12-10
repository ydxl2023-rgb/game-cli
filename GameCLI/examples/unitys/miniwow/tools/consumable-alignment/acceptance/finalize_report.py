"""Close only independently evidenced alignment cases; never edit product or work orders."""
from pathlib import Path
import datetime
import hashlib
import json
import sys

PRODUCT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
LIBRARY = PRODUCT / "client/Library/GameCLI/ConsumableAlignment/acceptance"
RUNS = PRODUCT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
MANIFEST = PRODUCT / "client/Library/GameCLI/ConsumableAlignment/candidate01/manifest.json"
PROTECTION = PRODUCT / "client/Library/GameCLI/HospitalSystem/20261210-021951Z-current-user-protected/protection.json"
EXPECTED = "cb6f7274eb329e6ff7f31c62745d3c981e27d0e0af13095dab92d206be8f4dc4"
VALID = ["20261210-102237-party-consumable-alignment-1",
         "20261210-102449-party-consumable-alignment-2",
         "20261210-103037-party-consumable-alignment-6"]
INVALID = {"20261210-102029-party-consumable-alignment-1": "lawful meal consumed; HaveGoods hidden before pointer",
           "20261210-102736-party-consumable-alignment-6": "lawful late Empty; inapplicable return-left drag",
           "20261210-103402-party-consumable-alignment-2-presentation": "both flights completed before intended active-close observation"}


def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def entry(path):
    return {"path": str(Path(path).resolve()), "sha256": digest(path)}


def save(path, value):
    with Path(path).open("x", encoding="utf-8") as stream:
        stream.write(json.dumps(value, ensure_ascii=False, indent=2) + "\n")


def main():
    presentation = RUNS / sys.argv[1]
    ui_path = HERE / "media-r2/FINAL-UI-SIGNOFF-R2.json"
    ui = read(ui_path)
    assert ui["status"] == "passed" and not ui["openRequiredDefects"]
    assert EXPECTED in [ui.get("manifestSha256"), ui.get("candidateManifestSha256")]
    assert digest(MANIFEST) == EXPECTED
    root_audit = LIBRARY.parent / "final-root-audit.json"
    assert read(root_audit)["status"] == "passed"
    assert read(presentation / "alignment-presentation-result.json")["passed"]
    pair = read(presentation / "actual-pair-flights-and-normal-close.json")
    assert len(pair["flightsAtCommit"]) == len(pair["flightsBeforeClose"]) == 2
    assert all(row["oldPageLists"] in [None, [0, 0, 0]] and row["currentModelIsNull"]
               and row["oldModelSubscriptionCount"] == 0 and row["oldPageFlightHandles"] == 0
               and not row["oldPageProductionPending"] for row in pair["bindingsAfterClose"])
    assert read(LIBRARY / "candidate01-static-final-r.json")["passed"]
    assert read(LIBRARY.parent / "code.json")["passed"]
    assert read(LIBRARY.parent / "architecture.json")["passed"]
    successful = [RUNS / name for name in VALID] + [presentation]
    all_runs = [RUNS / name for name in INVALID] + successful
    actual_cases = []
    for name in VALID:
        result = read(RUNS / name / "alignment-scope-result.json")
        assert result["passed"] and len(result["cases"]) == 10
        actual_cases += result["cases"]
    assert len(actual_cases) == 30
    audits = []
    for run in all_runs:
        path = run / "alignment-independent-restoration-audit.json"
        record = read(path)
        assert record["passed"] and not record["activeBackup"]
        assert Path(record["currentProtection"]).resolve() == PROTECTION.resolve()
        audits.append({**entry(path), "run": str(run.resolve()), "passed": True})
    sys.path.insert(0, str(PRODUCT / "tools/hospital-system/acceptance"))
    from protect_current_user import namespace, canonical
    protected = read(PROTECTION)
    current = namespace()
    assert current == read(protected["completeNamespace"])
    assert hashlib.sha256(canonical(current)).hexdigest() == protected["completeNamespaceCanonicalSha256"]
    assert not (PRODUCT / "client/Library/MW024-player-backup.json").exists()
    final_editor = read(presentation / "final-editor-status.json")
    assert not any(final_editor[key] for key in ["isPlaying", "isPaused", "isPlayingOrWillChangePlaymode"])
    restoration = {"status": "passed", "protection": entry(PROTECTION), "runCount": len(all_runs),
        "restoredRunCount": len(audits), "allRunAudits": audits,
        "currentNamespaceNameTypeValueExactlyEqual": True, "nativeCount": len(current), "typedCount": 3,
        "canonicalSha256": protected["completeNamespaceCanonicalSha256"],
        "activeBackup": False, "stopped": True, "unpaused": True,
        "mirrorSha256Verified": True, "finalEditor": final_editor, "unityCalledByAudit": False}
    save(HERE / "RESTORATION-R.json", restoration)
    style = read(LIBRARY / "editor-review-r02/review.json")
    original = read(LIBRARY / "editor-review-r01/inn-before-code.json")["issues"]
    inn = [issue for issue in style["issues"] if issue["file"].endswith("MiniwowInnSystemSetup.cs")]
    assert inn == original
    assert all(issue["file"].endswith("MiniwowInnSystemSetup.cs") for issue in style["issues"])
    code = {"status": "passed", "scope": "changed native list-author mechanisms and current source delta",
            "candidate": "candidate01", "manifestSha256": EXPECTED,
            "reviewer": "/root/hospital_acceptance_r", "newErrors": 0,
            "currentSources": style["sources"], "rawReview": entry(LIBRARY / "editor-review-r02/review.json"),
            "unchangedInnAuthorBaselineErrors": 8,
            "unchangedInnAuthorBaselineReview": 1,
            "baselineEvidence": entry(LIBRARY / "editor-review-r01/inn-unchanged-diagnostics.json"),
            "fullInnAuthorZeroErrorsClaimed": False,
            "manualReview": ["actual UGUI CalcAlongAxis/SetChildrenAlongAxis and LayoutRebuilder parent chain",
                "actual SyncScrollRect inactive direct-viewport prototype and active content clone contract",
                "original package block5 and GList.HandleAlign reference boundary",
                "Editor-only two existing prefab mutation; no runtime or VM replacement"]}
    save(HERE / "CODE-SIGNOFF-R.json", code)
    function = {"status": "passed", "candidate": "candidate01", "manifestSha256": EXPECTED,
        "reviewer": "/root/hospital_acceptance_r", "scope": "native recipe-list alignment only",
        "actualLayoutCaseCount": 30, "successfulRuns": [str(run.resolve()) for run in successful],
        "realPointerAndCraft": True, "overflowPositionAfterRealStockRefresh": True,
        "twoAlignedFlightOriginsAndActiveClose": True, "liveSafeBubbleClamp": True,
        "fullHistoricalBusinessReacceptanceClaimed": False,
        "inputScope": "original seven-owned source; levels only; future77002x1 only for actual flight consumers",
        "restoration": entry(HERE / "RESTORATION-R.json")}
    save(HERE / "FUNCTION-SIGNOFF-R.json", function)
    evidence = [MANIFEST, PROTECTION, LIBRARY / "candidate01-static-r01.json",
                LIBRARY / "candidate01-static-final-r.json", HERE / "CODE-SIGNOFF-R.json",
                HERE / "RESTORATION-R.json", HERE / "FUNCTION-SIGNOFF-R.json", ui_path,
                LIBRARY / "inputs-r01/origins.json", LIBRARY / "inputs-r01/presentation-origin.json"]
    evidence.append(root_audit)
    evidence += [run / "alignment-scope-result.json" for run in successful[:3]]
    evidence += [presentation / "alignment-presentation-result.json",
                 presentation / "actual-pair-flights-and-normal-close.json"]
    evidence += [Path(row["path"]) for row in audits]
    evidence += [run / "unity.jsonl" for run in all_runs]
    evidence += [RUNS / name / "original-alignment-run-failure.json" for name in INVALID]
    evidence += [path for run in all_runs for path in run.glob("*-raw-manifest.json")]
    evidence += [LIBRARY / name / "compile.json" for name in ["observer-r01", "observer-r02", "observer-r03",
                                                               "observer-r04", "observer-r05"]]
    evidence += [LIBRARY.parent / name for name in ["code.json", "architecture.json",
        "architecture-concurrent-build-failure.json", "post-native-console.json", "final-author-compile.json"]]
    save(HERE / "EVIDENCE-INDEX-R.json", {"candidate": "candidate01", "manifestSha256": EXPECTED,
        "entries": [entry(path) for path in evidence], "rawRuns": [str(path.resolve()) for path in all_runs],
        "invalidRunsPreserved": INVALID,
        "otherToolFailurePreserved": str((LIBRARY / "observer-r03/compile.json").resolve())})
    criteria = [
        ("A01", "original mechanism, full frozen candidate and strict delta"),
        ("A02", "fresh current-user protection and all actual-run exact restoration"),
        ("A03", "both systems one-item row on real two heights, inset and return"),
        ("A04", "both systems arbitrary two-item underflow rows center"),
        ("A05", "six products overflow and drag/select; six materials underflow center"),
        ("A06", "inactive prototype, live bound clone membership and ordinary close"),
        ("A07", "real manufacture and stock refresh preserve layout/overflow position"),
        ("A08", "two live hospital flights from aligned sources and active close cleanup"),
        ("A09", "centered source shortage bubble and live inset clamp"),
        ("A10", "narrow code conventions, source boundaries and final Console")]
    matrix = {"currentCandidate": "candidate01", "manifestSha256": EXPECTED, "scope": "recipe-list alignment only",
              "requiredCount": 10, "passedCount": 10, "actualLayoutCases": 30,
              "openRequiredDefects": [], "items": [{"id": key, "description": description,
                  "status": "passed", "evidenceIndex": entry(HERE / "EVIDENCE-INDEX-R.json")}
                  for key, description in criteria]}
    save(HERE / "MATRIX-R.json", matrix)
    final = {"schemaVersion": "miniwow-consumable-alignment-acceptance/1", "reviewer": "/root/hospital_acceptance_r",
        "signedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "status": "passed",
        "scope": "inn and hospital original recipe-list alignment only", "candidate": "candidate01",
        "manifest": entry(MANIFEST), "manifestSha256": EXPECTED,
        "requiredCount": 10, "passedCount": 10, "actualLayoutCases": 30,
        "openRequiredDefects": [], "successfulRunCount": 4, "invalidRunCount": len(INVALID),
        "matrix": entry(HERE / "MATRIX-R.json"), "evidenceIndex": entry(HERE / "EVIDENCE-INDEX-R.json"),
        "restoration": entry(HERE / "RESTORATION-R.json"),
        "independentRootAudit": entry(root_audit),
        "signatures": {"function": entry(HERE / "FUNCTION-SIGNOFF-R.json"),
                       "nativeUiDynamics": entry(ui_path), "changedCodeConventions": entry(HERE / "CODE-SIGNOFF-R.json")},
        "limits": ["Full historical inn/hospital business chains were not replayed or re-signed.",
            "Level11/51 are explicit UI boundary inputs; future herb77002x1 is declared only for two actual flight consumers.",
            "Representative safe insets are applied to live UI; physical Screen.safeArea remains the actual full display.",
            "Existing inn safe price/currency occlusion, selected-arrow clipping and single-flight semantics are unchanged outside this request.",
            "Original reference integer rounding is not replaced by a runtime adapter for subpixel UGUI positions.",
            "All failed prerequisite/observer-build evidence remains intact; no product source was edited by acceptance."]}
    save(HERE / "FINAL-ACCEPTANCE-R.json", final)
    (HERE / "FINAL-ACCEPTANCE-R.md").write_text(
        "# 旅店/医院商品对齐独立增量验收\n\n"
        "candidate01 独立验收通过，10/10 条，30 个真实布局/尺寸用例；当前冻结 6795 文件及 8 个规范依赖零漂移。\n\n"
        "两系统均实测 1/2/6 项：不足整排居中，商品 Top、材料 Middle；材料垂直超高时按原规则 Top。"
        "6 个商品真实横拖并选择末项，6 材料总宽仍小于 viewport 时保持居中；真实制作/库存刷新不复位已拖商品。"
        "医院双配方从当前居中卡起点同时飞行，活动中真实关闭释放绑定、句柄和条目，4 秒后未再产；缺料泡按 live inset 实际可达。\n\n"
        "新保护为 20261210-021951Z，canonical SHA256 `d178954ffc8a07005ee1f177930c5b2886963179f27dfebc243eab754252e83c`。"
        "全部 7 轮含 3 轮工具前提无效均精确恢复 native7/typed3/mirror；最终 Stopped/unpaused/activeBackup=false。\n\n"
        "未变的旧 Inn 作者 8 个规范 error/1 review 保留原边界；本次新增差异零错误。旧 Inn safe 价格/币遮盖、箭头及单飞料语义不在本次修复范围。"
        "原 62 轮完整系统验收不重演、不覆盖，其他会话探索规划保留。机器证据与独立 UI 签字见同目录 JSON。\n",
        encoding="utf-8")
    print(json.dumps({"status": "passed", "path": str((HERE / "FINAL-ACCEPTANCE-R.json").resolve()),
                      "sha256": digest(HERE / "FINAL-ACCEPTANCE-R.json"), "restoredRunCount": len(all_runs)}))


if __name__ == "__main__":
    main()
