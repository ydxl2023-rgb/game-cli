"""Reconcile every final chapter payout against the two raw snapshots and their frozen hashes."""
from ledger_check import compare, ids, read, root, table
from pathlib import Path
import csv,json,re
here=Path(__file__).parent
frozen=json.loads((here/"R2.json").read_bytes())["files"]
receipts=[]
for row in csv.DictReader((here/"ledger.csv").open(encoding="utf-8-sig")):
    if not re.fullmatch(r"ledger-[0-9]-paid\.json",row["file"]) or row["chapter"]!="114":
        continue
    dst=root/row["run"]/row["file"]
    src=dst.with_name(dst.name.replace("-paid","-before"))
    assert row["sha256"]==frozen[dst.relative_to(Path.cwd()).as_posix()]
    proof=compare("claim",src,dst)
    for path,h in proof["files"].items():
        assert h==frozen[(root/path).relative_to(Path.cwd()).as_posix()]
    key,=proof["added"]
    cfg=table("Task")[str(key)]
    before,after=read(src)[1],read(dst)[1]
    receipts.append(dict(task=key,condition=cfg["SourceConditionType"],goal=cfg["FinishValue"],
                         reward=cfg["Rewards"][0]["Id"],amount=proof["gold"],
                         balanceBefore=before["items"]["70001"],balanceAfter=after["items"]["70001"],
                         receiptsBefore=len(before["receipts"]),receiptsAfter=len(after["receipts"]),
                         run=row["run"],beforeFile=src.name,afterFile=dst.name,
                         beforeHash=next(iter(proof["files"].values())),afterHash=row["sha256"]))
assert sorted(r["task"] for r in receipts)==sorted(ids)
assert sum(r["amount"] for r in receipts)==70000
with (here/"STATUS-receipts.csv").open("x",newline="",encoding="utf-8-sig") as f:
    writer=csv.DictWriter(f,fieldnames=list(receipts[0]))
    writer.writeheader()
    writer.writerows(receipts)
print(len(receipts),"claims OK")
