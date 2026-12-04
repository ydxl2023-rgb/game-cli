"""Maintain R's current-candidate matrix; never changes task database or product files."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CANDIDATE = "c58c2e86d72a57e1deb53449d7728d0a7c5d746e31fca4312723ae4ccc544aa3"


def initial():
    accepted = {"P01": ("20261204-180017-party-natural-I01-prefix/natural-I01-result.json", "合法第二人、模型、装备属性、实际行动和结算在最终自然链贯通"),
        "P02": ("20261204-181132-party-formation-swaps/formation-swap-scoped-result.json", "44%真实装备输入同路/跨路实际Swap；冻结身份绝对HP装备不变，返回重启位置保持"),
        "B04": ("20261204-181729-party-battle/independent-individual-hud-and-death-audit.json", "125先死，139继续4次行动；163 HUD样本/652本人HP对照、伤亡目标合法"),
        "B06": ("20261204-180017-party-natural-I01-prefix/natural-I01-result.json", "真实ready/播放中不通关，最后一路完成后唯一收据提交，回城/重启保持"),
        "I01": ("20261204-180017-party-natural-I01-prefix/natural-I01-result.json", "原60321字节连续真实招募/合法装备/两人同路/101002首胜和再次胜利/回城完整重启")}
    gaps = {"P03": "资格、重复/非拥有者与缺路实际拒绝尚需专项", "P04": "总4/第5锁、离驻/取消专项待跑；草稿独立保存依原作N/A",
        "P05": "真实部署重启已过；入场后外部名单变化冻结尚待跑", "P06": "真实旧format4档已读且未丢；旧3/4实际重播待跑",
        "P07": "真实两装备/四部署已读；两组统计接口逐项核对待补", "B01": "101002已实际完成；当前候选101001真实完成待跑",
        "B02": "真实全胜已过；当前候选四人5%实际败局182118正在跑", "B03": "同一冻结多成员报告1x/2x真实回放待跑",
        "B05": "139及Boss逐effect/公式已核；143/127/129连击防反与多目标样本待补", "B07": "首通/重复和60329/10010真领已过；重复提交/领奖待跑",
        "B08": "A/B/晚A实际隔离待跑", "I02": "真实取消已过；加载故障/中途退出/立即新场与旧回调待跑",
        "I03": "每轮已回城/重启无room；跨场资源数量/引用对照待封证", "I04": "当前候选首关实跑与首章/MW026影响差异复用待收齐",
        "I05": "部署六尺寸与往返真实点击通过；新战斗HUD/集结/结果多尺寸待补", "I06": "静态/编译/当前Console0与原档恢复已核；所有验收轮次结束后的最终冻结及交接待完成"}
    cases = []
    for prefix, count in [("R", 6), ("E", 6), ("P", 7), ("B", 8), ("I", 6)]:
        for number in range(1, count + 1):
            key = prefix + str(number).zfill(2)
            case = {"id": key, "status": "incomplete", "finding": gaps.get(key, "待验"), "evidence": []}
            if prefix in ["R", "E"]:
                summary = HERE / ("SUMMARY-059.json" if prefix == "R" else "SUMMARY-062.json")
                case.update(status="passed", finding="此前独立签收保留；候选02招募/装备事务未改，真实联合链另证消费。", evidence=[str(summary.relative_to(ROOT))])
            elif key in accepted:
                path, finding = accepted[key]
                case.update(status="passed", finding=finding,
                    evidence=["client/Library/GameCLI/MultiPartyBattle/acceptance/" + path])
            cases.append(case)
    return {"candidateSha256": CANDIDATE, "reviewer": "/root/r_acceptance", "accepted": False,
        "cases": cases, "currentRun": "B02 actual5%failure + individual HUD / 20261204-182118-party-battle",
        "blocker": "无产品阻塞；剩余必需项继续验收", "newRequiredSubcases": [
            {"id": "N01", "status": "incomplete", "finding": "10010 locked/level0/failed repair不派发不发奖"},
            {"id": "N02", "status": "passed", "finding": "真实1100修理后10010 Completed且未自动发奖，180017run"},
            {"id": "N03", "status": "passed", "finding": "HUD真领76002×10/81005×100及原图/名字/队列自然清理，180017run"},
            {"id": "N04", "status": "incomplete", "finding": "重复报告/领取幂等与重启；自然重启已过，显式重试待补"},
            {"id": "N05", "status": "incomplete", "finding": "旧合法已修复但缺10010一次补派"},
            {"id": "N06", "status": "incomplete", "finding": "旧Active/Completed/Claimed不覆盖收据/状态"},
            {"id": "N07", "status": "passed", "finding": "自然链未伪领60321/60325、不把10010插入chapterTasks或推进父章"}],
        "booleanDelta": {"status": "passed", "cells": 3078, "fightCells": 87,
            "evidence": "client/Library/GameCLI/MultiPartyBattle/acceptance/candidate02-source-export-runtime-bools.json"},
        "uiGates": [{"id": "U" + str(i), "status": "incomplete", "finding": "已有原资源/自然链/个人HUD/部署尺寸证据；待完整影响范围封证"} for i in range(1, 7)],
        "history": []}


def write(value):
    value["generatedUtc"] = datetime.datetime.now(datetime.timezone.utc).isoformat()
    passed = sum(row["status"] == "passed" for row in value["cases"])
    failed = sum(row["status"] == "failed" for row in value["cases"])
    value["counts"] = {"total": 33, "passed": passed, "failed": failed, "pending": 33 - passed - failed}
    value["newSubcaseCounts"] = {status: sum(row["status"] == status for row in value["newRequiredSubcases"])
                                 for status in ["passed", "failed", "incomplete"]}
    (HERE / "CURRENT-MATRIX.json").write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding="utf8")
    lines = ["# 当前联合候选独立验收矩阵", "", "候选02 `" + CANDIDATE + "`，R；未最终签收。",
        "", f"已通过 {passed}/33，失败 {failed}，待验 {33-passed-failed}。新增10010子项另列，不能隐藏在33项分母中。",
        "", "当前：" + value["currentRun"], "", "阻塞：" + value["blocker"], "",
        "|编号|状态|实际结论/剩余缺口|证据|", "|---|---|---|---|"]
    for row in value["cases"]:
        lines.append("|" + "|".join([row["id"], row["status"], row["finding"], "<br>".join(row["evidence"])]) + "|")
    lines += ["", "## 新增10010必需子项", "", "|编号|状态|结论/待验|", "|---|---|---|"]
    lines += ["|" + "|".join([row["id"], row["status"], row["finding"]]) + "|" for row in value["newRequiredSubcases"]]
    lines += ["", "布尔差异：正式源/bytes/实际runtime3078项（含Fight87）独立一致。UI六门槛仍按各自证据完成后签收。",
        "", "历史失败候选与工具轮原始证据保留；当前failed仅统计本候选已确认产品失败，不把尚未完成改写为通过。"]
    (HERE / "CURRENT-MATRIX.md").write_text("\n".join(lines) + "\n", encoding="utf8")
    print(json.dumps({"counts": value["counts"], "newSubcases": value["newSubcaseCounts"], "currentRun": value["currentRun"]}, ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--id")
    parser.add_argument("--status", choices=["passed", "failed", "incomplete", "not-executed"])
    parser.add_argument("--finding")
    parser.add_argument("--evidence", action="append", default=[])
    parser.add_argument("--current")
    parser.add_argument("--blocker")
    args = parser.parse_args()
    path = HERE / "CURRENT-MATRIX.json"
    value = json.loads(path.read_text(encoding="utf8")) if path.exists() else initial()
    assert value["candidateSha256"] == CANDIDATE and len(value["cases"]) == 33
    if args.id:
        assert args.status and args.finding
        row = next(row for row in value["cases"] + value["newRequiredSubcases"] + value["uiGates"] if row["id"] == args.id)
        row.update(status=args.status, finding=args.finding)
        row["evidence"] = args.evidence
        value["history"].append({"id": args.id, "status": args.status, "utc": datetime.datetime.now(datetime.timezone.utc).isoformat()})
    if args.current:
        value["currentRun"] = args.current
    if args.blocker:
        value["blocker"] = args.blocker
    write(value)
