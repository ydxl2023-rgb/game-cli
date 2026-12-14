"""R3 read-only card readiness before handoff. Never issues a recipe or reward."""
from boundary import HERE, enter, main, press, page, json, time, hashlib
from branch import ROOT
def check(r):
    src=ROOT/'client/Library/GameCLI/MW054/natural-r2/20261214-104119/interrupted-natural-preferences.json'
    assert hashlib.sha256(src.read_bytes()).hexdigest()=='2eb9b38b176d3f9a102d41c50fa6c64ec5b91f9105b40937085489f26669e42d'
    enter(r,src,HERE/'route/cache/final-route')
    before=r.note('before',r.observe())
    assert before['tracked']==60103 and before['status']=='Active'
    with r.video('material-control'):
        press(r,'TaskClick')
        def read_card():
            card=json.loads(r.call('CompletionReviewObserver','CraftReady','Hospital',77101))
            return card if (card.get('button') or {}).get('ownsRaycast') else None
        v=r.note('bound-card',r.wait_read(read_card,'current UI interaction',35))
        time.sleep(1.6)
        r.note('targets',page(r))
        assert v['materialId']==77001 and v['button']['interactable'] and v['vmSelectInteractable']
        after=r.note('after',r.observe())
        assert after['save']['items']==before['save']['items'] and after['status']=='Active'
if __name__=='__main__':
    main(check,'MW054-card-contract')
