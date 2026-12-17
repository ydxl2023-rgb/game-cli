"""Isolated R10 continuation. Without --execute this only checks historical files."""
import argparse
from collections import Counter
import json
from pathlib import Path
import shutil
import sys
import time

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent/'mainline-chapters-15-26'))
from route055 import BASE, Mainline, config, current, digest, execute, publish, read, roundtrip
from checkpoint import paid
from preflight_chain import BACKUP

HISTORY = BASE/'Continuous/MW055-R10/20261216-135621-c287b33f'
SOURCE = HISTORY/'checkpoints/00034.json'
SHA = '40b02fae1d6b0bd4448196b60102e41c89729fd3ea2b1fc6a987b98e08a47895'
WORLD = 'Main/MainPage/WorldBtn'
RESOURCE = 'Manor/ManorMainPage/sceneCom/res_3'
ORDER = [62701, 62702]


def history():
    assert __debug__ and not BACKUP.exists() and digest(SOURCE) == SHA
    source = read(HISTORY/'source.json')
    previous = digest(Path(source['path']))
    assert source['sha256'] == previous == '0f010cc11c7f19b37919e6301b7f278ce4f79116532582b40a53f5ad013611cd'
    restored = read(HISTORY/'restoration.json')
    assert restored['exactTyped'] and restored['exactNamespace'] and not restored['backupActive']
    records = [json.loads(s) for s in (HISTORY/'transactions.jsonl').read_text(encoding='utf8').splitlines()]
    assert len(records) == len(list((HISTORY/'checkpoints').glob('*.json'))) == 34
    for index, row in enumerate(records, 1):
        path = HISTORY/'checkpoints'/f'{index:05}.json'
        assert Path(row['path']) == path and row['parent'] == previous
        previous = digest(path)
        assert previous == row['sha256']
    assert previous == SHA and records[-1]['label'] == 'terminal-26'
    tasks, village = roundtrip(read(SOURCE))
    assert tasks['chapterId'] == 26 and all(r['status'] == 2 for r in tasks['tasks'])
    assert all(village['receipts'].count(i) == 1 for i in config('TaskChapter')['26']['TaskIDs'])
    assert set(ORDER).isdisjoint(r['id'] for r in tasks['tasks'])
    assert not paid(village) and not village['tower']['pending'] and not village['arena']['pending']
    recruit = village['recruit']
    assert not any(recruit[k] for k in ('pendingHorn', 'pendingRewards', 'pendingCall', 'pendingCallReceipt'))
    assert len(set(recruit['callReceipts'])) == len(recruit['callReceipts']) == recruit['regularCount']
    assert not village['blacksmith']['listings']
    assert village['lastFight']['attemptId'] in village['fightReceipts']
    # Fixed-stage assembly records carry no charge. The tutorial assembly precedes a separate settled attempt.
    unsettled = [(k, a) for k, attempts in village['assemblies'].items() for a in attempts
                 if a not in village['fightReceipts']]
    assert unsettled == [('101002', 'de4843a70386444a893ce0b712571cc3')]
    assert 101002 in village['passedStages']
    print('R10 assisted, 34 links verified', SHA, 'disk free bytes', shutil.disk_usage(BASE).free, flush=True)


class ManorCheck(Mainline):
    def picture(self, label):
        # Media.close maps this event to the nearest recorded GameView PTS.
        # Never fall back to capturing the foreground desktop window.
        if self.media.active and not self.cleaning:
            self.media.event('picture-' + label, group=self.group, sequence=self.sequence)
        else:
            self.journal('missing-video-markers', label=label)

    def mark(self, label):
        raw = json.loads(self.call('MiniwowChapterProbe', 'CapturePreferences'))
        tasks, village = roundtrip(raw)
        before, old = self.previous
        self.serial += 1
        path = self.checkpoints/f'{self.serial:05}.json'
        publish(path, raw)
        assert read(path) == raw
        record = dict(label=label, path=str(path), parent=self.parent, sha256=digest(path),
                      chapter=tasks['chapterId'], receipts=village['receipts'], passed=village['passedStages'])
        self.journal('transactions', **record)
        self.note('checkpoint', record)
        self.parent = record['sha256']
        self.previous = tasks, village
        print(label, self.parent, flush=True)
        assert tasks['chapterId'] == 27
        issued = [row['id'] for row in tasks['tasks']]
        assert len(issued) == len(set(issued))
        assert [i for i in issued if 62701 <= i <= 62708] == ORDER
        assert set(issued) == {r['id'] for r in before['tasks']} | set(ORDER)
        assert Counter(village['receipts']) >= Counter(old['receipts'])
        assert len(village['receipts']) == len(set(village['receipts']))
        assert set(village['fightReceipts']) == set(old['fightReceipts'])
        assert village['lastFight'] == old['lastFight']
        for row in before['tasks']:
            if row['status'] == 2:
                restored = current(tasks, row['id'])
                assert all(restored.get(k) == row.get(k) for k in ('status','progress','forgeBaseline','forgeCarry'))
        for i in ORDER:
            assert village['receipts'].count(i) == int(current(tasks, i)['status'] == 2)
        return tasks, village

    def brother(self):
        with self.video('brother'):
            assert self.progress()['tracked'] == 62701
            self.jump(62701)
            self.wait(lambda: self.shown('UIRecruit'), 'brother dialogue', 60)
            lines = read(HERE.parents[1]/'research/config-study/tables/tbconversation.json')
            expected = next(r['Content'] for r in lines if r['ID'] == 3050001)
            self.wait(lambda: any(t['text'] == expected for t in self.progress()['texts']),
                      'full original line 3050001', 25)
            time.sleep(.45)
            self.inspect('brother-line')
            self.picture('brother-line')
            self.pointer('ContinueClick', owner='UIRecruit')
            self.home()
            self.wait(lambda: current(self.progress(), 62701)['status'] == 'Completed', 'talk committed', 12)
            task, village = self.mark('talk-committed')
            assert current(task, 62701)['status'] == 1 and village['recruit']['completed'].count(62701) == 1
            assert not (village.get('manor') or {}).get('level', 0)
        self.collect(62701, unlock=True)
        assert self.progress()['tracked'] == 62702

    def world(self):
        with self.video('world'):
            self.jump(62702)
            self.pointer(WORLD, owner='UIHomeEntry', identity=406)
            self.pointer(RESOURCE, click=False, timeout=30)
            self.inspect('resource-ready')
            self.picture('resource-ready')
            tasks, village = self.mark('resource-ready')
            assert current(tasks, 62702)['status'] == 0
            assert village['manor']['level'] > 0 and not village['manor'].get('gathered', 0)

    def representative(self):
        self.enter(self.arguments.source)
        self.brother()
        self.restart()
        assert self.progress()['tracked'] == 62702
        self.world()


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--execute', metavar='LABELNew')
    args = parser.parse_args()
    history()
    if args.execute:
        assert config('TaskChapter')['26']['NextChapterID'] == 27
        assert config('TaskChapter')['27']['TaskIDs'] == ORDER and not config('TaskChapter')['27']['NextChapterID']
        execute(ManorCheck, 'Manor-preflight', args.execute, SOURCE, SHA)

