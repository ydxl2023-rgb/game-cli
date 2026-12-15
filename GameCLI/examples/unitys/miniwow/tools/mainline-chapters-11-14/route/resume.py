"""Resume the exact R2/R3 lineage. Offline by default. Verify the 10 -> 11 boundary before continuing to 14."""
import argparse
from collections import Counter
from datetime import datetime, timezone
import json
from pathlib import Path
import signal
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
LEGACY = ROOT/'tools/mainline-chapters-01-10/route'
sys.path.insert(0, str(LEGACY))
from route import (Route, Late, CALL, IDS, AUTOMATIC, TASKS, KEY, BACKUP, FFMPEG, read,
                   protect_current_user, verify_original, digest, claimed, task)
from late import all_ids, next_chapter, config, dialogues, vill
from control import choose

BASE = ROOT/'client/Library/GameCLI'
OUT = BASE/'MW078/natural'
PREVIOUS = BASE/'MW054/natural-r2'
R2 = PREVIOUS/'20261214-104119'
R3 = PREVIOUS/'20261214-105502'
INITIAL = R3/'interrupted-natural-preferences.json'
SOURCE_HASH = '8f1c205b54ac96dfc8fc4211b80a1261b50daf6c84170e3f35fcb9d664e1be9a'


def history():
    assert read(PREVIOUS/'fresh.json')['root'] == str(R2)
    rows = []
    for folder, number, candidate, last, expected in (
        (R2,2,'94eeeab841fa00eda5ce5911aef88824216eb1e600523f7a462262881aeb1d4f',
         60102,'2eb9b38b176d3f9a102d41c50fa6c64ec5b91f9105b40937085489f26669e42d'),
        (R3,3,'32508690441ae705b69d7cb1f3c266efa92dc8988e49ded22d3559629fdae14a',
         60113,SOURCE_HASH)):
        lineage = read(folder/'lineage.json')
        assert lineage['root'] == str(R2) and lineage['candidate'] == candidate
        assert digest(BASE/f'MW054/candidate{number:02}.json') == candidate
        assert lineage['source'] == ('None' if folder == R2 else str(R2/INITIAL.name))
        origin = read(folder/'interrupted-origin.json')
        assert origin['source'] == str(folder) and origin['candidate'] == candidate and not origin['syntheticFields']
        assert origin['sha256'] == digest(folder/INITIAL.name) == expected
        assert (folder/INITIAL.name).read_bytes() == (folder/f'{last}-claimed-natural-preferences.json').read_bytes()
        rows.extend(json.loads(line) for line in (folder/'claims.jsonl').read_bytes().splitlines())
    assert [r['task'] for r in rows] == IDS[:12]
    for row in rows:
        assert row['automatic'] == (row['task'] in AUTOMATIC)
        rewards = {str(a['Id']):a['Num'] for a in TASKS[str(row['task'])]['Rewards'] or []}
        assert row['observed'] == row['expected'] == rewards and row['receiptCount'] == int(bool(rewards))
    saved = read(INITIAL)
    chapter, home = json.loads(saved[KEY]), json.loads(saved[vill])
    assert chapter['chapterId'] == 1 and not chapter['pendingDialogues']
    assert [t['id'] for t in chapter['tasks'] if t['status']==2] == IDS[:12]
    assert task(chapter,60114)['status'] == task(chapter,60114)['progress'] == 0
    assert home['receipts'] == IDS[4:12] and home['items']['70001'] == 18860
    assert home['heroId'] == 125 and home['recruit']['heroes'] == [129]
    assert home['recruit']['completed'] == [60106,60112,60113]
    assert not home['recruit']['pendingCall'] and not home['recruit']['pendingRewards']
    entered = read(R3/'066-60114-pointer-TaskClick.json')
    assert entered['accepted'] and entered['stamp']>2**53
    visible = read(R3/'067-60114-line.json')
    assert {'HornClick','SecondClick'} <= {b['name'] for b in visible['buttons'] if b['interactable']}
    assert read(R3/'068-60114-pointer-HornClick.json') is None
    stopped = read(R3/'069-60114-at-failure.json')
    assert stopped['status']=='Active' and stopped['tracked']==60114 and 60114 not in claimed(stopped)
    assert stopped['save']['receipts']==home['receipts']
    assert any(b['name']=='ContinueClick' and b['parent']=='DialogueVisible' for b in stopped['buttons'])
    line, = [r['Content'] for r in dialogues if r['GroupID']==CALL['60114']['DialogueGroupID']]
    assert any(t['name']=='Dialogue' and t['text'] and line.startswith(t['text']) for t in stopped['texts'])
    print('R2 -> R3 verified', INITIAL.stat().st_size, SOURCE_HASH, '12 claimed / 8 receipts', flush=True)


def provenance(path):
    path = path.resolve(strict=True)
    while path != INITIAL:
        assert path.parent.parent == OUT and path.name.endswith('-natural-preferences.json')
        meta = read(path.with_name(path.name.replace('-natural-preferences.json','-origin.json')))
        assert not meta['syntheticFields'] and meta['sha256']==digest(path) and meta['source']==str(path.parent)
        lineage = read(path.parent/'lineage.json')
        assert lineage['candidate']==meta['candidate'] and lineage['root']==str(R2)
        source = Path(lineage['source']).resolve(strict=True)
        assert lineage['inputHash']==digest(source)
        assert source==INITIAL or source.parent.name<path.parent.name
        path = source


sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from history import History

class Continuation(Route):
    close_first=History.close_first
    restart_check=History.restart_check
    first=History.first
    calls=History.calls
    chapter13=History.chapter13
    chapter14=History.chapter14

    def draw(self,*args):
        return History.draw(self) if self.late else super().draw(*args)

    late = False

    def video(self,label,resize=False):
        # A resumed task keeps the original video and the entire sidecar family.
        stem=label
        part=1
        while any((self.output/(label+suffix)).exists() for suffix in
                  ('-window-video','-visible.png','-manifest.json','-selection.json','-pts.json')):
            part+=1
            label=f'{stem}-part-{part:02}'
        return super().video(label,resize)

    def buy(self,offer,quantity=1):
        if offer in (6001,6006):
            # The first ray can hit a card during the entrance before the guide is bound.
            self.press('UIShopOffer','',offer,False,45)
            time.sleep(1.5)
            self.note('settled-store',self.view())
            self.press('UIShopOffer','',offer,False,15)
        return super().buy(offer,quantity)

    def hit(self,name,identity=0,timeout=35):
        self.wait(lambda:self.ready(name,identity),'top raycast '+name,timeout)
        time.sleep(.18)
        return super().hit(name,identity,timeout)


    def check_dialogue(self, data, allowed=('ContinueClick',)):
        # 1000003, 1000040 and 1042001/3 navigate to the resident and open on arrival.
        # The old bubbles can still own a raycast during movement. Never send a second open.
        return super().check_dialogue(data, tuple(name for name in allowed
                                                 if name not in ('HornClick','BrotherClick')))

    def collect_tax(self):
        self.collect_income()

    def reach(self,name,options=('ContinueClick',),timeout=60):
        if name in ('CloseClick','ResultCloseClick') and self.money()['recruit']['pendingCall']:
            owner='UIHeroReward' if name=='CloseClick' else 'UIRecruitCall'
            self.wait(lambda:self.heroes.ready(owner,name),'ready '+owner+'/'+name,timeout)
            self.current_case=f'{self.sequence:04}-call'
            page=self.heroes.page('UIRecruitCall')
            if owner=='UIHeroReward':
                self.heroes.page(owner)
                assert not self.heroes.ready('UIRecruitCall','ResultCloseClick')
                assert not any(p['bindings'].get('ResultVisible') for p in page['pages'])
            else:
                assert not self.heroes.call('Page','UIHeroReward')['pages']
            return page
        return super().reach(name,options,timeout)

    def act(self, identity, start):
        if identity in (60101,60107):
            self.jump(identity)
            self.hit('ConfirmClick',timeout=60)
            return
        step = CALL.get(str(identity))
        if not step or step['Kind'] != 3:
            return super().act(identity, start)
        # The HUD sends the request. Ignore all resident bubbles while awaiting the actual conversation.
        self.jump(identity)
        group = [row for row in dialogues if row['GroupID']==step['DialogueGroupID']]
        assert group
        for row in group:
            def revealed():
                state = self.observe()
                if any(t['name']=='Dialogue' and t['text']==row['Content'] for t in state['texts']):
                    if self.ready('ContinueClick'):
                        return state
            self.note('dialogue-'+str(row['ID']), self.wait(revealed, 'complete recruit dialogue', 55))
            time.sleep(.35)
            pointer = self.note('pointer-ContinueClick', json.loads(
                self.call('Chapter076Observer','Pointer','ContinueClick',0,True)))
            if pointer is not None:
                assert pointer['accepted'] and pointer['stamp']>2**53
                self.marks.append(pointer)
            else:
                self.note('transition-without-dispatch',self.observe())
        def completed():
            state=self.observe()
            saved=state['save']
            if (identity in claimed(state) and saved['receipts'].count(identity)==1 and
                    saved['recruit']['completed'].count(identity)==1 and
                    saved['recruit']['heroes'].count(step['HeroID'])==1):
                return state
        self.note('receive-confirmed', self.wait(completed,'hero, auto claim and receipt',40))

    def jump(self, identity):
        return Late.jump(self,identity) if self.late else super().jump(identity)

    def fixed(self, *args):
        return Late.fixed(self) if self.late else super().fixed(*args)

    def mark(self, name):
        if not self.late:
            return super().mark(name)
        task_state, home = Late.mark(self,name)
        index = read(self.output/'continuation.json')
        path = Path(index['path'])
        self.save(path.name.replace('-natural-preferences.json','-origin'),
                  dict(source=str(self.output),sha256=index['sha256'],candidate=self.arguments.candidate,
                       chapter=task_state['chapterId'],syntheticFields=[]))
        return task_state, home

    def continue_chain(self):
        self.enter(self.arguments.resume)
        first = self.note('resumed',self.observe())
        checkpoint = read(self.arguments.resume)
        previous = json.loads(checkpoint[KEY])
        assert claimed(first)=={r['id'] for r in previous['tasks'] if r['status']==2}
        assert Counter(first['save']['receipts'])==Counter(json.loads(checkpoint[vill])['receipts'])
        if self.arguments.resume==INITIAL:
            assert first['tracked']==60114 and first['status']=='Active'
            assert first['save']['items']['70001']==18860 and first['save']['recruit']['heroes']==[129]
        if set(IDS)-claimed(first):
            self.advance()
        self.late=True
        self.mark('handoff')
        while True:
            try:
                self.play()
                break
            except RuntimeError as error:
                if not choose(self,error):
                    raise
                self.mark('operator')
        final = self.note('boundary',self.observe())
        assert set(all_ids)<=claimed(final) and final['chapter']==11
        self.save_point('boundary-11')
        self.first()
        self.calls()


def main():
    if not __debug__:
        raise RuntimeError('Enable assertions')
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--observer',required=True)
    parser.add_argument('--manifest',type=Path)
    parser.add_argument('--sha256')
    parser.add_argument('--resume',type=Path,default=INITIAL)
    parser.add_argument('--execute',action='store_true')
    args=parser.parse_args()
    args.resume=args.resume.resolve(strict=True)
    history()
    provenance(args.resume)
    assert FFMPEG.is_file() and FFMPEG.with_name('ffprobe.exe').is_file() and not BACKUP.exists()
    assert args.observer.replace('-','').replace('_','').isalnum()
    review=read(LEGACY/'cache'/(args.observer+'-route')/'review.json')
    args.observer=Path(review['dll'])
    assert digest(args.observer)==review['sha256']
    for path,value in {**review['sources'],**review['references']}.items():
        assert digest(ROOT/path)==value, ('Rebuild observer',path)
    assert len(set(IDS))==41 and len(set(all_ids))==63
    if args.manifest:
        assert digest(args.manifest)==args.sha256.lower()
    print('observer verified',review['sha256'],'10 ->',next_chapter,flush=True)
    if not args.execute:
        return
    assert args.manifest and next_chapter==11
    previous_runs=sorted(OUT.glob('*/lineage.json'))
    if previous_runs:
        assert args.resume.parent==previous_runs[-1].parent, 'Review the latest interrupted run before continuing'
        latest=max(args.resume.parent.glob('*-natural-preferences.json'), key=lambda path:path.stat().st_mtime_ns)
        assert digest(args.resume)==digest(latest), 'Do not roll back a natural transaction'
    for i in range(11,15):
        assert config('TaskChapter')[str(i)]['NextChapterID']==(i+1 if i<14 else 0)
    args.candidate=args.sha256.lower()
    args.mode='mainline-natural'
    args.height=1920
    args.safe_area=False
    output = OUT/datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S')
    output.mkdir(parents=True,exist_ok=False)
    print(output,flush=True)
    args.protection=Path(protect_current_user()['protection'])
    verify_original(args.protection)
    review_session=Continuation(args,output)
    review_session.save('lineage',dict(root=str(R2),source=str(args.resume),inputHash=digest(args.resume),
                                       candidate=args.candidate,observer=review['sha256'],script=digest(Path(__file__))))
    def cancel(sig,frame):
        raise KeyboardInterrupt(sig)
    signals=(signal.SIGINT,signal.SIGBREAK,signal.SIGTERM)
    for sig in signals:
        signal.signal(sig,cancel)
    started=time.monotonic()
    try:
        review_session.start()
        review_session.continue_chain()
    except BaseException:
        review_session.save('failure',traceback.format_exc())
        try:
            if review_session.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true':
                review_session.note('interruption',review_session.observe())
                review_session.save_point('interrupted')
                review_session.capture('interruption')
        except BaseException:
            review_session.save('observation-error',traceback.format_exc())
        raise
    finally:
        for sig in signals:
            signal.signal(sig,signal.SIG_IGN)
        try:
            review_session.cleanup()
        finally:
            review_session.save('duration',dict(seconds=time.monotonic()-started))


if __name__=='__main__':
    main()
