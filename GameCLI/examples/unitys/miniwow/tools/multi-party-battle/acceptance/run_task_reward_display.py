"""Focused full task reward display acceptance; latest already-claimed user archive is the sole final restore."""
import argparse,json,time,traceback,subprocess,hashlib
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
 def rewards(self,l=None):
  v=json.loads(self.call('TaskRewardFlowReviewObserver','Snapshot'))
  if l:self.save(l,v)
  return v
 def assert_console(self,l):
  v=self.cli('console','--type','error','--count','100');self.save(l,v);assert v['totalCount']==0,'SamePlay reward errors must not be hidden by restart'
 def drain(self,label,paths=None,captions=None):
  seen_paths=set();seen_captions=set();trace=[]
  def check():
   r=self.rewards();trace.append(r)
   for x in r.get('icons',[]):
    if x['active']:seen_paths.add(x['path'])
   for x in r.get('captions',[]):
    if x['active']:seen_captions.add(x['text'])
   return r if r.get('exists') and not r['playback'] and r['queue']==0 and r['tracked']==0 and r['rootChildren']==self.baseline_children else None
  result=self.wait(check,'actual natural rewardPlayback null/queue0/transient0/root baseline',15);self.save(label+'-trace',trace);self.save(label+'-observed',{'paths':sorted(seen_paths),'captions':sorted(seen_captions),'idle':result})
  assert not paths or set(paths)<=seen_paths,(paths,seen_paths)
  assert not captions or set(captions)<=seen_captions,(captions,seen_captions)
  self.assert_console(label+'-same-play-console-after-natural-idle');return result
 def sameledger(self,b,a):
  for f in ['items','receipts','settlementLevel','recruit','blacksmith','heroGold','heroGoldById','deployment']:assert b['save'].get(f)==a['save'].get(f),f
p=argparse.ArgumentParser();p.add_argument('--manifest',type=Path,required=True);p.add_argument('--protection',type=Path,required=True);a=p.parse_args();s=Review('task-reward-display-live',a.protection);print(s.output,flush=True)
try:
 s.save('candidate-before',check_manifest(a.manifest));s.start();s.call('MiniwowSessionProbe','ClickStart');s.wait_read(lambda:s.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','latest user Home',45)
 latest=s.state('latest-already-claimed-user-opening');assert next(x for x in latest['tasks'] if x['id']==60325)['status']=='Claimed';assert latest['save']['items']['70008']==400 and latest['save']['items']['81001']==7
 src=Path(__file__).with_name('TaskRewardFlowReviewObserver.cs');s.observer=s.output/'TaskRewardFlowReviewObserver.dll';prior=json.loads(Path('client/Library/GameCLI/MultiPartyBattle/acceptance/observer-party-15/compile.json').read_text(encoding='utf-8'));cmd=[x for x in prior['command'] if not x.startswith('/out:') and not x.lower().endswith('.cs')]+['/out:'+str(s.observer.resolve()),str(src.resolve())];c=subprocess.run(cmd,capture_output=True,text=True,encoding='utf-8');s.save('observer-compile',{'exit':c.returncode,'stdout':c.stdout,'stderr':c.stderr,'sourceSha256':hashlib.sha256(src.read_bytes()).hexdigest()});assert c.returncode==0;s.call('System.Reflection.Assembly','LoadFrom',str(s.observer.resolve()))
 idle=s.rewards('latest-user-no-regrant-idle');assert not idle['playback'] and idle['queue']==0 and idle['tracked']==0;s.baseline_children=idle['rootChildren'];s.assert_console('latest-user-same-play-console');print('MILESTONE latestClaimed user no automatic regrant/playback; current archive preserved',flush=True)
 # Separate unmodified actual user checkpoint from before the user's manual claim; never final restoration input.
 source=Path('client/Library/GameCLI/ChapterOneCloseout/20261205-112944-village-level-user-resume/user-preferences-after-natural-task-sync.json');s.save('retained-completed-checkpoint-origin',{'path':str(source.resolve()),'sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'actualSnapshot':True,'modifiedByRunner':False,'notLatestUserFinalRestore':True})
 assert s.call('MiniwowSessionProbe','Return').lower()=='true';s.wait_read(lambda:s.call('MiniwowPrebattleProbe','IsLoginReady').lower()=='true','Login before retained checkpoint',45);s.call('MiniwowPrebattleProbe','RestoreUser',str(source.resolve()));s.full_restart();s.call('System.Reflection.Assembly','LoadFrom',str(s.observer.resolve()));before=s.state('retained-real-completed-unclaimed');assert next(x for x in before['tasks'] if x['id']==60325)['status']=='Completed' and 60325 not in before['save']['receipts'];s.baseline_children=s.rewards()['rootChildren'];s.assert_console('retained-opening-same-play-console')
 s.begin_recording('reward60325-natural-complete-and-cover')
 s.click('TaskClick');claimed=s.state('actual60325-claim-ledger');assert next(x for x in claimed['tasks'] if x['id']==60325)['status']=='Claimed'
 for k in set(before['save']['items'])|set(claimed['save']['items']):assert claimed['save']['items'].get(k,0)==before['save']['items'].get(k,0)+{'70008':300,'81001':1}.get(k,0),k
 assert set(claimed['save']['receipts'])-set(before['save']['receipts'])=={60325}
 paths=['Assets/Data/Widgets/Common/Icons/big_zuanshi.png','Assets/Data/Widgets/Common/Icons/big_whistle.png'];original_items={x['Id']:x for x in json.loads(Path('research/config-study/tables/tbitem.json').read_text(encoding='utf-8'))};captions=[original_items[70008]['Name']+'+300',original_items[81001]['Name']+'+1'];s.drain('actual60325-natural-flight',paths,captions);s.capture('actual60325-natural-idle');print('MILESTONE actual60325 two sprite/captions naturallycompleted queue0 tracked0 Console0 before any restart',flush=True)
 s.call('TaskRewardFlowReviewObserver','DuplicateClaim');time.sleep(.25);s.sameledger(claimed,s.state('duplicate-claim-no-second-grant'));after=s.rewards('duplicate-claim-no-new-playback');assert not after['playback'] and after['queue']==0 and after['tracked']==0;s.assert_console('duplicate-claim-same-play-console')
 # Explicit view-only replay: it must never be mistaken for another natural economic claim.
 assert s.call('TaskRewardFlowReviewObserver','Replay',60325).lower()=='true';s.click('LeaderPlate');s.wait(lambda:s.rewards()['covered'],'actual popup covers reward root',15);covered=s.rewards('view-only-replay-covered');assert not covered['rootActive'];time.sleep(.5);s.save('view-only-covered-stable',s.rewards());s.click('CloseClick');s.drain('view-only-uncovered-flight');s.sameledger(claimed,s.state('view-only-cover-economy-unchanged'));s.end_recording()
 s.begin_recording('reward-view-only-exit-return-and-next-queue')
 assert s.call('TaskRewardFlowReviewObserver','Replay',60325).lower()=='true';playing=s.rewards('view-only-active-before-session-exit');assert playing['playback'] or playing['tracked']>0;s.assert_console('before-session-exit-same-play-console');assert s.call('MiniwowSessionProbe','Return').lower()=='true';s.wait_read(lambda:s.call('MiniwowPrebattleProbe','IsLoginReady').lower()=='true','Login during view-only playback exit',45);closed=s.rewards('view-owner-released-on-login');assert not closed['exists'];s.assert_console('after-session-exit-same-play-console')
 s.call('MiniwowSessionProbe','ClickStart');s.wait_read(lambda:s.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','real Home return after view exit',45);s.sameledger(claimed,s.state('view-exit-home-economy-unchanged'));r=s.rewards('healthy-new-home-no-stale-playback');assert not r['playback'] and r['queue']==0 and r['tracked']==0;s.baseline_children=r['rootChildren']
 assert s.call('TaskRewardFlowReviewObserver','Replay',60327).lower()=='true';s.drain('next-ordinary-gold-view-queue',['Assets/Data/Widgets/Common/Icons/big_gold.png']);s.sameledger(claimed,s.state('next-view-gold-economy-unchanged'));s.end_recording();s.assert_console('before-full-restart-same-play-console');s.full_restart();s.call('System.Reflection.Assembly','LoadFrom',str(s.observer.resolve()));s.sameledger(claimed,s.state('claimed-full-restart-no-duplicate'));r=s.rewards('full-restart-no-reward-replay');assert not r['playback'] and r['queue']==0 and r['tracked']==0;s.assert_console('post-full-restart-console')
 s.save('runtime-result',{'passed':True,'actual60325FullVisualObjectsObserved':True,'naturalQueueIdleAndNoTransient':True,'samePlayConsoleBeforeEveryTransition':True,'alreadyClaimedLatestNoRegrant':True,'realRetainedCheckpointClaimFullBatchOnce':True,'coverUncoverViewOnly':True,'sessionExitViewOnly':True,'nextGoldViewQueueNaturallyCompletes':True,'presentationReplaysDoNotGrant':True,'fullRestartNoDuplicate':True})
except Exception:
 s.save('failure',{'traceback':traceback.format_exc()})
 try:s.save('same-play-failure-console-before-any-teardown',s.cli('console','--type','error','--count','100'))
 except Exception:s.save('failure-console-read-error',{'traceback':traceback.format_exc()})
 raise
finally:
 s.end_recording()
 if s.wait_read(lambda:s.cli('run','status'),'stable final status',45)['isPlaying']:s.finish()
 s.save('console-after-stop',s.cli('console','--type','error','--count','100'));s.save('candidate-after',check_manifest(a.manifest));s.save('latest-already-claimed-user-restored',__import__('protect').verify(json.loads(a.protection.read_text(encoding='utf-8'))))
