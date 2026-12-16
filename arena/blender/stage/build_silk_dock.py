"""SilkDock, the lacquer dance drum from Meme Duel's lantern street.

blender -b --factory-startup --python-exit-code 1 --python build_silk_dock.py
After -- pass a Studio output directory and optionally a .blend review folder.
For edited meshes, open SilkDock.blend and use -- OUTPUT --edited. Keep the three
pivots at rest, with Blender +Z up, -Y facing the camera, and the floor at 0.
"""
from math import cos, hypot, pi, radians, sin
from pathlib import Path
from struct import pack
import sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_festival_toys import PALETTE, Toy, angles, material


STUDIO = Path(__file__).resolve().parents[3] / 'unity/MemeDuel/Assets/Resources/Studio'
LIGHTS = {'Beam': '54FFBD', 'Acid': 'FFE339', 'Core': 'A4FFF1'}


def radial(a, r, z, offset=0.):
    return Vector((r*sin(a)+offset*cos(a), -r*cos(a)+offset*sin(a), z))


def drum(m):
    # Turn a single drum shell, with a recessed race between two gilt lips.
    profile = [
        (0., .745), (.032, .813), (.054, .851), (.076, .851),
        (.091, .824), (.184, .837), (.201, .872), (.221, .872),
        (.254, .852), (.277, .818), (.280, .778), (.280, .753),
        (.268, .747), (.268, .675), (.280, .665), (.280, .651),
        (.280, .624)]
    m.lathe(['Indigo', 'Bronze', 'Gold', 'Plum', 'Red', 'Bronze', 'Gold',
             'Plum', 'Red', 'Coral', 'Gold', 'Bronze', 'Plum', 'Gold',
             'Red', 'Cinnabar'], (0, 0), profile, 32)
    # Inlaid petals sit entirely outside the turning ring.
    for a in angles(12, pi/12):
        m.loft(['Bronze', 'Light'], [
            [radial(a, .809+r*k, z, x*k) for x, r in
             ((-.077, 0), (0, -.026), (.077, 0), (0, .029))]
            for z, k in ((.257, .88), (.281, 1.), (.295, .48))])


def eaves(m):
    # Glazed overlapping courses lift into points at the outer rim. The
    # silhouette opens at both ears for the moving lanterns and at the brooch.
    for degree in (-157, -125, -55, -23, 23, 55, 125, 157, 180):
        a = radians(degree)
        half = radians(12 if degree == 180 else 16)
        arc = [-1., -.74, -.36, 0., .36, .74, 1.]

        def tile(u):
            return [radial(a+half*u*(.81+.19*t),
                           .794+t*(.325-.167*abs(u)**1.65),
                           .184+.109*(1.-abs(u)**1.7)*t*t-drop)
                    for t, drop in ((.04, .08), (.95, .071), (1., .048),
                                    (1., .018), (.89, 0), (.02, 0))]

        m.loft([['Deep', 'Gold', 'Edge', 'Jade', 'Edge', 'Deep']]*(len(arc)-1),
               [tile(u) for u in arc])
        # The short folded spines echo the rolled tiles of SilkEaves.
        for side in (-1, 1):
            line = [radial(a+side*half*.43, r, z) for r, z in
                    ((.834, .186), (.967, .235), (1.069, .261))]
            m.tube(['Deep', 'Glaze'], line, [.014, .024, .018], 4)
        line = [radial(a, r, z) for r, z in
                ((.834, .199), (.957, .229), (1.079, .288),
                 (1.122, .326), (1.111, .362))]
        m.tube(['Bronze', 'Gold', 'Gold', 'Light'], line,
               [.029, .028, .039, .028, .009], 6, (cos(a), sin(a), 0))
        # A red bracket rises from the foot of the drum to the underside.
        m.tube(['Plum', 'Red', 'Gold'], [
            radial(a, r, z) for r, z in
            ((.797, .052), (.944, .072), (1.023, .123), (1.054, .213))],
            [.039, .064, .05, .035], 4, (cos(a), sin(a), 0))


def crest(m):
    # A tilted repoussé clasp keeps its lotus readable from stage and gallery.
    centre = Vector((0, -.966, .178))
    face = Vector((0, -.76, .65)).normalized()
    up = Vector((0, face.z, -face.y))
    right = Vector((1, 0, 0))

    def p(x, y, d):
        return centre+x*right+y*up+d*face

    m.loft(['Bronze', 'Gold', 'Light', 'Gold', 'Plum'], [
        [p(r*cos(a), r*sin(a), d) for a in angles(20)]
        for d, r in ((-.094, .133), (-.048, .186), (.017, .191),
                     (.033, .169), (.036, .147), (.027, .137))])
    for angle, length, width, color, depth in [
        (-63, .137, .036, 'Jade', .042), (63, .137, .036, 'Jade', .042),
        (-36, .150, .046, 'Pink', .051), (36, .150, .046, 'Pink', .051),
        (0, .181, .047, 'Bud', .066)]:
        angle = radians(angle)
        path = [(0, 0), (-width, length*.52), (0, length), (width, length*.52)]
        m.loft(['Kirsch', color], [
            [p(x*k*cos(angle)+y*sin(angle), y*cos(angle)-x*k*sin(angle)-.062, d)
             for x, y in path] for d, k in ((.023, .81), (depth, 1.), (depth+.012, .36))])
    m.tube(['Gold', 'Acid'], [p(0, -.062, z) for z in (.041, .085, .093)],
           [.029, .035, .021], 8)
    for side in (-1, 1):
        m.tube(['Bronze', 'Gold', 'Light', 'Gold', 'Gold'], [
            (x*side, y, z) for x, y, z in
            ((.094, -.951, .135), (.205, -.959, .119), (.303, -.938, .14),
             (.35, -.895, .194), (.317, -.876, .242), (.269, -.893, .229))],
            [.03, .038, .033, .034, .024, .014], 6, (0, 1, 0))


def meter(m):
    # Six comet tails and six little cut gems turn in the recessed race.
    m.joint('Meter', (0, 0, 0))
    for a in angles(6):
        m.loft('Acid', [[radial(a+.103+.843*i/8, .71+u*(1-i*.085), z)
                        for u, z in ((-.017, .271), (.017, .271),
                                     (.017, .280), (-.017, .280))]
                       for i in range(9)])
        m.loft('Beam', [[radial(a, .71+r, z, x) for x, r in
                        ((-.059, 0), (0, -.026), (.059, 0), (0, .026))]
                       for z in (.271, .280)])


def lanterns(m):
    # Curled handles frame the lanterns without entering their vertical travel.
    for side in (-1, 1):
        for end in (-1, 1):
            m.tube(['Plum', 'Gold', 'Light'], [
                (side*x, end*y, z) for x, y, z in
                ((.795, .209, .117), (.939, .202, .143),
                 (1.027, .19, .205), (1.046, .162, .266))],
                [.033, .043, .037, .017], 4, (0, 1, 0))
    m.joint('Pulse', (0, 0, 0))
    for side in (-1, 1):
        x = 1.011*side
        # Alternating rib colours, warm paper and two brass ferrules.
        shade = [(.112, .065), (.134, .11), (.191, .135), (.232, .136),
                 (.286, .118), (.309, .077)]
        m.lathe([[ink, accent]*6 for ink, accent in
                 [('Red', 'Plum'), ('Coral', 'Red'), ('Honey', 'Coral'),
                  ('Coral', 'Red'), ('Red', 'Plum')]], (x, 0), shade, 12)
        m.lathe(['Plum', 'Gold', 'Light', 'Core'], (x, 0), [
            (.301, .078), (.317, .09), (.336, .083), (.338, .043), (.357, .029)], 10)
        m.lathe(['Gold', 'Plum', 'Gold'], (x, 0), [
            (.074, .025), (.092, .063), (.105, .086), (.119, .082)], 8)
        for n in (-1, 0, 1):
            m.tube(['Gold', 'Red'], [(x, 0, .085), (x+.019*n, -.007, .051),
                   (x+.045*n, -.013, .009+.009*abs(n))], [.011, .013, .019], 4, (1, 0, 0))


def build():
    PALETTE.update(LIGHTS, Cinnabar='A5162D')
    model = Toy('SilkDock', 0)
    drum(model)
    eaves(model)
    crest(model)
    lanterns(model)
    meter(model)
    model.finish()
    for name in LIGHTS:
        material(name).name = name


def validate(root):
    """Require closed outward shells and clearance through the entire tap."""
    pivots = {obj['pivot']: obj for obj in root.children}
    assert len(root.children) == 3 and set(pivots) == {'Body', 'Pulse', 'Meter'}
    meshes = {}
    for name, obj in pivots.items():
        assert obj.matrix_basis.is_identity, f'Apply transforms on {obj.name}'
        geo = obj.data
        bm = bmesh.new()
        bm.from_mesh(geo)
        assert all(e.is_manifold and e.is_contiguous for e in bm.edges), name
        assert all(v.link_faces for v in bm.verts), name
        bm.free()
        geo.calc_loop_triangles()
        tops = .04 if name == 'Pulse' else 0
        verts = [v.co for v in geo.vertices]
        assert all(hypot(v.x, v.y) <= 1.15 and -.024 <= v.z <= .40-tops for v in verts)
        polys = [tri.vertices[:] for tri in geo.loop_triangles]
        meshes[name] = verts, polys
        for tri in geo.loop_triangles:
            assert tri.area > 1e-10 and tri.normal.length > .99, name
            points = [verts[i] for i in tri.vertices]
            if max(v.z for v in points)+tops > .281:
                # A supporting plane bounds the whole triangle, even between vertices.
                axis = sum(points, Vector()).to_2d().normalized()
                assert min(v.to_2d().dot(axis) for v in points) > .77, (name, points)
    body = BVHTree.FromPolygons(*meshes['Body'], all_triangles=True)
    assert abs(body.ray_cast((0, 0, 1), (0, 0, -1))[0].z-.28) < .00001
    points, tris = meshes['Pulse']
    for i in range(9):
        moving = BVHTree.FromPolygons([v+Vector((0, 0, .005*i)) for v in points], tris,
                                      all_triangles=True)
        assert not body.overlap(moving), ('lantern clearance', i)
    # The channel and meter are concentric. The two sloped walls stay beyond
    # this radial interval for any angle, including at their polygon midpoints.
    points, tris = meshes['Meter']
    assert all(.270 <= v.z <= .281 and hypot(v.x, v.y) < .74 for v in points)
    for tri in tris:
        a, b, c = (points[k].to_2d() for k in tri)
        axis = (a+b+c).normalized()
        assert min(p.dot(axis) for p in [a, b, c]) > .678
    assert not body.overlap(BVHTree.FromPolygons(points, tris, all_triangles=True))


def export(folder):
    root = bpy.data.objects['SilkDock']
    validate(root)
    sections = {}
    total = 0
    for obj in sorted(root.children, key=lambda o: o['pivot']):
        geo = obj.data
        for tri in geo.loop_triangles:
            mat = geo.materials[tri.material_index]
            vertices, indices = sections.setdefault((obj['pivot'], mat), ({}, []))
            nx, ny, nz = tri.normal
            for i in reversed(tri.vertices):  # Reflection into Unity Y-up reverses winding.
                x, y, z = geo.vertices[i].co
                indices.append(vertices.setdefault((x, z, y, nx, nz, ny), len(vertices)))
            total += 1
    data = bytearray(b'MDA1'+pack('<I', len(sections)))
    for (pivot, mat), (vertices, indices) in sections.items():
        for tag in (pivot, mat.name):
            assert tag.isascii() and 0 < len(tag) < 128
            data.extend(bytes([len(tag)])+tag.encode('ascii'))
        data.extend(bytes(round(max(0., min(1., v))**(1/2.2)*255) for v in mat.diffuse_color[:3]))
        data.extend(pack('<3fII', 0., 0., 0., len(vertices), len(indices)))
        for vertex in vertices:
            data.extend(pack('<6f', *vertex))
        data.extend(pack(f'<{len(indices)}I', *indices))
    print(f'SilkDock: {total} triangles, {len(sections)} sections, {len(data)} bytes', flush=True)
    assert total <= 5000
    (folder/'SilkDock.bytes').write_bytes(data)


def review(folder):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 12
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Night market')
    scene.world.color = (.36, .415, .52)
    for mat in bpy.data.materials:
        if mat.node_tree is None:
            mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = mat.diffuse_color
        bsdf.inputs['Metallic'].default_value = mat.metallic
        bsdf.inputs['Roughness'].default_value = mat.roughness
        if mat.name in LIGHTS or mat.name == 'FestHoney':
            bsdf.inputs['Emission Color'].default_value = mat.diffuse_color
            bsdf.inputs['Emission Strength'].default_value = .62
    bpy.ops.mesh.primitive_plane_add(size=50, location=(0, 0, -.003))
    bpy.context.object.data.materials.append(material('Indigo'))
    for pos, color, power, size in [((-2., -3., 5.), (1., .86, .82), 390, 3.),
                                    ((1., 2., 2.5), (.66, .9, 1.), 110, 2.5)]:
        bpy.ops.object.light_add(type='AREA', location=pos)
        light = bpy.context.object
        light.data.energy, light.data.color, light.data.size = power, color, size
        light.rotation_euler = (-light.location).to_track_quat('-Z', 'Y').to_euler()

    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 2.45
    scene.camera = cam
    for elevation, width in [(60, 148), (15, 148), (15, 768), (60, 768)]:
        a = radians(elevation)
        aim = Vector((0, 0, .193))
        cam.location = aim+6*Vector((0, -cos(a), sin(a)))
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.resolution_x = width
        scene.render.resolution_y = width if elevation == 60 else width//2
        scene.render.resolution_percentage = 100
        scene.render.filepath = str(folder/f'silk-dock-{elevation}-{width}.png')
        bpy.ops.render.render(write_still=True)
    bpy.context.preferences.filepaths.save_version = 0
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'MATERIAL'
            view.region_3d.view_distance = 3.8
            view.region_3d.view_location = aim
            view.region_3d.view_rotation = cam.rotation_euler.to_quaternion()
    scene.render.filepath = '//silk-dock-preview.png'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'SilkDock.blend'), compress=True)


def main():
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    target = Path(args[0]).resolve() if args else STUDIO
    target.mkdir(parents=True, exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        build()
    export(target)
    if len(args) > 1 and args[1] != '--edited':
        folder = Path(args[1]).resolve()
        folder.mkdir(parents=True, exist_ok=True)
        review(folder)


if __name__ == '__main__':
    main()
