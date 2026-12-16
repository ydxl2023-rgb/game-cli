"""MW-042 single protected layout check, using the same settled account as Focused."""
from final_review import Review, base, cases, json, time, sys, execute, digest, read


class Insets(Review):
    def sample(self,key,height,inset=True):
        time.sleep(.4)
        v=json.loads(self.call('ArenaObservation','Presentation',False))
        self.save('bounds-'+key,v)
        self.picture(key)
        print(key,v['height'],v['top'],v['bottom'],len(v['rows']),len(v['backdrops']),flush=True)
        if v['width']!=1080 or v['height']!=height or abs(v['bottom']-(64 if inset else 0))>.2 or abs(v['top']-(96 if inset else 0))>.2:
            self.errors.append(key+' insets')
        if not v['headers'] or not v['footers']:
            self.errors.append(key+' rank')
        for node in v['backdrops']+v['headers']:
            if node['top']<height-.5:
                self.errors.append([key,node])
        for node in v['backdrops']+v['footers']:
            if node['bottom']>.5:
                self.errors.append([key,node])
        if key.startswith(('stats','buy')) and len(v['backdrops'])<2:
            self.errors.append(key+' curtains')

    def resize(self,height,label):
        self.call('MiniwowHomeProbe','SetResolution',1080,height)
        time.sleep(.8)
        self.call('ArenaObservation','Presentation',True)
        self.sample(label,height)

    def statistics(self,height):
        self.click('History')
        self.click('Inspect',owner='UIArenaRecord')
        self.sample('stats-'+str(height),height)
        self.click('StatsExit')
        self.click('RecordsExit')

    def account(self):
        self.errors=[]
        native=json.loads(self.call('ArenaObservation','Native'))
        self.save('native',native)
        _,before=self.record('before')
        try:
            self.rank()
            self.sample('plain',1920,False)
            self.resize(1920,'initial')
            self.statistics(1920)
            for height in (2160,2340,2400):
                self.resize(height,'rank-'+str(height))
            self.statistics(2400)
            self.click('Challenge')
            self.click('BuyOpen')
            self.sample('buy-long',2400)
            self.click('BuyExit')
            self.click('ChallengeExit')
            self.click('Shop')
            self.sample('shop',2400)
            self.click('ShopExit')
            self.click('Defense')
            self.sample('defense',2400)
            self.click('DefendExit')
            self.resize(1920,'returned')
            self.click('Reward')
            self.sample('rewards',1920)
            self.click('RewardsExit')
            self.click('RankExit')
            self.home()
            self.rank()
            self.sample('reopened',1920,False)
            self.click('RankExit')
            _,after=self.record('after')
            assert before['arena']==after['arena'] and before['items']==after['items']
            assert not native['errors'] and not self.errors,self.errors
        finally:
            self.save('geometry-errors',self.errors)
            self.call('MiniwowHomeProbe','SetResolution',1080,1920)
            time.sleep(.6)


if __name__=='__main__':
    assert __debug__ and sys.argv[1:]==['--execute-insets']
    _,path,h=cases[1]
    assert digest(path)==h
    execute(Insets,'arena-insets-account','ArenaInsetsNew',path,h)
