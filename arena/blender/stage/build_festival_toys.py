"""Animated Phố đèn lồng miniatures, authored in metres for the 60-degree view.

blender -b --factory-startup --python-exit-code 1 --python build_festival_toys.py
Optional arguments following -- are the Studio directory and a review directory.
The latter saves editable objects per joint and renders both viewing angles.
To export after mesh edits, load the .blend and pass -- OUTPUT --edited.
Keep each object's pose at rest. Apply changed scales and rotations before export.
Material pigments use their viewport colour. Reuse materials across both models.
The asset origins stay at floor height. The camera is on Blender's negative Y side.
"""

import sys
from math import cos, sin, pi, tau, radians
from pathlib import Path
from struct import pack

import bpy
import bmesh
from mathutils import Vector


PALETTE = {
    'Indigo': '172440', 'Slate': '394263', 'Pewter': '70839A',
    'Plum': '601932', 'Red': 'D53427', 'Coral': 'FF643A',
    'Bronze': 'B35928', 'Gold': 'FFB52F', 'Light': 'FFDF80',
    'Honey': 'FF8830', 'Paper': 'FFF0A4',
    'Deep': '06434F', 'Edge': '117881', 'Jade': '0DB49D', 'Glaze': '56DEC4',
    'Blue': '054477', 'Shoal': '0079AC', 'Reef': '14A8C2', 'Foam': '90FCF7',
    'Stem': '157755', 'Pad': '72CA5B', 'Lime': 'B2F17B',
    'Kirsch': 'D12561', 'Pink': 'FF5B8D', 'Bud': 'FFAEAD',
    'Pearl': 'FFF8EA', 'Tail': 'FFB56E', 'Koi': 'FF6323', 'Spot': 'F43919',
    'Eye': '121434',
}


def material(name):
    # A distinct prefix avoids collisions with StudioModel's shared materials.
    tag = 'Fest' + name
    mat = bpy.data.materials.get(tag)
    if not mat:
        mat = bpy.data.materials.new(tag)
        mat.diffuse_color = tuple((v/255)**2.2 for v in bytes.fromhex(PALETTE[name])) + (1.,)
        mat.metallic = .4 if name in ('Gold', 'Light', 'Bronze') else .04
        mat.roughness = .28 if name in ('Reef', 'Glaze', 'Edge', 'Jade') else .42
    return mat


def angles(n, offset=0.):
    return [tau*i/n + offset for i in range(n)]


class Toy:
    """Each loft is a closed solid. Neighbouring facets can use different enamel."""

    def __init__(self, name, x):
        self.name = name
        self.parts = {}
        self.collection = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(self.collection)
        self.root = bpy.data.objects.new(name, None)
        self.collection.objects.link(self.root)
        self.root.location.x = x
        self.root.empty_display_size = .06
        self.joint('Body', (0, 0, 0))

    def joint(self, name, origin):
        self.origin = Vector(origin)
        self.verts, self.faces, self.paints = [], [], []
        self.parts[name] = self.origin, self.verts, self.faces, self.paints

    def loft(self, colors, rings):
        rings = list(rings)
        if isinstance(colors, str):
            colors = [colors] * (len(rings)-1)
        assert len(colors) == len(rings)-1 and len(rings) >= 2
        first, n = len(self.verts), len(rings[0])
        start_color = len(self.paints)
        for row in rings:
            assert len(row) == n and n >= 3
            self.verts.extend(Vector(p)-self.origin for p in row)
        for i, color in enumerate(colors):
            if isinstance(color, str):
                color = [color]*n
            assert len(color) == n
            k = first+i*n
            for j, ink in enumerate(color):
                a, b = k+j, k+(j+1)%n
                self.faces.append((a, b, b+n, a+n))
                self.paints.append(ink)
        last = len(self.verts)
        self.faces.extend((tuple(reversed(range(first, first+n))), tuple(range(last-n, last))))
        self.paints.extend((self.paints[start_color], self.paints[-1]))

    def plate(self, ink, at, w, d, h, cut=0):
        x, y, z = at
        u, v = w*.5, d*.5
        outline = [(-u, -v), (u, -v), (u, v), (-u, v)]
        if cut:
            outline = [(-u+cut, -v), (u-cut, -v), (u, -v+cut), (u, v-cut),
                       (u-cut, v), (-u+cut, v), (-u, v-cut), (-u, -v+cut)]
        self.loft(ink, [[(x+i, y+j, z+k) for i, j in outline] for k in (-h/2, h/2)])

    def lathe(self, colors, xy, profile, sides=10, ratio=1.):
        x, y = xy
        self.loft(colors, [[(x+r*cos(a), y+ratio*r*sin(a), z) for a in angles(sides)]
                           for z, r in profile])

    def tube(self, colors, line, radius, sides=6, up=(0, 0, 1)):
        line = list(map(Vector, line))
        rings = []
        for i, p in enumerate(line):
            t = (line[min(len(line)-1, i+1)]-line[max(0, i-1)]).normalized()
            u = t.cross(Vector(up)).normalized()
            v = t.cross(u)
            assert u.length > .99
            r = radius[i] if isinstance(radius, (list, tuple)) else radius
            rings.append([p+r*(u*cos(a)+v*sin(a)) for a in angles(sides)])
        self.loft(colors, rings)

    def finish(self):
        for joint, (origin, verts, faces, paints) in self.parts.items():
            geo = bpy.data.meshes.new(self.name+'.'+joint)
            geo.from_pydata(verts, [], faces)
            colors = list(dict.fromkeys(paints))
            for color in colors:
                geo.materials.append(material(color))
            for face, color in zip(geo.polygons, paints):
                face.material_index = colors.index(color)
            bm = bmesh.new()
            bm.from_mesh(geo)
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
            bm.normal_update()
            assert all(e.is_manifold and e.is_contiguous for e in bm.edges), geo.name
            assert bm.calc_volume(signed=True) > 0, geo.name
            bm.to_mesh(geo)
            bm.free()
            geo.update()
            obj = bpy.data.objects.new(geo.name, geo)
            obj.parent, obj.location = self.root, origin
            self.collection.objects.link(obj)
            obj['pivot'] = joint


def export(root, output):
    """Write the same length-prefixed Y-up MDA1 sections that StudioModel reads."""
    sections, bounds, pigments = {}, [], {}
    for obj in sorted(root.children, key=lambda o: o['pivot']):
        pivot = obj.location
        geo = obj.data
        geo.calc_loop_triangles()
        if tuple(obj.scale) != (1., 1., 1.) or not obj.rotation_euler.to_matrix().is_identity:
            raise ValueError(f'{obj.name}: apply rotation and scale before export')
        for tri in geo.loop_triangles:
            assert tri.area > 1e-10 and tri.normal.length > .99, obj.name
            mat = geo.materials[tri.material_index]
            if mat.name not in pigments:
                if not mat.name.startswith('Fest'):
                    raise ValueError(f'{mat.name}: use the Fest prefix for festival colours')
                pigments[mat.name] = bytes(round(max(0., min(1., v))**(1/2.2)*255)
                                           for v in mat.diffuse_color[:3])
            key = (obj['pivot'], mat.name)
            _, verts, indices = sections.setdefault(key, (pivot, {}, []))
            nx, ny, nz = tri.normal
            for vi in reversed(tri.vertices):  # the Y/Z reflection reverses winding
                p = geo.vertices[vi].co
                bounds.append(p+pivot)
                vertex = (p.x, p.z, p.y, nx, nz, ny)
                indices.append(verts.setdefault(vertex, len(verts)))
    data = bytearray(b'MDA1'+pack('<I', len(sections)))
    count = 0
    for (joint, finish), (p, verts, indices) in sections.items():
        for token in (joint, finish):
            assert token.isascii() and len(token) < 128
            data += bytes([len(token)]) + token.encode('ascii')
        data += pigments[finish]
        data += pack('<3fII', p.x, p.z, p.y, len(verts), len(indices))
        for vertex in verts:
            data += pack('<6f', *vertex)
        data += pack('<%dI' % len(indices), *indices)
        count += len(indices)//3
    low, high = [Vector(tuple(f(v) for v in zip(*bounds))) for f in (min, max)]
    size = high-low
    print(f'{root.name}: {count} triangles, {len(sections)} sections, '
          f'{size.x:.4f} x {size.y:.4f} x {size.z:.4f} m, {len(data)} bytes', flush=True)
    assert abs(low.z) < .0001 and size.x <= 1.42 and size.y <= 1.21 and size.z < 1.30
    (output/(root.name+'.bytes')).write_bytes(data)

def pavilion():
    toy = Toy('MoonPavilion', -.85)
    # Two shallow steps lead into a red-lacquered, open-sided lantern house.
    for ink, z, w, d, h in [
        ('Indigo', .048, 1.04, .78, .096), ('Bronze', .092, 1.06, .799, .026),
        ('Gold', .115, 1.038, .777, .028), ('Plum', .14, .99, .737, .034),
        ('Red', .155, .95, .7, .015),
    ]:
        toy.plate(ink, (0, .039, z), w, d, h, .066)
    for k in range(2):
        y, z = -.488+.092*k, .055+.052*k
        toy.plate('Slate', (-.075, y, z/2), .46, .126, z, .022)
        toy.plate('Light', (-.075, y-.042, z), .423, .022, .012)
    for x in (-.367, .367):
        for y in (-.228, .278):
            toy.lathe(['Indigo', 'Gold', 'Red', 'Gold', 'Plum'], (x, y), [
                (.151, .088), (.184, .085), (.213, .061), (.49, .049),
                (.532, .063), (.603, .079)
            ], 8)
            toy.plate('Coral', (x, y, .543), .21, .132, .037)
            toy.plate('Red', (x, y, .585), .159, .215, .045)
    toy.plate('Plum', (0, .24, .358), .697, .08, .409)
    toy.plate('Honey', (0, .191, .343), .622, .026, .294)
    for x in (-.224, -.112, 0, .112, .224):
        toy.plate('Red', (x, .17, .343), .021, .022, .296)
    for z in (.277, .412):
        toy.plate('Red', (0, .164, z), .634, .02, .016)
    toy.plate('Plum', (0, .039, .603), .958, .643, .074, .034)

    # The roof consists of four joined, concave sweeps. At the corners the
    # eaves turn back up to make a recognisable silhouette even from above.
    toy.joint('Roof', (0, .09, .62))
    def roof(side, u, t):
        w, d = .614-.316*t, .432-.412*t
        z = .687+.328*t**1.62+.137*(1.-t)**1.3*abs(u)**3
        x, y = ((u*w, -d), (w, u*d), (-u*w, d), (-w, -u*d))[side]
        return Vector((x, .09+y, z))

    sides = (12, 4, 12, 4)
    def ring(t, dz):
        return [roof(side, i*2/n-1, t)+Vector((0, 0, dz))
                for side, n in enumerate(sides) for i in range(n)]

    toy.loft(['Plum', 'Gold', 'Deep', 'Edge', 'Deep', 'Deep', 'Deep'], [
        ring(0, -.093), ring(0, -.054), ring(0, -.029), ring(0, -.009),
        ring(0, 0), ring(.28, 0), ring(.64, 0), ring(1, 0)])
    for side, n in enumerate(sides):
        # Raised barrel tiles alternate two jade glazes, with brass end dots.
        for j in range(1, n):
            u = j*2/n-1
            line = [roof(side, u, t) for t in (0., .28, .64, 1.)]
            tip = line[0]+(line[0]-line[1]).normalized()*.017
            glint = 'Jade' if j%2 else 'Edge'
            toy.tube(['Light', glint, glint, glint], [tip]+line,
                     [.024, .031, .029, .023, .014 if side%2 == 0 else .004], 5)
        # Sculptural corner ridge and upward-curled tip.
        hip = [roof(side, -1, t) for t in (1, .64, .28, 0)]
        dx, dy, _ = hip[-1]
        tip = Vector((dx*.052, (dy-.09)*.058, .073))
        toy.tube(['Bronze', 'Gold', 'Gold', 'Light', 'Gold'], hip+[hip[-1]+tip,
                  hip[-1]+tip+Vector((-.39*tip.x, -.39*tip.y, .064))],
                 [.022, .026, .029, .036, .024, .009], 6)
    toy.tube('Gold', [(-.403, .09, 1.12), (-.364, .09, 1.04),
                      (-.295, .09, 1.029), (.295, .09, 1.029),
                      (.364, .09, 1.04), (.403, .09, 1.12)],
             [.012, .029, .042, .042, .029, .012], 8)
    # Crescent and plum blossom on a tilted medallion facing the gameplay camera.
    def crest(x, v, h):
        return x, -.061+v*.796-h*.605, .941+v*.605+h*.796
    toy.loft(['Bronze', 'Gold', 'Plum'], [[crest(r*cos(a), r*sin(a), h) for a in angles(14)]
             for h, r in ((-.053, .124), (.002, .146), (.024, .136), (.028, .111))])
    arc = [i*1.43*pi/10 + .345*pi for i in range(11)]
    toy.loft('Light', [[crest(x, y, h) for x, y, h in [
        (.087*cos(a), .087*sin(a), .027), (.025+.059*cos(a), .013+.059*sin(a), .027),
        (.025+.059*cos(a), .013+.059*sin(a), .038), (.087*cos(a), .087*sin(a), .038)]]
        for a in arc])
    plum = []
    for i, a in enumerate(angles(15)):
        r = .024 if i%3 == 0 else .04
        plum.append((.044+r*cos(a), .021+r*sin(a)))
    toy.loft('Pink', [[crest(x, y, h) for x, y in plum] for h in (.026, .046)])
    toy.loft('Gold', [[crest(.044+.016*cos(a), .021+.016*sin(a), h) for a in angles(6)]
                      for h in (.042, .055)])

    # The projecting arm and hook move with the roof. Lamp swings below
    # the hook around its own origin, with no off-centre rotation in Unity.
    toy.plate('Plum', (.29, -.367, .619), .063, .206, .041)
    toy.plate('Gold', (.29, -.449, .619), .076, .041, .049)
    toy.joint('Lamp', (.29, -.44, .62))
    pos = (.29, -.44)
    toy.lathe(['Red', 'Gold', 'Plum', 'Gold', 'Plum', 'Gold', 'Bronze'], pos, [
        (.054, .033), (.122, .018), (.139, .026), (.188, .008),
        (.198, .062), (.224, .084), (.544, .02), (.621, .012)
    ], 8)
    globe = [(.212, .065), (.238, .1), (.287, .124), (.366, .134),
             (.448, .123), (.501, .094), (.525, .065)]
    toy.lathe(['Honey', 'Light', 'Paper', 'Paper', 'Light', 'Honey'], pos, globe, 14)
    toy.lathe(['Gold', 'Plum', 'Gold'], pos,
              [(.502, .084), (.519, .091), (.549, .067), (.557, .037)], 12)
    for a in angles(7, pi/14):
        toy.tube('Honey', [(pos[0]+r*cos(a), pos[1]+r*sin(a), z)
                           for z, r in globe], .006, 4, (1, 0, 0))
    toy.finish()


def pond():
    toy = Toy('LotusPool', .85)
    # Recessed azure pool held in a faceted, green-stone moon basin.
    toy.lathe(['Indigo', 'Gold', 'Deep', 'Edge', 'Glaze', 'Deep', 'Blue',
               'Reef', 'Shoal', 'Blue'], (0, 0), [
        (0, .487), (.026, .543), (.041, .561), (.104, .604), (.145, .649),
        (.225, .62), (.209, .564), (.165, .55),
        (.168, .493), (.17, .39), (.172, .291)
    ], 24, .846)

    def arc(ink, r, span, z, width, h, ratio=.846, steps=5):
        toy.loft(ink, [[(a*cos(t), ratio*a*sin(t), b) for a, b in
                        ((r-width, z), (r+width, z), (r+width, z+h), (r-width, z+h))]
                       for t in (span[0]+(span[1]-span[0])*i/steps for i in range(steps+1))])

    for i in range(12):
        a = i*tau/12
        # A continuous bronze line runs along the outside of the coping.
        arc('Bronze', .637, (a+.006, a+tau/12-.006), .176, .01, .023, steps=3)
        arc('Edge' if i%2 else 'Jade', .589, (a+.011, a+tau/12-.011),
            .201, .039, .036, steps=3)
        arc('Gold', .582, (a-.029, a+.029), .211, .044, .031, steps=1)

    def pad(x, y, r, yaw, lift=0):
        path = [(x, y)]+[(x+r*cos(a), y+r*.84*sin(a))
                          for a in [yaw+.22+i*(tau-.44)/10 for i in range(11)]]
        toy.loft(['Stem', 'Pad'], [[(x+s*(u-x), y+s*(v-y), h+lift) for u, v in path]
                                   for s, h in [(1, .17), (1, .187), (.87, .198)]])
        for a in (yaw+2.27, yaw-2.27):
            toy.tube('Lime', [(x, y, .199+lift), (x+r*.69*cos(a), y+r*.59*sin(a), .199+lift)],
                     [.006, .002], 4)
    pad(-.288, .206, .163, -.65)
    pad(-.154, .306, .119, 1.08, .018)
    pad(.367, .18, .099, -.89)

    # Folded petals in two pink whorls. The whole flower has its own axis.
    toy.joint('Lotus', (-.329, .255, .177))
    for row in range(2):
        for a in angles(7, .416*row):
            profile = [(.017, .205, .011), (.082, .238, .044), (.123, .262, .047), (.153, .311, .004)]
            if row:
                profile = [(.013, .224, .011), (.048, .266, .026), (.084, .304, .032), (.095, .357, .004)]
            petal = []
            for r, z, w in profile:
                cross = [(-w, 0), (0, -.46*w), (w, 0), (0, .012)]
                # Both sides taper together at the pointed tip.
                petal.append([(-.329+r*cos(a)-dx*sin(a), .255+r*sin(a)+dx*cos(a), z+dz)
                              for dx, dz in cross])
            toy.loft(['Kirsch', 'Pink', 'Bud'] if row else ['Kirsch', 'Pink', 'Pink'], petal)
    toy.lathe(['Gold', 'Light', 'Paper'], (-.329, .255), [
        (.207, .019), (.301, .042), (.326, .038), (.331, .019)
    ], 9)

    toy.joint('Ripple', (0, 0, .177))
    for r, first, last in [(.295, .1, 1.62), (.31, 2.38, 2.85), (.266, 3.51, 5.91)]:
        arc('Foam', r, (first, last), .174, .007, .006, 1., 9)
    for a in (.4, 1.51, 3.76, 5.57):
        x, y = .367*cos(a), .343*sin(a)
        toy.lathe('Foam', (x, y), [(.172, .013), (.183, .019), (.201, .007)], 5)

    # A koi swimming along +X. Each station has an elliptical cross-section
    # and an offset spine. Markings follow individual facets of the body.
    toy.joint('Fish', (0, -.075, .214))
    body = [
        (-.208, -.034, .216, .03, .024), (-.149, -.061, .221, .052, .058),
        (-.066, -.095, .225, .078, .078), (.006, -.108, .234, .106, .101),
        (.078, -.109, .236, .121, .107), (.135, -.098, .232, .12, .108),
        (.186, -.084, .227, .104, .098), (.239, -.065, .217, .084, .078),
        (.281, -.051, .213, .049, .044), (.293, -.047, .21, .027, .023),
    ]
    cross = angles(12)
    scales = ('PPPKKKPPPPPP', 'PPPPPPPPTTPP', 'PKKPPPPPPPPK',
              'KKKKKPPPPPPP', 'PPKKKKPPPPPP', 'PPPPPKPPPPPP',
              'PKSSRPPPPPPP', 'PPRRPPPPPPPP', 'TTTTTTTTTTTT')
    ink = dict(P='Pearl', K='Koi', T='Tail', S='Spot', R='Coral')
    toy.loft([[ink[c] for c in pattern] for pattern in scales],
             [[(x+(.016*sin(2*a+19*x) if -.15 < x < .184 else 0),
                y+w*cos(a), z+h*sin(a)) for a in cross] for x, y, z, w, h in body])
    for side in (-1, 1):
        eye = (.222-side*.012, -.071+side*.074)
        toy.lathe(['Gold', 'Eye', 'Eye'], eye,
                  [(.237, .022), (.257, .035), (.282, .024), (.29, .014)], 8)
        toy.lathe('Pearl', (eye[0]+.004, eye[1]-.004),
                  [(.288, .012), (.296, .009)], 6)
        # Wide, translucent-looking fins with pale tips, and a split tail.
        fin = []
        for x, y, z, w in [(.09, .074, .219, .016), (.051, .135, .226, .055),
                            (-.02, .203, .241, .032), (-.061, .219, .252, .004)]:
            fin.append([(x+i, -.111+y*side, z+j)
                        for i, j in ((-w, 0), (0, -.009), (w, 0), (0, .009))])
        toy.loft(['Koi', 'Tail', 'Pearl'], fin)
        tail = []
        for x, y, r, z, w in [(-.183, -.05, .009, .215, .01),
                               (-.228, -.028, .016, .229, .022),
                               (-.264, -.013, .034, .244, .035),
                               (-.305, -.014, .069, .257, .026),
                               (-.351+.019*side, -.012, .098, .274, .004)]:
            tail.append([(x, y+(r+i)*side, z+j)
                         for i, j in ((-w, 0), (0, -.013), (w, 0), (0, .013))])
        toy.loft(['Spot', 'Koi', 'Tail', 'Pearl'], tail)
    toy.loft(['Tail', 'Koi', 'Koi', 'Tail'], [
        [(x, y+i, z+j) for i, j in ((-.017, 0), (0, -.017), (.017, 0), (0, h))]
        for x, y, z, h in [(-.124, -.071, .274, .015), (-.082, -.09, .29, .049),
                           (-.025, -.101, .317, .045), (.034, -.107, .331, .043),
                           (.089, -.107, .336, .005)]])
    toy.tube('Coral', [(.276, -.08, .199), (.296, -.055, .188),
                      (.283, -.02, .199)], .008, 6)
    toy.finish()


def render_review(folder):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 3
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Festival')
    scene.world.color = (.35, .41, .51)

    for m in bpy.data.materials:
        if m.node_tree is None:  # Blender 4.x
            m.use_nodes = True
        bsdf = m.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = m.diffuse_color
        bsdf.inputs['Metallic'].default_value = m.metallic
        bsdf.inputs['Roughness'].default_value = m.roughness
        if m.name in ('FestPaper', 'FestHoney'):
            bsdf.inputs['Emission Color'].default_value = m.diffuse_color
            bsdf.inputs['Emission Strength'].default_value = .58

    bpy.ops.mesh.primitive_plane_add(size=50., location=(0, 0, -.003))
    floor = bpy.context.object
    floor.data.materials.append(material('Indigo'))
    for pos, color, power, size in [((-2., -3., 5.), (1., .86, .82), 312, 3.),
                                     ((1., 2., 2.5), (.66, .9, 1.), 105, 2.5)]:
        bpy.ops.object.light_add(type='AREA', location=pos)
        light = bpy.context.object
        light.data.energy = power
        light.data.color = color
        light.data.size = size
        light.rotation_euler = (-light.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 3.45
    scene.camera = cam
    for elevation, width, height in [(60, 264, 142), (23, 1360, 715), (60, 1360, 715)]:
        a = radians(elevation)
        aim = Vector((0, 0, .38 if elevation == 60 else .5))
        cam.location = aim + 6*Vector((0, -cos(a), sin(a)))
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.resolution_x, scene.render.resolution_y = width, height
        scene.render.resolution_percentage = 100
        scene.render.filepath = str(folder/f'festival-{elevation}-{width}.png')
        bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    output = (Path(args[0]) if args else Path(__file__).resolve().parents[3] /
              'unity/MemeDuel/Assets/Resources/Studio')
    output.mkdir(parents=True, exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        pavilion()
        pond()
    for name in ('MoonPavilion', 'LotusPool'):
        export(bpy.data.objects[name], output)
    if len(args) > 1 and args[1] != '--edited':
        folder = Path(args[1]).resolve()
        folder.mkdir(parents=True, exist_ok=True)
        bpy.context.preferences.filepaths.save_version = 0
        for area in bpy.context.screen.areas if bpy.context.screen else []:
            if area.type == 'VIEW_3D':
                view = area.spaces.active
                view.overlay.show_overlays = False
                view.shading.color_type = 'MATERIAL'
                view.region_3d.view_distance = 4.
                view.region_3d.view_location = (0., 0., .38)
        render_review(folder)
        # Preserve the review camera, lighting and materials for a direct F12 preview.
        bpy.context.scene.render.filepath = '//festival-preview.png'
        bpy.ops.object.select_all(action='DESELECT')
        bpy.context.view_layer.objects.active = None
        bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Lantern-Street.blend'), compress=True)


if __name__ == '__main__':
    main()
