from pathlib import Path
BASE=Path(__file__).resolve().parent
text=(BASE.parent/'independent-final14-hit-reactions/run.py').read_text(encoding='utf8').replace('final14','final16')
text=text.replace("time.sleep(1.8)\n assert hit('actual-1x-state')['runtimeSpeed']==1", """r.save('synthetic-hero-mix-test',json.loads(r.call('IndependentEntranceAudit16','TestHeroMixes',str(HERE/'independent-synthetic-hero-mix.json'))))
 if stage=='strong-2x':
  r.click('ContinueClick',retry=True)
  assert hit('actual-2x-initial')['runtimeSpeed']==2
 time.sleep(1.8)
 assert hit('actual-playback-state')['runtimeSpeed']==(2 if stage=='strong-2x' else 1)""")
text=text.replace("time.sleep(2.5)\n r.click('ContinueClick',retry=True)\n assert hit('actual-2x-state')['runtimeSpeed']==2", """time.sleep(2.5)
 assert hit('actual-speed-stable')['runtimeSpeed']==(2 if stage=='strong-2x' else 1)""")
insert='''
def birth_boundary():
 r.probe('Prepare',True)
 r.call('MiniwowTaskProbe','EnterGame')
 time.sleep(3)
 baseline=r.observe('town-baseline')
 previous_ids=[]
 for phase in ['hidden','mix']:
  r.select()
  fresh=r.depart()
  if phase=='mix':r.click('ContinueClick',retry=True)
  time.sleep(1.5)
  current=r.observe(phase+'-fresh-uncommitted')
  assert current['active']==fresh['active'] and current['gold']==19000 and not current['attempt'] and not current['receipts']
  state=hit(phase+'-fresh-actors')
  assert all(actor['id']not in previous_ids for actor in state['actors'])
  assert all(not effect['deathCloneNameMatches']for effect in state['effects'])
  r.call('IndependentEntranceAudit16','ArmClose',phase)
  deadline=time.monotonic()+100
  while time.monotonic()<deadline:
   value=json.loads(r.call('IndependentEntranceAudit16','Closed'))
   if value['status']=='closed':break
   time.sleep(.15)
  else:raise RuntimeError('Actual Boss '+phase+'phase never closed')
  r.save(phase+'-actual-close',value)
  assert value['phase']==phase
  previous_ids += [a['id']for lane in value['beforeClose']['lanes']for a in lane['actors']]
  r.town(baseline)
  clean=hit(phase+'-town-cleanup')
  assert clean['actors']==[] and clean['effects']==[] and clean['lanes']==[]
  assert numbers(phase+'-number-cleanup')['items']==[]
  shot(phase+'-returned-town')
 r.select()
 fresh=r.depart()
 time.sleep(2)
 state=hit('third-fresh-after-old-births')
 assert all(actor['id']not in previous_ids for actor in state['actors'])
 assert all(not effect['deathCloneNameMatches']for effect in state['effects'])
 current=r.observe('third-fresh-uncommitted')
 assert current['active']==fresh['active'] and current['gold']==19000 and not current['attempt'] and not current['receipts'] and current['rooms']==3
 shot('third-fresh-real-battle')
 r.independent('Close')
 r.town(baseline)
 assert hit('final-birth-cleanup')['actors']==[]
 assert numbers('final-birth-number-cleanup')['items']==[]
 print('actual hidden1x and visible birth-mix2x close, fresh real rooms/owners passed',flush=True)

'''
text=text.replace('\ncapture=None\n','\n'+insert+'capture=None\n')
text=text.replace("r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentHitAudit.dll'))", """r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentHitAudit.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentEntranceAudit16.dll'))""")
text=text.replace("r.call('IndependentHitAudit','Begin');own=True", """r.call('IndependentHitAudit','Begin');own=True
 r.call('IndependentEntranceAudit16','Begin','independent-final16-'+stage)""")
text=text.replace("{'strong':strong,'boundary':boundary}[stage]()", "{'strong-1x':strong,'strong-2x':strong,'boundary':boundary,'birth-boundary':birth_boundary}[stage]()")
text=text.replace("if own:r.save('own-observer-end'", """if own:
    ended=json.loads(r.call('IndependentEntranceAudit16','End',str(HERE)))
    r.save('entrance-observer-end',ended)
    r.save('own-observer-end'""")
text=text.replace("str(HERE/'independent-hit-frames.json'))))\n  finally:", "str(HERE/'independent-hit-frames.json'))))\n    assert ended['errors']==0,ended\n  finally:")
text=text.replace("if capture:\n stamps=", """if capture:
 if (HERE/'independent-entrance-images.json').exists():
  for row in json.loads((HERE/'independent-entrance-images.json').read_text(encoding='utf8')):
   original=r.CLIENT/row['path']
   if original.exists():shutil.copyfile(original,HERE/original.name)
 stamps=""")
(BASE/'run.py').write_text(text,encoding='utf8');compile(text,str(BASE/'run.py'),'exec')
print('protected final16 independent routes ready')
