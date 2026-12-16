"""Meme Duel • Blender source for the kinetic arena and companion docks.
Run Blender in background with --factory-startup --python-exit-code 1 --python build_stage.py.
The .blend stays editable. Every articulated part is named and pivoted at its actual axis.
"""
from math import atan2, cos, sin, tau, pi
from pathlib import Path
import struct
import bpy
import bmesh
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[3]
DEST = ROOT / 'unity/MemeDuel/Assets/Resources/Studio'
SOURCE = Path(__file__).resolve().parent
DEST.mkdir(exist_ok=True, parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'

# Value is sRGB, assembly shaders use the same palette in linear light.
swatches = dict(Night='090E22', Steel='303C68', Ice='738AB5', Coal='171D38',
                Rim='546694', Glass='101934', Pearl='F8FCFF', Acid='FFE339',
                Home='54FFBD', Away='FF3978', Core='A4FFF1', Beam='54FFBD',
                Slot='26385C', Cloud='D6E7FF', Cobalt='3757FF', Foil='A085FF')
materials = {}
for key, value in swatches.items():
    m = bpy.data.materials.new(key)
    m.diffuse_color = tuple((b/255)**2.2 for b in bytes.fromhex(value)) + (1.,)
    m.metallic = .42 if key in ('Rim', 'Ice', 'Coal', 'Steel') else .12
    m.roughness = .29
    materials[key] = m

current = None
collection = None
pivots = {}
buckets = {}
layout = {}
def group(name, pivot=(0., 0., 0.)):
    global current
    current = name
    pivots[name] = Vector(pivot)

def start(name, offset):
    global collection
    pivots.clear()
    buckets.clear()
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    layout[name] = Vector(offset)

def mesh(verts, faces, mat, bevel=0.0):
    acc = buckets.setdefault((current, mat, bevel), ([], []))
    n = len(acc[0])
    acc[0].extend(Vector(v) - pivots[current] for v in verts)
    acc[1].extend(tuple(n+i for i in face) for face in faces)

def slab(path, z, h, mat, bevel=.0):
    n = len(path)
    pts = [(x,y,l) for l in (z-h/2,z+h/2) for x,y in path]
    faces = [tuple(reversed(range(n))),tuple(range(n,2*n))]
    faces += [(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
    mesh(pts, faces, mat, bevel)

def plate(x, y, z, w, d, h, c, mat, bevel=.0, a=0):
    u, v = w/2, d/2
    if c:
        outline = [(-u+c,-v),(u-c,-v),(u,-v+c),(u,v-c),(u-c,v),(-u+c,v),(-u,v-c),(-u,-v+c)]
    else:
        outline = [(-u,-v),(u,-v),(u,v),(-u,v)]
    slab([(x+p*cos(a)-q*sin(a),y+p*sin(a)+q*cos(a)) for p,q in outline],z,h,mat,bevel)

def ring(r, R, z, h, mat, n=96, a=0, b=tau, bevel=0, xy=(0,0)):
    # Radial prism with independent end caps, valid for a full turn as well.
    circle = abs(b-a-tau) < .00001
    v = [(xy[0]+k*cos(a+(b-a)*i/n),xy[1]+k*sin(a+(b-a)*i/n),t)
         for i in range(n if circle else n+1)
         for k,t in ((r,z-h/2),(R,z-h/2),(R,z+h/2),(r,z+h/2))]
    f = []
    for i in range(0,n*4,4):
        j=(i+4)%len(v)
        for k in range(4):
            k1=(k+1)%4
            f.append((i+k,i+k1,j+k1,j+k))
    if not circle:
        f.extend([(0,1,2,3),tuple(reversed(range(len(v)-4,len(v))))])
    mesh(v,f,mat,bevel)

def disk(x, y, z, r, h, mat, n=48, bevel=.0):
    slab([(x+r*cos(tau*i/n), y+r*sin(tau*i/n)) for i in range(n)],z,h,mat,bevel)

def radial(a,r,z,width,depth,height,mat,chamfer=0,bevel=0):
    plate(r*cos(a),r*sin(a),z,depth,width,height,chamfer,mat,bevel,a)

def export():
    # One indexed mesh per material per moving part. Blender applies the manufacturing
    # bevels and splits normals. Keep pivots and transform axes stable across DCCs.
    asset = collection.name
    prepared = {}
    for (part, name, bevel),(v, f) in buckets.items():
        bm = bmesh.new()
        vertices = [bm.verts.new(p) for p in v]
        for poly in f:
            bm.faces.new([vertices[i] for i in poly])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        if bevel:
            bm.normal_update()
            edges = [e for e in bm.edges if e.calc_face_angle(0) > .33]
            bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=2, profile=.5,
                            affect='EDGES', clamp_overlap=True)
        bm.normal_update()
        dst = prepared.setdefault((part, name), bmesh.new())
        source = bpy.data.meshes.new('transfer')
        bm.to_mesh(source)
        dst.from_mesh(source)
        bpy.data.meshes.remove(source)
        bm.free()
    nodes = {}
    tris = 0
    raw = bytearray(b'MDA1')
    raw.extend(struct.pack('<I',len(prepared)))
    for (part, name), bm in prepared.items():
        pivot = pivots[part]
        if part not in nodes:
            obj = bpy.data.objects.new(asset+' '+part,None)
            collection.objects.link(obj)
            obj.empty_display_size = .15
            obj.location = layout[asset]+pivot
            nodes[part] = obj
        geo = bpy.data.meshes.new(part+' '+name)
        bm.to_mesh(geo)
        bm.free()
        geo.materials.append(materials[name])
        geo.update()
        child = bpy.data.objects.new(geo.name,geo)
        child.parent = nodes[part]
        collection.objects.link(child)
        geo.calc_loop_triangles()
        # Left handed Y-up. Deduplicate by face corner, so cut edges keep their highlights.
        unique, indices = {}, []
        for tri in geo.loop_triangles:
            for vi in reversed(tri.vertices):
                v = geo.vertices[vi].co
                n = tri.normal
                vertex = (v.x,v.z,v.y,n.x,n.z,n.y)
                indices.append(unique.setdefault(vertex,len(unique)))
        for label in (part, name):
            data = label.encode('ascii')
            raw.extend(bytes([len(data)]) + data)
        raw.extend(bytes.fromhex(swatches[name]))
        raw.extend(struct.pack('<3fII',pivot.x,pivot.z,pivot.y,len(unique),len(indices)))
        for vertex in unique:
            raw.extend(struct.pack('<6f',*vertex))
        raw.extend(struct.pack('<%dI'%len(indices),*indices))
        tris += len(indices)//3
    (DEST/(asset+'.bytes')).write_bytes(raw)
    print(f'MEME DUEL  {asset}: {len(prepared)} material sections, {tris:,} triangles, {len(raw):,} bytes')

# Broadcast deck. The printed playing mat rests at z=0. Its rails stay outside live slots.
start('Arena', (0,0,0))
group('Hull')
plate(0,0,-.52,18.75,10.1,.55,1.5,'Night',.09)
plate(0,0,-.38,18.55,10,.14,1.36,'Cobalt',.025)
plate(0,0,-.26,18.92,10.42,.25,1.49,'Steel',.045)
plate(0,0,-.115,18.6,10.23,.09,1.34,'Ice',.016)
plate(0,0,-.05,18.34,10.05,.09,1.27,'Night',.014)
for side in [-1,1]:
    led = 'Home' if side==-1 else 'Away'
    for s in [-1,1]:
        # Layered corner castings and individual LED slits.
        pts=[(5.94,4.81),(6.33,4.54),(7.64,4.54),(8.50,3.68),(8.50,3.08),
             (8.95,2.64),(9.34,2.64),(9.34,3.74),(7.94,5.14),(6.18,5.14)]
        slab([(s*x,side*y) for x,y in pts],.04,.19,'Rim',.026)
        pts=[(6.22,4.88),(6.53,4.66),(7.76,4.66),(8.61,3.81),(8.61,3.17),
             (8.98,2.79),(9.21,2.79),(9.21,3.69),(7.90,5.0),(6.36,5.)]
        slab([(s*x,side*y) for x,y in pts],.15,.12,'Coal',.018)
        plate(7.08*s,4.79*side,.23,1.17,.075,.04,.016,led,.008)
        plate(8.37*s,4.4*side,.23,1.31,.075,.04,.016,led,.007,-pi/4*s*side)
        plate(8.75*s,3.50*side,.23,.075,.61,.04,.016,led,.007)
        for j in range(5):
            plate(s*(8.12+j*.14),side*(4.83-j*.14),.226,.09,.205,.04,.012,
                  'Acid' if j<2 else 'Steel',.008,-pi/4*s*side)
        for u,v in [(6.48,4.88),(7.75,4.86),(8.97,3.64),(8.97,3.1)]:
            disk(s*u,side*v,.225,.078,.045,'Night',12)
            disk(s*u,side*v,.254,.056,.018,'Ice',6)
            disk(s*u,side*v,.264,.027,.006,'Coal',6)
        # Recessed faders and panel sections.
        plate(s*3.57,side*4.93,.034,5.42,.41,.12,.14,'Coal',.022)
        plate(s*3.39,side*4.85,.106,4.9,.034,.022,0,led,.004)
        for k in range(14):
            plate(s*(4.06+k*.135),side*5.012,.104,.061,.157,.016,.01,
                  'Rim' if k%4 else 'Ice',.003,.4*s*side)
        plate(s*9.115,side*1.38,.015,.61,2.77,.18,.22,'Coal',.035)
        for j in range(19):
            plate(s*9.15,side*(.26+j*.119),.115,.269,.052,.025,.014,
                  led if j < 3 else 'Steel',.004,.18*s*side)
        plate(s*8.946,side*1.57,.113,.034,2.06,.035,0,led,.004)
    plate(0,4.94*side,.02,1.88,.5,.17,.19,'Rim',.025)
    plate(0,4.94*side,.116,1.62,.44,.076,.17,'Coal',.012)
    for i in range(-1,2):
        plate(i*.23,4.94*side,.168,.115,.215,.04,.026,'Acid',.008,-.5)
    for edge in (-1,1):
        for j in range(4):
            plate(edge*(1.24+j*.23),side*5.02,.115,.16,.056,.02,.01,'Ice')
# Cosmetic signal lines to the two raised companion docks.
for s in (-1,1):
    for i in range(3):
        plate(6.66*s,-s*(2.86+i*.13),.023,1.02-i*.19,.054,.03,.008,['Home','Ice','Coal'][i])
export()

start('Dock',(0,7,0))
group('Base')
for r,z,h,m in [(1.15,.035,.11,'Night'),(1.06,.112,.085,'Rim'),(1.02,.158,.061,'Beam'),
                (.988,.196,.069,'Steel'),(.917,.241,.04,'Coal')]:
    disk(0,0,z,r,h,m,64,.012)
ring(.852,.88,.267,.01,'Beam',80)
ring(.742,.79,.267,.011,'Steel',80)
ring(.475,.494,.268,.012,'Rim',80)
for i in range(8):
    a=tau*i/8
    ring(1.017,1.131,.155,.11,'Steel',6,a+.063,a+.722,.012)
    ring(1.04,1.101,.217,.027,'Beam' if i%2 else 'Rim',6,a+.13,a+.65,.006)
    radial(a,1.105,.14,.058,.154,.097,'Acid',.011,.009)
group('Meter')
for i in range(56):
    a=tau*i/56
    radial(a,.695,.27,.032,.088 if i%7==0 else .054,.009,'Beam' if i%7<=2 else 'Ice',.003)
export()

start('Slot',(-7,7,0))
group('Frame')
for i in (-1,1):
    for j in (-1,1):
        path=[(.368,.897),(.52,.897),(.602,.815),(.602,.604),
              (.566,.604),(.566,.793),(.501,.858),(.368,.858)]
        slab([(i*x,j*y) for x,y in path],.021,.022,'Beam',.003)
    plate(0,.879*i,.015,.674,.014,.016,0,'Ice')
    plate(.585*i,0,.015,.014,1.114,.016,0,'Ice')
export()

# Keep an editable source, clean studio view and a neutral camera in the deliverable.
scene.world = bpy.data.worlds.new('World')
scene.world.color=(.016,.028,.056)
for area in bpy.context.screen.areas if bpy.context.screen else []:
    if area.type=='VIEW_3D':
        space=area.spaces.active
        space.overlay.show_overlays=False
        space.shading.color_type='MATERIAL'
        space.region_3d.view_distance=18.
        space.region_3d.view_location=(0.,1.45,0.)
        space.region_3d.view_rotation=Matrix.Rotation(.54,4,'X').to_quaternion()
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'Meme-Duel.blend'),compress=True)
