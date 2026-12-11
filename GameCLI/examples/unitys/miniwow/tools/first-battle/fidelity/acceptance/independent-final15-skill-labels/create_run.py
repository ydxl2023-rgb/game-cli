"""Extend the previously independent protected route without altering prior evidence."""
from pathlib import Path
BASE=Path(__file__).resolve().parent
source=(BASE.parent/'independent-final14-hit-reactions/run.py').read_text(encoding='utf8')
source=source.replace('final14','final15')
source=source.replace('entered=r.depart()\n r.save', '''entered=r.depart()
 r.call('IndependentNumberAudit','BeginPool')
 deadline=time.monotonic()+8
 while time.monotonic()<deadline:
  state=json.loads(r.call('IndependentSkillAudit','Snapshot'))
  if any(item.get('font') and item['active'] for item in state['items']):
   r.save('synthetic-shared-font-rebuild',json.loads(r.call('IndependentSkillAudit','RebuildSharedFont')))
   break
  time.sleep(.08)
 else:raise RuntimeError('No active real title for shared Font rebuild')
 r.save''')
source=source.replace("time.sleep(2.5)\n r.click('ContinueClick'", """time.sleep(2.5)
 pool=json.loads(r.call('IndependentNumberAudit','PoolStatus'))
 r.save('independent-pool',pool)
 assert pool['status']=='complete',pool
 r.click('ContinueClick'""",1)
source=source.replace("result=settle()\n r.save('result'", """deadline=time.monotonic()+12
 while time.monotonic()<deadline:
  test=json.loads(r.call('IndependentSkillAudit','TestFacingProjection'))
  if test.get('syntheticOnly'):
   r.save('synthetic-facing-projection',test)
   break
  time.sleep(.1)
 else:raise RuntimeError('No left-facing nonzero mount available')
 result=settle()
 r.save('result'""",1)
insert='''
def boss_window():
 r.probe('Prepare',True)
 r.call('MiniwowTaskProbe','EnterGame')
 time.sleep(3)
 baseline=r.observe('town-baseline')
 r.select()
 entered=r.depart()
 r.call('IndependentSkillAudit','ArmBossClose')
 deadline=time.monotonic()+100
 while time.monotonic()<deadline:
  value=json.loads(r.call('IndependentSkillAudit','BossClosed'))
  if value['status']=='closed':break
  time.sleep(.15)
 else:raise RuntimeError('No actual1x Boss death close')
 r.save('actual-1x-boss-death-window-close',value)
 assert 0<value['remaining']<.35 and value['track']=='death'
 r.town(baseline)
 clean=hit('death-window-town-cleanup')
 assert clean['actors']==[] and clean['effects']==[] and clean['lanes']==[]
 r.select()
 fresh=r.depart()
 time.sleep(2)
 state=hit('fresh-after-retired-death-timer')
 assert state['runtimeSpeed']==1 and len(state['lanes'])==3
 assert all(actor['id']!=value['bossId'] for actor in state['actors'])
 assert all(not effect['deathCloneNameMatches'] for effect in state['effects'])
 current=r.observe('fresh-result-uncommitted')
 assert current['active']==fresh['active'] and not current['attempt'] and not current['receipts'] and current['gold']==19000
 shot('fresh-after-death-window-close')
 # Let this real fresh1x attempt finish, providing uncensored Boss length timing.
 result=settle()
 r.save('fresh1x-strong-result',result)
 report=json.loads(r.probe('Report'))['battle']
 r.save('fresh1x-report',report)
 assert result['wins']==3 and [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]==[65,58,44]
 r.click('ContinueClick',retry=True)
 r.town(baseline)
 assert hit('final-actor-effects')['actors']==[]
 assert numbers('final-numbers')['items']==[]
 print('actual1x Boss death-window close/new real fight/uncensored1x Boss passed',flush=True)

'''
source=source.replace('\ncapture=None\n', '\n'+insert+'capture=None\n')
source=source.replace("r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentHitAudit.dll'))", """r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentHitAudit.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentSkillAudit.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentNumberAudit.dll'))
 r.call('IndependentSkillAudit','ReadNativeAssets',str(HERE/'independent-native-assets.json'))""")
source=source.replace("r.call('IndependentHitAudit','Begin');own=True", """r.call('IndependentHitAudit','Begin');own=True
 r.call('IndependentSkillAudit','Begin','independent-final15-'+stage)""")
source=source.replace("{'strong':strong,'boundary':boundary}[stage]()", "{'strong':strong,'boundary':boundary,'boss-window':boss_window}[stage]()")
source=source.replace("if own:r.save('own-observer-end'", """if own:
    r.save('independent-skill-end',json.loads(r.call('IndependentSkillAudit','End',str(HERE))))
    r.save('own-observer-end'""")
# End() closes the observer but source screenshots are asynchronous; capture copy is after GPU End Ready.
source=source.replace("if capture:\n stamps=", """if capture:
 if (HERE/'independent-skill-meshes.json').exists():
  for row in json.loads((HERE/'independent-skill-meshes.json').read_text(encoding='utf8')):
   original=r.CLIENT/row['path']
   if original.exists():shutil.copyfile(original,HERE/original.name)
 stamps=""")
source=source.replace('IndependentSkillAudit','IndependentSkillAudit15b')
(BASE/'run.py').write_text(source,encoding='utf8')
compile(source,str(BASE/'run.py'),'exec')
print('protected independent final15 routes prepared')
