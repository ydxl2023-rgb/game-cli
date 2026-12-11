from pathlib import Path
import json,subprocess,shutil,hashlib
BASE=Path(__file__).resolve().parent;ROOT=BASE.parents[4]
case=BASE/'birth-boundary'
for row in json.loads((case/'independent-entrance-images.json').read_text(encoding='utf8')):
    original=ROOT/'client'/row['path']
    if original.exists():shutil.copyfile(original,case/original.name)
lines=(case/'timestamps.tsv').read_text(encoding='utf8').splitlines()
(case/'summary.json').write_text(json.dumps({'rawFrames':len(lines),'duration':float(lines[-1].split('\t')[0]),'rawZipSha256':hashlib.sha256((case/'original-frames.zip').read_bytes()).hexdigest(),'status':'retained tools assertion failure: legitimate fresh normal death effect was rejected'},indent=2)+'\n',encoding='utf8')
case.rename(BASE/'birth-boundary-attempt1')
record=json.loads((BASE/'compile-observer.json').read_text(encoding='utf8'))
command=[a for a in record['command']if not a.startswith('/out:')and not a.lower().endswith('.cs')]+['/out:'+str(BASE/'IndependentEffectOwner16.dll'),str(BASE/'IndependentEffectOwner16.cs')]
run=subprocess.run(command,cwd=ROOT,capture_output=True,encoding='utf8',errors='replace')
(BASE/'compile-effect-owner.json').write_text(json.dumps({'command':command,'exit':run.returncode,'stdout':run.stdout,'stderr':run.stderr},indent=2)+'\n',encoding='utf8');assert run.returncode==0,run.stdout+run.stderr
path=BASE/'run.py';(BASE/'run-before-effect-owner-fix.py').write_bytes(path.read_bytes());text=path.read_text(encoding='utf8')
text=text.replace("r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentLoadingAudit16.dll'))", "r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentLoadingAudit16.dll'))\n r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentEffectOwner16.dll'))")
text=text.replace('previous_ids=[]','previous_ids=[]\n previous_lanes=[]')
text=text.replace("assert all(not effect['deathCloneNameMatches']for effect in state['effects'])", """owners=json.loads(r.call('IndependentEffectOwner16','Snapshot'))
  current_lanes=[lane['id']for lane in json.loads(r.call('IndependentEntranceAudit16','Snapshot'))['lanes']]
  r.save(phase+'-fresh-effect-owners',{'effects':owners,'currentLaneIds':current_lanes,'retiredLaneIds':previous_lanes})
  assert all(effect['ownerLaneId']in current_lanes and effect['ownerLaneId']not in previous_lanes for effect in owners)""",1)
text=text.replace("previous_ids += [a['id']for lane in value['beforeClose']['lanes']for a in lane['actors']]", "previous_ids += [a['id']for lane in value['beforeClose']['lanes']for a in lane['actors']]\n  previous_lanes += [lane['id']for lane in value['beforeClose']['lanes']]")
text=text.replace("assert all(not effect['deathCloneNameMatches']for effect in state['effects'])", """owners=json.loads(r.call('IndependentEffectOwner16','Snapshot'))
 current_lanes=[lane['id']for lane in json.loads(r.call('IndependentEntranceAudit16','Snapshot'))['lanes']]
 r.save('third-fresh-effect-owners',{'effects':owners,'currentLaneIds':current_lanes,'retiredLaneIds':previous_lanes})
 assert all(effect['ownerLaneId']in current_lanes and effect['ownerLaneId']not in previous_lanes for effect in owners)""",1)
compile(text,str(path),'exec');path.write_text(text,encoding='utf8');print('prior failed evidence preserved, actual effect owner checks prepared')
