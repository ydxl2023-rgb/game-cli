"""Focused independent real60321 playback; never installs a historical fixture."""
import argparse,hashlib,json,time,traceback,subprocess
from pathlib import Path
from s2_runner import AcceptanceSession,check_manifest
from run_party_review import ExistingRecordingReview
class Review(AcceptanceSession):
 def begin_recording(self,label):return ExistingRecordingReview.begin_recording(self,label)
 def end_recording(self):return ExistingRecordingReview.end_recording(self)
 def state(self,label=None):
  v=json.loads(self.call('MiniwowChapterProbe','Observe'))
  if label:self.save(label,v)
  return v
 def task(self,v):return next(x for x in v['tasks'] if x['id']==60321)
 def active(self,v):
  assert self.task(v)['status']=='Active' and self.task(v)['progress']==0
  assert 60321 not in v['save']['recruit']['completed'] and 60321 not in v['save']['receipts']
 def checkpoint(self,label):self.save(label+'-preferences',json.loads(self.call('MiniwowChapterProbe','CapturePreferences')))
p=argparse.ArgumentParser();p.add_argument('--manifest',type=Path,required=True);p.add_argument('--protection',type=Path,required=True);a=p.parse_args();s=Review('task31-live',a.protection);print(s.output,flush=True)
try:
 s.save('candidate-before',check_manifest(a.manifest));s.start()
 s.call('MiniwowSessionProbe','ClickStart');s.wait_read(lambda:s.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','real Home ready',45)
 before=s.state('current-user-opening');s.active(before);assert before['tracked']==60321
 s.begin_recording('task31-real-hud-navigation-dialogue-claim')
 s.click('TaskClick');s.save('first-click-actual-navigation',json.loads(s.call('MiniwowPlayerProbe','Snapshot')))
 # Real scene joystick gesture cancels pending navigation before any conversation commit.
 s.save('manual-route-interruption-begin',json.loads(s.call('MiniwowPlayerProbe','Begin',False)));time.sleep(.45)
 s.save('manual-route-interruption-stop',json.loads(s.call('MiniwowPlayerProbe','Stop')));s.active(s.state('manual-route-interrupted'))
 s.click('TaskClick')
 s.wait(lambda:any(x['name']=='Dialogue' for x in s.state()['texts']),'real3037dialogue after HUD navigation',45)
 s.save('first-dialogue-presented',s.state());s.capture('first-real3037-dialogue');print('MILESTONE actualHUD Navigate60021 and original3037 page reached',flush=True)
 # Only now compile the minimal external observer for original portrait and duplicate boundary evidence.
 src=Path(__file__).with_name('TaskDialogueReviewObserver.cs');target=s.output/'TaskDialogueReviewObserver.dll'
 prior=json.loads(Path('client/Library/GameCLI/MultiPartyBattle/acceptance/observer-party-15/compile.json').read_text())
 cmd=[x for x in prior['command'] if not x.startswith('/out:') and not x.lower().endswith('.cs')]+['/out:'+str(target.resolve()),str(src.resolve())]
 c=subprocess.run(cmd,capture_output=True,text=True,encoding='utf-8');s.save('observer-compile',{'exit':c.returncode,'stdout':c.stdout,'stderr':c.stderr,'sourceSha256':hashlib.sha256(src.read_bytes()).hexdigest()});assert c.returncode==0
 s.call('System.Reflection.Assembly','LoadFrom',str(target.resolve()));s.save('original-dialogue-identity',json.loads(s.call('TaskDialogueReviewObserver','Snapshot')))
 opened=s.state('before-dialogue-session-abort');s.active(opened)
 # Production session return is a declared lifecycle boundary, not a pointer claim through the modal.
 assert s.call('MiniwowSessionProbe','Return').lower()=='true';s.wait_read(lambda:s.call('MiniwowPrebattleProbe','IsLoginReady').lower()=='true','Login after actual session return',35)
 s.checkpoint('after-dialogue-cancel-login')
 s.call('MiniwowSessionProbe','ClickStart');s.wait_read(lambda:s.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home after aborted dialogue',45)
 aborted=s.state('after-dialogue-cancel-reopened');s.active(aborted)
 s.click('TaskClick');s.wait(lambda:any(x['name']=='Dialogue' for x in s.state()['texts']),'real3037reopened',45)
 s.save('reopened-dialogue-identity',json.loads(s.call('TaskDialogueReviewObserver','Snapshot')));s.active(s.state('before-last-confirm'))
 s.capture('real3037-before-last-confirm')
 # Single original line: wait visible original full content and click native Continue exactly once.
 row=next(x for x in json.loads(Path('research/config-study/tables/tbconversation.json').read_text(encoding='utf-8')) if x['GroupID']==3037)
 s.wait(lambda:any(x['name']=='Dialogue' and x['text']==row['Content'] for x in s.state()['texts']),'full original3037typed text',20)
 before_complete=s.state('full-original-before-last-confirm');s.click('ContinueClick');complete=s.state('after-final-confirm-completed-only')
 assert s.task(complete)['status']=='Completed' and s.task(complete)['progress']==1
 assert complete['save']['recruit']['completed'].count(60321)==1
 assert complete['save']['items']==before_complete['save']['items'] and complete['save']['receipts']==before_complete['save']['receipts']
 for f in ['heroId','heroGold','heroGoldById','blacksmith','deployment']:
  assert complete['save'].get(f)==before_complete['save'].get(f),f
 s.checkpoint('completed-no-auto-claim');s.capture('completed-no-auto-claim');s.end_recording()
 s.full_restart();s.call('System.Reflection.Assembly','LoadFrom',str(target.resolve()));persist=s.state('completed-after-full-restart')
 assert s.task(persist)['status']=='Completed' and persist['save']['items']==complete['save']['items'] and persist['save']['receipts']==complete['save']['receipts']
 s.begin_recording('task31-manual-reward-restart')
 before_claim=s.state('before-real-manual-claim');s.click('TaskClick');claimed=s.state('after-real-manual-claim')
 assert s.task(claimed)['status']=='Claimed';assert claimed['save']['items'].get('70001',0)==before_claim['save']['items'].get('70001',0)+10
 for k in set(claimed['save']['items'])|set(before_claim['save']['items']):
  if k!='70001':assert claimed['save']['items'].get(k)==before_claim['save']['items'].get(k),k
 assert set(claimed['save']['receipts'])-set(before_claim['save']['receipts'])=={60321}
 s.save('explicit-late-complete-and-duplicate-claim',json.loads(s.call('TaskDialogueReviewObserver','RetryBoundaries')))
 repeated=s.state('after-duplicate-boundary');assert claimed['save']['items']==repeated['save']['items'] and claimed['save']['receipts']==repeated['save']['receipts']
 s.capture('manual10-reward-only-once');s.checkpoint('claimed-only-once');s.end_recording();s.full_restart();s.call('System.Reflection.Assembly','LoadFrom',str(target.resolve()))
 restarted=s.state('claimed-after-full-restart');assert s.task(restarted)['status']=='Claimed';assert restarted['save']['items']==claimed['save']['items'] and restarted['save']['receipts']==claimed['save']['receipts'];assert not any(x['name']=='Dialogue' for x in restarted['texts'])
 errors=s.cli('console','--type','error','--count','80');s.save('business-console',errors);assert errors['totalCount']==0
 s.save('runtime-result',{'passed':True,'checks':6,'realCurrentUserNativeInput':True,'historicalFixtureInstalled':False,'routeInterruptedAndRetry':True,'dialogueAbortAndReopen':True,'originalSingleLine':3037001,'completedNotAutoClaimed':True,'manualReward':{'70001':10},'duplicateIgnored':True,'completedAndClaimedFullRestarts':True,'sourceScope':'only60321 talk registration; no3-2 started'})
except Exception:s.save('failure',{'traceback':traceback.format_exc()});raise
finally:
 s.end_recording()
 if s.cli('run','status')['isPlaying']:s.finish()
 s.save('console-after-stop',s.cli('console','--type','error','--count','80'));s.save('candidate-after',check_manifest(a.manifest));s.save('current-user-restored',__import__('protect').verify(s.protection))
