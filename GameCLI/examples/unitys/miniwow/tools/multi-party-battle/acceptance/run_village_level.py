"""Focused village-level observation acceptance; restore only the explicitly supplied latest archive."""
import argparse,json,hashlib,time,traceback,subprocess,copy
from pathlib import Path
from s2_runner import AcceptanceSession,check_manifest
from run_party_review import ExistingRecordingReview
class Review(AcceptanceSession):
 def begin_recording(self,l):return ExistingRecordingReview.begin_recording(self,l)
 def end_recording(self):return ExistingRecordingReview.end_recording(self)
 def state(self,l=None):
  v=json.loads(self.call('MiniwowChapterProbe','Observe'))
  if l:self.save(l,v)
  return v
 def task(self,v):return next(x for x in v['tasks'] if x['id']==60325)
 def load(self,path,label):
  self.end_recording()
  assert self.call('MiniwowSessionProbe','Return').lower()=='true';self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsLoginReady').lower()=='true','Login before supplied checkpoint',40)
  self.save(label+'-input-origin',{'path':str(path.resolve()),'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'currentUserOriginal':False,'source':'Actual Task31 real60321manual-claim level1 checkpoint; any boundary changes explicitly recorded separately'})
  self.call('MiniwowPrebattleProbe','RestoreUser',str(path.resolve()));self.full_restart();self.call('System.Reflection.Assembly','LoadFrom',str(self.observer.resolve()));return self.state(label+'-opening')
 def open_settlement(self,label):
  self.click('LeaderPlate');self.wait(lambda:any(x['name']=='UpgradeClick' for x in self.state()['buttons']),'actual settlement popup',20);self.capture(label)
 def assert_unchanged(self,b,a):
  for f in ['settlementLevel','items','receipts','blacksmith','recruit','heroGold','heroGoldById','deployment']:assert b['save'].get(f)==a['save'].get(f),f
p=argparse.ArgumentParser();p.add_argument('--manifest',type=Path,required=True);p.add_argument('--protection',type=Path,required=True);p.add_argument('--skip-current',action='store_true');a=p.parse_args();s=Review('village-level-live',a.protection);print(s.output,flush=True)
try:
 s.save('candidate-before',check_manifest(a.manifest));s.start();s.call('MiniwowSessionProbe','ClickStart');s.wait_read(lambda:s.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','current realHome ready',45)
 current=s.state('current-level2-recovered');assert current['save']['settlementLevel']==2 and current['save']['items']['70001']==20910;assert s.task(current)['status']=='Completed' and s.task(current)['progress']==2;assert 60325 not in current['save']['receipts'];print('MILESTONE current real level2 immediatelyCompleted2 gold20910 noextra charge',flush=True)
 if not a.skip_current:s.begin_recording('village-current2-manual-reward')
 s.capture('current-level2-completed-no-auto-claim')
 # Narrow external observer only after the first actual user-state replay has succeeded.
 src=Path(__file__).with_name('VillageLevelReviewObserver.cs');s.observer=s.output/'VillageLevelReviewObserver.dll';prior=json.loads(Path('client/Library/GameCLI/MultiPartyBattle/acceptance/observer-party-15/compile.json').read_text(encoding='utf-8'));cmd=[x for x in prior['command'] if not x.startswith('/out:') and not x.lower().endswith('.cs')]+['/out:'+str(s.observer.resolve()),str(src.resolve())];c=subprocess.run(cmd,capture_output=True,text=True,encoding='utf-8');s.save('observer-compile',{'exit':c.returncode,'stdout':c.stdout,'stderr':c.stderr,'sourceSha256':hashlib.sha256(src.read_bytes()).hexdigest()});assert c.returncode==0;s.call('System.Reflection.Assembly','LoadFrom',str(s.observer.resolve()))
 if not a.skip_current:
  s.save('current-repeated-level-observation',json.loads(s.call('VillageLevelReviewObserver','RepeatLevel')));s.assert_unchanged(current,s.state())
  before=s.state('before-real60325-manual-claim');s.click('TaskClick');claimed=s.state('after-real60325-manual-claim');assert s.task(claimed)['status']=='Claimed'
  costs={'70008':300,'81001':1}
  for key in set(before['save']['items'])|set(claimed['save']['items']):assert claimed['save']['items'].get(key,0)==before['save']['items'].get(key,0)+costs.get(key,0),key
  assert set(claimed['save']['receipts'])-set(before['save']['receipts'])=={60325};assert claimed['save']['settlementLevel']==2
  s.save('duplicate-claim-and-level-observation',json.loads(s.call('VillageLevelReviewObserver','RepeatClaim')));s.assert_unchanged(claimed,s.state('after-duplicate-claim'));s.capture('actual60325-manual-rewards-only-once');s.end_recording();s.full_restart();s.call('System.Reflection.Assembly','LoadFrom',str(s.observer.resolve()));persist=s.state('current-claimed-after-full-restart');s.assert_unchanged(claimed,persist);assert s.task(persist)['status']=='Claimed'
 legal=Path('client/Library/GameCLI/MultiPartyBattle/acceptance/20261205-095112-task31-live/claimed-only-once-preferences.json');first=s.load(legal,'legal-level1');assert first['save']['settlementLevel']==1 and s.task(first)['status']=='Active' and s.task(first)['progress']==1
 s.begin_recording('village-real-one-to-two-upgrade')
 s.open_settlement('legal-level1-original-popup');before=s.state('before-real1100-upgrade');s.click('UpgradeClick');upgraded=s.state('after-real1100-upgrade');assert upgraded['save']['settlementLevel']==2 and upgraded['save']['items']['70001']==before['save']['items']['70001']-1100
 for key in set(upgraded['save']['items'])|set(before['save']['items']):
  if key!='70001':assert upgraded['save']['items'].get(key)==before['save']['items'].get(key),key
 assert s.task(upgraded)['status']=='Completed' and s.task(upgraded)['progress']==2 and 60325 not in upgraded['save']['receipts'];s.capture('real-upgrade-level2-progress-completed')
 s.click('UpgradeClick');second=s.state('repeated-real-upgrade-rejected-at-level2');s.assert_unchanged(upgraded,second);s.click('CloseClick');s.end_recording();s.full_restart();s.call('System.Reflection.Assembly','LoadFrom',str(s.observer.resolve()));after=s.state('real-upgraded-completed-after-full-restart');s.assert_unchanged(upgraded,after);assert s.task(after)['status']=='Completed'
 raw=json.loads(legal.read_text(encoding='utf-8'))
 for kind in ['gold1099','prerequisite-unclaimed']:
  fixture=copy.deepcopy(raw);v=json.loads(fixture['home.homeentity.village']);changes={}
  if kind=='gold1099':v['items']['70001']=1099;fixture['home.homeentity.village']=json.dumps(v,ensure_ascii=False);changes={'items.70001':1099}
  else:
   tasks=json.loads(fixture['task.taskcollectionentity.chapterid']);row=next(x for x in tasks['tasks'] if x['id']==60220);row['status']=1;fixture['task.taskcollectionentity.chapterid']=json.dumps(tasks,ensure_ascii=False);changes={'tasks60220.status':'Completed rather thanClaimed; explicit isolated condition boundary, existing rewardreceipt retained, not natural progression'}
  target=s.output/(kind+'-declared-boundary-input.json');target.write_text(json.dumps(fixture,ensure_ascii=False,indent=2),encoding='utf-8');s.save(kind+'-changes',changes);opened=s.load(target,kind);assert opened['save']['settlementLevel']==1 and s.task(opened)['status']=='Active' and s.task(opened)['progress']==1
  s.begin_recording('village-reject-'+kind);s.open_settlement(kind+'-actual-popup');before=s.state(kind+'-before');s.click('UpgradeClick');after=s.state(kind+'-after');s.assert_unchanged(before,after);assert s.task(after)['status']=='Active' and s.task(after)['progress']==1;s.capture(kind+'-real-feedback');s.click('CloseClick');s.end_recording()
 s.save('runtime-result',{'passed':True,'requiredCases':4,'currentRealLevel2Reconciled':True,'currentLevel2NoExtraCharge':True,'realLevel1To2Cost':1100,'legacyLevel1AbsoluteProgress':1,'rejectedCases':['gold1099','prerequisite60220notClaimed','repeat-at-level2-existing-level3gate'],'manualRewards':{'70008':300,'81001':1},'duplicateClaimNoChange':True,'completedAndClaimedFullRestart':True,'historicalBoundaryInputsDistinctFromCurrentUser':True,'noMW058orLevel3Acceptance':True})
 errors=s.cli('console','--type','error','--count','80');s.save('business-console',errors);assert errors['totalCount']==0
except Exception:s.save('failure',{'traceback':traceback.format_exc()});raise
finally:
 s.end_recording()
 if s.wait_read(lambda:s.cli('run','status'),'stable stop status after any domain transition',45)['isPlaying']:s.finish()
 s.save('console-after-stop',s.cli('console','--type','error','--count','80'));s.save('candidate-after',check_manifest(a.manifest));s.save('latest-level2-user-restored',__import__('protect').verify(s.protection))
