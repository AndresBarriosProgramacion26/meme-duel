"""SilkEaves, a roofed street corner for Meme Duel's lantern district.

blender -b --factory-startup --python-exit-code 1 --python build_silk_eaves.py
Optional arguments after -- are the Studio directory and a review folder.
To work from edited meshes, load the .blend and append -- OUTPUT --edited.
The model faces -Y in Blender, -Z in Unity. Keep all four pivots in rest pose.
"""
from math import cos, pi, radians, sin
from pathlib import Path
from struct import pack
import sys

import bpy
from mathutils import Euler, Vector
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_festival_toys import Toy, angles, material

STUDIO = Path(__file__).resolve().parents[3] / 'unity/MemeDuel/Assets/Resources/Studio'
HOOKS = {'LanternL': (-.55, -.64, .94), 'LanternC': (0., -.70, .90),
         'LanternR': (.55, -.64, .94)}


def facade(m):
    # Four courses of stone, bronze and red lacquer fit into the board edge.
    for color, z, w, d, h in [
        ('Indigo', .054, 1.892, 1.811, .108), ('Bronze', .111, 1.913, 1.83, .03),
        ('Slate', .157, 1.839, 1.766, .072), ('Plum', .196, 1.763, 1.678, .03),
        ('Red', .211, 1.718, 1.61, .016)
    ]:
        m.plate(color, (0, .174, z), w, d, h, .073)
    for j in range(4):
        y, h, w = -1.079+.12*j, .047+.043*j, 1.052-.071*j
        m.plate('Slate', (0, y, .5*h), w, .151, h, .03)
        m.plate('Pewter', (0, y-.05, h), w-.052, .043, .008)
        for side in (-1, 1):
            m.plate('Gold', (side*(w*.5-.045), y, h+.004), .037, .117, .013)

    # Lit paper windows behind red lattices, with brass bosses on two doors.
    m.plate('Plum', (0, .409, .552), 1.456, 1.112, .674, .022)
    for s in (-1, 1):
        m.plate('Bronze', (s*.157, -.163, .54), .295, .041, .624)
        m.plate('Red', (s*.157, -.187, .534), .257, .022, .542)
        m.plate('Honey', (s*.157, -.202, .642), .192, .017, .219)
        for z in (.583, .701):
            m.plate('Plum', (s*.157, -.214, z), .198, .014, .021)
        m.plate('Plum', (s*.157, -.218, .642), .015, .015, .22)
        x = s*.064
        m.tube(['Gold', 'Light'], [(x, -.196, .442), (x, -.232, .442),
                                   (x, -.25, .442)], [.033, .038, .018], 8)
        m.plate('Light', (s*.501, -.167, .556), .276, .018, .361)
        for dz in (-.103, 0, .103):
            m.plate('Red', (s*.501, -.189, .556+dz), .294, .022, .024)
        for dx in (-.051, .051):
            m.plate('Red', (s*.501+dx, -.182, .556), .026, .022, .372)
        # Return walls are visible when the front faces diagonally across the board.
        m.plate('Honey', (s*.729, .419, .567), .029, .849, .352)
        for j in range(8):
            m.plate('Red', (s*.754, -.011+.123*j, .567), .038, .047, .415)
        for z in (.354, .579, .778):
            m.plate('Red', (s*.753, .419, z), .052, .968, .039)
        for x, y, radius in [(s*.727, -.355, .084), (s*.727, .888, .076),
                             (s*.331, -.18, .043)]:
            m.lathe(['Slate', 'Gold', 'Plum', 'Red', 'Gold', 'Plum'], (x, y),
                    [(z, radius*f) for z, f in [
                        (.215, 1.35), (.269, 1.31), (.286, 1.06), (.324, .88),
                        (.733, .80), (.759, .99), (.822, 1.34)]], 8)
            m.plate('Red', (x, y, .814), .246, .142, .054)
            m.plate('Gold', (x, y, .849), .156, .183, .025)
            m.plate('Plum', (x, y, .872), .187, .277, .041)
        # A pair of carved braces flares out under each corner of the eaves.
        for t in (-1, 1):
            m.tube(['Gold', 'Red', 'Gold'], [
                (s*.704, -.353, .718), (s*.709+.048*t, -.37, .761),
                (s*.703+.159*t, -.405, .807), (s*.702+.175*t, -.442, .89)],
                [.029, .048, .042, .034], 5)
    for z, w, d, h, color in [
        (.852, 1.61, 1.27, .057, 'Plum'), (.897, 1.676, 1.398, .051, 'Red'),
        (.929, 1.71, 1.411, .026, 'Gold'), (.963, 1.716, 1.422, .048, 'Plum')]:
        m.plate(color, (0, .254, z), w, d, h, .025)

    # Exposed rafter ends under the floating corners, and a recessed upper storey.
    for i in range(-8, 9):
        x = .102*i
        h = .908+.086*(i/9)**4
        m.plate('Red', (x, -.364, h), .065, .26, .076)
        m.plate('Gold', (x, -.49, h), .052, .031, .052)
    m.plate('Plum', (0, .335, 1.137), 1.317, .807, .156, .031)
    m.plate('Red', (0, .335, 1.175), 1.431, .838, .043, .033)
    for x in (-.566, -.29, 0, .29, .566):
        m.plate('Gold', (x, -.079, 1.145), .097, .117, .09)
    for x, y, z in HOOKS.values():
        m.plate('Plum', (x, (y-.346)/2, z+.04), .075, -.346-y+.055, .066)
        m.plate('Gold', (x, y, z+.033), .104, .088, .068, .013)


def canopy(m, upper):
    """Swept hip roof with glazed rolls, a gilded fascia and a curled hip ridge."""
    if upper:
        w, d, y0, z0, rise, lift = .795, .498, .367, 1.234, .232, .094
        ridge_w, ridge_d, steps = .361, .024, (14, 6, 10, 6)
    else:
        w, d, y0, z0, rise, lift = .957, .751, .252, 1.001, .166, .124
        ridge_w, ridge_d, steps = .596, .284, (18, 10, 12, 10)

    def point(side, u, t):
        # A shallow catenary at the lip climbs to a steeper pitch near the ridge.
        a, b = w+(ridge_w-w)*t, d+(ridge_d-d)*t
        x, y = ((u*a, -b), (a, u*b), (-u*a, b), (-a, -u*b))[side]
        z = z0 + rise*t**1.76 + lift*abs(u)**3.7*(1.-t)**1.42
        return Vector((x, y0+y, z))

    def outline(t, drop):
        return [point(side, i*2/n-1, t)-Vector((0, 0, drop))
                for side, n in enumerate(steps) for i in range(n)]

    m.loft(['Plum', 'Gold', 'Edge', 'Deep', 'Deep', 'Deep'], [
        outline(0, .086), outline(0, .061), outline(0, .024),
        outline(0, 0), outline(.27, 0), outline(.665, 0), outline(1, 0)])
    for side, n in enumerate(steps):
        for j in range(1, n):
            u = j*2/n-1
            path = [point(side, u, t) for t in (0, .27, .665, 1)]
            tip = (path[0]-path[1]).normalized()
            glaze = 'Jade' if j%3 else 'Edge'
            radius = .036 if upper else .04
            # End band and rounded barrel ribs. The side courses narrow to a
            # point where the upper roof's hips meet the short horizontal spine.
            m.tube(['Edge', glaze, glaze, 'Edge'],
                   [path[0]+tip*.026]+path, [radius*.87, radius, radius*.94,
                    radius*.75, .004 if upper and side%2 else radius*.59], 5)
            if side == 0:
                m.tube('Light' if j%2 else 'Gold',
                       [path[0]+tip*.021, path[0]+tip*.037], [.019, .016], 5)
        hip = [point(side, -1, t) for t in (1, .665, .27, 0)]
        lip = hip[-1]
        out = Vector((lip.x, lip.y-y0, 0)).normalized()
        wing = [lip+.068*out+Vector((0, 0, .04)), lip+.093*out+Vector((0, 0, .105)),
                lip+.071*out+Vector((0, 0, .157)), lip+.027*out+Vector((0, 0, .166))]
        m.tube(['Bronze', 'Gold', 'Gold', 'Gold', 'Light', 'Gold', 'Gold'],
               hip+wing, [.032, .036, .038, .05, .044, .031, .021, .01],
               7, (-out.y, out.x, 0))
        m.tube('Jade', [p+Vector((0, 0, .032)) for p in hip]+[wing[0]+Vector((0, 0, .018))],
               [.009, .015, .018, .021, .005], 4)

    if upper:
        # A rolled ceramic spine, upswept end caps and a sun finial.
        ridge = [(-.55, y0, 1.579), (-.523, y0, 1.528), (-.444, y0, 1.485),
                 (-.355, y0, 1.477), (.355, y0, 1.477), (.444, y0, 1.485),
                 (.523, y0, 1.528), (.55, y0, 1.579)]
        m.tube(['Light', 'Gold', 'Bronze', 'Gold', 'Bronze', 'Gold', 'Light'],
               ridge, [.012, .029, .044, .051, .051, .044, .029, .012], 8)
        m.tube('Jade', [(x, y, z+.039) for x, y, z in ridge[1:-1]],
               [.008, .018, .025, .025, .018, .008], 6)
        m.lathe(['Bronze', 'Gold', 'Light'], (0, y0), [
            (1.432, .077), (1.498, .102), (1.549, .087), (1.591, .021)], 12)


def courtyard(m):
    # A small twisting plum tree to one side, and jade stones to the other.
    for s in (-1, 1):
        m.plate('Indigo', (s*.714, -.846, .053), .458, .566, .106, .078)
        m.plate('Bronze', (s*.714, -.846, .108), .458, .565, .018, .074)
        m.plate('Deep', (s*.714, -.846, .124), .431, .536, .035, .068)
    rocks = [
        (-.87, -.855, .138, .17, 'Edge'), (-.699, -.988, .141, .12, 'Stem'),
        (-.62, -.829, .093, .136, 'Jade'), (-.884, -1.044, .091, .062, 'Pad'),
        (.678, -.823, .126, .129, 'Stem'), (.843, -.788, .129, .117, 'Jade'),
        (.742, -.975, .139, .096, 'Edge'), (.606, -1.048, .093, .052, 'Pad')]
    for x, y, r, h, color in rocks:
        m.loft(['Deep', color, color], [[
            (x+r*a*cos(u+f*.31)+f*r*.15, y+r*a*sin(u+f*.31), .13+f*h)
            for u in angles(7)] for f, a in ((0, .85), (.34, 1), (.86, .76), (1, .42))])
    for path in [[(.774, -.957, .161), (.806, -.957, .321),
                  (.756, -1.008, .43), (.791, -1.011, .571)],
                 [(.797, -.956, .292), (.888, -.963, .352),
                  (.943, -.928, .47), (.987, -.955, .498)],
                 [(.764, -1.003, .405), (.732, -1.075, .452),
                  (.668, -1.11, .461), (.648, -1.129, .503)]]:
        m.tube(['Plum', 'Bronze', 'Plum'], path, [.04, .037, .019, .008], 6, (1, 0, 0))

    def bloom(x, y, z, r, color):
        # Folded petals share a solid centre. Vary their tilt towards camera.
        rays = [(a, r*(1 if j%2 else .57)) for j, a in enumerate(angles(10, x*5))]
        m.loft(['Kirsch', color], [[(x+k*p*cos(a), y+.862*k*p*sin(a),
               z+h+.48*k*p*sin(a)) for a, p in rays]
               for h, k in ((-.45*r, .55), (.07*r, 1), (.22*r, .89))])
        m.lathe('Light', (x, y-.13*r), [(z+.04*r, .18*r), (z+.41*r, .237*r)], 6)
    bloom(.801, -1.026, .569, .139, 'Pink')
    bloom(.961, -.963, .484, .113, 'Pink')
    bloom(.664, -1.113, .495, .093, 'Bud')
    bloom(.831, -1.086, .412, .088, 'Pink')
    bloom(.944, -1.067, .383, .066, 'Bud')
    bloom(-.89, -.919, .298, .097, 'Pink')
    bloom(-.738, -1.065, .256, .076, 'Bud')
    bloom(-.622, -1.009, .237, .062, 'Pink')


def lantern(m, name, hook):
    """Each light, including knot and fringes, swings around its fixed brass pin."""
    m.joint(name, hook)
    x, y, z = hook
    wide = 1.12 if name == 'LanternC' else 1.
    pos = (x, y)
    m.lathe(['Gold', 'Red', 'Bronze', 'Gold', 'Red', 'Gold'], pos,
            [(z-h, r) for h, r in [(.173, .101), (.148, .109), (.126, .078),
                                    (.111, .053), (.094, .017), (.026, .011), (.009, .015)]], 12)
    shade = [(.508, .072), (.476, .115), (.42, .147), (.344, .161),
             (.264, .149), (.207, .12), (.169, .081)]
    m.lathe(['Honey', 'Light', 'Paper', 'Paper', 'Light', 'Honey'], pos,
            [(z-h, r*wide) for h, r in shade], 16)
    for a in angles(6, pi/6):
        m.tube('Honey', [(x+r*wide*cos(a), y+r*wide*sin(a), z-h)
                         for h, r in shade], .007, 4, (1, 0, 0))
    m.lathe(['Gold', 'Red', 'Gold', 'Plum', 'Gold'], pos,
            [(z-h, r) for h, r in [(.596, .016), (.579, .029), (.563, .017),
                                    (.546, .03), (.519, .088), (.492, .086)]], 10)
    for s in (-1, 0, 1):
        m.tube(['Red', 'Coral'], [(x, y, z-.588), (x+.016*s, y, z-.641),
               (x+.039*s, y+.008, z-.686+.014*abs(s))], [.011, .014, .018], 5, (1, 0, 0))


def build():
    m = Toy('SilkEaves', 0)
    facade(m)
    canopy(m, False)
    canopy(m, True)
    courtyard(m)
    for name, point in HOOKS.items():
        lantern(m, name, point)
    m.finish()


def check_swing():
    """Keep all three lamps clear of the eaves, garden and each other."""
    pivots = {obj['pivot']: obj for obj in bpy.data.objects['SilkEaves'].children}

    def tree(name, swing=0, tilt=0):
        # Reflect Unity Quaternion.Euler(tilt, 0, swing) into Blender's frame.
        rotation = Euler((-radians(tilt), -radians(swing), 0), 'YXZ').to_matrix()
        m = pivots[name]
        return BVHTree.FromPolygons([rotation @ v.co + m.location for v in m.data.vertices],
                                    [f.vertices[:] for f in m.data.polygons])

    body = tree('Body')
    samples = [(z, x) for z in range(-15, 16) for x in (0, 3, 5, 7, 9)]
    centre = {a: tree('LanternC', *a) for a in samples}
    for name in HOOKS:
        for pose in samples:
            lamp = centre[pose] if name == 'LanternC' else tree(name, *pose)
            assert not lamp.overlap(body), (name, pose, 'Body')
            if name != 'LanternC':
                for other, middle in centre.items():
                    assert not lamp.overlap(middle), (name, pose, 'LanternC', other)


def export(folder):
    """Emit MDA1 sections by pivot and colour, applying the larger scenery limits."""
    parts, count, bounds = {}, 0, []
    root = bpy.data.objects['SilkEaves']
    for obj in sorted(root.children, key=lambda o: o['pivot']):
        p, geo = obj.location, obj.data
        if tuple(obj.scale) != (1., 1., 1.) or not obj.rotation_euler.to_matrix().is_identity:
            raise ValueError(f'{obj.name}: apply rotation and scale before export')
        geo.calc_loop_triangles()
        bounds.extend(v.co+p for v in geo.vertices)
        for tri in geo.loop_triangles:
            assert tri.area > 1e-10 and tri.normal.length > .99, obj.name
            mat = geo.materials[tri.material_index]
            _, vertices, indices = parts.setdefault((obj['pivot'], mat), (p, {}, []))
            nx, ny, nz = tri.normal
            for vi in reversed(tri.vertices):
                x, y, z = geo.vertices[vi].co
                key = x, z, y, nx, nz, ny
                indices.append(vertices.setdefault(key, len(vertices)))
            count += 1
    low, high = [Vector(tuple(f(axis) for axis in zip(*bounds))) for f in (min, max)]
    print(f'SilkEaves {count} triangles, {len(parts)} sections, {low} to {high}', flush=True)
    assert max(abs(low.x), abs(high.x)) <= 1.08 and max(abs(low.y), abs(high.y)) <= 1.23
    assert abs(low.z) < .0001 and high.z <= 1.6 and count <= 14000
    data = bytearray(b'MDA1'+pack('<I', len(parts)))
    for (joint, mat), (p, vertices, indices) in parts.items():
        for s in (joint, mat.name):
            assert s.isascii() and len(s) < 128
            data.extend(bytes([len(s)])+s.encode('ascii'))
        data.extend(bytes(round(max(0., min(1., v))**(1/2.2)*255) for v in mat.diffuse_color[:3]))
        data.extend(pack('<3fII', p.x, p.z, p.y, len(vertices), len(indices)))
        for vertex in vertices:
            data.extend(pack('<6f', *vertex))
        data.extend(pack(f'<{len(indices)}I', *indices))
    (folder/'SilkEaves.bytes').write_bytes(data)


def review(folder):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 12
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Dusk')
    scene.world.color = (.36, .415, .52)
    for mat in bpy.data.materials:
        if mat.node_tree is None:
            mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = mat.diffuse_color
        bsdf.inputs['Metallic'].default_value = mat.metallic
        bsdf.inputs['Roughness'].default_value = mat.roughness
        if mat.name in ('FestPaper', 'FestHoney'):
            bsdf.inputs['Emission Color'].default_value = mat.diffuse_color
            bsdf.inputs['Emission Strength'].default_value = .62
    bpy.ops.mesh.primitive_plane_add(size=50, location=(0, 0, -.003))
    bpy.context.object.data.materials.append(material('Indigo'))
    for pos, color, power, size in [((-2., -3., 5.), (1., .86, .82), 322, 3.),
                                    ((1., 2., 2.5), (.66, .9, 1.), 110, 2.5)]:
        bpy.ops.object.light_add(type='AREA', location=pos)
        light = bpy.context.object
        light.data.energy = power
        light.data.color = color
        light.data.size = size
        light.rotation_euler = (-light.location).to_track_quat('-Z', 'Y').to_euler()

    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 3.34
    scene.camera = cam
    for elevation, width in [(60, 208), (22, 1024), (60, 1024)]:
        a, yaw = radians(elevation), radians(-18)
        aim = Vector((0, -.051, .657))
        cam.location = aim+6*Vector((sin(yaw)*cos(a), -cos(yaw)*cos(a), sin(a)))
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.resolution_x = scene.render.resolution_y = width
        scene.render.resolution_percentage = 100
        scene.render.filepath = str(folder/f'silk-eaves-{elevation}-{width}.png')
        bpy.ops.render.render(write_still=True)
    bpy.context.preferences.filepaths.save_version = 0
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'MATERIAL'
            view.region_3d.view_distance = 4.
            view.region_3d.view_location = (0., 0., .657)
            view.region_3d.view_rotation = cam.rotation_euler.to_quaternion()
    scene.render.filepath = '//silk-eaves-preview.png'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'SilkEaves.blend'), compress=True)


def main():
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    target = Path(args[0]).resolve() if args else STUDIO
    target.mkdir(parents=True, exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        build()
    check_swing()
    export(target)
    if len(args) > 1 and args[1] != '--edited':
        folder = Path(args[1]).resolve()
        folder.mkdir(parents=True, exist_ok=True)
        review(folder)


if __name__ == '__main__':
    main()
