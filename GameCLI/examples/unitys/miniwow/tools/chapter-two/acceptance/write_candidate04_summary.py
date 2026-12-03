"""Record independently completed candidate04 checks and explicitly scoped evidence reuse."""
from pathlib import Path
import copy
import datetime
import hashlib
import json


ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
CURRENT = HERE / "candidate04"
SHA = "38ae05b2cb677b06118f3205b3c9591138b8b75ce985c9fc2bdf3ace77e17653"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def evidence(path):
    full = ROOT / path
    assert full.is_file(), path
    return {"path": path, "sha256": hashlib.sha256(full.read_bytes()).hexdigest()}


def main():
    old_summary = HERE / "SUMMARY-candidate01-final.json"
    old_report = HERE / "REPORT-candidate01-final.md"
    if not old_summary.exists():
        old_summary.write_bytes((HERE / "SUMMARY.json").read_bytes())
    if not old_report.exists():
        old_report.write_bytes((HERE / "REPORT.md").read_bytes())
    original = read(old_summary)
    assert original["candidateSha256"] == "573d8a56c9cda9befa433f4dc7d1c49f4ca88e856816e29820eb306ba94097bd"
    assert hashlib.sha256((ROOT / "tools/chapter-two/candidate-review-04.json").read_bytes()).hexdigest() == SHA
    checks = ["layout-focus-02", "legacy-01", "first-dialogue-01", "free-heroes-facilities-02"]
    for folder in checks:
        assert read(CURRENT / folder / "scoped-result.json")["passed"] is True
    assert read(CURRENT / "layout-focus-02/visual-review.json")["passed"] is True
    assert read(CURRENT / "final-integrity/final-integrity.json")["passed"] is True
    audit = read(CURRENT / "candidate-diff-audit.json")
    assert audit["drift"] == []
    assert audit["differences"][1]["runtimeCSharpChanged"] == []
    assert audit["differences"][1]["configurationChanged"] == []
    assert audit["differences"][1]["frameworkChanged"] == []
    effects = read(CURRENT / "effect-semantic-audit.json")
    assert len(effects["differences"]) == 1
    assert effects["differences"][0]["path"].endswith("/kuosan::ParticleSystemRenderer/m_Mesh/guid")
    for filename in ("compile", "console", "UIRecruitCall-metadata", "UIRecruitWhistle-metadata",
                     "UIRecruitCall-references", "UIRecruitWhistle-references"):
        assert read(ROOT / "client/Library/GameCLI/ChapterTwo/final04" / (filename+".json"))["ok"] is True
    assert read(ROOT / "client/Library/GameCLI/ChapterTwo/code-verification-final02.json")["passed"] is True
    assert read(ROOT / "client/Library/GameCLI/ChapterTwo/architecture-verification-final02.json")["passed"] is True
    cases = copy.deepcopy(original["cases"])
    base = "tools/chapter-two/acceptance/"
    current = base + "candidate04/"
    reuse = [current+"candidate-diff-audit.json", current+"effect-semantic-audit.json", current+"R02-native-inspection.json"]
    updates = {
        "A01": ("Verified binding/identity and final native-user protection;5691 frozen files unchanged, Console0, no active backup, Editor stopped.",
                [current+"final-integrity/final-integrity.json"]),
        "A03": ("Current04 formal compile, Console, Metadata and native references passed; runtime C# unchanged03, with existing passed oathx-code/10 and architecture reports reused within their stated limits.",
                ["client/Library/GameCLI/ChapterTwo/final04/compile.json", "client/Library/GameCLI/ChapterTwo/final04/console.json",
                 "client/Library/GameCLI/ChapterTwo/final04/UIRecruitCall-metadata.json", "client/Library/GameCLI/ChapterTwo/final04/UIRecruitWhistle-metadata.json",
                 "client/Library/GameCLI/ChapterTwo/code-verification-final02.json", "client/Library/GameCLI/ChapterTwo/architecture-verification-final02.json"]),
        "B02": ("Current04 continues a retained actual chapter-one completion through all five second-chapter tasks; this is not a same-new-save B01 run.",
                [current+"legacy-01/scoped-result.json", current+"legacy-01/legacy-fixture-source.json", current+"legacy-01/third-chapter-boundary.json"]),
        "C01": ("Current04 collects actual hospital50 once; task10 is a separate claim.",
                [current+"legacy-01/hospital-collected-before-task-reward.json", current+"legacy-01/claimed-60212.json"]),
        "D01": ("Current04 actual3032 dialogue completes60217 without inventing an83010 reward.",
                [current+"legacy-01/brother-completed-native.json", current+"legacy-01/claimed-60217.json"]),
        "D02": ("Current04 original whistle idle/sui, delayed real input, interrupted animation restart and automatic receipt grant81001 once.",
                [current+"legacy-01/whistle-original-idle-native.json", current+"legacy-01/whistle-original-sui-native.json", current+"legacy-01/whistle-auto-claimed.json"]),
        "D03": ("Current04 repeated five reward intentions leave the ledger unchanged; unclaimed3032 state survives actual restart. Unacknowledged dialogue cancellation uses retained unchanged mechanism evidence.",
                [current+"legacy-01/duplicate-five-second-reward-requests.json", current+"legacy-01/second-completed-60217-after-restart.json"]),
        "E01": ("Current04 uses actual143/127/139 Spine candidates, configured81001x1 and first result139; source Calling body icons and six original effects were independently checked on03.",
                [current+"legacy-01/first-call-original-candidates-native.json", current+"legacy-01/first-call-detached-boundaries.json", base+"candidate03/calling-normal-01/scoped-result.json"]),
        "E02": ("Current04 one committed call owns139, consumes81001 once, regularCount1 and pending139. Focused first-chapter free129/133 leave regularCount0 and83010 unchanged.",
                [current+"legacy-01/first-call-committed-unacknowledged.json", current+"free-heroes-facilities-02/free-three-heroes-regular-count-zero.json"]),
        "E03": ("03 actual insufficient81001 rejects without a transaction;04 runtime and configuration unchanged, so scoped03 evidence is reused.",
                [base+"candidate03/reveal-01/call-insufficient/scoped-result.json"]),
        "E04": ("03 actual duplicate business intention during Calling preserves the one committed transaction; unchanged runtime evidence reused for04.",
                [base+"candidate03/calling-normal-01/repeat-business-intent-during-calling.json"]),
        "E05": ("03 actual skip/Return interruption/full Stop/lifecycle passed;04 unchanged runtime reuses those checks and current04 naturally finishes Calling and restores pending result after restart.",
                [base+"candidate03/reveal-01/matrix-results.json", current+"legacy-01/first-call-result-unacknowledged-after-restart.json"]),
        "E06": ("Existing139 rejection and true5/15 fragment display reuse passed03; missing legacy field migration reuses01 unchanged Entity/config evidence.",
                [base+"candidate03/reveal-01/call-owned/scoped-result.json", base+"candidate03/reveal-01/call-fragments/actual-fragments-5-of-15.json", base+"boundaries-01/legacy-fields/scoped-result.json"]),
        "F02": ("Current04 actual101002 three-team assembly and Member0/HeroSwap preserve attempt identity and spend one action.",
                [current+"legacy-01/actual-old-road-exchange.json"]),
        "F04": ("Current04 assembly has no battle inputs/rooms, no101002 victory or first-clear;2000 task reward remains separate.",
                [current+"legacy-01/actual-old-road-exchange.json", current+"legacy-01/claimed-60220.json"]),
        "F05": ("Current04 unclaimed101002 assembly survives full restart and task claim needs no duplicate assembly.",
                [current+"legacy-01/old-road-assembly-unclaimed-after-restart.json", current+"legacy-01/claimed-60220.json"]),
        "G01": ("Current04 five actual claims naturally reach chapter3/task60321 and restore there; no chapter-three interaction executed.",
                [current+"legacy-01/third-chapter-boundary.json", current+"legacy-01/third-chapter-boundary-after-restart.json"]),
        "G02": ("Current04 reconciles19110+hospital50+task2040=21200; taskwhistle+1 and call-1 cancel, ending81001 remains3.",
                [current+"legacy-01/second-economy-audit.json"]),
        "H01": ("Original Calling presentation omissions repaired:03 full24 highlights in source order and12.451s versus source12.2058s plus frame scheduling, six original effects, original static body icons, hidden main HUD/visible town and result close restoration. Current04 naturally runs the same presentation; repaired Mesh remains correct. No per-pixel requirement inferred.",
                [base+"candidate03/calling-normal-01/source-timing-comparison.json", base+"candidate03/calling-normal-01/observed-original-candidate-order.json", base+"candidate03/calling-normal-01/scoped-result.json",
                 current+"legacy-01/first-call-result-native.json", current+"R02-native-inspection.json"]),
        "H02": ("Latest user scope: layout anchors/stretch/major positions and interaction.04 full/safe geometry passed at1920/2160/2340/2400;1920/2400 screenshots and actual close/reopen passed. R03 back arrow clipping and R04 long-screen gap repaired. No eight full gameplay reruns or pixel matching claimed.",
                [current+"layout-focus-02/scoped-result.json", current+"layout-focus-02/visual-review.json"]),
        "H03": ("03 actual modal loading cancellation, close/reopen, unpaid full restart and pending-result relogin reuse unchanged runtime. Current04 chapter-one ordinary dialogue/defaultfalse event, freeheroes and actual Inn/Hospital close/restore also pass; derived compatibility fixture does not replace B01.",
                [base+"candidate03/reveal-01/lifecycle/scoped-result.json", current+"first-dialogue-01/scoped-result.json", current+"free-heroes-facilities-02/scoped-result.json",
                 base+"candidate03/first-chapter-after-paid-movie-derived-preferences-origin.json"]),
        "H04": ("Retained original native authoring/GUID audit plus current04 formal prefab references/Metadata validate native asset delivery. Current04 changes restricted to7 frozen files; all other runtime/config/framework bytes unchanged03.",
                [base+"authoring-rebuild-review.json", "client/Library/GameCLI/ChapterTwo/final04/UIRecruitCall-references.json", "client/Library/GameCLI/ChapterTwo/final04/UIRecruitWhistle-references.json"]),
    }
    for case in cases:
        identifier = case["id"]
        case["previousCandidate"] = original["candidateSha256"]
        case["previousEvidenceRetainedIn"] = evidence(base+"SUMMARY-candidate01-final.json")
        case["evidenceReuseAudit"] = [evidence(path) for path in reuse]
        if identifier == "B01":
            case["status"] = "incomplete"
            case["finding"] = "Same fresh save all18 first-chapter and five second-chapter tasks remains uncompleted: actual paid60112 video stayed at frame0. User deferred further video work. Focused/derived fixtures and retained continuation are not B01; no waiver or full MW-026 completion claimed."
            case["evidence"] = [evidence(base+"B01-ISSUE.md"), evidence(base+"fresh-05-skip-confirm/FAILURE.txt")]
            case["missingEvidence"] = ["Successful natural same-new-save completion of both chapters"]
        elif identifier in updates:
            case["status"] = "passed"
            case["finding"], paths = updates[identifier]
            case["evidence"] = [evidence(path) for path in paths]
            case["missingEvidence"] = []
        else:
            assert case["status"] == "passed"
            case["finding"] += " Reused within unchanged01 Entity/config/battle mechanisms, audited against04; not represented as a new runtime run."
            # Historical hashes stay in the preserved01 report; current report
            # names the preserved review rather than rehashing mutable files.
            case["evidence"] = [evidence(base+"SUMMARY-candidate01-final.json")]
    value = {"generatedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
             "reviewer": "/root/chapter_two_acceptance_resume", "implementerIndependent": True,
             "candidateManifest": "tools/chapter-two/candidate-review-04.json", "candidateSha256": SHA, "files": 5691,
             "passed": False, "secondChapterScopedPassed": True,
             "requiredCount": len(cases), "requiredPassed": sum(case["status"] == "passed" for case in cases),
             "requiredFailed": [case["id"] for case in cases if case["status"] == "failed"],
             "requiredIncomplete": [case["id"] for case in cases if case["status"] == "incomplete"],
             "cases": cases, "closedDefects": ["R02", "R03", "R04", "candidate01-H01"],
             "harnessCorrections": [
                 {"evidence": current+"layout-focus-01/layout-focus-FAILURE.txt", "reason": "Whole-save equality included autonomous exploration timers; transaction fields remained unchanged; corrected02 passes."},
                 {"evidence": current+"free-heroes-facilities-01/free-heroes-facilities-FAILURE.txt", "reason": "Incorrect expectation that Inn hides Camp VM. Actual established event keeps Camp true under facility cover; corrected02 passes real close/reopen."}],
             "limits": ["B01 remains incomplete; no complete MW-026 status", "No Android/device proof or per-pixel visual matching", "No MW-027, database update, commit, push or publication", "No source baseline refresh; existing source study drift limitation retained"],
             "finalIntegrity": evidence(current+"final-integrity/final-integrity.json")}
    assert value["requiredCount"] == 29 and value["requiredPassed"] == 28
    assert value["requiredIncomplete"] == ["B01"] and not value["requiredFailed"]
    raw = json.dumps(value, ensure_ascii=False, indent=2)+"\n"
    (CURRENT / "SUMMARY.json").write_text(raw, encoding="utf-8")
    (HERE / "SUMMARY.json").write_text(raw, encoding="utf-8")
    report = """# MW-026 candidate04 独立复验

候选 SHA `38ae05b2cb677b06118f3205b3c9591138b8b75ce985c9fc2bdf3ace77e17653`，5691 文件。

**第二章专项通过；完整29项为28 passed、B01 incomplete、0 failed。不能据此宣称 MW-026 完整完成。** B01仍缺同一新档自然完成首章18任务及第二章5任务的成功证据；60112付费影片frame0问题按用户要求暂缓，不继续排查，也不以保留档或派生档冒充新档。

本轮04保留真实首章完成档自然续玩全部五任务，完成实际医院收入、3032对话、原哨子输入/中断恢复、139单次招募和原Calling自然结束、真实101002集结及Member0/HeroSwap，最后到chapter3/task60321并实际重启保持。金币19110+50+2040=21200，81001的任务+1/招募-1相抵；101002仍未通关，没有战斗结算或第三章实现。证据 `candidate04/legacy-01`。

按用户最新适配范围，本轮只要求锚点、伸缩、主要位置和交互：1920/2400全屏与模拟safe截图及真实返回/重开通过，中间2160/2340快速几何检查通过。返回箭头完整在界内；长屏主体背景连续连接footer，原R03/R04关闭。没有重复8组完整业务或逐像素验收。证据 `candidate04/layout-focus-02/visual-review.json`。

首章受影响事件兼容通过：普通对话保持原HUD，取消重进不改招募台账；免费129/133仍count0且83010不变；旅店、医院实际导航和关闭恢复通过，沿用底层Camp VM=true、页面覆盖的既有机制。免费英雄专项从历史60112完成状态重建的明确派生隔离档启动，绝不作为B01。证据 `candidate04/first-dialogue-01`、`candidate04/free-heroes-facilities-02`及派生档origin。

对03仅7个冻结文件变更，运行时C#/配置/framework完全相同。03已通过的24步12.451秒完整Calling、skip/Return/full Stop/lifecycle和拒绝/碎片边界按差异复用；当前04自然路线另实际经历完整Calling。对01未变的Entity/配置/战斗边界只复用有明确原候选来源的证据。原生爆开40对象语义比较仅有已修复kuosan Mesh GUID差异；04再次原生inspect确认正确负PathID Mesh、零缺引用。具体逐项依据见同目录SUMMARY.json。

两次验收脚本错误期望的失败原始记录保留：layout-focus-01误比较自主探索计时，事务未变；free-heroes-facilities-01误期望Inn隐藏Camp。修正均有源机制依据，02通过；不计为产品回归。

终检：绑定和身份一致，原用户native SHA `f815e600d6a4e48ba3f1c9c80545ccc74913c35ee588cbfe0e68ccf25f85da5c`恢复一致，5691文件changed[]，Console0，无活动备份，Unity两Play旗false，已明确交回开发。验收未改产品，未刷新源码基线，未更新数据库/提交/推送/发布。证据 `candidate04/final-integrity/final-integrity.json`。

旧候选01最终结论与视频追加保留在SUMMARY-candidate01-final.json、REPORT-candidate01-final.md及VIDEO-ADDENDUM.md；候选02/03失败报告保持原样。当前报告不改写历史观察。
"""
    (CURRENT / "REPORT.md").write_text(report, encoding="utf-8")
    (HERE / "REPORT.md").write_text(report, encoding="utf-8")
    print(json.dumps({"candidateSha256": SHA, "secondChapterScopedPassed": True, "requiredPassed": 28,
                      "requiredCount": 29, "requiredIncomplete": ["B01"], "requiredFailed": []}))


if __name__ == "__main__":
    main()
