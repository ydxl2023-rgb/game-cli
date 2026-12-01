import bpy,json,math
from pathlib import Path
OUT=Path(__file__).resolve().parent
d=json.loads((OUT/'original-nav-triangulation.json').read_text(encoding='utf8'))
report=json.loads((OUT/'exact-model-report.json').read_text(encoding='utf8'))
s=bpy.data.scenes['Miniwow_ExactSource'];a=bpy.data.scenes['Miniwow_NavigationAudit']
def mat(name,color):
    m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();e=nt.nodes.new('ShaderNodeEmission');e.inputs[0].default_value=(*color,1);out=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(e.outputs[0],out.inputs[0]);return m
grey=mat('Audit_Unreachable',(.08,.10,.13));white=mat('Audit_Labels',(.9,.94,1));green=mat('Audit_Reachable',(.06,.56,.44))
nav=bpy.data.objects['Original_Navigation_UNMODIFIED'];nav.data.materials.clear();nav.data.materials.append(green);nav.data.materials.append(grey)
assert len(nav.data.vertices)==len(d['vertices'])
for v,n in zip(nav.data.vertices,d['vertices']):assert max(abs(v.co[0]-n['x']),abs(v.co[1]-n['z']),abs(v.co[2]-(n['y']-35)))<.0001
for face,reachable in zip(nav.data.polygons,d['reachableFromOriginalSpawn']):face.material_index=0 if reachable else 1
labels=bpy.data.collections.new('Audit_Legend_and_SourceIds');a.collection.children.link(labels)
def text(name,body,position,size=1):
    f=bpy.data.curves.new(name,'FONT');f.body=body;f.size=size;o=bpy.data.objects.new(name,f);labels.objects.link(o);o.location=position;f.materials.append(white)
text('Legend','ORIGINAL NAVIGATION / X-Z\nGREEN: reachable from original spawn\nDARK: other original nav surfaces\nBLUE: rendered building projection\nAMBER / RED: trigger / non-trigger box\nCollider outlines are NOT assumed wall lines.',(-59,48,16),1.1)
for b in report['buildingRenderBounds']:
    lo=b['renderMinBlender'];hi=b['renderMaxBlender'];text('Building_'+str(b['buildingId']),str(b['buildingId'])+' '+b['name'],(lo[0],hi[1]+.6,16),.85)
spawn=d['originalSpawnOnNavigation'];text('OriginalSpawn','SPAWN',(spawn['x']+.5,spawn['z']+.5,16),1)
curve=bpy.data.curves.new('SpawnMarker','CURVE');curve.dimensions='3D';curve.bevel_depth=.08;sp=curve.splines.new('POLY');sp.points.add(31)
for i,p in enumerate(sp.points):p.co=(spawn['x']+.45*math.cos(i*math.tau/32),spawn['z']+.45*math.sin(i*math.tau/32),15,1)
sp.use_cyclic_u=True;o=bpy.data.objects.new('SpawnMarker',curve);labels.objects.link(o);curve.materials.append(white)
report['nativeReachableTriangleCentroids']=sum(d['reachableFromOriginalSpawn']);report['nativeOtherTriangleCentroids']=len(d['reachableFromOriginalSpawn'])-sum(d['reachableFromOriginalSpawn']);report['originalSpawnOnNavigation']=spawn
report['reachabilityMethod']='Unity NavMesh.CalculatePath to each original triangle centroid; original agent type; PathComplete; original asset registered alone and removed in finally.'
report['note']='Original 2.5D geometry preserved. Blue = render hull, amber = trigger box, red = non-trigger box (not necessarily a navigation obstacle), green = native centroid reachable from original spawn.'
(OUT/'exact-model-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
bpy.context.window.scene=a;a.render.filepath=str(OUT/'miniwow-original-navigation-audit.png');bpy.ops.render.render(write_still=True)
bpy.context.window.scene=s
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-exact-source-navigation.blend'))
print('Reachable triangle centroids',report['nativeReachableTriangleCentroids'],'other',report['nativeOtherTriangleCentroids'])
