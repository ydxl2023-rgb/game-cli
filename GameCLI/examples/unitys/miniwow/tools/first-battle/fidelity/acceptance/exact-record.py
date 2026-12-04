"""Exercise the original pre/post controls and preserve actor ownership evidence."""
import importlib.util
import json
from pathlib import Path
import sys
import shutil
import time

MODULE = Path(__file__).with_name("record.py")
SPEC = importlib.util.spec_from_file_location("battle_record", MODULE)
RECORD = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RECORD)

class ExactRecording(RECORD.Recording):
    def click_when_visible(self, name):
        deadline = time.monotonic() + 3
        while True:
            try:
                return super().click(name)
            except RuntimeError as error:
                if "button is obscured" not in str(error) or time.monotonic() >= deadline:
                    raise
                time.sleep(.15)

    def cli(self, *args):
        for attempt in range(5):
            try:
                return super().cli(*args)
            except RuntimeError as error:
                if "Missing or invalid token" not in str(error) or attempt == 4:
                    raise
                time.sleep(.6)

    def click(self, name):
        if name == "GatherClick":
            self.click_when_visible("StageBackClick")
            time.sleep(.5)
            self.click_when_visible("StageClick")
            time.sleep(.6)
            self.click_when_visible("FourthStageDrop")
            time.sleep(.5)
            self.cli("screenshot", "--dst", "Library/MW024Exact/drop-tip.png")
            shutil.copyfile(RECORD.CLIENT / "Library/MW024Exact/drop-tip.png", self.out / "drop-tip.png")
            self.click_when_visible("DropTipClose")
            time.sleep(.3)
        if name == "DepartClick":
            self.inspect("before-filter")
            for control in ("GatherProfessionCell0_0", "GatherProfessionCell0_0",
                            "GatherProfessionCell0_1", "GatherProfessionCell0_1"):
                self.click_when_visible(control)
                time.sleep(.2)
                self.inspect(control + "-" + str(time.monotonic_ns()))
            time.sleep(2)
            self.inspect("before-depart")
        self.click_when_visible(name)

    def inspect(self, label):
        result = self.call("MiniwowBattleDeploymentProbe", "Inspect")
        (self.out / (label + ".json")).write_text(result, encoding="utf8")
        data = json.loads(result)
        world_party = [item for item in data["world"]
                       if any(key in item["source"] for key in ("20025", "20029", "20033"))
                       and item["renderer"]]
        ui_party = [item for item in data["graphics"]
                    if any(key in item["source"] for key in ("20025", "20029", "20033"))
                    and item["active"]]
        native_party = [item for item in world_party
                        if "NativeGathering" in item["path"].split("/")]
        native_sources = {item["source"] for item in native_party}
        if len(native_party) != 3 or len(native_sources) != 3 or len(world_party) != 3 or ui_party:
            raise RuntimeError("Party rendering is duplicated or incomplete: " + result)

if __name__ == "__main__":
    ExactRecording(sys.argv[1]).play("DepartClick")
