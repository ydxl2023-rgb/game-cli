"""Release-specific gates supplement the read-only MW-030 engine."""
import hashlib
import json
import subprocess
from io import BytesIO
from pathlib import Path

import openpyxl


proof_files = {
    "MW-070": "hero-system/completion/acceptance/REVIEW-TOTAL06.md",
    "MW-072": "random-dungeon-system/acceptance/CANDIDATE03.md",
    "MW-074": "idle-production/independent/functional/r3.md",
    "MW-076": "mainline-preflight-mw053/REVIEW.md",
    "MW-077": "equipment-system/STATUS.md",
    "MW-083": "joint83030/ACCEPTANCE-R2.md",
    "MW-048": "manor-resource-system/independent/R4.md",
    "MW-049": "manor-campaign/independent/R2.md",
    "MW-050": "manor-plunder-cheer/independent/R6.md",
    "MW-051": "forge-task-verification/REVIEW.md",
    "MW-052": "mainline-chapters-41-113/REVIEW.md",
    **{f"MW-{n:03}": "mainline-history-closure/REVIEW.md" for n in (54, 55, 56, 78)},
    **{f"MW-{n:03}": "mainline-final-prerequisites/REVIEW.md" for n in (34, 36, 39, 46, 71, 73)},
    **{f"MW-{n:03}": "tower-system/independent/R2.md" for n in (43, 47)},
    **{f"MW-{n:03}": "statue-system/independent/R3.md" for n in (44, 45)},
}

criteria = {
    "MW-053": [
        "原始方法、框架、批准差异|conditions.csv + mainline-preflight-mw053/DELIVERY.md + 本批变更说明",
        "真实成功、拒绝、取消、重入及恢复|七项逐笔业务账本与跨进程重启",
        "参数及通用机制|mechanisms.csv + 错参和重复拒绝实测 + 代码审查",
        "页面交互与适配|四档尺寸和安全区原片、PTS、命中与独立媒体复核",
        "助威、常规招募及竞技场独立次数|64224～64226 激活、0→3、封顶及退出恢复收据",
        "076 引导与完成闭环|deferred.csv + 七项实点、原片与重启证据",
        "授权和历史轮次|joint4282/ACCEPTANCE-R1.md + tickets.csv + 本批轮次记录",
    ],
    "MW-057": [
        "已签收能力与内容|mainline.csv + tickets.csv + capability-priority-queue.json",
        "真实末章和终止|七项业务收据、最后一笔领取、登录与完整重启",
        "独立复核|各专项验收范围、本批独立业务和媒体报告",
        "英雄基础门禁|070、071，heroes 见 hero-system/completion/MECHANISM-COVERAGE-TOTAL06.md",
        "57 人资源及差异|071、mainline-final-prerequisites/REVIEW.md + assets.csv",
        "随机事件、资源、装备来源、挂机|072、073、074、items.csv + resource-edges.csv",
        "任务、对话、引导基础|076、conditions.csv + guides.csv + npc.csv + 变更回归",
        "完整装备与三店|077、034、051、equipment-system/STATUS.md + forge-task-verification/REVIEW.md",
        "延期消费者|external.csv + deferred.csv + npc.csv + totems.csv + illustrations.csv + 末章联验",
        "全量自动和代表实测|validation.json + mainline.csv + 七项业务、交易、重启和媒体",
        "递归门禁、授权和旧档|validation.json/open057 + 113已领未领及末章实测，053通过后复查",
    ],
}


def verify_chapters(a):
    chapters = a["ch"]
    assert list(chapters) == [x["ID"] for x in a["tb"]("chaptertask")] == list(range(1, 115))
    sheet = openpyxl.load_workbook("config/propTask.xlsx", read_only=True)["TaskChapter"]
    rows = list(sheet.values)
    assert rows[1][:4] == ("ID", "NumID", "TaskIDs", "NextChapterID")
    assert len(rows) == 117
    for n, row in enumerate(rows[3:], 1):
        chapter = chapters[n]
        assert row[:2] == (chapter["ID"], chapter["NumID"]) == (n, n)
        assert list(map(int, row[2].strip("{}").split(","))) == chapter["TaskIDs"]
        assert row[3] == chapter["NextChapterID"] == (n+1 if n < 114 else 0), n
    for i in chapters[114]["TaskIDs"]:
        assert a["local"][i]["FinishValue"] == 3
        assert a["local"][i]["Rewards"] == [{"Id": 70001, "Num": 10000}]


def verify_change(path, prior, digest, tables):
    """Permit only the independently recomputed chapter transition."""
    base = subprocess.check_output(["git", "show", "1e78f7277:./" + path])
    assert prior in {hashlib.sha256(b).hexdigest() for b in (base, base.replace(b"\n", b"\r\n"))}, path
    if path == "config/propTask.xlsx":
        before = openpyxl.load_workbook(BytesIO(base), read_only=True)
        after = openpyxl.load_workbook(path, read_only=True)
        assert before.sheetnames == after.sheetnames
        changes = []
        for name in before.sheetnames:
            old = list(before[name].values)
            new = list(after[name].values)
            for r, (left, right) in enumerate(zip(old, new, strict=True), 1):
                for c, (x, y) in enumerate(zip(left, right, strict=True), 1):
                    if x != y:
                        changes.append((name, r, c, x, y))
        assert changes == [("TaskChapter", 116, 4, 0, 114)], changes[:10]
        delta = "TaskChapter!D116 0→114"
    elif path == "client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes":
        original = json.loads(base)
        assert original["data"]["113"]["NextChapterID"] == 0
        original["data"]["113"]["NextChapterID"] = 114
        assert original == json.loads(Path(path).read_bytes())
        delta = "113.NextChapterID 0→114"
    else:
        raise AssertionError(("review MW-082 evidence", path, digest))
    tables.setdefault("changes", []).append(dict(path=path, prior=prior, current=digest, delta=delta))


def build_matrix(a, tables, positions, batch, proof):
    db, read, main, join = a["db"], a["read"], a["main"], a["cat"]
    assert len(tables["changes"]) == 2
    assert len(tables["systems"]) == 56
    assert len({r["condition"] for r in tables["external"]}) == 16
    assert len(tables["deferred"]) == 226
    assert set(db["MW-053"]["original_task_ids"]) == {64224, 64225, 64226}
    assert "MW-053" in db["MW-057"]["depends_on"]
    if db["MW-057"]["status"] == "done":
        assert not a["pending"](a["closure"]("MW-057"))
    for k in a["closure"]("MW-057"):
        if db[k]["status"] == "done":
            assert db[k]["completion_evidence"], k
    tables["criteria"] = []
    for k, links in criteria.items():
        for n, (text, link) in enumerate(zip(db[k]["definition"]["acceptance"], links, strict=True), 1):
            scope, evidence = link.split("|", 1)
            tables["criteria"].append(dict(ticket=k, number=n, original=text, scope=scope,
                                           review=evidence, ticketStatus=db[k]["status"]))
    for path in ("manor-mystic-realm/independent/R3.md", "mainline-chapters-15-26/REPAIRS.md",
                 "mainline-chapters-27-40/evidence/delivery.csv", "joint83030/EDGES.md",
                 "joint83030/ACCEPTANCE-R1.md", "hero-system/completion/MECHANISM-COVERAGE-TOTAL06.md",
                 "task-dialogue-guide-foundation/independent/round05.md", "equipment-system/DELIVERY.md",
                 "statue-system/independent/R3-inventory.md", "mainline-dependency-audit/FINDINGS.md",
                 "development-tasks/DEVELOPMENT-WORKFLOW.md", "development-tasks/AUDIT-FOLLOWUP.md",
                 "development-tasks/CHAPTER-CAPABILITY-PLAN.md", "mainline-preflight-mw053/ROUNDS.md"):
        read("tools/" + path)
    retest = {61082: "mainline-chapters-01-10/independent/r3-functional.md",
              61088: "mainline-chapters-01-10/independent/r3-functional.md",
              61501: "arena-system/FINAL-REVIEW.md"}
    recruit = a["cfg"]("RecruitStep")
    tables["mainline"], tables["npc"] = [], []
    for i, (n, pos) in main.items():
        r = positions[i]
        abilities = set(a["jobs"](r["system"])) - {"MW-057", "MW-087", "MW-053"}
        if i in db["MW-053"]["original_task_ids"]:
            abilities.add("MW-053")
        assert abilities and all(k in a["closure"]("MW-057") for k in abilities), (i, abilities)
        assert r["receipt"] and r["evidence"] and r["consumer"] and r["ledger"], i
        supporting = {proof[k] for k in abilities | {batch[i]} if k in proof}
        if i == 62810:
            supporting.add("manor-mystic-realm/independent/R3.md")
        if i in retest:
            assert str(i) in read("tools/" + retest[i])
            supporting.add(retest[i])
        if int(r["talk"]):
            step = recruit[i]
            assert step["DialogueGroupID"] == int(r["talk"]) and step["Kind"] == 1, i
            tables["npc"].append(dict(id=i, building=step["BuildingID"], prerequisite=step["RequiredTaskID"],
                                       dialogue=r["talk"], proof=retest.get(i, r["evidence"]), history=r["receipt"]))
        history = r["receipt"]
        if n == 114:
            r["receipt"] = "本批业务收据另核，静态检查不代签"
        tables["mainline"].append(dict(chapter=n, position=pos, **r, batchStatus=db[batch[i]]["status"],
                                       ability=a["state"](sorted(abilities)), historicalReceipt=history,
                                       supporting=join(sorted(supporting)),
                                       pending=a["pending"](abilities | {batch[i]})))
    assert len(tables["npc"]) == 11 and len(tables["mainline"]) == 754
    original = {(x["task"],x["node"]): x for x in a["paths"] if x["original"] and x["task"] in main}
    actual = {(x["task"],x["node"]): x for x in a["paths"] if x["exported"] and x["task"] in main}
    assert len({g for _,g in original}) == 1107 and len({g for _,g in actual}) == 1103
    assert {i for i,g in original.keys() ^ actual.keys()} == {62202}
    for row in tables["deferred"]:
        i, node = int(row["task"]), int(row["node"])
        assert row["path"] == original[i,node]["params"]
        assert ((i,node) in actual) == (i != 62202)
        row["historicalDisposition"] = row.pop("disposition")
        row["ownerStatus"] = a["state"](["MW-"+s for s in row["owner"].split("/")])
        row["receipt"] = positions[i]["receipt"]
        row["review"] = positions[i]["proof"]
    for confirm, counts in [(True, (1,19)), (False, (45,63))]:
        records = [x for x in tables["deferred"] if ("ExploreDifficultPage" in x["path"]) == confirm]
        assert (len({x["path"] for x in records}), len({x["node"] for x in records})) == counts
    tables["totems"] = [r for r in tables["items"] if r["effect"] == "GiveTotemEffect"]
    assert {r["id"]: r["grants"] for r in tables["totems"] if r["auto"] == "True"} == {
        "610102":"61507×1", "620102":"62001×1", "630102":"62201×1"}
    tables["illustrations"] = json.loads(read("tools/mainline-chapters-01-10/illustrations/assets.json"))
    assert {r["line"] for r in tables["illustrations"]} == {3030001, 3033001}
    for row in tables["illustrations"]:
        for path in [row["source"], "client/" + row["destination"]]:
            digest = hashlib.sha256(Path(path).read_bytes()).hexdigest()
            assert digest == row["sha256"]
            a["inputs"][path] = digest
    tables["evidence"] = list(check_references(db, read))
    for task in a["seed"]:
        encoded = json.dumps(task, ensure_ascii=False, separators=(",", ":")).encode()
        assert hashlib.sha256(encoded).hexdigest() == db[task["id"]]["definition_sha256"]
    tables["rollouts"] = []
    for ticket, name, field, count in [("MW-071","heroes","asset",894), ("MW-073","dungeons","unity",1004)]:
        seen = {}
        for row in a["rows"]("mainline-final-prerequisites/raw/b/" + name + "/resources"):
            if not row[field]:
                continue
            for path, guid, sha in zip(row[field].split("|"), row["guid"].split("|"), row["sha256"].split("|"), strict=True):
                if not path.startswith("client/"):
                    path = "client/" + path
                assert seen.setdefault(path, (guid,sha)) == (guid,sha)
        assert len(seen) == count, (name,len(seen))
        for path,(guid,sha) in seen.items():
            assert hashlib.sha256(Path(path).read_bytes()).hexdigest() == sha, path
            assert "guid: " + guid in Path(path + ".meta").read_text(encoding="utf-8-sig").splitlines(), path
            tables["rollouts"].append(dict(ticket=ticket,path=path,guid=guid,sha256=sha))
    read("client/Assets/Scripts/Systems/Home/HomeVillageEntity.ManorTasks.cs")


def check_references(db, read):
    """Keep unavailable historical paths explicit. Never substitute stale artifacts."""
    root = Path.cwd().resolve()
    alternate = {
        "MW-012": "tools/joint83030/ACCEPTANCE-R1.md",
        "MW-013": "tools/joint83030/ACCEPTANCE-R1.md",
        "MW-019": "tools/hospital-system/acceptance/OLD-MW019-MW020-INDEPENDENT-R.md",
        "MW-020": "tools/hospital-system/acceptance/OLD-MW019-MW020-INDEPENDENT-R.md",
        "MW-024": "tools/chapter-one-closeout/acceptance/REPORT.md",
        "MW-067": "tools/building-system/acceptance/extra-round5-hospital143-independent-r01/FINAL-SIGNATURES-R.md",
    }
    for k, ticket in db.items():
        for ref in ticket["completion_evidence"]:
            path = ref if isinstance(ref, str) else ref["path"]
            expected = ref.get("sha256","").lower() if isinstance(ref, dict) else ""
            digest, alternate_review = "", ""
            if path == "git:c8ab3fc9":
                resolved = subprocess.check_output(["git","rev-parse","--verify","c8ab3fc9^{commit}"], text=True).strip()
                state = "commit"
            else:
                local = Path(path)
                if local.is_absolute():
                    local = Path(local.as_posix().split("/unitys/miniwow/")[-1])
                assert local.resolve().is_relative_to(root), path
                resolved = local.as_posix()
                if local.is_file():
                    digest = hashlib.sha256(local.read_bytes()).hexdigest()
                    if expected:
                        assert digest == expected, (k, path)
                    state = "relocated" if Path(path).resolve() != local.resolve() else "present"
                else:
                    alternate_review = alternate[k]
                    assert read(alternate_review)
                    state = "historical file missing"
            yield dict(ticket=k, original=path, resolved=resolved, status=state,
                       expected=expected, actual=digest, laterReview=alternate_review)
