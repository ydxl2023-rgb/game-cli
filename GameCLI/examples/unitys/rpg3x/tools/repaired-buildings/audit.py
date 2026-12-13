import ast, json, math, random
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT.parent / 'miniwow/tools/blender-main-scene'
OUT = ROOT / 'runs/20261210-repaired-buildings'
OUT.mkdir(parents=True, exist_ok=True)
code = (SOURCE / 'build_locked_volumes.py').read_text(encoding='utf8')
defs = [n for n in ast.parse(code).body if isinstance(n, (ast.ClassDef, ast.FunctionDef)) and n.name != 'material']
W,T,C,B,BL,S,SL,CAN,DARK,IRON,GOLD,PINE,LEAF,OCHRE,PURPLE,WATER,FIRE,FEATHER = range(18)
exec(compile(ast.Module(body=defs, type_ignores=[]), 'source-defs', 'exec'))
bpy.ops.wm.open_mainfile(filepath=str(SOURCE / 'miniwow-solid-navigation.blend'))
records = []
for o in bpy.data.scenes['Miniwow_LockedVolumes'].objects:
    if o.type != 'MESH' or not any(o.name.lower().startswith(k+'__') for k in ['inn','tent','pavilion']):
        continue
    kind = o.name.split('__')[0].lower()
    g = Geometry()
    globals()[kind](g)
    raw = np.array(g.v)
    world = np.array([tuple(o.matrix_world @ v.co) for v in o.data.vertices])
    fit = None
    error = None
    if len(raw) == len(world):
        fit = np.linalg.lstsq(np.column_stack([raw, np.ones(len(raw))]), world, rcond=None)[0]
        error = float(np.abs(np.column_stack([raw, np.ones(len(raw))]) @ fit - world).max())
    records.append(dict(name=o.name, node=o.get('sourceNodeId'), properties=dict(o.items()), vertices=len(world), rawVertices=len(raw), fit=fit.tolist() if fit is not None else None, error=error, pivot=list(o.matrix_world.translation), min=world.min(0).tolist(), max=world.max(0).tolist(), materials=[dict(name=m.name,color=list(m.diffuse_color)) for m in o.data.materials]))
(OUT / 'source-audit.json').write_text(json.dumps(records, indent=2), encoding='utf8')
print(json.dumps(records, indent=2))
