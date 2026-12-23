"""Read-only static GUID check. Unity manifest remains authoritative."""
from pathlib import Path
import re
from collections import defaultdict
import csv
import argparse

def scan(root):
    paths = {}
    for meta in sorted(root.rglob("*.meta")):
        asset = meta.with_suffix("")
        name = asset.relative_to(root).as_posix()
        data = meta.read_bytes()
        guid = re.search(rb"^guid: (\w+)", data, re.M)
        if guid:
            assert guid[1] not in paths
            paths[guid[1]] = name
    for name in paths.values():
        path = root/name
        if path.suffix not in (".asset",".prefab",".controller",".mat",".anim",".overrideController",".unity"):
            continue
        for target in sorted(set(re.findall(rb'guid: ([a-f0-9]{32})', path.read_bytes()))):
            if target in paths:
                yield name, paths[target]

def predict(data,source):
    labels = {"Jsons":"miniwow_config","Config":"miniwow_settings"}
    for parent, kind in (("Widgets","ui"),("Scenes","scene")):
        for folder in (data/parent).iterdir():
            if folder.is_dir():
                labels[parent+"/"+folder.name] = f"miniwow_{kind}_{folder.name.lower()}"
    for path,label in re.findall(r'AssignBundle\("Assets/Data/([^"]+)",\s*"([^"]+)"\)', source):
        assert (data/path).exists(), path
        labels[path]=label
    return labels

def edges(references,labels):
    def owner(path):
        while path not in labels:
            path,sep,_ = path.rpartition("/")
            assert sep
        return labels[path]
    graph = defaultdict(set)
    for src,tgt in references:
        a,b = owner(src),owner(tgt)
        if a!=b:
            graph[a,b].add((src,tgt))
    return graph

def cycles(graph):
    reachable = defaultdict(set)
    for a,b in graph:
        reachable[a].add(b)
    for a in list(reachable):
        while True:
            parents = list(reachable[a])
            for b in parents:
                reachable[a].update(reachable[b])
            if len(parents)==len(reachable[a]):
                break
    participants=set()
    for (a,b),refs in sorted(graph.items()):
        if a in reachable[b]:
            participants.add(a)
    return participants

if __name__ == "__main__":
    here = Path(__file__).resolve().parent
    data = here.parents[4]/"client/Assets/Data"
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output",type=Path)
    args=parser.parse_args()
    args.output.mkdir(exist_ok=False)
    refs=list(scan(data))
    for key,source in [("original",""),("candidate",(here/"MiniwowAndroidBuildSetup.cs").read_text(encoding="utf8"))]:
        labels=predict(data,source)
        graph=edges(refs,labels)
        participants=cycles(graph)
        with (args.output/(key+".csv")).open("x",encoding="utf8",newline="") as fp:
            w=csv.writer(fp)
            w.writerow(["sourceBundle","targetBundle","source","target"])
            for (a,b),links in sorted(graph.items()):
                for x,y in sorted(links):
                    w.writerow([a,b,x,y])
        print(key,len(refs),"references",len(graph),"cross-bundle edges",len(participants),"cyclic bundles")
        if key=="candidate":
            assert not participants, participants
            for a,b in graph:
                if a.startswith("miniwow_shared_") or a in ["miniwow_ui_common","miniwow_ui_login"]:
                    assert b.startswith("miniwow_shared_") or b=="miniwow_ui_common", (a,b)
