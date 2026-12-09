"""Promote B01 only after a protected actual fresh first-and-second-chapter run succeeds."""
from pathlib import Path
import copy
import datetime
import hashlib
import json


ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
CURRENT = HERE / "candidate04"
FRESH = CURRENT / "fresh-final-01"
SHA = "38ae05b2cb677b06118f3205b3c9591138b8b75ce985c9fc2bdf3ace77e17653"
FIRST_TASKS = [60001, 60002, 60003, 60004, 60101, 60102, 60103, 60104, 60105,
               60106, 60112, 60113, 60114, 60107, 60108, 60109, 60110, 60111]
SECOND_TASKS = [60212, 60217, 60218, 60219, 60220]


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def evidence(path):
    full = ROOT / path
    assert full.is_file(), path
    return {"path": path, "sha256": hashlib.sha256(full.read_bytes()).hexdigest()}


def main():
    scoped = read(FRESH / "scoped-result.json")
    assert scoped["passed"] is True and scoped["scope"] == "independent natural first-and-second chapters"
    assert scoped["finalTask"] == 60321
    initial = read(FRESH / "initial-natural-player.json")
    assert initial["chapter"] == 1 and initial["tracked"] == 60001 and initial["phase"] == "Movie"
    assert initial["save"]["recruit"]["heroes"] == []
    assert initial["save"]["recruit"]["regularCount"] == 0 and initial["save"]["passedStages"] == []
    assert initial["save"]["receipts"] == []
    movie = read(FRESH / "paid-horn-actual-frames-before-interruption.json")
    actual = next(row for row in movie["movies"] if row["name"] == "UIRecruit")
    assert actual["isPlaying"] and actual["frame"] > 0 and actual["time"] > 0
    assert actual["clip"] == "Assets/Data/Widgets/Recruit/heroDrawVideo.mp4"
    after_movie = read(FRESH / "auto-claimed-60112.json")
    assert after_movie["tracked"] == 60113 and after_movie["save"]["recruit"]["pendingHorn"] == 0
    assert any(row["id"] == 60112 and row["status"] == "Claimed" for row in after_movie["tasks"])
    final = read(FRESH / "third-chapter-boundary-after-restart.json")
    assert final["chapter"] == 3 and final["tracked"] == 60321
    assert all(any(row["id"] == task and row["status"] == "Claimed" for row in final["tasks"])
               for task in FIRST_TASKS + SECOND_TASKS)
    assert 101001 in final["save"]["passedStages"] and 101002 not in final["save"]["passedStages"]
    assert read(FRESH / "natural-economy-audit.json")["passed"] is True
    assert read(FRESH / "second-economy-audit.json")["passed"] is True
    integrity_path = CURRENT / "final-integrity-after-fresh/final-integrity.json"
    integrity = read(integrity_path)
    assert integrity["passed"] is True and integrity["candidateManifestSha256AtEnd"] == SHA
    assert integrity["files"] == 5691 and integrity["changed"] == []
    assert not integrity["stopped"]["isPlaying"] and not integrity["stopped"]["isPlayingOrWillChangePlaymode"]
    assert integrity["console"]["totalCount"] == 0
    assert read(FRESH / "frozen-before.json")["manifestSha256"] == SHA
    assert read(FRESH / "frozen-after.json")["changed"] == []
    assert read(FRESH / "native-after.json")["verified"] is True
    for name in ("SUMMARY", "REPORT"):
        suffix = ".json" if name == "SUMMARY" else ".md"
        archived = CURRENT / (name + "-before-fresh-final" + suffix)
        if not archived.exists():
            archived.write_bytes((CURRENT / (name + suffix)).read_bytes())
    value = copy.deepcopy(read(CURRENT / "SUMMARY-before-fresh-final.json"))
    assert value["requiredPassed"] == 28 and value["requiredIncomplete"] == ["B01"]
    base = "tools/chapter-two/acceptance/candidate04/"
    fresh = base + "fresh-final-01/"
    b01 = next(case for case in value["cases"] if case["id"] == "B01")
    b01["status"] = "passed"
    b01["finding"] = ("Actual same new save naturally completed all18 first-chapter tasks and all five second-chapter tasks to60321, "
                      "including full Stop/Play and reconciled inventories. Opening used real Skip/visible Confirm. Paid60112 original clip "
                      "played to frame26/time1.083 before actual Stop/Play; restored paid state naturally finished and auto-claimed without another cost. "
                      "No movie Play/Seek/finish injection and no checkpoint import. Previous Editor-background stall resolved by actual foreground startup; no product change or cross-platform claim.")
    b01["missingEvidence"] = []
    b01["evidence"] = [evidence(fresh + name) for name in (
        "scoped-result.json", "initial-natural-player.json", "actual-opening-skip-confirmation.json",
        "paid-horn-actual-frames-before-interruption.json", "paid-horn-pending-after-restart.json", "auto-claimed-60112.json",
        "natural-economy-audit.json", "second-economy-audit.json", "third-chapter-boundary-after-restart.json",
        "frozen-before.json", "frozen-after.json", "native-after.json", "unity.jsonl")]
    a01 = next(case for case in value["cases"] if case["id"] == "A01")
    a01["finding"] = "Verified binding/identity and final native-user protection after the full fresh run;5691 frozen files unchanged, Console0, no active backup, Editor stopped."
    a01["evidence"] = [evidence(base+"final-integrity-after-fresh/final-integrity.json")]
    g01 = next(case for case in value["cases"] if case["id"] == "G01")
    g01["finding"] = "Actual same new save naturally completed23 first/second-chapter tasks and reached60321, preserving that boundary after restart. No chapter-three interaction executed."
    g01["evidence"] += [evidence(fresh+"third-chapter-boundary-after-restart.json")]
    g02 = next(case for case in value["cases"] if case["id"] == "G02")
    g02["evidence"] += [evidence(fresh+"natural-economy-audit.json"), evidence(fresh+"second-economy-audit.json")]
    value["generatedUtc"] = datetime.datetime.now(datetime.timezone.utc).isoformat()
    value["passed"] = True
    value["wholeAcceptanceComplete"] = True
    value["requiredCount"] = len(value["cases"])
    value["requiredPassed"] = sum(case["status"] == "passed" for case in value["cases"])
    value["failedCaseIds"] = [case["id"] for case in value["cases"] if case["status"] == "failed"]
    value["incompleteCaseIds"] = [case["id"] for case in value["cases"] if case["status"] == "incomplete"]
    # Existing record_progress.mjs consumes numeric failure/incomplete counts.
    value["requiredFailed"] = len(value["failedCaseIds"])
    value["requiredIncomplete"] = len(value["incompleteCaseIds"])
    value["resolvedIncomplete"] = ["B01"]
    value["freshAcceptance"] = {"scope": scoped["scope"], "firstChapterTasks": FIRST_TASKS, "secondChapterTasks": SECOND_TASKS,
        "finalTask": 60321, "checkpointImported": False, "sourceRun": fresh,
        "foregroundControlAfterPaidVideo": evidence(fresh+"native-foreground-control.json")}
    value["finalIntegrity"] = evidence(base+"final-integrity-after-fresh/final-integrity.json")
    value["limits"] = [limit for limit in value["limits"] if not limit.startswith("B01 remains")]
    value["limits"] += ["Actual foreground startup resolved this Editor video stall without product/clip changes; no claim for other platforms",
                         "Prior incomplete reports retained in candidate04/SUMMARY-before-fresh-final.json and REPORT-before-fresh-final.md"]
    assert value["requiredCount"] == 29 and value["requiredPassed"] == 29
    assert value["requiredFailed"] == 0 and value["requiredIncomplete"] == 0
    raw = json.dumps(value, ensure_ascii=False, indent=2)+"\n"
    (CURRENT / "SUMMARY.json").write_text(raw, encoding="utf-8")
    (HERE / "SUMMARY.json").write_text(raw, encoding="utf-8")
    report = """# MW-026 candidate04 最终独立验收

**29/29通过，passed=true；0 failed、0 incomplete。** 候选SHA `38ae05b2cb677b06118f3205b3c9591138b8b75ce985c9fc2bdf3ace77e17653`，5691文件。实现者与验收者独立，未修改产品来消缺。

本轮B01使用真正同一新档，无checkpoint导入：开场实际Skip→可见Confirm后，自然完成首章18任务、第二章5任务，到chapter3/task60321并完整Stop/Play恢复。包含真实修复、购买、制作、治疗、探索、付费影片、免费英雄、旅店、首关101001实际通关，以及第二章医院收入、3032对话、哨子、139常规招募、原Calling自然结束、101002有效集结及Member0/HeroSwap。101002仍没有通关/战斗结算，未执行第三章玩法。

此前60112视频阻塞在本次Editor后台启动条件下出现；用户同意并保持Unity前台后，同一原片恢复真实播放，无产品或视频改动。独立新档实际记录frame26/time1.083/Playing=true后执行完整Stop/Play；付费状态恢复后原片自然结束、自动领取60112，没有再次扣83010，也未调用Play/Seek/影片完成或隐藏Skip。该观察限于本次Editor，不外推其他平台。用户随后释放前台要求，本轮helper改为只读观察，不再主动激活窗口。

两份同档经济核账均通过：首章按导出配置逐项核对奖励、修复/购买/制作/治疗/用餐/影片成本及首关首次奖励，章2入口金币19110、81001×3；第二章19110+实际医院50+任务2040=21200，哨子奖励+1和常规招募-1相抵，81001仍3。所有首章18及第二章5任务实际Claimed，任务60321在重启后保持。

另外28项继续沿用同一冻结04的独立结论：当前候选保留档续玩、首章受影响事件/免费英雄/旅店医院真实关开、1920/2400全屏与safe端点截图及真实返回、中间2160/2340快速几何均通过。R02 Mesh身份及R03返回截断/R04长屏断带均已关闭。03的Calling24步12.451秒、skip/Return/fullStop/lifecycle及边界按精确无运行时代码/配置/framework差异复用；01的未变Entity/战斗边界保留原候选来源。没有新增逐像素或8组完整业务验收要求。

核心证据：`candidate04/fresh-final-01/scoped-result.json`、`paid-horn-actual-frames-before-interruption.json`、`auto-claimed-60112.json`、`natural-economy-audit.json`、`second-economy-audit.json`、`third-chapter-boundary-after-restart.json`、原始unity.jsonl及录制清单；逐项证据及SHA见同目录SUMMARY.json。

最后终检通过：Studio/Unity身份一致；原用户native SHA `f815e600d6a4e48ba3f1c9c80545ccc74913c35ee588cbfe0e68ccf25f85da5c`恢复一致；5691文件changed[]；Console0；无活动备份；Unity两Play旗false，已明确交回开发。未更新数据库/提交/推送/发布，未刷新源码基线。见 `candidate04/final-integrity-after-fresh/final-integrity.json`。

历史完整保留：此前28/29见 `candidate04/SUMMARY-before-fresh-final.json`、`REPORT-before-fresh-final.md`；候选01最终历史见 `SUMMARY-candidate01-final.json`、`REPORT-candidate01-final.md`；候选02/03缺陷、两次验收脚本错误期望及修正依据仍在原目录。最终通过不改写此前真实失败或待验观察。
"""
    (CURRENT / "REPORT.md").write_text(report, encoding="utf-8")
    (HERE / "REPORT.md").write_text(report, encoding="utf-8")
    (HERE / "B01-RESOLUTION.md").write_text(
        "# B01最终解决\n\ncandidate04/fresh-final-01真正同一新档自然完成首章18+第二章5任务至60321。"
        "60112原影片实际播放、完整Stop/Play付费恢复后自然完成；未改产品或影片。原档恢复及5691冻结文件终检通过。"
        "最终29/29结论见candidate04/REPORT.md和SUMMARY.json；B01-ISSUE.md保留此前阻塞原始记录与哈希。\n", encoding="utf-8")
    print(json.dumps({"passed": True, "requiredPassed": 29, "requiredCount": 29, "requiredFailed": 0,
                      "requiredIncomplete": 0, "failedCaseIds": [], "incompleteCaseIds": [], "candidateSha256": SHA}))


if __name__ == "__main__":
    main()
