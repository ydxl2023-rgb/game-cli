"""Original lifecycle boundary methods with current full-restart and drift guards."""
import argparse
from pathlib import Path

from run_final_batch import MatrixBatchReview
from run_final_natural import execute
from run_early_chain import purchase_module


class PaidBoundaryReview(MatrixBatchReview):
    def __init__(self, arguments):
        assert not purchase_module.module.check_manifest(arguments.manifest)["changed"]
        super().__init__(arguments)

    def chain(self):
        super().chain()
        assert not purchase_module.module.check_manifest(self.arguments.manifest)["changed"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--case", choices=["retired-owner", "paid-unload"], required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.mode = "ix-ret" if args.case == "retired-owner" else "ix-unload"
    args.supply_batches = 0
    args.input_kind = "declared-level51-three-supported-unpaid-reservations"
    execute(args, PaidBoundaryReview)


if __name__ == "__main__":
    main()
