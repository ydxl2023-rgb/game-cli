"""Single operator. Only the isolated, already pending historical reward is used for preflight."""
import argparse, json, signal, sys, time, traceback, uuid
from datetime import datetime, timezone
from pathlib import Path
from types import SimpleNamespace

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent/'mainline-chapters-11-14/route'))
from resume import BASE, ROOT, LEGACY, BACKUP, digest, read, protect_current_user, verify_original, History
from late import current, roundtrip

PENDING = BASE/'MW078/history/20261215-042511-late/0020-pending-61201-natural-preferences.json'
EXPECTED = '56446e5ecb09dd5c22bdd5a05cbaf680287972d1e64b41c53b71c017297c84ac'


class Timed(History):
    from late import Late
    enter = Late.enter

    def cli(self, *args):
        start = time.perf_counter()
        try:
            return super().cli(*args)
        finally:
            with (self.output/'timing.jsonl').open('a') as stream:
                print(json.dumps(dict(start=start, elapsed=time.perf_counter()-start,
                                      method=args[4] if args[0]=='call' else args[0])),file=stream)

    def representative(self):
        self.enter(PENDING)
        self.home()
        before, wallet = self.mark('pending')
        assert current(before,61201)['status']==1 and 61201 not in wallet['receipts']
        self.claim(61201)
        self.restart_check('paid')
        after, saved = self.mark('restored')
        assert current(after,61201)['status']==2 and saved['receipts'].count(61201)==1
        assert saved['items']['70001']==wallet['items']['70001']+10


def execute(cls, mode, label, source=PENDING, expected=EXPECTED):
    if not __debug__ or BACKUP.exists() or digest(source)!=expected:
        raise RuntimeError('Check backup, assertion mode or input hash')
    assert label.isalnum()
    review=read(LEGACY/'cache'/(label+'-route')/'review.json')
    dll=Path(review['dll'])
    assert digest(dll)==review['sha256']
    for path, h in {**review['sources'],**review['references']}.items():
        assert digest(ROOT/path)==h,path
    start=time.monotonic()
    output=BASE/'Continuous'/mode/(datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S-')+uuid.uuid4().hex[:8])
    output.mkdir(parents=True)
    print(output,flush=True)
    protected=Path(protect_current_user()['protection'])
    verify_original(protected)
    args=SimpleNamespace(mode='continuation',observer=dll,protection=protected,case=mode,source=source,
                         deadline=start+360 if mode!='natural' else float('inf'))
    r=cls(args,output)
    r.save('source',dict(path=str(source),sha256=expected,observer=digest(dll),driver=digest(Path(__file__)),mode=mode))
    def cancel(sig,frame):
        raise KeyboardInterrupt(sig)
    signals=signal.SIGINT,signal.SIGBREAK,signal.SIGTERM
    for sig in signals:
        signal.signal(sig,cancel)
    try:
        r.start()
        r.representative()
        r.save('completed',dict(independentSignoff=False))
    except BaseException:
        r.save('failure',traceback.format_exc())
        try:
            if Timed.call(r,'MiniwowPrebattleProbe','IsOpeningReady').lower()=='true':
                r.mark('interrupted')
        except BaseException:
            r.save('observation-error',traceback.format_exc())
        raise
    finally:
        for sig in signals:
            signal.signal(sig,signal.SIG_IGN)
        try:
            r.cleanup()
        finally:
            r.save('duration',dict(seconds=time.monotonic()-start))


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('mode',choices=['baseline','probe','cancel','fault'])
    parser.add_argument('label')
    parser.add_argument('--execute',action='store_true')
    options=parser.parse_args()
    assert digest(PENDING)==EXPECTED
    if options.execute:
        if options.mode=='baseline':
            execute(Timed,options.mode,options.label)
        else:
            from continuous import Continuous
            if options.mode=='cancel':
                execute(Continuous,options.mode,options.label,
                        BASE/'MW078/history/20261215-033558-late/0069-interrupted-natural-preferences.json',
                        '85ecc9e378e88d70cbc6378c34192482b480ad99e2ae34b8a736fb5b04968a0e')
            else:
                execute(Continuous,options.mode,options.label)

