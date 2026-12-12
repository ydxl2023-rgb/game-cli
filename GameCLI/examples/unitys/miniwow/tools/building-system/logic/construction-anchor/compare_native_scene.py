"""Independently compare native before/after scene data; never write scene YAML or touch Unity."""
from pathlib import Path
import argparse,copy,hashlib,json,re,sys
sys.path.insert(0,"D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/research/python-libs")
import yaml
VIEW_GUID="3b476da52ded8234bb9bf02a35c5e13a"
FORGES={60002,60003,60016}
def parse(text):
    result={}
    for match in re.finditer(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?\s*\n(.*?)(?=^--- !u!|\Z)",text,re.S|re.M):
        kind,data=next(iter(yaml.safe_load(match[3]).items()))
        result[int(match[2])]=(kind,data)
    return result

def compare(before,after):
    assert set(before)==set(after),"Scene object identity set changed"
    views={identity:row for identity,(kind,row) in after.items() if kind=="MonoBehaviour" and row.get("m_Script",{}).get("guid")==VIEW_GUID}
    assert len(views)==5 and {r["buildingId"] for r in views.values()}==FORGES|{60017,60018}
    changes=[];normalized=copy.deepcopy(after)
    for identity,row in views.items():
        old=before[identity][1]
        for name in ["scene","constructionSmoke","upgradeGlow","repairAnchor"]:
            assert row[name]["fileID"]!=0,(row["buildingId"],name)
        assert row["constructionSeconds"]==3 and row["smokeSeconds"]==5.2 and row["upgradeSeconds"]==2.2
        if row["buildingId"] in FORGES:
            game=after[row["m_GameObject"]["fileID"]][1]
            target=next(ref["component"]["fileID"] for ref in game["m_Component"] if after[ref["component"]["fileID"]][0]=="Transform")
            assert old["constructionAnchor"]=={"fileID":0},"Repair input must preserve the actual three missing references"
            assert row["constructionAnchor"]=={"fileID":target},"Forge did not bind its existing source world-zero root"
            current=target
            while current:
                kind,transform=after[current]
                assert all(v==0 for v in transform["m_LocalPosition"].values())
                assert transform["m_LocalRotation"]=={"x":0,"y":0,"z":0,"w":1}
                assert transform["m_LocalScale"]=={"x":1,"y":1,"z":1}
                current=transform["m_Father"]["fileID"]
            changes.append({"buildingId":row["buildingId"],"viewFileId":identity,"from":old["constructionAnchor"],"to":row["constructionAnchor"]})
            normalized[identity][1]["constructionAnchor"]=old["constructionAnchor"]
        else:
            assert row["constructionAnchor"]==old["constructionAnchor"] and row["constructionAnchor"]["fileID"]!=0
    assert len(changes)==3
    assert normalized==before,"Unexpected scene field, transform, model, effect, clock or reference change"
    return changes

if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--before",required=True,type=Path)
    parser.add_argument("--after",required=True,type=Path)
    parser.add_argument("--output",required=True,type=Path)
    args=parser.parse_args()
    changes=compare(parse(args.before.read_text(encoding="utf-8-sig")),parse(args.after.read_text(encoding="utf-8-sig")))
    result={"passed":True,"scope":"Independent read-only native scene save comparison; not dynamic acceptance","changes":changes,"beforeSha256":hashlib.sha256(args.before.read_bytes()).hexdigest(),"afterSha256":hashlib.sha256(args.after.read_bytes()).hexdigest()}
    args.output.write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print(json.dumps(result,ensure_ascii=False))
