"""Original-art-inspired volumetric reconstruction, separate from the blockout.
Run in Blender; references: main-scene atlas textures and Building_sdc anchors.
"""
from pathlib import Path
import bpy, math, random, json
from mathutils import Vector
OUT=Path(__file__).resolve().parent
source_template=(OUT/'build_scene.py').read_text(encoding='utf8')
source_template=source_template.replace("PREFIX = 'Ranch_MiniwowMain'", "PREFIX = 'Miniwow_OriginalStyle'")
source_template=source_template.replace("'Miniwow_LowPoly'", "'Miniwow_OriginalStyle'")
exec(source_template.split('# Compact terrain slab')[0])
random.seed(81)
root['style']='Original Miniwow hand-painted fantasy; volumetric interpretation'
root['state']='Buildings interpreted in restored state, not initial ruins'

def recolor(m,c):
    m.diffuse_color=(*c,1)
    next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(*c,1)
recolor(grass,(.22,.255,.095));recolor(dirt,(.24,.13,.065));recolor(roadmat,(.47,.29,.105))
recolor(stone,(.34,.31,.34));recolor(wall,(.63,.42,.19));recolor(blue,(.055,.19,.44))
roofmats=[mat('SlateBlue_'+str(i),(.045+i*.018,.13+i*.033,.29+i*.055)) for i in range(5)]
stones=[mat('Masonry_'+str(i),(.27+i*.027,.255+i*.025,.28+i*.028)) for i in range(5)]
leaves=[mat('Forest_'+str(i),c) for i,c in enumerate([(.075,.16,.13),(.10,.21,.17),(.19,.25,.12),(.25,.27,.11),(.14,.18,.22),(.18,.14,.24)])]
metal=mat('ForgedIron',(.095,.105,.12));glass=mat('AmberWindow',(.96,.48,.07));canvas=mat('AgedCanvas',(.65,.49,.28))

# Broad subtle tonal variation replaces flat color without photographic textures.
for m,scale,strength in [(grass,.9,.25),(roadmat,1.6,.2),(wood,3,.15),(wall,2,.16)]:
    nt=m.node_tree;bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');c=tuple(bs.inputs['Base Color'].default_value)
    noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=scale;noise.inputs['Detail'].default_value=2
    ramp=nt.nodes.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].color=tuple(x*(1-strength) for x in c[:3])+(1,);ramp.color_ramp.elements[1].color=tuple(min(1,x*(1+strength)) for x in c[:3])+(1,)
    nt.links.new(noise.outputs['Fac'],ramp.inputs[0]);nt.links.new(ramp.outputs[0],bs.inputs['Base Color'])

def cube(name,pos,size,material,group='Facilities',bevel=.045):
    # Data API avoids a dependency-graph rebuild for each individual brick/tile.
    a,b,c=(v/2 for v in size)
    vertices=[(-a,-b,-c),(a,-b,-c),(a,b,-c),(-a,b,-c),(-a,-b,c),(a,-b,c),(a,b,c),(-a,b,c)]
    o=mesh(name,vertices,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],material,group)
    o.location=pos
    if bevel:
        m=o.modifiers.new('SoftCorners','BEVEL');m.width=bevel;m.segments=1
    return o

def roof(name,x,y,z,w,d,h,material=blue,group='Facilities'):
    # Swept silhouette: steep ridge, sagging middle, kicked-up eaves.
    rows=max(4,round(w/.85));cols=max(4,round(d/.65))
    def height(t):return z+h*(1-t)**1.6+.18*t**5
    for side in [-1,1]:
        for i in range(rows):
            t0=i/rows;t1=min(1,(i+1.13)/rows);xa=x+side*w*.5*t0;xb=x+side*w*.5*t1
            for j in range(cols):
                ya=y-d/2+j*d/cols;yb=ya+d/cols-.025
                jitter=random.uniform(-.025,.025)
                vs=[(xa,ya,height(t0)+jitter),(xb,ya,height(t1)+jitter),(xb,yb,height(t1)+jitter),(xa,yb,height(t0)+jitter)]
                vs += [(a,b,c-.12) for a,b,c in vs]
                o=mesh(name+'_Shingle',vs,[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],random.choice(roofmats) if material==blue else material,group)
                be=o.modifiers.new('TileEdge','BEVEL');be.width=.035;be.segments=1
        for yy in [y-d/2-.04,y+d/2+.04]:
            for i in range(5):
                t0=i/5;t1=(i+1)/5
                beam(name+'_Bargeboard',(x+side*w*.5*t0,yy,height(t0)-.1),(x+side*w*.5*t1,yy,height(t1)-.1),.23,trim,group)
    for j in range(cols):cube(name+'_RidgeCap',(x,y-d/2+(j+.5)*d/cols,z+h+.10),(.34,d/cols-.025,.22),random.choice(roofmats),group,.07)

def barrel(x,y,z=0,s=1,group='Facilities'):
    sides=12;vs=[]
    for zz,rr in [(0,.38),(.15,.44),(.65,.50),(1.15,.44),(1.3,.38)]:
        vs.extend((x+s*rr*math.cos(i*math.tau/sides),y+s*rr*math.sin(i*math.tau/sides),z+s*zz) for i in range(sides))
    fs=[]
    for row in range(4):
        for i in range(sides):fs.append((row*sides+i,row*sides+(i+1)%sides,(row+1)*sides+(i+1)%sides,(row+1)*sides+i))
    fs.extend([tuple(reversed(range(sides))),tuple(range(4*sides,5*sides))]);mesh('Barrel_Staves',vs,fs,trim,group)
    for zz in [.22,1.07]:
        bpy.ops.mesh.primitive_torus_add(major_segments=12,minor_segments=4,location=(x,y,z+zz*s),major_radius=.455*s,minor_radius=.045*s)
        finish(bpy.context.object,'Barrel_IronHoop',metal,group)

def crate(x,y,z=0,s=1):
    cube('Crate',(x,y,z+s*.5),(s,s,s),wood)
    for xx in [-.38,.38]:cube('Crate_Strapping',(x+xx*s,y-s*.52,z+s*.5),(.13*s,.10,s),trim)
    beam('Crate_Diagonal',(x-s*.43,y-s*.56,z+.1),(x+s*.43,y-s*.56,z+s*.9),.13,trim,'Facilities')

def lantern(x,y,z):
    cube('Lantern_Glass',(x,y,z),(.32,.32,.48),glass)
    cone('Lantern_Cap',(x,y,z+.32),.31,.12,.23,metal,verts=4)
    cube('Lantern_Base',(x,y,z-.29),(.43,.43,.1),metal)
    beam('Lantern_Hook',(x,y,z+.42),(x,y,z+.75),.07,metal,'Facilities')

def window(name,x,y,z,w=1,h=1.3):
    cube(name+'_Recess',(x,y,z),(w+.2,.16,h+.2),wood)
    cube(name+'_Glass',(x,y-.1,z),(w,.06,h),glass)
    cube(name+'_Mullion',(x,y-.16,z),(.12,.12,h),wood)
    cube(name+'_Crossbar',(x,y-.16,z),(w,.12,.12),wood)
    cube(name+'_Sill',(x,y-.2,z-h/2-.1),(w+.4,.45,.16),trim)

def house(name,x,y,w,d,h,roofmat=blue):
    if 'Hospital' in name:
        # Source hospital's recognizable canvas shelter and timber veranda.
        cube(name+'_Deck',(x,y,.25),(w+1,d+1,.5),wood)
        for i in range(11):cube('Hospital_Plank',(x-w/2+i*w/10,y,.54),(.38,d+.8,.12),trim)
        roof(name+'_Canvas',x,y,1,w+1,d+1,3,canvas)
        for xx in [-w/2,w/2]:cube('Hospital_Support',(x+xx,y-d/2,1.6),(.26,.26,2.3),wood)
        mesh('Hospital_CanvasBack',[(x-w/2,y+d/2,.5),(x+w/2,y+d/2,.5),(x,y+d/2,4)],[(0,1,2)],canvas)
        cube('Hospital_DarkDoor',(x,y-d/2,1.5),(1.2,.1,2),dark)
        cube('Hospital_RedBanner',(x+1.5,y-d/2-.2,2),(.9,.1,1.25),wall)
        for sz in [(.2,.12,.7),(.65,.14,.2)]:cube('Hospital_Cross',(x+1.5,y-d/2-.27,2),sz,red)
        barrel(x-w/2-.6,y);crate(x+w/2+.6,y)
        return (x,y)
    if 'Auction' in name:
        # Original auction has an open blue-and-gold pavilion silhouette.
        cube('Auction_StonePodium',(x,y,.3),(w+.8,d+.8,.6),stone)
        for xx in [-w*.42,w*.42]:
            for yy in [-d*.4,d*.4]:
                cube('Auction_PierFoot',(x+xx,y+yy,.8),(.8,.8,.6),stone)
                cube('Auction_TimberColumn',(x+xx,y+yy,2),(.38,.38,2.8),wood)
                for sz,zz in [((.65,.65,.25),3.1),((.8,.8,.2),3.4)]:cube('Auction_Capital',(x+xx,y+yy,zz),sz,trim)
        for k in range(4):
            radius=(w*.7)*(1-k/4);cone('Auction_Canopy',(x,y,3.55+k*.48),radius,radius*.73,.65,blue,verts=4).rotation_euler.z=math.pi/4
        cone('Auction_Finial',(x,y,5.7),.28,0,.8,gold,verts=8)
        for xx in [-w*.42,w*.42]:cube('Auction_GoldValance',(x+xx,y-d*.43,3.1),(.55,.14,.9),gold)
        for i in range(5):cube('Auction_CounterPlank',(x-2+i,y-d*.48,1.15),(.94,1.1,.8),trim)
        crate(x+w*.6,y);barrel(x-w*.6,y)
        return(x,y)
    h=h*1.15
    if 'Inn' in name:h+=.8
    cube(name+'_Plinth',(x,y,.3),(w+.6,d+.6,.6),stone)
    cube(name+'_Plaster',(x,y,h/2+.5),(w,d,h),wall)
    for zz in [.7,h*.55,h+.35]:cube(name+'_HorizontalBeam',(x,y-d/2-.06,zz),(w+.25,.25,.24),wood)
    for xx in [-w/2,0,w/2]:cube(name+'_Upright',(x+xx,y-d/2-.10,h/2+.5),(.3,.3,h),wood)
    for xx in [-w/2,w/2]:
        cube(name+'_SideBeam',(x+xx,y,h*.6),(.26,d,.22),wood)
        for yy in [-d/2,d/2]:cube(name+'_CornerPost',(x+xx,y+yy,h/2+.5),(.38,.38,h+.4),wood)
    for side in [-1,1]:
        beam(name+'_Diagonal',(x+side*.3,y-d/2-.18,h*.56),(x+side*(w/2-.2),y-d/2-.18,h-.1),.2,trim,'Facilities')
    roof(name+'_CurvedRoof',x,y,h+.45,w+1.25,d+1.25,2.6)
    mesh(name+'_Gable',[(x-w/2,y-d/2,h+.4),(x+w/2,y-d/2,h+.4),(x,y-d/2,h+2.8)],[(0,1,2)],wall)
    beam(name+'_KingPost',(x,y-d/2-.15,h+.4),(x,y-d/2-.15,h+2.7),.28,wood,'Facilities')
    window(name,x,y-d/2-.15,h+1.2,.8,.8)
    for xx in [-w*.29,w*.29]:window(name,x+xx,y-d/2-.15,2.4,.9,1.1)
    cube(name+'_Door',(x,y-d/2-.2,1.6),(1.3,.25,2.3),wood)
    for i in range(5):cube(name+'_DoorBoard',(x-.52+i*.26,y-d/2-.35,1.6),(.23,.10,2.1),trim)
    for zz in [1,2.1]:cube(name+'_DoorStrap',(x,y-d/2-.43,zz),(1.15,.1,.12),metal)
    for i in range(2):cube(name+'_Step',(x,y-d/2-.6-i*.4,.4-i*.13),(1.8,.65,.25),stone)
    lantern(x+w*.42,y-d/2-.45,3.2)
    barrel(x-w/2-.55,y-d*.25,s=.85);crate(x+w/2+.5,y+.5,s=.9)
    if 'Inn' in name:
        roof('Inn_Dormer',x+1.1,y-.8,h+1.25,2,1.9,1.3)
        window('Inn_Dormer',x+1.1,y-1.8,h+1.7,.8,.8)
        cube('Inn_Chimney',(x-1.4,y+1,h+1.7),(.9,1,3.7),stone)
        cube('Inn_ChimneyCap',(x-1.4,y+1,h+3.6),(1.2,1.3,.25),trim)
        beam('Inn_SignBracket',(x+w/2,y-1,3.9),(x+w/2+1.8,y-1,3.9),.18,wood,'Facilities')
        cube('Inn_HangingSign',(x+w/2+1.1,y-1,3),(1.5,.25,1.1),trim,'Facilities',.14)
        # Raised mug emblem, readable without small text.
        cube('Inn_Mug',(x+w/2+1.1,y-1.18,3),(.48,.12,.58),gold)
        barrel(x-2.7,y-2.5);barrel(x-3.5,y-1.6)
    if 'Tailor' in name or 'Alchemy' in name:
        aw=blue if 'Tailor' in name else canvas
        for i in range(5):
            o=cube(name+'_Awning',(x-w/2+(i+.5)*w/5,y-d/2-.85,3.2),(w/5-.02,1.8,.12),aw if i%2==0 else gold);o.rotation_euler.x=.16
        for xx in [-w/2,w/2]:cube(name+'_AwningPost',(x+xx,y-d/2-1.6,1.6),(.16,.16,3.2),wood)
        cube(name+'_DisplayTable',(x,y-d/2-1,1.1),(w-.5,.75,.28),trim)
        for i in range(5):
            if 'Alchemy' in name:
                cone('Alchemy_Flask',(x-1.2+i*.6,y-d/2-1,1.5),.19,.13,.55,[glass,blue,leaf][i%3],verts=12)
                cone('Alchemy_Stopper',(x-1.2+i*.6,y-d/2-1,1.83),.08,.08,.16,wood,verts=8)
            else: cube('Tailor_FoldedFabric',(x-1.2+i*.6,y-d/2-1,1.4),(.5,.6,.25),[blue,canvas,red][i%3])
    return(x,y)

# Retain the measured layout, now with source-specific architecture.
body=source_template.split('# Compact terrain slab')[1].split('\n',1)[1].split('# Camera and neutral studio lighting')[0]
exec(body)

def remove_named(fragment):
    for o in list(scene.objects):
        if fragment in o.name:bpy.data.objects.remove(o,do_unlink=True)

# Replace coarse gate towers with coursed masonry and layered tile roofs.
for frag in ['Gate_Tower','Gate_TimberCrown','Gate_PyramidRoof','Gate_ArchStone','Tree_Crown','Pine_Crown','Tree_Trunk','Boundary_Rock','Hospital_Emblem','Auction_Counter','WestBridge_Deck']:
    remove_named(frag)
for yy in [0,10]:
    cube('Gate_Core',(-42,yy,3),(3.4,3.4,6),stone,'Gate_Bridge')
    for row in range(9):
        for side in range(4):
            for j in range(3):
                a=-1.8+(j+.5)*1.2;z=.36+row*.66
                pos=(-42+a,yy+1.76,z) if side==0 else (-42+a,yy-1.76,z) if side==1 else (-43.76,yy+a,z) if side==2 else (-40.24,yy+a,z)
                size=(1.16,.22,.61) if side<2 else (.22,1.16,.61)
                cube('Gate_DressedStone',pos,size,random.choice(stones),'Gate_Bridge',.06)
    cube('Gate_Cornice',(-42,yy,6),(4.15,4.15,.4),trim,'Gate_Bridge')
    cube('Gate_WatchHouse',(-42,yy,6.8),(3.85,3.85,1.4),wood,'Gate_Bridge')
    for side in [-1,1]:
        for offset in [-1.3,0,1.3]:
            cube('Gate_TimberStud',(-42+offset,yy+side*1.96,6.8),(.18,.18,1.35),trim,'Gate_Bridge')
        cube('Gate_Window',(-42,yy+side*1.99,6.8),(.65,.08,.8),dark,'Gate_Bridge')
    for layer in range(6):
        radius=3.25-layer*.4;zz=7.65+layer*.36
        cone('Gate_RoofTier',(-42,yy,zz),radius,radius*.76,.52,roofmats[layer%5],'Gate_Bridge',4).rotation_euler.z=math.pi/4
        for side in range(4):
            half=radius/math.sqrt(2);count=max(2,int(half*3))
            for j in range(count):
                a=-half+(j+.5)*2*half/count
                pos=(-42+a,yy-half,zz-.15) if side==0 else (-42+a,yy+half,zz-.15) if side==1 else (-42-half,yy+a,zz-.15) if side==2 else (-42+half,yy+a,zz-.15)
                sz=(2*half/count-.025,.18,.22) if side<2 else (.18,2*half/count-.025,.22)
                cube('Gate_ShingleLip',pos,sz,random.choice(roofmats),'Gate_Bridge',.025)
for i in range(11):
    a=math.pi*i/11;b=math.pi*(i+1)/11-.012
    vs=[(xx,5+r*math.cos(t),4.2+r*.65*math.sin(t)) for xx in [-42.6,-41.4] for r,t in [(3,a),(4,a),(4,b),(3,b)]]
    mesh('Gate_ArchVoussoir',vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],random.choice(stones),'Gate_Bridge')
for i in range(20):
    xx=-59+(i+.5)*.5;zz=.3+.5*math.sin(math.pi*i/19)
    cube('Bridge_IndividualPlank',(xx,4,zz),(.47,3.45,.25),trim if i%3 else wood,'Gate_Bridge',.06)

# Forge furnace, chimney courses, bellows and outdoor workbench.
for i in range(8):
    cube('Forge_ChimneyCourse',(2.1,27.8,.5+i*.69),(1.3,1.7,.12),stones[i%5])
cube('Forge_ChimneyCrown',(2.1,27.8,6),(1.6,1.9,.4),stone)
cube('Forge_Flame',(2.1,26.83,.85),(.55,.08,.7),gold)
cube('Forge_Workbench',(-2,23.2,1),(2.6,1.1,.35),wood)
for xx in [-3,-1]:cube('Forge_BenchLeg',(xx,23.2,.5),(.22,.7,1),wood)
beam('Forge_HammerHandle',(-2.4,23,1.25),(-1.8,23.2,1.25),.09,wood,'Facilities')
cube('Forge_HammerHead',(-2.4,23,1.3),(.24,.55,.22),metal)

# Coins, masonry joints, winding spindle and rope make the well a hero landmark.
for i in range(28):
    a=random.random()*math.tau;r=random.random()**.5*.95
    cone('Well_Coin',(-17.2+r*math.cos(a),14.1+r*math.sin(a),.75+random.random()*.2),.16,.16,.07,gold,verts=12)
beam('Well_Spindle',(-19,14.1,2.8),(-15.4,14.1,2.8),.17,wood,'Facilities')
beam('Well_Rope',(-17.2,14.1,.9),(-17.2,14.1,2.8),.06,trim,'Facilities')
for i in range(12):
    a=i*math.tau/12;cube('Well_LowerStone',(-17.2+1.42*math.cos(a),14.1+1.42*math.sin(a),.5),(.4,.4,.25),stones[i%5])

# Dense, grouped canopies replace isolated geometric tree markers.
def canopy(x,y,h,pine=False):
    cone('Forest_Trunk',(x,y,h*.3),.55,.3,h*.6,wood,'Forest',9)
    if pine:
        for i in range(5):
            r=h*.38*(1-i*.15)
            o=cone('Fir_Layer',(x+.15*math.sin(i),y,h*.3+i*h*.13),r,.08,h*.45,leaves[i%2],'Forest',11)
    else:
        for i in range(7):
            a=i*math.tau/6;r=h*.22 if i<6 else 0
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(x+r*math.cos(a),y+r*math.sin(a),h*.65+(i%3)*.4))
            o=bpy.context.object;o.scale=(h*.26,h*.25,h*.27);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
            finish(o,'Forest_Canopy',leaves[(int(abs(x+y))+i//3)%len(leaves)],'Forest')
for i,(x,y) in enumerate([(-46,-10),(-40,-13),(-34,-13),(-28,-12),(-12,-12),(-5,-9),(1,-5),(7,3),(9,12),(10,22),(9,32),(6,40),(-1,45),(-9,46),(-17,47),(-25,46),(-34,43),(-41,38),(-44,31),(-46,23),(-47,16),(-48,-4)]):canopy(x,y,random.uniform(5.5,8),i%3==0)
for i in range(10):
    x=-44+i*5.3;y=47+random.uniform(-1.5,1);h=random.uniform(6,11)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(x,y,h*.35))
    o=bpy.context.object;o.scale=(4.7,3.3,h*.65);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish(o,'RockEscarpment',random.choice(stones),'Forest')

# Ground dressing concentrated at path edges, leaving clear walking space.
for i in range(100):
    x=random.uniform(-40,5);y=random.uniform(-9,42)
    if (x+17)**2+(y-15)**2<70:continue
    if any(abs(x-a)<3.2 and abs(y-b)<3.2 for a,b in [(-20,-3.6),(-28,.1),(-9,7.6),(-10,30.7),(-3.8,36),(-.7,26.8)]):continue
    for j in range(3):
        a=j*2.1;w=.12;h=random.uniform(.3,.75)
        mesh('GrassTuft',[(x-w*math.cos(a),y-w*math.sin(a),.02),(x+w*math.cos(a),y+w*math.sin(a),.02),(x+.15*math.sin(a),y+.15*math.cos(a),h)],[(0,1,2)],leaves[2],'Forest')
for i in range(16):
    a=i*math.tau/16;r=6.3
    o=cube('Plaza_Paving',(-17.2+r*math.cos(a),14.1+r*math.sin(a),.11),(1.1,.65,.13),stones[i%5],'Roads',.12);o.rotation_euler.z=a
for x,y in [(-24,11),(-12,22),(-28,32),(-8,3)]:
    cube('LampPost',(x,y,1.8),(.22,.22,3.6),wood)
    beam('LampArm',(x,y,3.5),(x+.85,y,3.5),.16,wood,'Facilities');lantern(x+.75,y,2.9)

# Presentation retains the measured isometric village composition.
tail=source_template.split('# Camera and neutral studio lighting')[1].split('\n',1)[1].split('stats=')[0]
exec(tail)
cam.location=(57,-86,84);cam.rotation_euler=(Vector((-22,16,2))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=98
scene.render.resolution_x=1800;scene.render.resolution_y=1600
light.data.energy=19000;sun.data.energy=2.3
bg.inputs[0].default_value=(.37,.43,.51,1);bg.inputs[1].default_value=.45
scene.render.filepath=str(OUT/'miniwow-original-style-preview.png')
scene['reconstruction_note']='Original art style, volumetric reconstructed buildings; restored state. Not original 3D source.'
deps=bpy.context.evaluated_depsgraph_get();tris=0
for o in scene.objects:
    if o.type=='MESH':
        e=o.evaluated_get(deps);m=e.to_mesh();tris+=sum(len(f.vertices)-2 for f in m.polygons);e.to_mesh_clear()
(OUT/'original-style-stats.json').write_text(json.dumps({'mesh_objects':sum(o.type=='MESH' for o in scene.objects),'evaluated_triangles':tris,'style':'Original Miniwow-inspired volumetric reconstruction'},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-original-style.blend'))
print('Saved original-style scene; triangles:',tris)
