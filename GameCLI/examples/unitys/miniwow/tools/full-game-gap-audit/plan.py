from baseline import *
import csv
def read(f):return list(csv.DictReader((out/(f+'.csv')).open(encoding='utf-8-sig')))
def write(f,rows):
 with (out/(f+'.csv')).open('w',newline='',encoding='utf-8-sig') as s:
  w=csv.DictWriter(s,fieldnames=rows[0]);w.writeheader();w.writerows(rows)
def join(v):return '|'.join(dict.fromkeys(i for i in v if i))
systems=read('systems');features=read('features');cov=read('source-coverage')
jobs={r['id']:r for r in read('legacy-issues')}
plan={'S'+s.split()[0]:s.split()[1:] for s in (out/'plan.txt').read_text(encoding='utf8').splitlines() if s.strip()}
todo=[]
req={'26':'25','27':'25','28':'25','29':'25','31':'25','32':'25','34':'47','35':'47','36':'47','37':'36','38':'47','39':'36 38 42','40':'47','41':'25','42':'25','43':'42','44':'42','45':'42 48','46':'42 38','48':'47','49':'47','50':'47'}
gates={'25':'主城常驻','26':'63213与开服日2','27':'63509与开服日7','28':'63817与开服日15','31':'60101及建筑','36':'62701','40':'领地2级','39':'地图11'}
def add(id,sid,p,first,dep,work,test,assets,decision):
 todo.append(dict(id=id,system=sid,priority=p,first=first,depends=dep,deliver=work,accept=test,resources=assets,decision=decision))
for s in systems:
 key=s['system'];i=key[1:];group=s['scope']
 s['contract'],s['verify']=plan[key]
 s['features_ref']=join(r['feature'] for r in features if r['system']==key)
 s['gate_refs']=join(r['key'] for r in cov if r['type']=='featureunlock' and key in r['system'].split('|'))
 s['history']=join(r['report'] for r in features if r['system']==key)
 s['original']=join(r['source'] for r in features if r['system']==key)
 s['product']=join(r['target'].split('|')[0] for r in features if r['system']==key)
 if int(i)<=22 or i in ['23','24','90']:continue
 dep=' '.join('D-'+q for q in req.get(i,'').split())
 dec={'本地':'本地范围待选','联网':'须先决定服务端与多人状态','平台':'平台准入与合规决定','运营':'活动日历、奖池与服务授权','候选':'仅查证，不启动开发'}[group]
 add('D-'+i,key,s['priority'],gates.get(i,s['entry']),dep,s['contract'],s['verify'],s['packages']+' / '+s['tables'],dec)
for j,n in [('034','09'),('036','21'),('037','18'),('039','19'),('040','20'),('042','13'),('046','07'),('054','22'),('078','22'),('055','22'),('056','22'),('051','09'),('052','22'),('053','17'),('057','22'),('071','06'),('073','07')]:
 k='MW-'+j;job=jobs[k];sid='S'+n;sys=systems[int(n)-1]
 first={'051':'41-4','052':'41-1至113末','053':'114-4至6','057':'114全章','071':'动态招募','073':'地区6起','054':'1-10','078':'11-14','055':'15-26','056':'27-40'}
 special={'051':'制造1+2、取消、售出、重复观察、激活前与重启精确','052':'各章数组与首通来源、真实手动领取、旧档接续、重启','053':'助威、招募、竞技分别激活，成功与失败、重启和幂等','057':'64221至64227逐项领、冷启动无重派、完整自然链'}
 add(k,sid,'P0' if j in ('051','052','053','057','073','054','078','055','056') else 'P1',first.get(j,sys['entry']),job['depends_on'],job['title']+' · '+job['finding'],special.get(j,sys['verify']),sys['packages']+' / '+sys['tables'],'依实时依赖和原轮次，未授权不重跑')
add('D-FIX','S05','P0','41-1','MW-068','固定战逐区铺量，先106009至106016','三路胜负、83101来源、首通重入、80028及模型高度','chapter-battles.csv 固定战','与MW-073分开，授权后实施')
add('D-SIDE','S22','P2','领地2级等','MW-076','支线和订单的接取、提交、任务栏和奖励','6条解锁、重复接取、抢占与撤销、主线隔离','tbtaskunlock / tbordertaskcontent','核订单投放')
add('D-PRE','S22','P0','60980','', '前批自然链和冻结差异归因，登记各单缺证','确认旧结果可复用范围、缺少的录像与额度，保留历史失败','history-check.json','超原额度先决定是否授权')
add('D-BASE','S90','P1','旧档接续','', '核登录、时钟、存档及引导清理，复用MW-001至008','迁移、重启、回登录、切换与中断收据一致','FunctionSystem / PlayerPrefs','核历史拆单范围')
write('systems',systems);write('proposed-tasks',todo)
for f in features:
 sid=f['system'];s=next(r for r in systems if r['system']==sid)
 f.update(check=s['verify'],gates=s['gate_refs'],depends=s['jobs'] or 'D-'+sid[1:],resource='asset-components.csv → '+(f['fgui'] or '共享包待映射')+' / assets.csv → '+sid,return_path=f['cleanup'] or ('未接入' if not f['target'] else '共享宿主，查产品调用'))
write('features',features)
