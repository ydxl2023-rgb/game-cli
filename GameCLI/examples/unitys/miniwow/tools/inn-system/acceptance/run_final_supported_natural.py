"""Same lawful mandatory loops, with every actually paid supported diner settled.

Additional formal consumers may pay while the mandatory125/129/133 loops run.
Wait for their real deadlines before ending the same trace; never extend time,
change a wallet, cancel a paid visit, or fabricate an arrival.
"""
from run_final_batch import MatrixBatchReview
from run_final_natural import FinalNaturalReview, main
from run_early_chain import purchase_module


class SupportedNaturalReview(MatrixBatchReview):
    def __init__(self, arguments):
        assert not purchase_module.module.check_manifest(arguments.manifest)["changed"]
        arguments.mode = "ix-natural"
        super().__init__(arguments)

    def chain(self):
        FinalNaturalReview.chain(self)
        assert not purchase_module.module.check_manifest(self.arguments.manifest)["changed"]

    def inn(self, label=None):
        current = super().inn(label)
        if label == "real-nonprimary-paid-recovery-and-next-departure-complete":
            def paid_settled():
                value = self.inn()
                complete = all(visit["startTicks"] == 0 or visit["phase"] == "Complete" for visit in value["visits"])
                feedback_finished = all(not view["floats"] for view in value["feedback"]["views"])
                return value if complete and feedback_finished else None
            current = self.wait(paid_settled,
                "all actual paid diners finish real deadlines, exit and independent feedback before trace end", 25)
            self.save("all-actually-paid-supported-diners-settled-before-trace-end", current)
        return current


if __name__ == "__main__":
    main(SupportedNaturalReview)
