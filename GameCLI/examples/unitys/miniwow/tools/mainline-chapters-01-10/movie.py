"""Only the changed video start and authored skip confirmation, using the original Movie input."""
from boundary import HERE, main, time, json, hashlib, press
from branch import ROOT
def movie(r):
    src=ROOT/'client/Library/GameCLI/MW054/opening-probe/20261214-100857/interrupted-natural-preferences.json'
    assert hashlib.sha256(src.read_bytes()).hexdigest()=='4bf85424f08dc0254987378cc46ca0925f89ed981bbcf64b2feaeabfad4b7b58'
    r.arguments.observer=HERE/'route/cache/final-route/HeroReview.dll'
    r.load_observer()
    r.call('MiniwowPrebattleProbe','PrepareReplay',str(r.output/'pre-restore.json'))
    r.call('MiniwowPrebattleProbe','RestoreUser',str(src))
    assert json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))==json.loads(src.read_bytes())
    with r.video('movie-start'):
        r.call('MiniwowSessionProbe','ClickStart')
        r.wait_read(lambda:r.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','opening',90)
        first=r.note('first',r.observe())
        assert first['phase']=='Movie'
        for i in range(6):
            r.note('decoder',json.loads(r.call('MiniwowChapterProbe','ObserveMovies')))
            time.sleep(.4)
        press(r,'SkipClick')
        time.sleep(.7)
        press(r,'ConfirmClick')
        r.wait_read(lambda:r.observe()['phase']=='Introduction','original transition',20)
        time.sleep(.8)
        assert not r.note('intro',r.observe())['save']['receipts']
if __name__=='__main__':
    main(movie,'MW054-movie')
