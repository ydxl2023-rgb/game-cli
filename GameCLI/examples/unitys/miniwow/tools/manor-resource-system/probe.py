"""Preflight the updated observer against the already protected entrance checkpoint."""
from pathlib import Path
import sys
from review import Review, BASE, execute, history, digest, read

class Probe(Review):
    def representative(self):
        self.arguments.deadline = float('inf')
        self.enter(self.arguments.source)
        with self.video('typed-reads'):
            self.open_land()
            view = self.view('loaded-territory')
            assert view['pages'][0] and len(view['pages']) == 14 and view['stamp'] > 2**53
            assert view['conditions']['63302'] == 0
            self.slot('locations', 3, click=False)
            self.action(0)
            self.wait(lambda: self.view()['pages'][3], 'queue ready', 5)
            self.dismiss(3)
            self.leave()
            self.mark('probe-return')

if __name__ == '__main__':
    history()
    source = BASE/'Continuous/Manor-preflight/20261216-143149-989d638a/checkpoints/00007.json'
    sha = digest(source)
    assert sha == '2cfb33a08d44ef0e9300182b7ddf7f5e27a0078ca4fe30cbfb9b6da64bb51d6a'
    execute(Probe, 'Manor-probe', sys.argv[1], source, sha)
