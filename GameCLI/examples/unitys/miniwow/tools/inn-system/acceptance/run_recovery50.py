"""Minimal actual 50-percent service/capacity boundary, not future-region natural acquisition."""
import argparse
import hashlib
import json
from pathlib import Path
from prepare_boundary_inputs import differences
from run_final_batch import MatrixBatchReview
from run_final_supported_natural import SupportedNaturalReview
from run_final_natural import execute
from audit_configuration import audit

class Recovery50Review(SupportedNaturalReview):
    def __init__(self,arguments):
        super().__init__(arguments)
        self.arguments.mode="ix-50"

    def chain(self):
        self.install_exact_input()
        self.observed_visits={}
        initial=self.inn("actual-declared-level21-existing-native-state")
        assert initial["energyPercent"]==60 and initial["explore"]["dispatches"]["129"]["stamina"]==1
        trace=self.output/"actual-recovery50-world-frames.jsonl"
        assert self.call("InnReviewObserver","BeginTrace",str(trace.resolve())).lower()=="true"
        self.begin_recording(self.stamp("actual-main-and-secondary50percent"))
        self.lifecycle(10009,False)
        def two_waiting():
            value=self.inn()
            return value if all(any(v["heroId"]==identity and v["phase"]=="Waiting" and v["waitReason"]=="NoFood"
                for v in value["visits"]) for identity in [125,129]) else None
        waiting=self.wait(two_waiting,"both existing actual heroes physically reach missing-food wait",45)
        self.open_inn()
        pointers=[]
        for index in range(2):
            pointer=self.pointer_page("UIInn","CraftClick")
            pointers.append(pointer)
            assert pointer["after"]["items"]["77011"]==pointer["before"]["items"]["77011"]-1
            assert pointer["after"]["items"].get("77111",0)==pointer["before"]["items"].get("77111",0)+1
            if index==0:self.stable(3.1,"real production cooldown before second ordinary craft")
        def both_done():
            value=self.inn()
            return value if all(any(v["heroId"]==identity and v["phase"]=="Complete"
                and v["visitId"] in value["inn"]["mealReceipts"] for v in value["visits"])
                for identity in [125,129]) else None
        completed=self.wait(both_done,"both actual50percent services finish on original deadlines",50)
        definition=next(row for row in audit()["expectations"] if row["Level"]==21 and row["Order"]==0)
        price=definition["FinalPrice"]
        assert definition["RecoveryPercent"]==50 and definition["UseSeconds"]==2
        primary=next(v for v in completed["visits"] if v["heroId"]==125)
        secondary=next(v for v in completed["visits"] if v["heroId"]==129)
        assert primary["recoveryPercent"]==secondary["recoveryPercent"]==50
        assert primary["recoveredPower"]==40 and primary["powerCapacity"]==100
        assert secondary["recoveredPower"]==3 and secondary["powerCapacity"]==5
        assert completed["energyPercent"]==100 and completed["explore"]["dispatches"]["129"]["stamina"]==4
        assert completed["heroGold"]==initial["heroGold"]-price
        assert completed["heroGoldById"]["129"]==initial["heroGoldById"]["129"]-price
        assert completed["innMeals"]==initial["innMeals"]+2 and completed["innCrafts"]==initial["innCrafts"]+2
        assert completed["items"]["77011"]==initial["items"]["77011"]-2 and completed["items"].get("77111",0)==0
        assert set(completed["inn"]["mealReceipts"])-set(initial["inn"]["mealReceipts"])=={primary["visitId"],secondary["visitId"]}
        self.save("actual-main-and-secondary50percent-ledger",{"initial":initial,"waiting":waiting,"actualFishCraftPointers":pointers,
            "completed":completed,"price":price,"primary":primary,"secondary":secondary,
            "nativeDispatchRecreated":False,"naturalLevelAcquisitionClaimed":False,"completeSystemAccepted":False})
        self.pointer_page("UIInn","CloseClick")
        self.call("InnReviewObserver","EndTrace")
        self.end_recording()
        self.console("actual-recovery50-console")

if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    for name in ["manifest","protection","observer","input"]:parser.add_argument("--"+name,type=Path,required=True)
    for name in ["manifest-sha","input-sha","input-origin","unity-lease"]:parser.add_argument("--"+name,required=True)
    parser.add_argument("--execute",action="store_true")
    args=parser.parse_args()
    args.mode="ix-50"
    args.height=1920
    args.supply_batches=0
    args.hero=125
    args.input_kind="declared-level21-existing-primary60-secondary1-no-resource-or-native-power-change"
    execute(args,Recovery50Review)
