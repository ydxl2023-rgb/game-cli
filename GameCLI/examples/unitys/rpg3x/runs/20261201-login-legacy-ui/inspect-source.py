import re,json,yaml,pathlib
p=pathlib.Path('D:/Works/rpg3x/master/v0/client/client/Assets/Resources/Widgets/UILogin.prefab')
objects={}
for tag,fid,body in re.findall(r'--- !u!(\d+) &(\d+)\n(.*?)(?=\n--- !u!|\Z)',p.read_text(),re.S):
 objects[fid]=yaml.safe_load(body)
rows=[]
for fid,o in objects.items():
 if 'GameObject' not in o:continue
 go=o['GameObject']; row={'id':fid,'name':go['m_Name'],'active':go['m_IsActive'],'components':[]}
 for ref in go['m_Component']:
  c=objects[str(ref['component']['fileID'])];kind=next(iter(c));d=c[kind]
  row['components'].append({'kind':kind,**{k:v for k,v in d.items() if k in ['m_Script','m_AnchorMin','m_AnchorMax','m_Pivot','m_AnchoredPosition','m_SizeDelta','m_Father','m_LocalScale','m_Sprite','m_Color','m_Text','m_FontData','m_Options']}})
 rows.append(row)
pathlib.Path('GameCLI/examples/unitys/rpg3x/runs/20261201-login-legacy-ui/legacy-prefab.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf8')
for r in rows:
 print(json.dumps(r,ensure_ascii=False))
