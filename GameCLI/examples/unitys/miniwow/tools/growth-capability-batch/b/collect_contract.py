from pathlib import Path
import json,hashlib
root=Path.cwd();out=root/'tools/growth-capability-batch/b';tables=root/'research/config-study/tables'
def load(n):return json.loads((tables/(n+'.json')).read_text(encoding='utf8'))
levels={r['ID']:r for r in load('tbbuildinglevel')}; recipes={r['ID']:r for r in load('tbheroequip')}; attrs={r['ID']:r for r in load('tbequipmentenhancelevel')};items={r['Id']:r for r in load('tbitem')}
request={'mode':'merge into existing Excel source via CLI then formal export; never write generated data','sheets':{},'texts':[]}
request['sheets']['HomeBuildingLevel']=[{'ID':r['ID'],'BuildingID':60002,'Level':r['Level'],'Power':r['BuildingPower'],'Model':r['ModelPath'],'BuildSeconds':r['BuildingUpNeedTime'],'PricePercent':0,'CutSeconds':0,'Capacity':0,'JumpGuideID':r['JumpType']} for r in [levels[60002001],levels[60002002]]]
request['sheets']['HomeBuildingCost']=[{'ID':r['ID']*10+i,'LevelID':r['ID'],'ItemID':c['Id'],'Amount':c['Num']} for r in [levels[60002001],levels[60002002]] for i,c in enumerate(r['BuildingUpCost'],1)]
request['sheets']['HomeBuildingCondition']=[{'ID':r['ID']*10+i,'OwnerKind':2,'OwnerID':r['ID'],'Type':c['Type']['value'],'Value':c['Value']} for r in [levels[60002001],levels[60002002]] for i,c in enumerate(r['BuildingUpCondition'],1)]
build=next(r for r in load('tbbuilding') if r['ID']==60002)
request['homeBuildingOriginal']=build
request['sheets']['BlacksmithRecipe']=[];request['sheets']['BlacksmithCost']=[]
for id in levels[60002002]['Effect']['NormalFormula']:
 r=recipes[id]; a={x['AttributeID']:x['AttributeValue'] for x in attrs[id*100]['Attribute']}
 row={'ID':id,'Level':1 if id in levels[60002001]['Effect']['NormalFormula'] else 2,'NameTextID':600000+id,'Trade':r['Trade']['value'],'Price':r['Price'],'IconPath':'Assets/Data/Widgets/Common/Icons/'+r['Icon'].split('/')[-1]+'.png','Slot':r['EquipmentType']['value'],'Attack':a.get(4100,0),'Health':a.get(4101,0),'Armor':a.get(4107,0),'Quality':r['Quality']['value'],'Tier':r['Tier'],'Stars':r['Star']}
 request['sheets']['BlacksmithRecipe'].append(row)
 request['texts'].append({'ID':'TEXT_FORGE_RECIPE_'+str(id),'NumID':row['NameTextID'],'Context':r['EquipmentName']})
 request['sheets']['BlacksmithCost'] += [{'ID':id*10+i,'RecipeID':id,'ItemID':c['Id'],'Amount':c['Num']} for i,c in enumerate(r['FormulaCost'],1)]
r=items[76005];request['sheets']['BlacksmithMaterial']=[{'ID':76005,'NameTextID':876005,'IconPath':'Assets/Data/Widgets/Common/Icons/'+r['Icon'].split('/')[-1]+'.png'}]
languages={r['ID']:r['SimpleChinese'] for r in load('tblanguage')};request['texts'].append({'ID':'TEXT_FORGE_MATERIAL_76005','NumID':876005,'Context':languages.get(r['Name'],r['Name'])})
request['enumAdditions']=['CumulativeBuildEquipmentConditionTimes','CumulativeTradeEquipmentConditionTimes']
request['tasks']=[r for r in load('tbtask') if r['TaskID'] in [60860,60861,60862]]
request['sources']=[{'path':p.relative_to(root).as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()} for p in [tables/(n+'.json') for n in ['tbbuildinglevel','tbbuilding','tbheroequip','tbequipmentenhancelevel','tbitem','tbtask']]]
(out/'configuration-contract.json').write_text(json.dumps(request,ensure_ascii=False,indent=2),encoding='utf8')
print('Wrote configuration contract',[(k,len(v)) for k,v in request['sheets'].items()])
