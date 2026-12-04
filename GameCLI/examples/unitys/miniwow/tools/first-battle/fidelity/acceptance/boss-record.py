"""Record the real route and inspect boss bars before and after health changes."""
from pathlib import Path
import importlib.util
import json
import sys

path = Path(__file__).with_name("exact-record.py")
spec = importlib.util.spec_from_file_location("exact_recording", path)
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


class BossRecording(module.ExactRecording):
    def call(self, cls, method, *values):
        result = super().call(cls, method, *values)
        if cls == "MiniwowFirstBattleProbe" and method == "Snapshot":
            samples = json.loads(super().call("MiniwowBattleSessionProbe", "BossBars"))
            with (self.out / "boss-bars.jsonl").open("a", encoding="utf8") as log:
                log.write(json.dumps(samples) + "\n")
            for sample in samples:
                if sample["bossPresent"] and sample["enemySmallBarInstances"] != 0:
                    raise RuntimeError("Boss has an instantiated small health bar: " + json.dumps(sample))
        return result


if __name__ == "__main__":
    BossRecording(sys.argv[1]).play("DepartClick")
