"""Replay the active checkpoint with the player's remaining allowance."""
from explore import Explore, main


class Settlement(Explore):
    def representative(self):
        self.arguments.deadline=float('inf')
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        with self.video('reopen'):
            self.resume_map()
        with self.video('dimensions', True):
            self.sizes()
        with self.video('settlement'):
            self.settle()
        self.restart()


if __name__=='__main__':
    main(Settlement)
