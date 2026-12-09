"""Read-only independent correlation of authoring runs, frozen inputs, native references and preserved GUIDs."""
from pathlib import Path
import hashlib
import json


ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def source(path, start, end):
    file = ROOT / path
    return {"path": path, "sha256": sha(file), "start": start, "end": end,
            "text": "\n".join(file.read_text(encoding="utf-8-sig").splitlines()[start - 1:end])}


def main():
    old_path = ROOT / "tools/chapter-one-closeout/candidate-reward-repaired.json"
    current_path = ROOT / "tools/chapter-two/candidate-review-01.json"
    old = {row["path"]: row["sha256"] for row in json.loads(old_path.read_text())["files"]}
    current = {row["path"]: row["sha256"] for row in json.loads(current_path.read_text())["files"]}
    log = ROOT / "client/Library/GameCLI/ChapterTwo/installation/unity.jsonl"
    rows = [json.loads(line) for line in log.read_text(encoding="utf-8-sig").splitlines()]
    latest = rows[-18:]
    raw = []
    for row in latest:
        response = json.loads(row["stdout"])
        assert response["ok"], row
        assert not response["data"].get("issues"), row
        raw.append({"args": row["args"], "response": response, "stderr": row["stderr"]})
    for page in ("UIRecruitWhistle", "UIRecruitCall"):
        imports = [row for row in raw if row["args"][:2] == ["ugui", page]]
        assert len(imports) == 2 and "--dry-run" in imports[0]["args"] and "--dry-run" not in imports[1]["args"]
        assert all("--no-scene-replace" in row["args"] for row in imports)
    references = []
    for name in ("whistle", "call", "map", "reward"):
        file = ROOT / ("client/Library/GameCLI/ChapterTwo/" + name + "-references-final.json")
        response = json.loads(file.read_text(encoding="utf-8-sig"))
        data = response["data"]
        assert response["ok"] and data["valid"] and data["missingReferenceCount"] == 0 and data["missingScriptCount"] == 0
        prefab = "client/" + data["prefabPath"]
        assert sha(ROOT / prefab) == current[prefab]
        references.append({"path": str(file.relative_to(ROOT)), "sha256": sha(file),
                           "frozenPrefab": prefab, "frozenPrefabSha256": current[prefab], "nativeInspection": response})
    preserved = []
    for path, digest in current.items():
        selected = path in ("client/Assets/Scenes/App.unity", "client/Assets/Scenes/Home.unity") or (
            path.endswith(".prefab.meta") and any(token in path for token in ("UIHome", "UIBattle", "UIFight", "UIRecruit")))
        if not selected or path not in old:
            continue
        assert old[path] == digest and sha(ROOT / path) == digest, path
        preserved.append({"path": path, "sameAsAcceptedFirstChapter": True, "sha256": digest})
    receipts = []
    for path, operation in (("client/Library/GameCLI/ChapterTwo/installation/whistle-authoring.json", "whistle"),
                            ("client/Library/GameCLI/ChapterTwo/installation/call-authoring.json", "call"),
                            ("tools/chapter-two/install-result.json", "map")):
        file = ROOT / path
        receipt = json.loads(file.read_text(encoding="utf-8-sig"))
        assert receipt == {"ok": True, "operation": operation}
        receipts.append({"path": path, "sha256": sha(file), "receipt": receipt})
    record = {"passed": True, "kind": "independent read-only review of actual development authoring evidence",
              "independentFullRebuildExecuted": False, "unityOperated": False, "productModified": False,
              "firstChapterCandidateSha256": sha(old_path), "currentCandidateSha256": sha(current_path),
              "authoringLog": {"path": str(log.relative_to(ROOT)), "sha256": sha(log), "rowCount": len(rows), "latestRows": raw},
              "nativeAuthoringReceipts": receipts, "currentNativeReferences": references, "preservedScenesAndGuids": preserved,
              "sourceMechanisms": [source("client/Assets/Editor/MiniwowChapterSetup.cs", 29, 60),
                                   source("client/Assets/Editor/MiniwowChapterSetup.cs", 360, 408),
                                   source("client/Assets/Editor/MiniwowStoryDetailsSetup.cs", 32, 53),
                                   source("client/Assets/Editor/MiniwowStoryDetailsSetup.cs", 243, 280)],
              "runtimeEvidence": ["acceptance/legacy-02/whistle-auto-claimed.json", "acceptance/legacy-02/actual-old-road-exchange.json",
                                  "acceptance/legacy-02/third-chapter-boundary-restored-native.json"],
              "limits": ["No standalone native field-change transaction log exists for InstallMap/RefreshRewardItems; correlate receipt, frozen executing source, current references and independent runtime.",
                         "No independent full product rebuild was executed after candidate freeze; do not describe this audit as one."]}
    (HERE / "authoring-rebuild-review.json").write_text(json.dumps(record, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"passed": True, "nativeInspections": len(references), "preservedSceneOrGuidFiles": len(preserved), "rawAuthoringRows": len(rows)}))


if __name__ == "__main__":
    main()
