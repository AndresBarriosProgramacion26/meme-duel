"""Vịnh san hô • sculpted scallop pedestal. Blender metres. Front -Y becomes Unity -Z.

    blender -b --factory-startup -P build_coral_dock.py -- STUDIO REVIEW
    blender -b REVIEW/CoralDock.blend -P build_coral_dock.py -- STUDIO --edited

Body carries the shell and lagoon, Meter turns around the up axis, and Pulse
rises 4 cm. Edit child meshes or viewport colours and leave the empties at rest.
"""

import sys
from math import cos, sin, radians, tau, hypot
from pathlib import Path
from struct import pack

import bmesh
import bpy
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_arcade_toys import Toy, PIGMENTS, OUTPUT, Z, ZERO, pigment
from build_reef_edge import tube, orb

PIGMENTS.update({
    'Trench': '141A49', 'Indigo': '293179', 'Abyss': '094969',
    'Deep': '006B8A', 'Tide': '009EAB', 'Lagoon': '0DCACA',
    'Glaze': '4FEBD7', 'Spray': '96FCDE', 'Foam': 'E8FFF8',
    'Core': 'BAFFF4', 'Acid': '62FFEE',
    'Claret': '7A2357', 'Rose': 'CB466B', 'Guava': 'F57870',
    'Peach': 'FFAB88', 'Silk': 'FFD2AB', 'Cream': 'FFEFCC',
    'Carmine': 'CE193F', 'Hibiscus': 'FF3351', 'Tip': 'FF8D7C',
    'Amber': 'D74307', 'Orange': 'FF7211', 'Mango': 'FFAE22',
    'Custard': 'FFE290', 'Frond': '008573', 'Jade': '13C889',
    'Lime': '92EB50', 'Opal': '91E6FF', 'Moon': 'FFF9F2',
})


def ray(degrees):
    a = radians(degrees)
    return V((sin(a), -cos(a), 0))


def band(dock, name, sections, inks, smooth=True):
    """Close the profile on itself to leave a true circular opening."""
    steps = len(sections)
    n = len(sections[0])
    faces, colors = [], []
    for i in range(steps):
        for j in range(n):
            a, b = i*n+j, i*n+(j+1) % n
            faces.append((a, b, (b+n) % (steps*n), (a+n) % (steps*n)))
            colors.append(inks[i][j])
    dock.solid(name, [p for row in sections for p in row], faces, colors, smooth, inlay=smooth)


def base(dock):
    # An undercut foot, luminous tidal seam, then a broad overhanging blue shelf.
    dock.revolve('Tidal shelf', [(0, .823), (.036, .918), (.070, .937), (.090, .942),
                 (.114, .942), (.127, .914), (.157, .951), (.184, .987), (.223, .946)],
                 ['Trench', 'Indigo', 'Deep', 'Acid', 'Deep', 'Trench', 'Abyss', 'Tide'], 32)
    for a in range(0, 360, 90):
        r = ray(a)
        t = Z.cross(r)
        p = r*.958+Z*.146
        for h, w, ext, color in ((.076, .112, .031, 'Trench'), (.050, .073, .046, 'Beam')):
            dock.loft('Enamel lozenge', [[p+r*d+s*k for s in (t*w, Z*h, -t*w, -Z*h)]
                      for d, k in ((-.04, 1), (ext*.7, 1), (ext, .80))], [color, color])


def lagoon(dock):
    # The flat glass face includes its reflections in the tessellation.
    # Recess the dark rotating channel so the current floats clear of its base.
    steps = 48
    pts, faces, colors = [], [], []
    for i in range(steps):
        a = tau*i/steps
        swell = .027*cos(3*a+.59)+.019*sin(5*a)
        for r, h in ((.818, .172), (.821, .273), (.790, .264), (.692, .264),
                     (.666+swell*.35, .280), (.616+swell, .280), (.567+swell, .280)):
            pts.append(V((r*cos(a), r*sin(a), h)))
    n = len(pts)//steps
    for i in range(steps):
        gleam = i in (1, 2, 8, 9, 10, 11, 12, 24, 25, 32, 33, 34, 35, 41, 42)
        for j, ink in enumerate(('Abyss', 'Glaze', 'Deep', 'Tide',
                                 'Spray' if gleam else 'Lagoon', 'Glaze' if gleam else 'Lagoon')):
            a = i*n+j
            faces.append((a, a+1, (a+1+n) % len(pts), (a+n) % len(pts)))
            colors.append(ink)
    faces.extend((tuple(range(0, len(pts), n)), tuple(range(n-1, len(pts), n))))
    dock.solid('Lagoon glass', pts, faces, colors+['Abyss', 'Lagoon'])


def shell(dock):
    # Nine broad radiating ribs. The outer return draws in at the back to
    # form the small hinge and flared ears of a scallop, beside the staghorns.
    ribs = []
    for i in range(55):
        a = (i-27)*23/6
        fold = (0, .55, .90, 1., .90, .55)[i % 6]
        width = .985+.135*fold+.012*sin(radians(a))**2
        ribs.append((a, width, fold, 0.))
    ears = [(111, .955, .42), (118, .945, .72), (126, .940, .25),
            (131, 1.07, .49), (136, 1.081, .83), (143, .986, .56),
            (150, .949, .13), (161, .989, .69), (170, 1.03, .83)]
    ribs.extend((a, w, f, 1.) for a, w, f in ears)
    ribs.append((180, 1.046, .22, 1.))
    ribs.extend((-a, w, f, 1.) for a, w, f in reversed(ears))
    rows, inks = [], []
    for i, (a, w, f, rear) in enumerate(ribs):
        reach = w-.805
        # Lower the middle flute into a saddle for the large sea star.
        h = .278+(.037 if abs(a) < 11.5 else .063)*f-.013*rear
        # A folded ridge runs from the lagoon lip to a rolled pale free edge.
        profile = [(.795, .193), (.795, .277), (.822, .296), (.866, .294+.018*f),
                   (.805+reach*.73, h), (w-.023, h+.006), (w, h-.014),
                   (w-.012, .227+.03*f), (.871, .161)]
        rows.append([ray(a)*r+Z*z for r, z in profile])
        bright = (f+ribs[(i+1) % len(ribs)][2])*.5
        nacre = 'Cream' if bright > .92 else 'Silk' if bright > .54 else 'Peach'
        lip = 'Silk' if bright > .58 else 'Peach'
        inks.append(['Claret', 'Cream', 'Silk', nacre, lip, 'Silk', 'Guava',
                     'Rose' if bright > .45 else 'Claret', 'Claret'])
    band(dock, 'Fluted nacre', rows, inks)
    # A pair of team-coloured gems sit in the troughs visible over the shoulder.
    for a in (-57.5, 57.5):
        r = ray(a)
        t = Z.cross(r)
        for h, w, d, ink in ((.334, .102, .074, 'Claret'), (.354, .081, .054, 'Beam')):
            dock.loft('Shell inlay', [[r*.966+Z*z+s*k for s in (t*w, r*d, -t*w, -r*d)]
                      for z, k in ((.271, 1), (h-.018, 1), (h, .76))], [ink, ink])


def starfish(dock, angle, offset, h, scale, spin):
    """Sculpt the five arms with raised midribs and tapering, bevelled tips."""
    r = ray(angle)
    u = Z.cross(r)
    v = (-r+Z*.018).normalized()
    n = u.cross(v)
    c = r*offset+Z*h
    pts, faces, colors = [], [], []
    for i in range(5):
        theta = radians(spin)+i*tau/5
        d = u*cos(theta)+v*sin(theta)
        t = n.cross(d)
        for x, y, z in ((.925, -.107, .154), (1., 0, .166), (.925, .107, .154),
                        (.383, .278, .145)):
            pts.extend([c+scale*((d*x+t*y)*k+n*j)
                        for k, j in ((.91, -.17), (1., 0.), (.94, z))])
    for i in range(20):
        a, b = i*3, ((i+1) % 20)*3
        for j, ink in enumerate(('Amber', 'Orange')):
            faces.append((a+j, b+j, b+j+1, a+j+1))
            colors.append(ink)
    faces.append(tuple(range(0, 60, 3)))
    colors.append('Amber')
    pts.append(c+scale*.343*n)
    for i in range(20):
        a, b = i*3+2, ((i+1) % 20)*3+2
        faces.append((a, b, 60))
        colors.append('Mango' if i % 4 in (1, 2) else 'Orange')
    dock.solid('Ochre sea star', pts, faces, colors)
    for i in range(5):
        a = radians(spin)+i*tau/5
        p = c+scale*((u*cos(a)+v*sin(a))*.45+n*.230)
        dock.revolve('Star freckles', [(-.072*scale, .092*scale), (.055*scale, .074*scale)],
                     ['Custard'], 5, p, n, u, v)
    dock.revolve('Star crown', [(.243*scale, .19*scale), (.369*scale, .135*scale)],
                 ['Custard'], 7, c, n, u, v)


def coral(dock, angle, size, lean):
    # The branches fork radially and upward, readable from above and at the side.
    r = ray(angle)
    t = Z.cross(r)
    root = r*.882+Z*.246

    def twig(line):
        path = []
        for side, reach, h, w in line:
            p = root+size*(t*(side+lean*reach)+r*reach+Z*(h*.72))
            path.append((*p, w*size))
        tube(dock, 'Staghorn', path, ['Carmine']+['Hibiscus']*(len(line)-3)+['Tip'], 6,
             up=(r-Z*1.8).normalized())

    twig([(0, 0, 0, .057), (.006, .086, .102, .045), (-.013, .153, .128, .036),
          (.010, .232, .156, .033), (.011, .247, .160, .022)])
    twig([(0, .058, .076, .040), (-.109, .09, .115, .036), (-.134, .182, .150, .032),
          (-.129, .199, .156, .019)])
    twig([(.0, .118, .114, .035), (.082, .135, .137, .031), (.102, .192, .160, .027),
          (.098, .206, .163, .015)])
    twig([(-.114, .115, .124, .029), (-.182, .114, .138, .026), (-.21, .16, .15, .023),
          (-.215, .172, .154, .015)])
    twig([(0, .055, .076, .035), (.158, .051, .107, .030), (.186, .118, .130, .027),
          (.181, .132, .137, .017)])


def weed(dock, angle, lean, scale):
    r, t = ray(angle), Z.cross(ray(angle))
    root = r*.875+Z*.241
    for i, (d, length, width) in enumerate(((-.101, .209, .049), (.041, .232, .053),
                                           (.155, .178, .052))):
        rows = []
        for s, w, bend, h in ((0., .33, 0., 0.), (.43, .93, -.019, .089),
                              (.72, .95, .017, .139), (1., .074, .012, .148)):
            p = root+scale*(t*lean*(s*d+bend)+r*length*s+Z*h)
            rows.append([p+width*scale*w*point for point in (t, Z*.36, -t, -Z*.41)])
        dock.loft('Ribbon kelp', rows, ['Frond', 'Jade', 'Lime' if i != 1 else 'Jade'])


def meter(dock):
    dock.joint('Meter')
    rows, inks = [], []
    for i in range(64):
        r = ray(i*360/64)
        wave = i % 16
        # Four longer pearl-white strokes show current direction as the ring turns.
        half = .014 if wave < 12 else (.018, .027, .034, .022)[wave-12]
        rows.append([r*(.734+offset)+Z*h for offset, h in
                     ((-half, .269), (-half, .280), (half, .280), (half, .269))])
        color = 'Acid' if wave < 11 else 'Core'
        inks.append([color]*4)
    band(dock, 'Current', rows, inks, False)


def pearls(dock):
    dock.joint('Pulse')
    for a, d, h, r in ((-34.5, 1.015, .301, .058), (34.5, 1.015, .301, .058),
                       (-80.5, 1.015, .301, .058), (80.5, 1.015, .301, .058),
                       (180, 1.013, .289, .071), (172, 1.0, .298, .047),
                       (-172, 1., .298, .047)):
        orb(dock, 'Tide pearl', ray(a)*d+Z*h, (r, r, r),
            ['Deep', 'Opal', 'Moon', 'Foam'], 8 if r > .05 else 6, 4)


def build():
    dock = Toy('CoralDock', 0.)
    base(dock)
    lagoon(dock)
    shell(dock)
    starfish(dock, 0, .959, .333, .163, -77)
    starfish(dock, -149, .941, .296, .111, -108)
    coral(dock, 116, 1., .031)
    coral(dock, -117, .91, -.17)
    weed(dock, 101, -1, 1.)
    weed(dock, -99, 1, .96)
    weed(dock, 150, 1, .94)
    meter(dock)
    pearls(dock)

def export(output):
    sections, bounds, clearance = {}, [], []
    bpy.context.view_layer.update()
    for joint in ('Body', 'Meter', 'Pulse'):
        root = bpy.data.objects['CoralDock '+joint]
        assert root.matrix_world.is_identity and root.children, joint
        for obj in sorted(root.children, key=lambda o: o.name):
            mesh = obj.data
            bm = bmesh.new()
            bm.from_mesh(mesh)
            assert all(e.is_contiguous for e in bm.edges) and bm.calc_volume(signed=True) > 0, obj.name
            bm.free()
            mesh.calc_loop_triangles()
            tr = obj.matrix_local
            assert tr.determinant() > 0, obj.name
            normals = tr.inverted().transposed().to_3x3()
            for tri in mesh.loop_triangles:
                assert tri.area > 1e-10, obj.name
                ink = mesh.materials[tri.material_index]
                _, vertices, indices = sections.setdefault((joint, ink.name), (ink, {}, []))
                axis = (normals @ tri.normal).normalized()
                # Y/Z reflection for Unity reverses the face winding.
                pts = []
                for loop in reversed(tri.loops):
                    p = tr @ mesh.vertices[mesh.loops[loop].vertex_index].co
                    n = (normals @ mesh.corner_normals[loop].vector).normalized()
                    assert n.dot(axis) > .75, (obj.name, n.dot(axis))
                    key = p.x, p.z, p.y, n.x, n.z, n.y
                    indices.append(vertices.setdefault(key, len(vertices)))
                    bounds.append(key[:3])
                    pts.append(p)
                # The entire projected face, including any chord cutting inside
                # the rim, must stay outside the central cylinder at full lift.
                top = max(p.z for p in pts)+(.04 if joint == 'Pulse' else 0.)
                assert top <= .400001, (obj.name, top)
                if top > .281:
                    radial = sum(pts, ZERO.copy())
                    radial.z = 0.
                    radial.normalize()
                    inner = min(radial.dot(p) for p in pts)
                    assert inner >= .770, (obj.name, inner)
                    clearance.append(inner)

    data = bytearray(b'MDA1'+pack('<I', len(sections)))
    tris = 0
    for (joint, name), (mat, vertices, indices) in sections.items():
        for tag in (joint, name):
            assert tag.isascii() and len(tag) < 128
            data += bytes([len(tag)])+tag.encode('ascii')
        data += bytes(round(max(0., min(1., c))**(1/2.2)*255) for c in mat.diffuse_color[:3])
        data += pack('<3fII', 0., 0., 0., len(vertices), len(indices))
        for values in vertices:
            data += pack('<6f', *values)
        data += pack(f'<{len(indices)}I', *indices)
        tris += len(indices)//3
    lo, hi = [tuple(fn(v) for v in zip(*bounds)) for fn in (min, max)]
    radius = max(hypot(x, z) for x, y, z in bounds)
    print(f'CoralDock {tris} triangles, {len(sections)} sections, {len(data)} bytes. '
          f'Unity bounds {lo} to {hi}, radius {radius:.7f}, clearance {min(clearance):.7f}', flush=True)
    assert tris <= 5000 and radius <= 1.15 and lo[1] >= -.024
    (output/'CoralDock.bytes').write_bytes(data)


def review(folder, quick):
    folder.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 4 if quick else 20
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 3
    scene.render.use_persistent_data = True
    scene.view_settings.view_transform = 'Standard'
    scene.world = bpy.data.worlds.new('Sea air')
    scene.world.color = (.25, .31, .41)
    scene.render.image_settings.file_format = 'PNG'
    scene.render.resolution_percentage = 100
    bpy.ops.mesh.primitive_plane_add(size=18, location=(0, 0, -.003))
    bpy.context.object.name = 'Backdrop for review'
    bpy.context.object.data.materials.append(pigment('Trench'))
    for mat in bpy.data.materials:
        if mat.node_tree is None:
            mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = mat.diffuse_color
        bsdf.inputs['Roughness'].default_value = .23 if mat.name in ('Opal','Foam','Moon','Lagoon') else .38
        if mat.name in ('Acid', 'Core', 'Beam'):
            bsdf.inputs['Emission Color'].default_value = mat.diffuse_color
            bsdf.inputs['Emission Strength'].default_value = .58
    for pos, color, power, size in (((-2.3, -3.2, 4.8), (1., .84, .77), 335, 3.2),
                                    ((2.5, 2.2, 3.), (.5, .83, 1.), 170, 2.4)):
        bpy.ops.object.light_add(type='AREA', location=pos)
        lamp = bpy.context.object
        lamp.data.energy, lamp.data.size, lamp.data.color = power, size, color
        lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 2.4
    for elevation in (15, 60):
        a = radians(elevation)
        aim = V((0, 0, .18))
        cam.location = aim+V((0, -cos(a), sin(a)))*5
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z', 'Y').to_euler()
        for px in ((540,) if quick else (138, 1050)):
            scene.render.resolution_x = px
            scene.render.resolution_y = px if elevation == 60 else round(px*.53)
            scene.render.filepath = str(folder/f'coral-dock-{elevation}-{px}.png')
            bpy.ops.render.render(write_still=True)
    if quick:
        return
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'MATERIAL'
            view.region_3d.view_distance = 3.06
            view.region_3d.view_location = (0., 0., .18)
            view.region_3d.view_rotation = cam.rotation_euler.to_quaternion()
    scene.render.filepath = '//coral-dock-preview.png'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'CoralDock.blend'), compress=True)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    out = Path(args[0]).resolve() if args else OUTPUT
    out.mkdir(parents=True, exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        build()
    export(out)
    if len(args) > 1 and '--edited' not in args:
        review(Path(args[1]).resolve(), '--quick' in args)
