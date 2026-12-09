"""Read-only native YAML comparison after normalizing local object identifiers/order."""
from pathlib import Path
import hashlib
import json
import re
import yaml


ROOT = Path(__file__).resolve().parents[3]


def normalize(path):
    pieces = re.split(r"(?m)^--- !u!(\d+) &(-?\d+)\s*\n", path.read_text(encoding="utf-8-sig"))
    records = {}
    for index in range(1, len(pieces), 3):
        identifier = int(pieces[index + 1])
        record = yaml.safe_load(pieces[index + 2])
        kind, data = next(iter(record.items()))
        records[identifier] = (kind, data)
    transforms = {identifier: data for identifier, (kind, data) in records.items() if kind == "Transform"}
    by_game_object = {value["m_GameObject"]["fileID"]: identifier for identifier, value in transforms.items()}

    def transform_path(identifier):
        transform = transforms[identifier]
        name = records[transform["m_GameObject"]["fileID"]][1]["m_Name"]
        father = transform["m_Father"]["fileID"]
        return transform_path(father) + "/" + name if father else name

    identities = {}
    for identifier, (kind, data) in records.items():
        game_object = identifier if kind == "GameObject" else data["m_GameObject"]["fileID"]
        identities[identifier] = transform_path(by_game_object[game_object]) + "::" + kind
    assert len(identities) == len(set(identities.values()))

    def replace(value):
        if isinstance(value, dict):
            if "fileID" in value and "guid" not in value and value["fileID"] in identities:
                return {**value, "fileID": identities[value["fileID"]]}
            return {key: replace(child) for key, child in value.items()}
        if isinstance(value, list):
            return [replace(child) for child in value]
        return value

    return {identities[identifier]: replace(data) for identifier, (_, data) in records.items()}


def changes(before, after, path=""):
    if isinstance(before, dict) and isinstance(after, dict):
        output = []
        for key in sorted(before.keys() | after.keys()):
            if key not in before or key not in after:
                output.append({"path": path+"/"+key, "before": before.get(key), "after": after.get(key)})
            else:
                output += changes(before[key], after[key], path+"/"+key)
        return output
    if before != after:
        return [{"path": path, "before": before, "after": after}]
    return []


def main():
    before = ROOT / "tools/chapter-two/acceptance/candidate02/source-evidence/e_zhaomu_baokai_1.prefab"
    after = ROOT / "client/Assets/Data/Widgets/Recruit/Calling/Effects/e_zhaomu_baokai_1.prefab"
    original = normalize(before)
    current = normalize(after)
    differences = changes(original, current)
    value = {"before": str(before), "beforeSha256": hashlib.sha256(before.read_bytes()).hexdigest(),
             "after": str(after), "afterSha256": hashlib.sha256(after.read_bytes()).hexdigest(),
             "normalization": "Local fileID replaced by hierarchy-path/component identity; top-level serialization order ignored; all particle/transform/renderer payloads compared",
             "beforeObjects": len(original), "afterObjects": len(current), "differences": differences,
             "productModified": False, "unityOperated": False}
    destination = ROOT / "tools/chapter-two/acceptance/candidate04/effect-semantic-audit.json"
    with destination.open("x", encoding="utf-8") as stream:
        stream.write(json.dumps(value, ensure_ascii=False, indent=2)+"\n")
    print(json.dumps(value, ensure_ascii=False))


if __name__ == "__main__":
    main()
