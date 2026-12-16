"""Modular reef and touchable marine toys for Vịnh san hô (metres, front -Y).

blender -b --factory-startup --python-exit-code 1 --python build_reef_edge.py
Optional arguments after -- are the Studio output and a review directory.
For a hand edit, open Reef-Garden.blend, keep the empty pivots at rest and run
blender -b Reef-Garden.blend --python build_reef_edge.py -- OUTPUT --edited
Each collection holds a separate object per part, grouped by Unity pivot.
"""
import sys
from math import cos, sin, pi, tau, radians
from pathlib import Path
from struct import pack

import bpy
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_arcade_toys import Toy, PIGMENTS, OUTPUT, X, Y, Z, circle, pigment

PIGMENTS.update({
    'ReefTrench': '122445', 'ReefDeep': '145478', 'ReefRock': '247CA0',
    'ReefSlope': '39ADBD', 'ReefMist': '80E7DE', 'ReefSurf': 'B8FAFB',
    'ReefTeal': '007F85', 'ReefGrass': '11C99A', 'ReefKelp': '66EA84',
    'ReefLime': 'C0F756', 'ReefOchre': 'E2761B', 'ReefSun': 'FFB523',
    'ReefCream': 'FFF588', 'ReefShell': 'C33578', 'ReefRose': 'FF6D97',
    'ReefPeach': 'FFABAC', 'ReefSilk': 'FFDEC9', 'ReefMilk': 'FFFAE8',
    'ReefMurex': '633991', 'ReefOrchid': 'AC72E9', 'ReefLilac': 'F6C7FF',
    'ReefScarlet': 'D3363B', 'ReefRed': 'FF4E29', 'ReefOrange': 'FF8633',
    'ReefBlush': 'FF9693', 'ReefPupil': '141333', 'ReefCornea': '394494',
    'ReefSand': 'F5B265', 'ReefDune': 'FFDA8D', 'ReefWine': '8E2844',
})
LIMITS = {
    'ReefLine': (1500, (2.301, 1.251, 1.13), ('Body', 'Lights')),
    'SeaPearl': (2400, (1.10, .90, 1.03), ('Body', 'Lid', 'Pearl')),
    'ClawCrab': (2400, (1.16, .86, 1.04), ('Body', 'Left', 'Right')),
}


def export(name, folder):
    """Read artist-edited objects and collapse colours per joint into MDA1."""
    budget, limit, joints = LIMITS[name]
    sections, bounds = {}, []
    bpy.context.view_layer.update()
    for joint in joints:
        root = bpy.data.objects[name+' '+joint]
        p = root['rest']
        for obj in sorted(root.children, key=lambda x: x.name):
            mesh = obj.data
            mesh.calc_loop_triangles()
            local = obj.matrix_local
            normals = local.to_3x3().inverted().transposed()
            assert local.determinant() > 0, f'{obj.name}: apply mirrored scales'
            for tri in mesh.loop_triangles:
                assert tri.area > 1e-10, obj.name
                ink = mesh.materials[tri.material_index]
                block = sections.setdefault((joint, ink.name), (ink, p, {}, []))
                _, _, verts, indices = block
                # Mirroring Y/Z for Unity also reverses triangle winding.
                for index in reversed(tri.loops):
                    a = local @ mesh.vertices[mesh.loops[index].vertex_index].co
                    n = (normals @ mesh.corner_normals[index].vector).normalized()
                    assert n.dot((normals @ tri.normal).normalized()) > .79, obj.name
                    bounds.append((a.x+p[0], a.z+p[2], a.y+p[1]))
                    values = a.x, a.z, a.y, n.x, n.z, n.y
                    indices.append(verts.setdefault(values, len(verts)))
    data = bytearray(b'MDA1'+pack('<I', len(sections)))
    count = 0
    for (joint, ink), (mat, p, verts, indices) in sections.items():
        for label in (joint, ink):
            assert label.isascii() and len(label) < 128
            data += bytes([len(label)])+label.encode('ascii')
        data += bytes(round(max(0., min(1., x))**(1/2.2)*255) for x in mat.diffuse_color[:3])
        data += pack('<3fII', p[0], p[2], p[1], len(verts), len(indices))
        for v in verts:
            data += pack('<6f', *v)
        data += pack(f'<{len(indices)}I', *indices)
        count += len(indices)//3
    lo, hi = [V(tuple(f(axis) for axis in zip(*bounds))) for f in (min, max)]
    print(name, count, 'triangles,', len(data), 'bytes,', lo, 'to', hi, flush=True)
    assert abs(lo.y) < 1e-5 and all(v < lim for v, lim in zip(hi-lo, limit))
    assert count <= budget, (count, budget)
    (folder / (name+'.bytes')).write_bytes(data)


def finish(toy):
    for node, anchor in toy.joints.values():
        node['rest'] = tuple(anchor)
    return toy


def orb(t, label, p, size, colors, sides=8, rows=4, frame=(X, Y, Z)):
    """Round volumes with a smooth meridian and small flat poles."""
    u, v, n = frame
    sx, sy, sz = size
    rings = []
    for i in range(rows+1):
        a = (i/rows-.5)*pi*.88
        rings.append([V(p)+(u*x*sx+v*y*sy)*cos(a)+n*sz*sin(a)
                      for x, y in circle(sides)])
    if isinstance(colors, str):
        colors = [colors]*rows
    t.loft(label, rings, colors, True)


def folded(t, name, rings, bands):
    """Split curved elbows and concave caps before setting corner normals."""
    n, last = len(rings[0]), (len(rings)-1)*len(rings[0])
    faces = [tuple(reversed(range(n))), tuple(range(last,last+n))]
    paints = [bands[0],bands[-1]]
    for j, ink in enumerate(bands):
        for i in range(n):
            a, b = j*n+i, j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
            paints.append(ink)
    t.solid(name, [v for ring in rings for v in ring], faces, paints, True, inlay=True)


def tube(t, label, line, inks, sides=5, up=Y):
    pts = [V((x, y, z)) for x, y, z, _ in line]
    rings = []
    for i, p in enumerate(pts):
        r = line[i][3]
        tangent = (pts[min(i+1, len(pts)-1)]-pts[max(i-1, 0)]).normalized()
        u = tangent.cross(up).normalized()
        v = tangent.cross(u)
        assert u.length > .99
        rings.append([p+r*(u*x+v*y) for x, y in circle(sides)])
    folded(t, label, rings, inks)


def sparkle(t, p, r, u, v, colors):
    n = u.cross(v)
    t.loft('Sea glint', [[p+(x*u+y*v*1.27)*(r if i%2 == 0 else r*.36)*s+n*r*h
                          for i, (x,y) in enumerate(circle(8))]
                         for h,s in [(-.14,.8),(.04,1),(.21,.66)]], colors)


def star(t, p, r, phase, incline):
    """The five arms share one low crown and a bevelled orange foot."""
    v = V((0, cos(incline), sin(incline)))
    n = X.cross(v)
    path = [(cos(phase+i*pi/5), sin(phase+i*pi/5)) for i in range(10)]
    t.loft('Five arm sea star', [[V(p)+(X*x+v*y)*r*s*(1 if i%2==0 else .47)+n*r*h
                                 for i, (x,y) in enumerate(path)]
                                for h,s in [(-.10,.94),(.06,1.),(.24,.63)]],
           ['ReefOchre', 'ReefSun'])
    t.revolve('Starfish spot', [(r*.23,r*.22),(r*.29,r*.17)], ['ReefCream'], 6,
              V(p), n, X, v)


def sea_pearl():
    t = Toy('SeaPearl', -1.89)
    hinge = V((0,.24,.14))
    rows = [(.062, -.004), (.325, -.054), (.56, -.084), (.84, -.036), (1., .038)]
    count = 22

    def valve(label, angle, upper):
        forward = V((0, -cos(angle), sin(angle)))
        inside = X.cross(forward)*(1 if upper else -1)
        points, faces, paints = [], [], []
        # Concentric arcs widen into eleven flutes and a scalloped free edge.
        # These are real pleats on both valve faces, including the underside.
        for shell in range(2):
            for k, (r, h) in enumerate(rows):
                for j in range(count+1):
                    a = (j/count-.5)*pi
                    spread = cos(a)**.72
                    ridge = j % 2
                    flare = 1-.075*(1-ridge)*r
                    x = .48*sin(1.125*a)*flare*r
                    d = .009+(.037+.63*spread)*r*flare
                    fold = .049*ridge*r + .043*sin(a)**2*r
                    thickness = (.056+.01*ridge) if shell else 0
                    height = (h+fold+.01)*spread-thickness
                    points.append(hinge+X*x+forward*d+inside*height)

        n = count+1
        back = len(points)//2
        def add(face, paint):
            faces.append(face)
            paints.append(paint)

        for k in range(len(rows)-1):
            for j in range(count):
                i = k*n+j
                face = (i,i+1,i+n+1,i+n)
                lobe = j//2
                front = (('ReefShell','ReefRose','ReefRose','ReefPeach') if upper else
                         ('ReefShell','ReefRose','ReefPeach','ReefSilk'))
                if j%2 == 0:
                    front = ('ReefShell','ReefRose','ReefPeach','ReefSilk')
                if lobe%2 and j%2:
                    front = ('ReefMurex','ReefShell','ReefRose','ReefPeach')
                add(face, front[k])
                add(tuple(a+back for a in face), 'ReefShell' if j%2 else 'ReefRose')
        # Individual lip edges provide the bright rim of the open shell.
        edge = list(range(n))+list(range(2*n-1,back,n))
        edge += list(reversed(range(back-n,back-1))) + list(reversed(range(n,back-n,n)))
        for i, j in zip(edge, edge[1:]+edge[:1]):
            add((i,j,j+back,i+back), 'ReefRose' if min(i,j) >= back-n else 'ReefShell')
        t.solid(label, points, faces, paints, True, inlay=True)

    valve('Nacre cup', 0., False)
    t.revolve('Shell foot', [(0,.133),(.018,.158),(.055,.130)],
              ['ReefShell','ReefRose'], 12, V((0,-.095,0)))
    t.revolve('Hinge', [(-.362,.026),(-.31,.046),(.31,.046),(.362,.026)],
              ['ReefPeach','ReefShell','ReefPeach'], 8, hinge, X, Y, Z)
    for sign in (-1,1):
        orb(t, 'Hinge cushion', (sign*.145,.231,.137), (.154,.064,.062),
            ['ReefShell','ReefRose','ReefPeach'], 8, 3)

    t.joint('Lid', hinge)
    valve('Scallop fan', radians(102), True)

    pearl = V((0,-.124,.286))
    t.joint('Pearl', pearl)
    v = V((0,.82,.57236)).normalized()
    n = X.cross(v)
    # Offset the axis of the nacre. The coloured bands read as reflected
    # seawater on a sphere rather than circles facing the overhead camera.
    w = (v*.936+n*.331-X*.296).normalized()
    radial = n.cross(w).normalized()
    orb(t, 'Iridescent pearl', pearl, (.21,)*3,
        ['ReefMurex','ReefOrchid','ReefRock','ReefSlope','ReefSlope',
         'ReefMist','ReefMist','ReefSurf','ReefSurf','ReefMilk'],
        18, 10, (radial,w.cross(radial),w))
    # Hard specular inlays let the pearl read even at its smallest board scale.
    for x,z,r in [(-.072,.062,.042),(.004,.105,.019)]:
        norm = (X*x+v*z+n*.177).normalized()
        axis = v.cross(norm).normalized()
        orb(t, 'Moonstone fleck', pearl+norm*.212, (r,r,.011),
            'Pearl', 8, 2, (axis,norm.cross(axis),norm))
    sparkle(t, pearl+X*.245+v*.093+n*.08, .068, X, v, ['ReefOchre','ReefCream'])
    sparkle(t, pearl-X*.233+v*.118+n*.10, .045, X, v, ['ReefSun','ReefMilk'])
    finish(t)


def claw_crab():
    t = Toy('ClawCrab', 1.89)
    v = V((0,.722,.692)).normalized()
    n = X.cross(v)
    center = V((0,.017,.272))
    # A low, asymmetric sandbar with a luminous wet edge and an exposed star.
    edge = [(x*(1+.09*y), y*(1-.1*x)) for x,y in circle(14)]
    t.loft('Sandbar', [[V((x*w,y*d,h)) for x,y in edge]
                        for w,d,h in [(.39,.401,0),(.457,.468,.029),
                                      (.445,.462,.061),(.42,.437,.066)]],
           ['ReefDeep','ReefSlope','ReefMist'], True)
    t.loft('Beach', [[V((x*w-.012,y*d+.024,h)) for x,y in edge]
                     for w,d,h in [(.404,.39,.064),(.359,.353,.092)]], ['ReefDune'], True)
    star(t, (.068,-.312,.093), .109, .54, 0.)
    for s in (-1, 1):
        for i, (x,y) in enumerate([(.322,-.248),(.405,.047),(.273,.286)]):
            base = (.184*s,.65*y,.201)
            knee = ((x-.016)*s,y*.85,.169+i*.026)
            end = (x*s,y,.065)
            tube(t, 'Crab foot', [(*base,.034),(*knee,.058),(*end,.015)],
                 ['ReefRed','ReefOrange'], 5, up=V((y,-x*s,0)).normalized())
    orb(t, 'Carapace', center, (.285,.226,.195),
        ['ReefWine','ReefScarlet','ReefRed','ReefRed','ReefOrange'], 12, 5, (X,v,n))

    def face(x, z, extra=0.):
        depth = .195*(1-(x/.285)**2-(z/.226)**2)**.5
        return center+X*x+v*z+n*(depth+extra)
    for s in (-1,1):
        eye = center+X*(s*.115)+v*.133+n*.167
        orb(t, 'Cream eyestalk', eye, (.095,.108,.091), 'ReefMilk', 9, 4, (X,v,n))
        gaze = eye+n*.061-X*(s*.003)
        orb(t, 'Indigo eye', gaze, (.067,.079,.053),
            ['ReefCornea','ReefPupil','ReefPupil'], 9, 3, (X,v,n))
        orb(t, 'Eye catchlight', gaze-X*.018+v*.024+n*.049, (.022,.026,.013),
            'Pearl', 6, 2, (X,v,n))
        orb(t, 'Blush', face(s*.151,-.015,.002), (.05,.025,.019),
            'ReefBlush', 7, 2, (X,v,n))
    mouth = [(-.061,-.013),(-.043,-.042),(0,-.056),(.043,-.042),(.061,-.013)]
    tube(t, 'Smile', [(*face(x,z,.006), .015) for x,z in mouth], ['ReefPupil']*4, 6, n)
    for s in (-1,1):
        anchor = V((.205*s,-.057,.245))
        t.joint('Left' if s < 0 else 'Right', anchor)
        tube(t, 'Claw wrist', [(*anchor,.053),(.34*s,-.149,.286,.079),
                              (.396*s,-.126,.438+.043*s,.066)], ['ReefScarlet','ReefOrange'], 7)
        # The outer finger wraps behind the shorter thumb. Its curved bite is
        # cut through the entire mitten and stays visible from the game camera.
        claw = V((.396*s,-.114,.503+.043*s))
        outline = [(-.073,-.133),(-.139,-.067),(-.154,.017),(-.123,.073),
                   (-.082,.105),(-.069,.051),(-.027,.027),(.016,.054),
                   (.023,.102),(-.032,.172),(-.006,.194),(.071,.177),(.139,.111),
                   (.158,.016),(.128,-.087),(.055,-.137)]
        rings = [[claw+s*X*x*r+v*z*r+n*h for x,z in outline]
                 for h,r in [(-.081,.77),(-.038,1.),(.042,1.),(.093,.79)]]
        folded(t, 'Snapping pincer', rings, ['ReefWine','ReefScarlet','ReefRed'])
        for x,z,r in [(.072,.068,.025),(.096,.007,.013)]:
            orb(t, 'Claw freckle', claw+X*s*x+v*z+n*.094, (r,.78*r,.009),
                'ReefSilk', 6, 2, (X,v,n))
    finish(t)


def reef_line():
    t = Toy('ReefLine', 0.)
    outline = [(-1.15,-.476),(-.884,-.548),(-.461,-.515),(.175,-.558),
               (.817,-.49),(1.15,-.476),(1.15,.525),(.334,.56),(-.481,.514),(-1.15,.525)]
    t.loft('Shelf', [[V((x*s,y*s,h)) for x,y in outline]
                     for h,s in [(0.,1.),(.171,1.),(.24,.942)]],
           ['ReefTrench','ReefDeep'])

    def rock(x,y,w,d,z,h,spin,inks):
        ring = [(cos(a)*(1+.09*sin(a*3+.81)),sin(a)) for a in [i*tau/7+spin for i in range(7)]]
        t.loft('Basalt', [[V((x+dx*w*r,y+dy*d*r,z+(e+.06*dx)*h)) for dx,dy in ring]
                          for r,e in [(.88,0.),(1.,.51),(.76,.83),(.52,1.)]], inks)
    for i, site in enumerate([(-.798,.082,.333,.386,.15,.412),(-.413,-.239,.339,.289,.178,.319),
                              (-.181,.229,.369,.288,.181,.394),(.22,-.09,.447,.394,.145,.372),
                              (.753,.181,.348,.368,.16,.475),(.814,-.282,.313,.221,.171,.263)]):
        rock(*site, i*.75, ['ReefDeep','ReefRock','ReefSlope' if i%2 else 'ReefRock'])

    # A coral thicket with thick forks. The tips are warm to hold their colour
    # against dark blue water, while the rock shelf meets the next module.
    def branch(line):
        tube(t, 'Staghorn coral', line, ['ReefShell']+['ReefRed']*(len(line)-3)+['ReefPeach'])
    branch([(-.645,.125,.385,.109),(-.596,.121,.705,.094),(-.599,.165,.922,.068),
            (-.667,.216,1.112,.067),(-.672,.224,1.168,.038)])
    branch([(-.596,.119,.618,.063),(-.815,.096,.726,.065),(-.919,.144,.962,.067),
            (-.92,.145,1.016,.029)])
    branch([(-.598,.142,.875,.062),(-.442,.161,.921,.067),(-.343,.082,1.121,.063),
            (-.34,.076,1.185,.031)])
    branch([(-.46,.147,.916,.049),(-.481,.302,1.102,.055),(-.481,.31,1.154,.028)])
    branch([(-.848,.12,.793,.046),(-1.014,.172,.804,.062),(-1.04,.205,.916,.051),
            (-1.04,.207,.955,.027)])
    branch([(-.654,.129,.68,.071),(-.482,-.078,.72,.069),(-.39,-.148,.802,.064),
            (-.374,-.155,.851,.026)])
    # Flared sponge tubes include the dark throat and rolled lip.
    for x,y,height,size in [(.511,.105,.885,.129),(.763,.202,1.061,.156),
                            (.872,-.047,.738,.121),(.614,-.18,.694,.093)]:
        rings = [[V((x+u*r*size,y+v*r*size-.13*(z-.4),z+.03*v))
                  for u,v in circle(7)] for z,r in [(.36,1.07),(height-.121,.83),
                  (height-.039,1.07),(height,1.),(height-.011,.62),(height-.113,.52)]]
        t.loft('Amethyst sponge', rings, ['ReefMurex','ReefOrchid','ReefPeach',
                                        'ReefLilac','ReefTrench'])
    star(t, (.167,-.104,.517), .261,.262,.25)
    star(t, (-.443,-.281,.504), .134,-.137,.22)

    for x,y,h in [(-.892,-.035,.54),(-.964,-.116,.514),(-.798,-.067,.574)]:
        orb(t, 'Sea foam', (x,y,h), (.044,.054,.039), ['ReefMist','ReefSurf'], 5,2)

    # Lights is the batched flexible joint. Its local height drives the amount
    # of bending, leaving the kelp rooted in the reef when the current changes.
    t.joint('Lights', V((0.,0.,.26)))
    def frond(x,y,z,h,dx,dy,w,phase,c):
        rings = []
        for u,width in [(0.,.27),(.31,.88),(.593,1.),(.845,.73),(1.,.067)]:
            mid = V((x+dx*u+.062*sin(phase+u*5.67), y+dy*u,z+h*u))
            rings.append([mid+w*width*p for p in (-X, -.412*Y, X, .24*Y)])
        t.loft('Wave kelp', rings, ['ReefTeal','ReefGrass',c,'ReefLime'])
    for i, (rx,ry,h,dx,dy,w) in enumerate([
            (.073,.259,.804,-.26,.032,.108),(.19,.283,.964,.063,.026,.118),
            (.313,.323,.584,.146,.104,.079),(-.905,-.279,.478,-.156,-.011,.09),
            (-.852,-.291,.394,.158,-.152,.071),(.965,-.241,.444,.114,.115,.076)]):
        frond(rx,ry,.279,h,dx,dy,w,i*1.63,'ReefKelp' if i%2 else 'ReefGrass')
    for x,y,z,r in [(-.104,.099,.949,.049),(-.009,.123,1.115,.034),
                    (-.089,.142,1.207,.031),(.946,.115,.945,.045)]:
        orb(t, 'Air bubble', (x,y,z), (r,)*3, ['ReefMist','ReefSurf'], 5,2)
    finish(t)


def review(folder):
    folder.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 10
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 3
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Water')
    scene.world.color = (.27,.37,.44)
    bpy.ops.mesh.primitive_plane_add(size=50, location=(0,0,-.004))
    deck = bpy.context.object
    deck.name = 'Lagoon preview'
    deck.data.materials.append(pigment('ReefTrench'))
    for m in bpy.data.materials:
        if not m.node_tree:
            m.use_nodes = True
        bsdf = m.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = m.diffuse_color
        bsdf.inputs['Roughness'].default_value = .33
        if m.name in ('ReefMilk','ReefCream','ReefSurf'):
            bsdf.inputs['Emission Color'].default_value = m.diffuse_color
            bsdf.inputs['Emission Strength'].default_value = .34
    for xyz, color, power, size in [((-2., -3., 5.), (1., .85, .78), 365, 3.),
                                    ((2., 2., 2.8), (.66, .91, 1.), 178, 2.3)]:
        bpy.ops.object.light_add(type='AREA', location=xyz)
        lamp = bpy.context.object
        lamp.data.energy = power
        lamp.data.color = color
        lamp.data.size = size
        lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 5.26
    scene.camera = cam
    for elevation, width in [(60,340), (25,1580), (60,1580)]:
        angle = radians(elevation)
        aim = V((0,0,.44))
        cam.location = aim + 7.*V((0,-cos(angle),sin(angle)))
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.resolution_x = width
        scene.render.resolution_y = round(width*.343)
        scene.render.resolution_percentage = 100
        scene.render.filepath = str(folder/f'reef-edge-{elevation}-{width}.png')
        bpy.ops.render.render(write_still=True)
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'MATERIAL'
            view.region_3d.view_distance = 5.8
            view.region_3d.view_location = (0.,0.,.434)
            view.region_3d.view_rotation = cam.rotation_euler.to_quaternion()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    scene.render.filepath = '//reef-edge-preview.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Reef-Garden.blend'), compress=True)


def main(args):
    out = Path(args[0]).resolve() if args else OUTPUT
    out.mkdir(parents=True, exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        reef_line()
        sea_pearl()
        claw_crab()
    for name in LIMITS:
        export(name, out)
    if len(args) > 1 and '--edited' not in args:
        review(Path(args[1]).resolve())


if __name__ == '__main__':
    main(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
