"""Read archived paid searches and optionally exercise Close only in an isolated session."""
from pathlib import Path
import argparse
import sys
import time

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'mainline-preflight-mw053'))
from history_live import Mainline, BACKUP, checked_restore, lines, r

SOURCE = r.ROOT / 'MW055-R9/20261216-132127-61c7ec17/checkpoints/00210.json'
EXPECTED = '381b38a53d6a51678715398b9489edd38c030afd0e0d234d040f4d2a98ebbc07'
REQUEST = '34ad08cc20be4616897d3f298a9a5a8f'


def ledger(save):
    return save['items']['83009'], save['explore']['search']['purchases']


def archived():
    assert __debug__ and r.digest(SOURCE) == EXPECTED
    root = SOURCE.parents[1]
    checked_restore(root)
    journal = lines(root / 'transactions.jsonl')
    previous = r.read(root / 'source.json')['sha256']
    for row in journal:
        assert row['parent'] == previous
        previous = row['sha256']
    assert journal[209]['sha256'] == EXPECTED and journal[209]['label'] == 'before-area-3'
    task, home = r.roundtrip(r.read(SOURCE))
    assert task['chapterId'] == 26 and home['explore']['currentAreaId'] == 2
    assert not r.paid(home) and not home['recruit']['pendingCall']
    assert all(home['receipts'].count(i) == 1 for i in (60432, 62101, 62102, 62107, 62302))
    count, receipts = ledger(home)
    assert count == 95 and len(receipts) == 5 and receipts[REQUEST]['areaId'] == 2
    print('archived auxiliary input', SOURCE, EXPECTED, count, len(receipts), flush=True)


class Cancellation(Mainline):
    def representative(self):
        self.group = self.current_case = self.arguments.case
        self.misses = 0
        origin = self.previous[1]
        self.enter(self.arguments.source)
        assert ledger(self.previous[1]) == ledger(origin)
        with self.video('cancel-area-2'):
            self.button('MapClick')
            self.button('MapMotion_SearchBtn')
            self.button('SearchBtn', click=False)
            time.sleep(.8)
            self.picture('before-close')
            self.button('CloseBtn')
            self.pointer('CloseClick', owner='UIBattleEntry')
            self.home()
            _, closed = self.mark('cancelled')
            assert ledger(closed) == ledger(origin)
            assert closed['receipts'] == origin['receipts']
            assert closed['fightReceipts'] == origin['fightReceipts']
        self.restart()
        assert ledger(self.previous[1]) == ledger(origin)


if __name__ == '__main__':
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument('--execute', choices=['R1', 'R2', 'R3'])
    args.add_argument('--observer', default='JointArenaBNew')
    options = args.parse_args()
    archived()
    if options.execute:
        case = 'ClosureSearch' + options.execute
        assert not BACKUP.exists() and not (r.ROOT / case).exists()
        r.execute(Cancellation, case, options.observer, SOURCE, EXPECTED)
        run, = (r.ROOT / case).iterdir()
        checked_restore(run)
