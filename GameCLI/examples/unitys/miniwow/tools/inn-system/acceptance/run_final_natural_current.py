"""Natural scope with the same verified full-restart/cache guard and endpoint epoch wait."""
from run_final_batch import MatrixBatchReview
from run_final_natural import FinalNaturalReview, main


class CurrentNaturalReview(MatrixBatchReview):
    chain = FinalNaturalReview.chain


if __name__ == "__main__":
    main(CurrentNaturalReview)
