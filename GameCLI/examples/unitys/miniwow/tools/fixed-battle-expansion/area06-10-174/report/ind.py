import sys,json,hashlib,re,struct,collections,math,subprocess,os
from pathlib import Path as P
from collections import Counter
d=P('tools/fixed-battle-expansion/area06-10-174')
w=P('client/Library/GameCLI/Fixed174')
root=P('client/Assets/Data')
def read(p):return json.loads(p.read_bytes())
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def table(name):return {x.get('ID',x.get('Id')):x for x in read(P('research/config-study/tables/tb'+name+'.json'))}
def export(k):
 p=root/'Jsons/Excels'/(k+'Config.bytes')
 assert p.read_bytes()==(P('client/Library/SceneConfigExport/output/json')/p.name).read_bytes(),k
 return {int(i):x for i,x in read(p)['data'].items()}
def codes(s,k):
 b=bytes.fromhex(re.search('^  '+k+': (.+)$',s,re.M)[1])
 return list(struct.unpack('<%di'%(len(b)//4),b))
def refs(s,k):
 seq=re.search('^  '+k+':\n((?:  - .+\n)+)',s,re.M)[1]
 return [m[1] if (m:=re.search(r'guid: (\w+)',line)) else None for line in seq.splitlines()]
def catalog(s,keys,values):
 i=codes(s,keys); v=refs(s,values)
 assert len(i)==len(set(i))==len(v),(keys,values,len(i),len(v))
 return dict(zip(i,v))
def meta(p):return re.search(r'guid: (\w+)',p.read_text())[1]
def fmatch(x,y):return len(x)==len(y) and all(math.isclose(a,b,rel_tol=1e-6,abs_tol=1e-6) for a,b in zip(x,y))
def check(k,*args):
 if not k:issues.append((stage,*args))
candidate=d/(sys.argv[1]+'.json')
print(candidate.name,sha(candidate))
print("changed",[(path,h,sha(P(path))) for path,h in read(candidate).items() if sha(P(path))!=h])
print('Hash checked',len(read(candidate)),flush=True)
B,A,M,G,S,K,Q,H=map(table,['battle','battlearea','monster','monstergroup','skillplay','heroskill','heroskilleffect','monstersound'])
E,R,L,W,F,T,J,C,Y,Z,X,U,D=map(export,['BattleEntry','FightRule','FightLane','FightWave','FightModel','FightModelSkill','FightPlay','CommonText','Language','FightSettlement','FightProjectile','FightSkill','FightSkillEffect'])
AA=export('ExploreArea')
def text(i):return Y[int(C[i]['Context'])]
allfixed=[s for row in A.values() for s in row['Boss']]
fixed=[i for i,v in E.items() if v['Mode']==0]
assert fixed==allfixed[:304],(len(fixed),fixed[-1])
assert len(set(allfixed))==804 and len(set(allfixed)-set(fixed))==500
assert export('TaskChapter')[40]['NextChapterID']==0
print('fixed order',len(fixed),'remaining',len(set(allfixed)-set(fixed)),flush=True)
roomNames={B[i]['Scene'] for i in fixed[130:]}
scenes={}
issues=[]; models=set();monsters=set();groups=set();plays=set();skills=set();projectiles=set();rewards=Counter();areas=Counter();sc=Counter();casts=set()
stage=0
heroes=export('HeroResource'); voice=table('herosound')
voiced={i for i,x in table('hero').items() if i in heroes and voice[x['SoundID']]['DieSound'] and voice[x['SoundID']]['FleeSound']}
assert len(voiced)==50 and len(heroes)==57 and all(x['BattleReady'] for x in heroes.values())
sample=read(w/'fixed-expansion-sample.json')
assert sample['ok'] and len(sample['result']['skeletons'])==42
for name in roomNames:
 p=root/'Scenes/Battle'/(name+'.prefab')
 s=p.read_text()
 scene={'models':catalog(s,'monsterIds','monsterModels')}
 for v in ['Cast','Hit','Projectile']:
  scene[v]=catalog(s,'sourceEffectKeys','source'+v+'Effects')
 for k in ['nativeModelIds','textModelIds','voicedHeroIds']:
  ids=codes(s,k); assert len(ids)==len(set(ids)),(name,k)
  scene[k]=set(ids)
 check(scene['voicedHeroIds']==voiced,name,'hero',len(scene['voicedHeroIds']))
 check(set(heroes)<=scene['nativeModelIds'] and set(heroes)<=scene['textModelIds'],name,'hero geometry')
 for prop,orig in [('blockSounds','Block'),('criticalSounds','Crit'),('missSounds','Miss')]:
  clips=refs(s,prop)
  sounds=H[30002][orig+'Sound']
  check(len(clips)==len(sounds) and all(clips),name,prop)
 check('  reactionVolume: 0.5' in s and re.search('  battleAudio: {fileID: [^0]',s),name,'audio')
 old=w/'before'/p.name
 if old.exists():
  before=old.read_text()
  for k,v in [('monsterIds','monsterModels')]+[('sourceEffectKeys','source'+v+'Effects') for v in ['Cast','Hit','Projectile']]:
   check(catalog(before,k,v).items()<=catalog(s,k,v).items(),name,'preserve',v)
  for prop in ['blockSounds','criticalSounds','missSounds','heroDeathSounds','heroFleeSounds','soundClips']:
   check(refs(before,prop)==refs(s,prop),name,'preserve',prop)
 check(sample['result'][name]['loads']==2 and sample['result'][name]['meshes']>0,name,'sample')
 scenes[name]=scene
print('room catalog count',len(scenes),'preservation issues',issues[:8],flush=True)
for a in range(6,12):
 stage=a
 area=AA[a]
 cond={i['Type']['name']:i['Value'] for i in A[a]['UnlockNeedCondition']}
 check(area['BossIDs']==A[a]['Boss'] and area['RequiredBossIDs']==[cond['PassedBoss']]==[A[a-1]['Boss'][-1]] and area['RequiredServerDay']==cond['ServerDay'],a,'unlock')
for seq,stage in enumerate(fixed[130:],131):
 b=B[stage];a=b['AreaId'];scene=scenes[b['Scene']];e=E[stage];r=R[stage];z=Z[stage];areas[a]+=1;sc[b['Scene']]+=1
 check(b['Sequence']==seq and e['AreaID']==z['AreaID']==a and e['DropTipItemID']==b['DropTips'] and e['RecommendPower']==b['RecommendPower'] and e['PreviewItemIDs']==AA[a]['RewardItemIDs'],'entry')
 check(text(e['NameTextID'])==text(z['StageNameTextID'])==b['BattleName'] and text(e['TitleTextID'])==text(z['MapNameTextID'])==b['SceneName'] and text(e['DescriptionTextID'])==A[a]['AreaDesc'],'text')
 check(z['FinalBossID']==A[a]['Boss'][-1] and r['WinsNeeded']==b['PassedNeedWinTeamNum'] and r['RoomPath']=='Assets/Data/Scenes/Battle/'+b['Scene']+'.prefab','rule')
 check(list(zip(r['RewardItemIDs'],r['RewardAmounts'],strict=True))==[(p['Id'],p['Num']) for p in b['Reward']],'reward')
 for p in b['Reward']:rewards[p['Id']]+=p['Num']
 ng,=b['NormalMonsterGroup'];eg,=b['EliteMonsterGroup'];groups.update([ng,eg])
 n,h=([v['Id'] for v in G[g]['Monster']] for g in (ng,eg)); boss,=b['BossMonster']
 def hp(i):return math.ceil(F[i]['EnemyHealth']*r['HealthOutput']/r['HealthInput'])
 for j,ms in enumerate((n[:3],[n[0]]+h,[boss]),1):
  lane=L[stage*100+j];wave=W[stage*100+j]
  check(lane['StageID']==wave['StageID']==stage and wave['Wave']==j==lane['Lane'] and lane['MonsterID']==boss and lane['EnemyHP']==hp(boss) and lane['EnemyDamage']==F[boss]['EnemyAttack']*r['AttackOutput']//r['AttackInput'],'lane',j)
  check(wave['Monsters']==wave['MiddleMonsters']==wave['LowerMonsters']==ms and wave['Health']==list(map(hp,ms)),'wave',j)
 for i in n+h+[boss]:
  m=M[i];fm=F[i];model=m['Model'][0].split('/')[0];models.add(model);monsters.add(i)
  attrs={v['AttributeID']:v['Min'] for v in m['BaseAttributeRange']}
  check([fm[k] for k in ('EnemyHealth','EnemyAttack','EnemyArmor')]==[attrs[k] for k in (4101,4100,4107)] and fm['Column']==m['Column'] and fm['Level']==m['MonsterLevel'] and fm['AttackPlayID']==m['AttackPlayId'] and fm['DisplayHeight']>0,'attr',i)
  check(i in scene['nativeModelIds'] and i in scene['textModelIds'] and scene['models'].get(i) in {meta(p) for p in (root/'Scenes/FirstBattle'/model).glob('*.asset.meta')},'skeleton',i,model)
  check(T[i]['SkillIDs']==m['Skill'] and m['SoundID']==30002,'skill map',i)
  for sk in m['Skill']:
   skills.add(sk);k=K[sk];u=U[sk]
   check(fm['SkillID']==sk and k['PlayId']==fm['SkillPlayID']==u['PlayID'] and k['Effects']==u['EffectIDs'] and u['Cooldown']==k['CD']==fm['SkillRounds'] and u['InitCooldown']==k['InitCD']==fm['InitialSkillRound'] and u['TargetType']==k['Target']['Type']['value'],'skill',sk)
   for eff in k['Effects']:
    check(D[eff]['EffectType']==Q[eff]['EffectType']['value'] and D[eff]['Value']==Q[eff]['Effect']['Value'],'effect',eff)
  for x in [m['AttackPlayId']]+[K[v]['PlayId'] for v in m['Skill']]:
   src=S[x];dest=J[x];plays.add(x)
   check(dest['AnimationClips']==[t['Name'] for t in src['Animations']] and fmatch(dest['AnimationDurations'],[t['Time'] for t in src['Animations']]) and fmatch(dest['HitTimes'],src['HitTimes']) and dest['CastParticleKeys']==[t['Name'] for t in src['Particles']] and dest['Projectile']==int(src['FireBullet']),'play',x)
   for key,needed in [('Cast',src['Particles']),('Hit',src['HitParticle']),('Projectile',src['FireBullet'])]:
    if needed:check(scene[key].get(x),'native fx',x,key)
   if src['FireBullet']:
    projectiles.add(x); projectile=X[x];q=src['BulletParam']
    check(fmatch(projectile['FireTimes'],q['FireTime']) and fmatch([projectile['MoveTime']],[q.get('MoveTime',0)]),'bullet',x)
out=dict(areas=areas,maps=sc,rewards=rewards,skills=sorted(skills),groups=len(groups),monsters=len(monsters),models=len(models),plays=len(plays),projectiles=len(projectiles),issues=issues)
print(str(out)[:1250])
(w/'review'/(sys.argv[1]+'-config.json')).write_text(json.dumps(out,indent=1))

