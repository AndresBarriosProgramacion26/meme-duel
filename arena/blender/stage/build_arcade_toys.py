"""Clickable 3D arcade toys for the global field. Blender metres, Y-up in MDA1.

blender -b --factory-startup --python-exit-code 1 --python build_arcade_toys.py
Optional arguments following -- are the export folder and editable .blend path.
Each model has its own collection. Sibling empties are independent Unity joints.
"""
from math import cos, pi, radians, sin, sqrt, tau
from pathlib import Path
from struct import pack
import sys

import bmesh
import bpy
from mathutils import Vector as V

OUTPUT = Path(__file__).resolve().parents[3] / 'unity/MemeDuel/Assets/Resources/Studio'
PIGMENTS = dict(Night='090E22', Pearl='F8FCFF', Acid='FFE339', Beam='54FFBD',
                Away='FF3978', Cobalt='3757FF', Arcade='5718B4',
                Joy='FFD12A', ToyGold='FF9C22', Giggle='340C30', Soda='28C8FF',
                Blusher='FF7948', KeyTop='7554FC', KeyEdge='A79AFF',
                KeyWall='392A85', KeyBase='211546', IceBlue='88CFFF')
X, Y, Z = (V(v) for v in ((1, 0, 0), (0, 1, 0), (0, 0, 1)))
ZERO = V((0, 0, 0))


def pigment(name):
    if name not in bpy.data.materials:
        m = bpy.data.materials.new(name)
        m.diffuse_color = tuple((c / 255) ** 2.2 for c in bytes.fromhex(PIGMENTS[name])) + (1.,)
        m.roughness = .31
    return bpy.data.materials[name]


def circle(count):
    return [(cos(i*tau/count), sin(i*tau/count)) for i in range(count)]


class Toy:
    def __init__(self, name, x):
        self.name = name
        self.offset = X*x
        self.collection = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(self.collection)
        self.joints = {}
        self.joint('Body')

    def joint(self, name, point=ZERO):
        self.origin = point
        self.active = bpy.data.objects.new(self.name+' '+name, None)
        self.active.location = self.offset + point
        self.active.empty_display_size = .045
        self.collection.objects.link(self.active)
        self.joints[name] = (self.active, point)

    def solid(self, name, points, faces, colors, smooth=False, inlay=False):
        geo = bpy.data.meshes.new(name)
        geo.from_pydata([p-self.origin for p in points], [], faces)
        for color in dict.fromkeys(colors):
            geo.materials.append(pigment(color))
        for polygon, color in zip(geo.polygons, colors, strict=True):
            polygon.material_index = geo.materials.find(color)
        bm = bmesh.new()
        bm.from_mesh(geo)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        if inlay:
            # Triangulate the sloping mouth corners before calculating normals.
            bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY')
        bm.normal_update()
        assert all(e.is_manifold for e in bm.edges) and bm.calc_volume(signed=True) > 0, name
        if smooth:
            for f in bm.faces:
                f.smooth = True
            for e in bm.edges:
                e.smooth = e.calc_face_angle() < radians(21 if inlay else 40)
        bm.to_mesh(geo)
        bm.free()
        geo.update()
        obj = bpy.data.objects.new(name, geo)
        obj.parent = self.active
        self.collection.objects.link(obj)

    def loft(self, name, rings, colors, smooth=False):
        """Solid through parallel contours. One color per connecting band."""
        n = len(rings[0])
        assert all(len(ring) == n for ring in rings) and len(rings) == len(colors)+1
        faces = [tuple(reversed(range(n)))]
        for row in range(len(colors)):
            for i in range(n):
                a, b = row*n+i, row*n+(i+1) % n
                faces.append((a, b, b+n, a+n))
        faces.append(tuple(range(len(colors)*n, len(rings)*n)))
        palette = [colors[0]] + [c for c in colors for _ in range(n)] + [colors[-1]]
        self.solid(name, [p for ring in rings for p in ring], faces, palette, smooth)

    def revolve(self, name, profile, colors, n=24, center=ZERO, axis=Z, a=X, b=Y):
        self.loft(name, [[center + axis*h + (a*x+b*y)*r for x,y in circle(n)]
                         for h,r in profile], colors, True)

    def export(self, target):
        # The tiny faceted props in build_scenery.py store one normal per face.
        # These curved pieces preserve split corner normals across smooth patches.
        groups = {}
        bounds = []
        for part, (joint, pivot) in self.joints.items():
            for obj in sorted(joint.children, key=lambda o: o.name):
                geo = obj.data
                geo.calc_loop_triangles()
                normals = geo.corner_normals
                for tri in geo.loop_triangles:
                    assert tri.area > 1e-10, obj.name
                    finish = geo.materials[tri.material_index].name
                    points, indices = groups.setdefault((part, finish), ({}, []))
                    # The Y/Z reflection changes winding.
                    for loop in reversed(tri.loops):
                        p = geo.vertices[geo.loops[loop].vertex_index].co
                        n = normals[loop].vector
                        assert n.dot(tri.normal) > .8 and abs(n.length-1) < 1e-4, obj.name
                        bounds.append(p+pivot)
                        key = p.x, p.z, p.y, n.x, n.z, n.y
                        indices.append(points.setdefault(key, len(points)))
        buf = bytearray(b'MDA1'+pack('<I', len(groups)))
        triangles = 0
        for (part, finish), (points, indices) in groups.items():
            for token in (part, finish):
                assert token.isascii() and len(token) < 128
                buf.extend(bytes([len(token)])+token.encode('ascii'))
            buf.extend(bytes.fromhex(PIGMENTS[finish]))
            p = self.joints[part][1]
            buf.extend(pack('<3fII', p.x, p.z, p.y, len(points), len(indices)))
            for vertex in points:
                buf.extend(pack('<6f', *vertex))
            buf.extend(pack('<%dI' % len(indices), *indices))
            triangles += len(indices)//3
        lo, hi = [V(tuple(fn(vals) for vals in zip(*bounds))) for fn in (min,max)]
        size = hi-lo
        assert abs(lo.z) < 1e-5 and size.x <= 1.2 and size.y <= 1.13 and size.z <= 1.1
        assert triangles <= 3500, triangles
        (target/(self.name+'.bytes')).write_bytes(buf)
        print(f'{self.name} {size.x:.3f}w x {size.z:.3f}h x {size.y:.3f}d, '
              f'{len(groups)} sections, {triangles} triangles, {len(buf)} bytes')


def patch(toy, name, color, coords, grid, depth):
    """Closed curved inlay between two outlines on a sphere."""
    n, m = len(grid), len(grid[0])
    points = [coords(x,y,d) for d in depth for row in grid for x,y in row]
    quads = []
    for i in range(n-1):
        for j in range(m-1):
            a = i*m+j
            quads.append((a,a+m,a+m+1,a+1))
    faces = quads + [tuple(x+n*m for x in q) for q in quads]
    edge = [i*m for i in range(n)] + list(range((n-1)*m+1, n*m))
    edge += [i*m+m-1 for i in reversed(range(n-1))] + list(reversed(range(1,m-1)))
    for a,b in zip(edge, edge[1:]+edge[:1]):
        faces.append((a,b,b+n*m,a+n*m))
    toy.solid(name, points, faces, [color]*len(faces), True, inlay=True)


def ribbon(count, rows, section):
    # Cosine spacing rounds the ends of the tongue and cheek highlights.
    lines = []
    for i in range(count+1):
        a,b = section(-cos(i*pi/count))
        lines.append([tuple(p+(q-p)*j/rows for p,q in zip(a,b)) for j in range(rows+1)])
    return lines


def emote(out):
    toy = Toy('EmotePod', -.70)
    # A radiused base, team-coloured light ring and three illuminated status bars.
    toy.revolve('Cradle', [(0,.41),(.038,.495),(.082,.508),(.107,.543),(.150,.543),
                           (.173,.520),(.212,.496),(.214,.445),(.193,.392),(.158,.274)],
                ['Night','Cobalt','Night','Beam','Arcade','Cobalt','Night','Beam','Night'],
                32, b=Y*.94)
    for i in (-1,0,1):
        a = i*.19
        u,v = X*cos(a)+Y*sin(a), X*sin(a)-Y*cos(a)
        ring = [(u*x+v*(y+.442)) for x,y in ((-.033,-.016),(.033,-.016),
                                               (.033,.016),(-.033,.016))]
        toy.loft('Front LED', [[p+Z*h for p in ring] for h in (.207,.221)],
                 ['Away' if i else 'Acid'])

    # Face the duel camera. Raised expressions bend over the actual sphere
    # so the silhouette and specular lighting hold up during a head turn.
    radius = .45
    center = Z*.606
    toy.joint('Head', center)
    angle = radians(50)
    up = Y*sin(angle)+Z*cos(angle)
    front = -Y*cos(angle)+Z*sin(angle)
    rings = [(radius*sin(a),radius*cos(a)) for a in
             (radians(-86+i*172/18) for i in range(19))]
    toy.revolve('Laugh', rings, ['Joy']*18, 32, center, front, X, up)

    def on_ball(x, y, offset):
        return center+X*x+up*y+front*(sqrt(radius**2-x*x-y*y)+offset)

    def smile(t):
        return ((.281*t,.036-.321*sqrt(1-t*t)),(.281*t,-.023+.079*t*t))

    patch(toy, 'Smile', 'Giggle', on_ball, ribbon(16,4,smile), (-.015,.012))
    patch(toy, 'Grin', 'Pearl', on_ball, ribbon(12,2,lambda t: (
        (.214*t,-.038+.047*t*t-.061*sqrt(1-t*t)),(.214*t,-.032+.047*t*t)
    )), (.006,.022))
    patch(toy, 'Tongue', 'Away', on_ball, ribbon(12,2,lambda t: (
        (.161*t,-.207-.052*sqrt(1-t*t)),(.161*t,-.203+.066*sqrt(1-t*t)
         -.012*cos(t*pi))
    )), (.006,.024))

    def shine(name, x, y, w, h, tilt, color):
        t, u = cos(tilt), sin(tilt)
        def section(s):
            v = h*sqrt(1-.99*s*s)
            return ((x+w*t*s+v*u,y+w*u*s-v*t), (x+w*t*s-v*u,y+w*u*s+v*t))
        patch(toy, name, color, on_ball, ribbon(7,1,section), (-.013,.008))

    # Horizontal samples of a rounded chevron, reflected for the other eye.
    lid = [(.078,.247,.255),(.082,.231,.266),(.094,.192,.275),
           (.118,.131,.271),(.138,.091,.210),(.154,.079,.169),
           (.166,.079,.177),(.186,.097,.214),(.217,.152,.266),
           (.232,.177,.275),(.251,.209,.272),(.265,.234,.260),(.268,.244,.251)]
    for side in (-1,1):
        patch(toy, 'Eye', 'Night', on_ball, [
            [(side*p,y),(side*(p+q)/2,y),(side*q,y)] for y,p,q in lid
        ], (-.011,.018))
        shine('Cheek',side*.325,.029,.044,.020,side*.59,'Blusher')
    shine('Polish',-.153,.319,.071,.019,.497,'Pearl')
    shine('Polish',-.043,.347,.018,.016,.1,'Pearl')

    # The independent droplet starts just beyond the cheek. Its long axis
    # tilts slightly away from the camera, with a raised pearl catchlight.
    origin = center + X*.431 - up*.039 + front*.278
    toy.joint('Drop', origin)
    axis = (X*.72-up*.68-front*.23).normalized()
    a = (.68*X+.72*up).normalized()
    b = axis.cross(a)
    toy.revolve('Tear', [(-.186,.008),(-.14,.041),(-.071,.077),
                          (-.026,.104),(.018,.11),(.07,.09),(.10,.06),(.116,.022)],
                ['Soda']*5+['Cobalt']*2, 14, origin, axis, a, b*.83)
    toy.revolve('Tear glint', [(-.054,.008),(-.021,.021),(.022,.024),(.045,.012)],
                ['Pearl']*3, 8, origin + a*.033 + b*.081 - axis*.012, axis, a, b*.7)
    toy.export(out)


def rectangle(w,d,r):
    # Five bevel edges per corner preserve the rounded silhouette at 72px.
    for i in range(4):
        ox = (w/2-r)*(1 if i in (0,3) else -1)
        oy = (d/2-r)*(1 if i < 2 else -1)
        for j in range(6):
            a = (i+j/5)*pi/2
            yield ox+r*cos(a), oy+r*sin(a)


def cursor(out):
    toy = Toy('CursorKey', .70)
    # A separate plunger leaves an 85 mm gap for the moving keycap.
    def key_rings(name, profiles, colors):
        toy.loft(name, [[V((x,y,h+y*slope)) for x,y in rectangle(w,d,r)]
                        for h,w,d,r,slope in profiles], colors, True)

    key_rings('Switch socket', [(0,1.01,.923,.135,0),(.046,1.112,1.009,.176,0),
              (.081,1.112,1.009,.176,0),(.093,1.14,1.048,.168,0),
              (.149,1.14,1.048,.168,0),(.187,1.088,.986,.131,0),
              (.187,.971,.891,.141,0),(.171,.891,.806,.144,0)],
              ['Night','Beam','Cobalt','KeyBase','Cobalt','Night','KeyWall'])
    key_rings('Stem', [(.165,.57,.56,.113,0),(.287,.57,.56,.113,0)], ['Night'])
    for i in (-1,0,1):
        toy.loft('Socket LED', [[V((x+i*.152,y-.521,h)) for x,y in rectangle(.105,.026,.01)]
                                for h in (.11,.145)], ['Acid' if i == 0 else 'Away'])

    toy.joint('Key', Z*.396)
    slope = .224
    key_rings('Arcade keycap', [(.272,.966,.879,.105,0),(.296,1.012,.928,.122,0),
              (.329,1.012,.928,.122,0),(.355,.981,.907,.130,0),
              (.50,.929,.857,.137,slope),(.562,.878,.806,.113,slope),
              (.583,.811,.739,.105,slope),(.586,.746,.663,.085,slope)],
              ['Night','KeyWall','Cobalt','KeyWall','KeyTop','KeyEdge','KeyTop'])

    # Build a thick double-shot cursor. The pointer and flash are one hinged
    # piece so the key returns first and the white enamel can bounce freely.
    def cap(x, y, z=0):
        return V((x,y,.586+y*slope+z))

    tip = cap(-.206,.237)
    toy.joint('Cursor', tip)
    outline = [(-.232,.284),(-.231,-.279),(-.079,-.161),
               (.045,-.389),(.235,-.292),(.117,-.071),(.346,-.071)]
    # Even inset distances keep the dark keyline legible at the inside corners.
    def inset(i, t):
        point = V(outline[i])
        edges = ((point-V(outline[i-1])).normalized(),
                 (V(outline[(i+1) % len(outline)])-point).normalized())
        a,b = [V((-v.y,v.x)) for v in edges]
        return point+(a+b)*(t/(1+a.dot(b)))

    def arrow(name, profile, colors):
        rings = []
        for z, edge in profile:
            ring = []
            for i in range(len(outline)):
                p = inset(i,edge)
                ring.append(cap(p.x,p.y,z))
            rings.append(ring)
        toy.loft(name,rings,colors)

    arrow('Pointer housing', [(-.009,.021),(.026,-.004),(.053,-.004),
          (.073,-.016),(.145,-.016),(.170,.001)],
          ['Night','Soda','Cobalt','Night','Night'])
    arrow('Enamel pointer',[(.161,.031),(.195,.031),(.212,.045)],['IceBlue','Pearl'])

    def spark(x, y, r):
        path = [((r if i%2 == 0 else .38*r)*cos(i*pi/4),
                 (r if i%2 == 0 else .38*r)*sin(i*pi/4)) for i in range(8)]
        toy.loft('Click spark', [[cap(x+u*s,y+v*s,h) for u,v in path]
                 for h,s in ((-.008,.8),(.068,1),(.095,.74))], ['ToyGold','Acid'])

    spark(.205,.203,.119)
    spark(.046,.283,.053)
    toy.export(out)


def main(args):
    out = Path(args[0]).resolve() if args else OUTPUT
    out.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    emote(out)
    cursor(out)
    if len(args) > 1:
        # Open the editable source from the same elevation as the game.
        for area in bpy.context.screen.areas if bpy.context.screen else []:
            if area.type == 'VIEW_3D':
                space = area.spaces.active
                space.shading.color_type = 'MATERIAL'
                space.region_3d.view_distance = 3.3
                space.region_3d.view_location = Z*.48
                space.region_3d.view_rotation = V((0,.5,-.866)).to_track_quat('-Z','Y')
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(args[1]).resolve()))


if __name__ == '__main__':
    main(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
