"""Single isolated opening contract probe. Cannot feed a formal run."""
import route as r
import sys
from pathlib import Path
class Probe(r.Route):
    def run_chain(self):
        self.load_observer()
        source=r.RUNDIR.parent/'opening-probe/20261214-100857/interrupted-natural-preferences.json'
        assert r.digest(source)=='4bf85424f08dc0254987378cc46ca0925f89ed981bbcf64b2feaeabfad4b7b58'
        self.arguments.resume=source
        self.note('resume-movie',dict(source=str(source),sha256=r.digest(source)))
        self.fresh()
        self.login()
        self.full_restart()
        self.load_observer()
        data=self.wait_read(lambda:v if (v:=self.observe())['input'] else None,'home input',65)
        self.note('restored',data)
        assert set(r.IDS[:4])<=r.claimed(data)
if __name__=='__main__':
    p=Path(__file__).resolve()
    r.Route=Probe
    r.RUNDIR=r.RUNDIR.parent/'opening-pointer'
    sys.argv.extend(['--observer','pointer','--manifest',str(p),'--sha256',r.digest(p)])
    r.main()

