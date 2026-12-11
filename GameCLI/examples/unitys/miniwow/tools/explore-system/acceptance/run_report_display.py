"""Actual original already-receipted report presentation through public Prepare.

This is an explicit historical compatibility boundary, never a new natural
battle. Loads one preserved complete typed input, opens the actual map and
uses the observer's direct existing runtime entry without Gather or Resolve.
"""
import argparse
import hashlib
import json
from pathlib import Path
import time

import run_explore as existing
from run_cases import CaseReview
from audit_purchase_concurrent import economic, service_payments, source_events


def old_fields(original, current, path="report"):
    if isinstance(original, dict):
        assert isinstance(current, dict), path
        for key, value in original.items():
            assert key in current, path + "." + key
            old_fields(value, current[key], path + "." + key)
    elif isinstance(original, list):
        assert isinstance(current, list) and len(original) == len(current), path
        for index, value in enumerate(original):
            old_fields(value, current[index], path + "[" + str(index) + "]")
    else:
        assert original == current, path


class ReportDisplayReview(CaseReview):
    def full(self, label):
        value = json.loads(self.call("PartyReviewObserver", "Snapshot"))
        self.save(self.stamp(label), value)
        return value

    def chain(self):
        raw = self.arguments.input.read_bytes()
        typed = json.loads(raw.decode("utf-8-sig"))
        source = json.loads(typed["home.homeentity.village"])["lastFight"]
        assert (source["ruleVersion"], source["formatVersion"]) in [(2, 3), (2, 4), (2, 5), (3, 5)]
        self.save("actual-original-report-source", {"input": str(self.arguments.input.resolve()),
            "inputSha256": hashlib.sha256(raw).hexdigest(), "originalReport": source,
            "sourceNature": "preserved whole historical typed input; declared compatibility presentation",
            "reportInstalledSeparately": False, "versionFieldsModified": False})
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        trace = self.output / "actual-historical-presentation-world-ledgers.jsonl"
        self.call("HospitalReviewObserver", "BeginTrace", str(trace.resolve()))
        self.begin_recording(self.stamp("actual-original-report-gathering-playback-result-and-return"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        baseline = self.full("actual-original-report-before-public-Prepare")
        canonical = baseline["save"]["lastFight"]
        old_fields(source, canonical)
        assert source["attemptId"] in baseline["save"]["fightReceipts"]
        begin = json.loads(self.call("ExploreReviewObserver", "BeginSavedReportCompatibility"))
        self.save("actual-direct-public-Prepare-whole-same-call", begin)
        for field in ["sameFrame", "fullSavedExactlyUnchanged", "typedExactlyUnchanged", "started"]:
            assert begin[field], field
        assert not begin["resolveRequested"] and not begin["gatherRequested"] and not begin["receiptInjected"]
        old_fields(source, json.loads(begin["sourceReport"]))
        old_fields(source, json.loads(begin["preparedReport"]))
        ready = self.wait(lambda: row if (row := self.parsed("Gathering")) and row["ready"]
            and row["depart"]["hitOwnsCenter"] else None, "original report's real gathering and departure", 90)
        self.save("actual-historical-report-native-gathering-ready", ready)
        gathered = self.full("actual-historical-report-whole-ledgers-at-ready")
        for field in ["lastFight", "fightReceipts", "assemblies", "passedStages"]:
            assert gathered["save"][field] == baseline["save"][field], \
                ("historical presentation changed durable battle progress before departure", field)
        pointer = self.parsed("ClickDeparture")
        self.save("actual-historical-report-real-departure-pointer", pointer)
        assert pointer["accepted"]
        self.wait(lambda: (row := self.state())["runtime"] and row["runtime"]["ready"],
            "actual archived report room resources", 90)
        self.growth_pointer("UIFight", "ContinueClick")
        self.wait(lambda: (row := self.state())["runtime"] and row["runtime"]["finished"],
            "original frozen report playback naturally finishes", self.arguments.seconds)
        terminal = self.full("actual-historical-report-terminal-before-return")
        assert terminal["save"]["lastFight"] == canonical, "Historical presentation replaced the persistent report."
        self.capture(self.stamp("actual-historical-report-result-native"))
        time.sleep(2)
        self.growth_pointer("UIFight", "ContinueClick")
        self.wait(lambda: (row := self.state())["runtime"] is None and row["input"],
            "ordinary historical report Continue returns to Home", 60)
        final = self.full("actual-historical-report-returned-and-released")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        for name in ["lastFight", "fightReceipts", "assemblies", "passedStages"]:
            assert final["save"][name] == baseline["save"][name], ("historical regrant/progress", name)
        rows = [json.loads(line) for line in trace.read_text(encoding="utf-8-sig").splitlines() if line.strip()]
        # Separate CLI baselines may occur later inside an already sampled frame.
        # Strict interior frames avoid splicing that earlier sample backwards.
        rows = [row for row in rows if row.get("saved") and row["frame"] > baseline["frame"]
            and row["frame"] < final["frame"]]
        saved = [baseline["save"], *[row["saved"] for row in rows], final["save"]]
        definitions = existing.purchase_module.module.configuration("ExploreDispatchEvent")
        known, transactions = {}, []
        for a, b in zip(saved, saved[1:]):
            expected = economic(a)
            items, receipts = source_events(a, b, definitions, known)
            for item, amount in items.items():
                expected["items"][item] = expected["items"].get(item, 0) + amount
            paid = service_payments(a, b, expected)
            assert economic(b) == expected, "An old report presentation has unattributed economic change."
            transactions.append({"newActualExploreReceipts": receipts, "newActualServicePayments": paid})
        self.save("actual-historical-report-display-scoped-result", {"ruleVersion": source["ruleVersion"],
            "formatVersion": source["formatVersion"], "attemptId": source["attemptId"],
            "directPublicPrepare": begin, "transactions": transactions,
            "oldReportFightAssemblyPassedUnchanged": True,
            "tasksExactlyUnchanged": baseline["tasks"] == final["tasks"],
            "tasksChangedRequireExplicitAttribution": baseline["tasks"] != final["tasks"],
            "dynamicVisualAccepted": False, "wholeSystemAccepted": False})
        if baseline["tasks"] != final["tasks"]:
            raise RuntimeError("UNVERIFIED task changes during historical presentation; preserve actual background attribution.")
        self.checkpoint("actual-historical-report-return-end")
        self.console("actual-historical-report-current-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["independent-acceptance", "development-observation"],
        default="independent-acceptance")
    parser.add_argument("--seconds", type=int, default=600)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.case, args.hero, args.select_area, args.rules = "historical-report-display", 125, None, []
    args.food_batches = args.medicine_batches = 0
    args.require_main_and_secondary = args.require_hospital_loop = False
    existing.ExploreReview = ReportDisplayReview
    existing.execute(args)


if __name__ == "__main__":
    main()
