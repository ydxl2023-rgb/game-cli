"""Read-only inventory of project-owned Continuous checkpoints only. Never stages saves."""
from collections import Counter
from datetime import datetime, timedelta, timezone
from hashlib import sha256
import json
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[4]
ROOT = PROJECT/"client/Library/GameCLI/Continuous"
EXCEL = PROJECT/"client/Assets/Data/Jsons/Excels"
ZONE = timezone(timedelta(hours=8))
NOW = datetime.now(ZONE)
TODAY = NOW.date()
BEFORE = 'Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00170.json'
AFTER = 'Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00171.json'
LAST = 'MW052-R3-113/20261218-100904-685f45d3/checkpoints/00021.json'


def read(path):
    return json.loads(path.read_bytes())


def scan():
    settings = read(EXCEL/"GrowthTrialSettingConfig.bytes")["data"]["5"]
    areas = read(EXCEL/"ExploreAreaConfig.bytes")["data"]
    gates = [*areas["7"]["RequiredBossIDs"], *areas["8"]["RequiredBossIDs"]]
    counts = Counter()
    days, periods, maps = Counter(), Counter(), Counter()
    picks = {}
    candidates = {}
    for p in sorted(ROOT.glob("*/*/checkpoints/*.json")):
        if any(a.is_symlink() or a.is_junction() for a in (p,*p.parents)):
            counts['skipped_links']+=1
            continue
        raw = p.read_bytes()
        counts['files'] += 1
        if not any(marker in raw for marker in [b'63213', b'106030', b'107040', b'chapterId\\":113']):
            continue
        data = json.loads(raw)
        task = json.loads(data.get("task.taskcollectionentity.chapterid") or "{}")
        v = json.loads(data.get("home.homeentity.village") or "{}")
        rows = [r for r in task.get("tasks",[]) if r["id"]==63213]
        e = v.get("explore") or {}
        claimed = 63213 in v.get("receipts",[])
        end = task.get('chapterId')==113
        passed = set(v.get('passedStages',[]))
        opened = set(e.get('unlockedAreas',[]))
        lineage = p.relative_to(ROOT).as_posix()
        ticks = e.get('createdDayTicks') or 0
        start = (datetime(1,1,1,tzinfo=timezone.utc)+timedelta(microseconds=ticks//10)).astimezone(ZONE).date() if ticks else None
        day = (TODAY-start).days+1 if start else None
        period = (v.get("growthTrial") or {}).get('period')
        trialDay = TODAY.toordinal()-period if period else None
        if claimed:
            counts['claimed63213']+=1
            days[day]+=1
            periods[period]+=1
            maps[max(opened or {0})]+=1
            if end:
                counts['ch113_claimed']+=1
        if not claimed and any(r.get("status")==1 for r in rows):
            counts['ready_to_claim']+=1
        conditions = {
            'ch113_day22':end and day and day>=22,
            'ch113_in_trial':end and trialDay and 1<=trialDay<=settings["DurationDays"],
            'ch113_map8':end and 8 in opened,
            'claim_day22': claimed and day and day>=22,
            'claim_in_trial':claimed and trialDay and 1<=trialDay<=settings["DurationDays"],
            'claim_map7_or_8':claimed and bool({7,8}&opened),
            'map7_or_8_any':bool({7,8}&opened),
            'either_gate_boss':bool(passed.intersection(gates))
        }
        for label, matched in conditions.items():
            counts[label]+=int(bool(matched))
            if matched:
                candidates.setdefault(label,lineage)
        if lineage not in {BEFORE,AFTER,LAST}:
            continue
        restoration = read(p.parents[1]/'restoration.json')
        picks[lineage] = dict(sha256=sha256(raw).hexdigest(), chapter=task.get('chapterId'), rows=rows, claimed=claimed,
            coins=v['items']['70001'], serverStart=str(start), serverDay=day,
            day22=str(start+timedelta(days=21)), activityPeriod=period, activityDay=trialDay,
            unlocked=sorted(opened), passedGates=sorted(passed.intersection(gates)),
            missingArea6_7={k:[i for i in areas[k]["BossIDs"] if i not in passed] for k in ["6","7"]},
            restoration={k:restoration[k] for k in ("exactNamespace","exactTyped","backupActive")})
    assert picks[BEFORE]['sha256']=='6947128b80b8179ff31224373f93842644613c81887d385e865cc0edae0cd302'
    assert picks[AFTER]['sha256']=='6340d1afeb253f6421ceac6a2e5dfb3d6f9b3e64706ebecf1932eb3a5b00c92e'
    assert picks[LAST]['sha256']=='7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55'
    assert not picks[BEFORE]['claimed'] and picks[BEFORE]['rows'][0]['status']==1
    assert picks[AFTER]['claimed'] and picks[AFTER]['rows'][0]['status']==2
    assert picks[AFTER]['coins']-picks[BEFORE]['coins']==10000
    assert all(v['restoration']==dict(exactNamespace=True,exactTyped=True,backupActive=False) for v in picks.values())
    return dict(asOf=NOW.isoformat(), scope="Continuous/*/*/checkpoints/*.json", trialDays=settings["DurationDays"],
                gateBosses=gates, counts=counts, daysForClaimed=days, periodsForClaimed=periods,
                highestMapForClaimed=maps, screeningOnly=candidates, verifiedInputs=picks)


if __name__ == '__main__':
    print(json.dumps(scan(),ensure_ascii=False,indent=2))
