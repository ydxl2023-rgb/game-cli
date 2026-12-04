"""Candidate03 affected equipment UI only; independent protected capability replay."""
import argparse,json,hashlib,time,traceback
from pathlib import Path
from run_natural_i01 import NaturalSession
from s2_runner import check_manifest
from check_s2_transactions import verify
p=argparse.ArgumentParser()
for name in ['manifest','observer','protection','input']:p.add_argument('--'+name,type=Path,required=True)
p.add_argument('--resume',action='store_true')
a=p.parse_args(); a.mode='equipment03'; a.input_kind='declared-resource-boundary';a.input_origin='Exact natural I01 repaired+10010 checkpoint; ONLY copper/shards/player-gold expanded to five actual forge UI transactions, no gates/owners/stocks injected; not I01 proof.'
s=NaturalSession(a);print(s.output,flush=True)
def state(label=None):return s.equipment_state(label)
def modal(label,kind,hero=None):
 s.wait(lambda:state()['confirmations']==1,'real modal',20)
 data=json.loads(s.call('EquipmentReviewObserver','Confirmation'));s.save(label,data)
 ts={x['name']:x for x in data[0]['texts']};assert (ts['PopupTitle']['text']=='打造' if kind=='forge' else ts['PopupTitle']['text'].startswith('出售'))
 if kind=='sell':
  assert ts['Cost']['active']
  assert '113' in ts['Cost']['text']; assert not ts['MaterialTitle']['active']
  assert not any(x['active'] for x in data[0]['texts'] if x['name']=='Amount')
  assert ts['ConfirmText']['preferredWidth']<=ts['ConfirmText']['size'][0]+1
 else:assert ts['MaterialTitle']['active']
 s.capture(label);return data

def scroll_to(identity,shelf,label):
 for i in range(5):
  st=state();row=next(x for x in st['entries'] if x['identity']==identity and x['shelf']==shelf)
  if any(x['hitOwnsCenter'] for x in row['buttons']):
   s.save(label+'-visible',st);return
  assert s.call('EquipmentReviewObserver','ScrollCatalog').lower()=='true'
  drag=s.wait(lambda:json.loads(s.call('EquipmentReviewObserver','BuyerDragResult')),'catalog native drag',15)
  s.save(label+'-drag-'+str(i),drag)
 raise AssertionError('Catalog item not reachable '+str(identity))

def recipe(recipe_id,label):
 s.click('RecipesClick');scroll_to(recipe_id,False,label)
 assert s.call('MiniwowBlacksmithProbe','ClickEntry',recipe_id,False).lower()=='true'
 modal(label+'-modal','forge')

def buyer(hero):
 s.click('HeroClick')
 for i in range(5):
  row=next(x for x in state()['rows'] if x['heroId']==hero)
  if any(x['hitOwnsCenter'] for x in row['buttons']):break
  assert s.call('EquipmentReviewObserver','ScrollBuyers').lower()=='true'
  s.save('buyer-'+str(hero)+'-drag-'+str(time.monotonic_ns()),s.wait(lambda:json.loads(s.call('EquipmentReviewObserver','BuyerDragResult')),'buyer native drag',15))
 assert s.call('MiniwowEquipmentProbe','ClickHeroEntry',hero).lower()=='true'
 assert state()['selectedHero']==hero

def sell_open(identity,hero,label):
 buyer(hero);scroll_to(identity,True,label)
 assert s.call('MiniwowBlacksmithProbe','ClickEntry',identity,True).lower()=='true'
 return modal(label+'-modal','sell',hero)

def close_segment(label):
 s.end_recording();print('CLOSED '+str(s.output/(label+'-raw-manifest.json')),flush=True)

try:
 s.save('candidate-before',check_manifest(a.manifest))
 if not a.resume:
  raw=json.loads(a.input.read_text(encoding='utf-8'));v=json.loads(raw['home.homeentity.village'])
  for k,x in {'76001':60,'76002':25,'70001':335}.items():v['items'][k]=x
  raw['home.homeentity.village']=json.dumps(v,ensure_ascii=False)
  target=s.output/'five-forge-resource-boundary-input.json';target.write_text(json.dumps(raw,ensure_ascii=False,indent=2),encoding='utf-8');a.input=target
  s.save('resource-boundary-provenance',{'base':str(p.parse_args().input),'onlyChanges':{'76001':60,'76002':25,'70001':335},'gateAndOwnershipUnchanged':True,'shelfNotInjected':True,'notNaturalI01':True})
  s.start();s.install_exact_input();s.call('EquipmentReviewObserver','OpenAtBoundary');s.wait(lambda:state()['pages']==1,'real forge',20)
  label='equipment03-five-recipes-native-scroll-forge';s.begin_recording(label)
  recipe(110001,'first-recipe')
  before=state('max-cancel-before');s.click('MaximumClick');assert state()['quantity']==5
  s.save('max-five-modal',json.loads(s.call('EquipmentReviewObserver','Confirmation')));s.click('CancelClick')
  assert before['save']['blacksmith']==state()['save']['blacksmith'];assert before['save']['items']==state()['save']['items']
  instances={}
  for rid in range(110001,110006):
   recipe(rid,'recipe-'+str(rid))
   before=state('forge-'+str(rid)+'-before');s.click('ConfirmClick');after=state('forge-'+str(rid)+'-after')
   verify(before['save'],after['save'],'forge',rid,125,1)
   ids={x['id'] for x in after['save']['blacksmith']['shelf']}-{x['id'] for x in before['save']['blacksmith']['shelf']};assert len(ids)==1;instances[rid]=next(iter(ids))
  s.click('ShelfClick');s.save('five-real-stock-initial',state());s.capture('five-real-stock-initial')
  scroll_to(instances[110005],True,'fifth-real-stock');s.capture('fifth-real-stock-reachable')
  close_segment(label)
 else:
  s.start();s.install_exact_input();s.call('EquipmentReviewObserver','OpenAtBoundary');s.wait(lambda:state()['pages']==1,'actual forge resume',20)
  instances={x['recipeId']:x['id'] for x in state()['save']['blacksmith']['shelf']}
 label='equipment03-two-profession-trade-cancel-reopen';s.begin_recording(label)
 for hero,rid in [(125,110001),(143,110005)]:
  # Reopen resets catalog initial projection; use real navigation, never content assignments.
  s.click('CloseClick');s.call('EquipmentReviewObserver','OpenAtBoundary');s.wait(lambda:state()['pages']==1,'reopened real forge',20)
  sell_open(instances[rid],hero,'sell-'+str(hero));before=state('sell-'+str(hero)+'-cancel-before')
  assert s.call('MiniwowChapterProbe','ClickButton','HeroClick').lower()=='false'
  s.click('CancelClick');after=state('sell-'+str(hero)+'-cancel-after')
  assert before['save']['items']==after['save']['items'] and before['save']['blacksmith']==after['save']['blacksmith']
  scroll_to(instances[rid],True,'resell-'+str(hero));assert s.call('MiniwowBlacksmithProbe','ClickEntry',instances[rid],True).lower()=='true'
  modal('sell-'+str(hero)+'-reopened','sell',hero)
  before=state('trade-'+str(hero)+'-before');s.click('ConfirmClick');after=state('trade-'+str(hero)+'-after');verify(before['save'],after['save'],'trade',rid,hero,1)
  s.click('HeroClick');s.save('trade-'+str(hero)+'-refreshed-owner',state());s.capture('trade-'+str(hero)+'-refreshed-owner')
 s.checkpoint('after-two-current-profession-trades')
 close_segment(label)
 # Stable-size recordings, only geometrical interpolation points need no whole video.
 for height,safe in [(1920,False),(1920,True),(2400,False),(2400,True),(2160,False),(2340,True),(1920,False)]:
  s.click('CloseClick');s.call('MiniwowHomeProbe','SetResolution',1080,height);s.wait(lambda:s.state()['height']==height,'actual height',20)
  s.call('EquipmentReviewObserver','OpenAtBoundary');s.wait(lambda:state()['pages']==1,'actual resized page',20);s.call('EquipmentReviewObserver','ApplySafeArea',safe)
  label='equipment03-'+str(height)+('-safe' if safe else '-full')+'-'+str(time.monotonic_ns())
  record=height in [1920,2400]
  if record:s.begin_recording(label)
  recipe(110001,label+'-forge');s.call('EquipmentReviewObserver','ApplySafeArea',safe);modal(label+'-forge-safe','forge');s.click('MaximumClick');assert state()['quantity']==1;s.click('CancelClick')
  # The unsold real warrior stock is shown as a blocked transaction for tank125: selection remains real and popup displays actual owner.
  buyer(125);scroll_to(instances[110002],True,label+'-shelf');assert s.call('MiniwowBlacksmithProbe','ClickEntry',instances[110002],True).lower()=='true'
  s.call('EquipmentReviewObserver','ApplySafeArea',safe);modal(label+'-sale-safe','sell',125)
  before=state(label+'-reject-before');s.click('ConfirmClick');after=state(label+'-reject-after')
  assert before['save']['blacksmith']==after['save']['blacksmith'] and before['save']['items']==after['save']['items'];assert state()['confirmations']==1
  s.capture(label+'-rejection');s.click('CancelClick')
  if record:close_segment(label)
 s.click('CloseClick');s.wait(lambda:s.state()['input'],'town input',20)
 s.save('equipment03-result',{'passedBusiness':True,'fiveActualForgeTransactions':True,'nativeRecipeAndShelfFifthReachable':True,'twoRealOwners':[125,143],'sizeCases':7,'noNaturalI01Claim':True,'visualReviewPending':True})
except Exception:
 s.save('failure',{'traceback':traceback.format_exc()});raise
finally:
 s.end_recording()
 if s.cli('run','status')['isPlaying']:s.finish()
 s.save('console-after-stop',s.cli('console','--type','error','--count','80'))
 s.save('candidate-after',check_manifest(a.manifest));s.save('s0-user-restored',__import__('protect').verify(s.original_protection))
