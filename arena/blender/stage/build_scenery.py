"""Blender source for four miniature decorations on the two half-fields.

blender -b --factory-startup --python-exit-code 1 --python build_scenery.py
Optional arguments after -- are an output directory and an editable .blend path.
Only the four MDA1 files are exported. No changes to the arena or its rig.
Lengths are metres. The camera looks down at 60 degrees from negative Y in
Blender (negative Z in the player), so the cabinet and pixel sign tilt upward.
"""
from math import cos, sin, pi, tau
from pathlib import Path
from struct import pack
import sys

import bpy
import bmesh
from mathutils import Vector

DEST = Path(__file__).resolve().parents[3] / 'unity/MemeDuel/Assets/Resources/Studio'
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
if args:
    DEST = Path(args[0]).resolve()
DEST.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'

# These names are shared with StudioModel.Paint across every prop and the
# stadium. Beam is a live colour controlled by StudioModel.Add's tint.
paint = dict(Night='090E22', Pearl='F8FCFF', Acid='FFE339',
             Home='54FFBD', Away='FF3978', Core='A4FFF1', Beam='54FFBD',
             Cobalt='3757FF', Arcade='5718B4', Cherry='9D174E',
             Silk='F5341C', Persimmon='FF7935', Lacquer='780E26', Brass='FFB53B',
             Jade='0EB795', Bloom='FF718E', Blush='FFCC91')
materials = {}
for label, code in paint.items():
    material = bpy.data.materials.new(label)
    material.diffuse_color = tuple((b / 255) ** 2.2 for b in bytes.fromhex(code)) + (1.,)
    materials[label] = material


class Prop:
    """Collect disjoint solids by joint, pigment and bevel before triangulating."""

    def __init__(self, name, x):
        self.name, self.x = name, x
        self.parts = {}
        self.pivots = {}
        self.joint('Body')

    def joint(self, name, xyz=(0., 0., 0.)):
        self.part = name
        self.pivots[name] = Vector(xyz)

    def loft(self, mat, levels, bevel=0):
        """Join closed, equally sampled rings. All caps are real faces."""
        key = self.part, mat, bevel
        verts, faces = self.parts.setdefault(key, ([], []))
        start, n = len(verts), len(levels[0])
        for level in levels:
            assert len(level) == n
            verts.extend(Vector(p) - self.pivots[self.part] for p in level)
        faces.append(tuple(reversed(range(start, start + n))))
        for s in range(start, len(verts) - n, n):
            for i in range(n):
                a, b = s + i, s + (i + 1) % n
                faces.append((a, b, b+n, a+n))
        faces.append(tuple(range(len(verts) - n, len(verts))))

    def stamp(self, mat, center, path, depth, bevel=0, tilt=0):
        # tilt rotates the extruded face about X, towards the viewer.
        def point(x, y, z):
            return (x+center[0], center[1]+y*cos(tilt)-z*sin(tilt),
                    center[2]+y*sin(tilt)+z*cos(tilt))
        self.loft(mat, [[point(x, y, z) for x, y in path]
                        for z in (-depth/2, depth/2)], bevel)

    def box(self, mat, center, w, d, h, bevel=0, tilt=0):
        u, v = w*.5, d*.5
        self.stamp(mat, center, [(-u,-v), (u,-v), (u,v), (-u,v)], h, bevel, tilt)

    def revolve(self, mat, profile, n=12, xy=(0., 0.), angle=0, bevel=0):
        points = [(cos(i*tau/n+angle), sin(i*tau/n+angle)) for i in range(n)]
        self.loft(mat, [[(xy[0]+x*r, xy[1]+y*r, z) for x,y in points]
                        for z,r in profile], bevel)

    def export(self):
        # As in build_stage.py, split hard normals and keep one draw per
        # finish per joint. Reflection across Y=Z requires reversing winding.
        meshes = {}
        for (part, mat, bevel), (verts, faces) in self.parts.items():
            bm = bmesh.new()
            v = [bm.verts.new(p) for p in verts]
            for poly in faces:
                bm.faces.new([v[i] for i in poly])
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
            bm.normal_update()
            if bevel:
                edges = [e for e in bm.edges if e.calc_face_angle(0) > .35]
                bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=1,
                                profile=.5, affect='EDGES', clamp_overlap=True)
            if (part, mat) not in meshes:
                meshes[part, mat] = bmesh.new()
            target = meshes[part, mat]
            transfer = bpy.data.meshes.new('component')
            bm.to_mesh(transfer)
            target.from_mesh(transfer)
            bpy.data.meshes.remove(transfer)
            bm.free()
        coll = bpy.data.collections.new(self.name)
        scene.collection.children.link(coll)
        joints = {}
        binary = bytearray(b'MDA1' + pack('<I', len(meshes)))
        triangles = 0
        bounds = []
        for (part, mat), bm in meshes.items():
            pivot = self.pivots[part]
            if part not in joints:
                root = bpy.data.objects.new(self.name+' '+part, None)
                coll.objects.link(root)
                root.location = pivot + Vector((self.x,0,0))
                root.empty_display_size = .04
                joints[part] = root
            bmesh.ops.triangulate(bm, faces=bm.faces[:])
            bm.normal_update()
            assert all(e.is_manifold for e in bm.edges)
            geo = bpy.data.meshes.new(self.name+' '+part+' '+mat)
            bm.to_mesh(geo)
            bm.free()
            geo.update()
            geo.materials.append(materials[mat])
            child = bpy.data.objects.new(geo.name, geo)
            child.parent = joints[part]
            coll.objects.link(child)
            geo.calc_loop_triangles()
            points, indices = {}, []
            for tri in geo.loop_triangles:
                assert tri.area > 1e-11, geo.name
                nx, ny, nz = tri.normal
                for vi in reversed(tri.vertices):
                    p = geo.vertices[vi].co
                    bounds.append(p+pivot)
                    key = p.x, p.z, p.y, nx, nz, ny
                    indices.append(points.setdefault(key, len(points)))
            for token in (part, mat):
                assert token.isascii() and len(token) < 128
                binary.extend(bytes([len(token)]) + token.encode('ascii'))
            binary.extend(bytes.fromhex(paint[mat]))
            binary.extend(pack('<3fII', pivot.x, pivot.z, pivot.y, len(points), len(indices)))
            for p in points:
                binary.extend(pack('<6f', *p))
            binary.extend(pack('<%dI' % len(indices), *indices))
            triangles += len(indices)//3
        low, high = [Vector(tuple(fn(values) for values in zip(*bounds))) for fn in (min,max)]
        size = high-low
        assert -.0001 <= low.z <= .0001 and size.x <= .65 and size.z <= .84 and size.y <= .6
        (DEST/(self.name+'.bytes')).write_bytes(binary)
        print(f'{self.name} {size.x:.3f}w x {size.z:.3f}h x {size.y:.3f}d '
              f'{len(meshes)} sections, {triangles} triangles, {len(binary)} bytes')


def arcade():
    m = Prop('ArcadeCabinet', -1.18)
    side = [(-.215,.025),(.245,.025),(.245,.783),(.213,.822),
            (.036,.822),(.024,.738),(.063,.694),(-.178,.382),
            (-.288,.342),(-.288,.235),(-.215,.175)]
    m.loft('Arcade', [[(x,y,z) for y,z in side] for x in (-.299,.299)], .012)
    for s in (-1,1):
        m.loft('Cobalt', [[(s*x,y,z) for y,z in side] for x in (.297,.320)], .007)
    m.box('Night', (0,.01,.029), .588,.45,.058,.012)
    m.box('Night', (0,-.220,.137), .456,.022,.147,.011)
    m.box('Acid', (0,-.238,.132), .12,.02,.073,.005)
    m.box('Night', (0,-.250,.133), .078,.010,.025)
    # A tilted pixel face remains legible from the actual overhead duel camera.
    tilt = .884
    def screen(mat, x, y, z, width, height, depth=.012, bevel=.002):
        center = (x, -.061+y*cos(tilt)-z*sin(tilt), .541+y*sin(tilt)+z*cos(tilt))
        m.box(mat, center, width, height, depth, bevel, tilt)
    screen('Beam', 0,0,.0,.558,.447,.036,.012)
    screen('Night',0,0,.022,.517,.407,.027,.012)
    for x in (-.101,.101):
        screen('Home',x,.055,.042,.057,.091)
    screen('Home',0,-.088,.042,.162,.04)
    for x in (-.098,.098):
        screen('Home',x,-.062,.042,.037,.048)
    for x in (-.176,.176):
        screen('Away',x,-.022,.042,.048,.028)
    m.box('Night',(0,.117,.793),.568,.193,.068,.018)
    for x in (-.162,0,.162):
        m.box('Away' if x else 'Acid',(x,.104,.828),.105,.082,.012,.004)
    m.box('Night',(0,-.219,.335),.558,.15,.045,.011)
    m.box('Away',(0,-.282,.286),.524,.023,.061,.008)
    for x, color in ((.079,'Acid'),(.189,'Away')):
        m.revolve(color,[(.348,.046),(.38,.046),(.39,.038)],10,(x,-.229))
    m.joint('Stick',(-.173,-.223,.355))
    m.revolve('Core',[(.349,.024),(.44,.017)],8,(-.173,-.223))
    m.revolve('Away',[(.416,.034),(.447,.056),(.486,.04),(.495,.019)],10,(-.173,-.223))
    m.export()


def heart():
    m = Prop('PixelHeart', -.38)
    for mat,z,w,d,h in [('Night',.032,.381,.266,.064), ('Beam',.067,.349,.235,.028),
                        ('Arcade',.094,.367,.248,.04), ('Night',.116,.237,.141,.017)]:
        m.box(mat,(0,0,z),w,d,h,.006)
    m.revolve('Core',[(.121,.046),(.15,.06)],10)
    m.joint('Icon',(0,0,.279))
    # A single solid stepped silhouette with an inset face and two glints.
    shape = [(0,-4.5),(1,-4.5),(1,-3.5),(2,-3.5),(2,-2.5),(3,-2.5),
             (3,-1.5),(4,-1.5),(4,-.5),(5,-.5),(5,2.5),(4,2.5),
             (4,3.5),(1,3.5),(1,2.5),(0,2.5)]
    shape += [(-x,y) for x,y in reversed(shape[1:-1])]
    tilt = .777
    for mat,r,z,d in [('Cherry',.0384,0,.064), ('Away',.033,.036,.028)]:
        m.stamp(mat,(0,-z*sin(tilt),.279+z*cos(tilt)),[(x*r,y*r) for x,y in shape],d,.002,tilt)
    for x,y in ((-.093,.056),(-.126,.023)):
        m.box('Pearl',(x,y*cos(tilt)-.054*sin(tilt),.279+y*sin(tilt)+.054*cos(tilt)),
              .034,.034,.012,0,tilt)
    m.export()


def lantern():
    m = Prop('SilkLantern', .38)
    # A brass foot, flared silk, lacquered top and the six ribs of a silk lamp.
    m.revolve('Lacquer',[(0,.191),(.045,.222),(.091,.182)],12)
    m.revolve('Brass',[(.056,.212),(.084,.203),(.126,.139)],12)
    m.revolve('Acid',[(.113,.135),(.151,.156)],12)
    body = [(.135,.153),(.177,.211),(.246,.256),(.33,.274),
            (.444,.274),(.53,.253),(.597,.204),(.63,.143)]
    m.revolve('Silk',body,18)
    for i in range(6):
        a = i*tau/6
        def p(z,r,delta=0):
            return r*cos(a+delta), r*sin(a+delta), z
        rib = [[p(z,r+dr,d) for dr,d in ((-.012,-.038),(.008,-.038),(.008,.038),(-.012,.038))]
               for z,r in body]
        m.loft('Brass',rib)
    for z,r in ((.202,.23),(.29,.268),(.486,.265),(.567,.23)):
        m.revolve('Persimmon',[(z-.005,r-.004),(z,r+.006),(z+.005,r-.004)],18)
    m.revolve('Brass',[(.609,.17),(.634,.206),(.655,.176)],12)
    m.revolve('Lacquer',[(.64,.181),(.658,.247),(.696,.171),(.718,.085)],12)
    m.revolve('Acid',[(.656,.252),(.671,.239)],12)
    m.revolve('Brass',[(.697,.165),(.718,.145),(.733,.083)],12)
    m.revolve('Silk',[(.727,.087),(.744,.087),(.77,.055)],12)
    m.revolve('Acid',[(.757,.042),(.795,.047),(.826,.014)],8)
    # Luminous eight-point cut-paper star on the upper front of the silk.
    gold = [((.097 if k%2 == 0 else .044)*cos(k*tau/16),
             (.104 if k%2 == 0 else .044)*sin(k*tau/16)) for k in range(16)]
    m.stamp('Acid',(0,-.264,.508),gold,.027,.002,1.154)
    m.stamp('Lacquer',(0,-.28,.513),[(0,.04),(.035,0),(0,-.04),(-.035,0)],.014,0,1.154)
    m.joint('Tassel',(0,-.24,.199))
    m.revolve('Brass',[(.107,.016),(.189,.013),(.211,.025)],8,(0,-.239))
    m.revolve('Acid',[(.082,.017),(.109,.031),(.132,.018)],8,(0,-.239))
    m.revolve('Silk',[(.01,.048),(.067,.031),(.092,.012)],9,(0,-.239))
    m.export()


def lotus():
    m = Prop('LotusLight',1.18)
    m.revolve('Jade',[(0,.111),(.029,.167),(.05,.132)],14)
    m.revolve('Brass',[(.027,.151),(.047,.162),(.066,.122)],14)
    for row in range(2):
        # Give each petal a concave center and a curled tip, sharing the same
        # axis but alternating the two whorls so light reaches the inner cup.
        for i in range(8):
            a = (i+.5*row)*tau/8
            levels = []
            profile = [(.036,.052,.015),(.106,.073,.053),(.157,.118,.046),(.197,.143,.004)]
            if row:
                profile = [(.033,.051,.01),(.085,.115,.045),(.107,.156,.036),(.132,.201,.003)]
            for r,z,width in profile:
                loop = []
                for t,h in ((-1,0),(0,-.016),(1,0),(1,.009),(0,.006),(-1,.009)):
                    loop.append((r*cos(a)-t*width*sin(a),r*sin(a)+t*width*cos(a),z+h))
                levels.append(loop)
            m.loft('Blush' if row else 'Bloom',levels)
    m.revolve('Brass',[(.093,.054),(.13,.083),(.155,.081)],16)
    m.revolve('Acid',[(.151,.078),(.161,.081),(.174,.064)],16)
    m.joint('Fire',(0,0,.163))
    levels = []
    for z,r,x in ((.16,.036,0),(.209,.058,0),(.253,.036,.01),(.32,.004,-.008)):
        levels.append([(x+r*cos(i*tau/9),.87*r*sin(i*tau/9),z) for i in range(9)])
    m.loft('Acid',levels)
    m.revolve('Pearl',[(.166,.019),(.199,.029),(.251,.004)],8,(0,-.032))
    m.export()


arcade()
heart()
lantern()
lotus()
if len(args) > 1:
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(args[1]).resolve()))
