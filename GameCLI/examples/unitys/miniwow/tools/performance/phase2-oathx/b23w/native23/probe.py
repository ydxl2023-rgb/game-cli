"""Run from Miniwow using the protected F26 Bee build and isolated test company."""
from pathlib import Path
import sys
here=Path(__file__).resolve().parent
b=here.parent
sys.path.insert(0,str(b))
import player
from protect import sha
assert player.w.joinpath('F26/Audit_Data/app.info').is_file()
source=(b/'player.py').read_text()
hook="""   if mode=='A2':
    probe=probe.replace('    private void Act(string cmd)', (b/'native23/native.inc').read_text()+'\\n    private void Act(string cmd)')
    probe=probe.replace('case "wait":return;', 'case "unused":StartCoroutine(CheckUnused());return; case "wait":return;')
    probe=probe.replace('var all=Resources.FindObjectsOfTypeAll<Object>();','NativeCensus();var all=Resources.FindObjectsOfTypeAll<Object>();')
"""
source=source.replace("   (target/'probe.cs').write_text(probe)",hook+"   (target/'probe.cs').write_text(probe)")
exec(compile(source,str(b/'player.py'),'exec'),player.__dict__)
player.revision.update(A6='F26',A2='NAT23')
player.build('A2',True)
runner=(b/'run.py').read_text().replace("mode in ['F26Checks'", "mode in ['NAT23','F26Checks'").replace("Path(__file__).with_name(scenario+'.tsv').exists()", "False").replace("Path(__file__).resolve().parents[2]/'phase1-game/p123a'", "Path(__file__).parent/'native23'")
ctx={'__file__':str(b/'run.py'),'__name__':'native'}
exec(compile(runner,str(b/'run.py'),'exec'),ctx)
ctx['run']('native23','NAT23','chapter-113','native')
