"""Prepare explicit guard/qualification boundaries without installing them or changing resources."""
import copy
import hashlib
import json
from pathlib import Path
from prepare_boundary_inputs import differences

ROOT = Path(__file__).resolve().parents[3]
INPUTS = ROOT / "client/Library/GameCLI/InnSystem/acceptance/inputs"

def main():
    output = INPUTS / "qualification-v1"
    output.mkdir(exist_ok=True)
    records = []
    def write(name, source, modify):
        original = json.loads(source.read_text(encoding="utf-8-sig"))
        decoded = {key: json.loads(value) if isinstance(value,str) and value.startswith(("{", "[")) else value for key, value in original.items()}
        current = copy.deepcopy(decoded)
        modify(current)
        before, after = decoded["home.homeentity.village"], current["home.homeentity.village"]
        assert before["items"] == after["items"]
        for key in ["heroGold", "heroGoldById", "energyPercent", "innCrafts", "innMeals", "innRevenue"]:
            assert before.get(key) == after.get(key)
        for identity, dispatch in before.get("explore",{}).get("dispatches",{}).items():
            for key in ["stamina", "staminaCapacity", "seed", "sequence"]:
                assert after["explore"]["dispatches"][identity][key] == dispatch[key]
        prefs = {key: json.dumps(value, ensure_ascii=False, separators=(",", ":")) if isinstance(value,(dict,list)) else value for key,value in current.items()}
        path = output / (name + "-preferences.json")
        content = json.dumps(prefs, ensure_ascii=False, indent=2)
        if path.exists(): assert path.read_text(encoding="utf-8") == content
        else: path.write_text(content, encoding="utf-8")
        record = {"path":str(path),"sha256":hashlib.sha256(path.read_bytes()).hexdigest(),
            "source":str(source),"sourceSha256":hashlib.sha256(source.read_bytes()).hexdigest(),
            "declaredBoundaryNotNatural":True,"inventoryWalletStaminaSeedChanges":0,
            "diffs":differences(decoded,current)}
        path.with_suffix(".origin.json").write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding="utf-8")
        records.append(record)
    partial = INPUTS / "boundaries-v3/partial-home-manual-unpaid-wait-preferences.json"
    def arrival(current):
        village = current["home.homeentity.village"]
        for identity in village["recruit"]["heroes"]:
            if identity != 129: village["recruit"]["health"][str(identity)] = 0
    write("arrival-health", partial, arrival)
    def hospital(current):
        arrival(current)
        village = current["home.homeentity.village"]
        village["recruit"]["health"]["129"] = 0
        village["healthPercent"] = 50
        village["recovery"] = 0
        village["explore"]["dispatches"]["125"]["phase"] = 0
        village["inn"]["visits"]["125"] = {"visitId":"declared-hospital-unpaid-primary", "heroId":125,
            "phase":0,"waitReason":3,"startTicks":0,"endTicks":0,"productId":0,"paidGold":0,
            "recoveryPercent":0,"recoveredPower":0,"powerCapacity":100}
    write("hospital",partial,hospital)
    first = INPUTS / "natural-60107-reconstructed-preferences.json"
    def locked(current):
        for task in current["task.taskcollectionentity.chapterid"]["tasks"]:
            if task["id"] == 60101: task["status"] = 1
    write("locked", first, locked)
    (output/"index.json").write_text(json.dumps({"unityCalls":0,"records":records},ensure_ascii=False,indent=2),encoding="utf-8")
    print(json.dumps({"output":str(output),"count":len(records),"unityCalls":0}))

if __name__ == "__main__": main()
