"""Reef field toys. Blender -Y faces the viewer, Unity pivots are Y-up.

blender -b --factory-startup --python-exit-code 1 --python build_reef_toys.py
Optional args after -- are STUDIO [REVIEW_DIR]. Omit REVIEW_DIR for export only.
To re-export edited models, load Coral-Bay.blend and pass -- STUDIO --edited.
Edit the meshes under the named joints at rest. The material swatches are sRGB.
"""
import sys
from math import cos, sin, pi, radians, tau
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_arcade_toys import OUTPUT, PIGMENTS, Toy, X, Y, Z, ZERO, circle, pigment

PIGMENTS.update(
    Bay='005E9E', Lagoon='02B8D3', Surf='55F6F3', Sail='FAFAE8', Buoy='FA3940',
    Lemon='FFD520', Yellow='FFDD25', Butter='FFF67F', Wing='FFBB12', Feet='FF8A1C',
    Tangerine='FF7420', Smile='842123', Melon='FA4C29', Coating='FD9531',
    Mask='063253', Strap='154884', Lining='0FC2D9', Mint='98FCFF', Glass='46E3FB',
    Dusk='261739', Ink='4F162A', Oak='8E2540', Lacquer='D74539', Cherry='FB6551',
    Brass='BD4F22', Copper='E98028', Gold='FFBA33', Polished='FFE778',
    Spruce='004764', Enamel='009DB2', Seal='4CFFBE', Shell='FF906C',
    Ground='FFCF7C', Sand='F7A450', Coral='F64957', Shadow='042851',
)

# Blender joint positions. Export reuses the arcade winding and split normal checks.
TOYS = {
    'RubberDuck': (-.75, {'Body': ZERO, 'Duck': Z*.38, 'Flipper': V((.264, .022, .42))}),
    'TreasureChest': (.75, {'Body': ZERO, 'Lid': V((0., .304, .474)), 'Gem': Z*.31}),
}


def bead(toy, name, center, axis, a, b, palette, radii, sides=10):
    """An elliptical, closed solid through (depth, radius) pairs."""
    if isinstance(palette, str):
        palette = [palette]*(len(radii)-1)
    toy.revolve(name, radii, palette, sides, center, axis, a, b)


def disc(toy, name, center, axis, a, b, ink, radius, depth, sides=10):
    bead(toy, name, center, axis, a, b, ink, [(0, radius), (depth, radius)], sides)


def box(toy, name, center, a, b, axis, ink):
    corners = [center+a*i+b*j for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    toy.loft(name, [[p-axis for p in corners], [p+axis for p in corners]], [ink])


def buoy(toy):
    # Broad, scalloped water edge. The annular tube has a real hole for the duck.
    rim = [(X*x+Y*y*.947)*(.563+.025*sin(i*tau*7/28)) for i, (x, y) in enumerate(circle(28))]
    toy.loft('Tide pool', [[p*r+Z*h for p in rim] for r, h in
             ((.91, 0.), (1., .048), (.973, .074), (.894, .081))],
             ['Bay', 'Surf', 'Lagoon'], True)
    bead(toy, 'Sparkling water', ZERO, Z, X, Y*.986, ['Lagoon', 'Surf', 'Lagoon'],
         [(.073, .34), (.195, .333), (.225, .315), (.212, .282)], 18)
    n, m = 24, 10
    points, faces, colors = [], [], []
    for i in range(n):
        angle = tau*(i+.5)/n
        out = X*cos(angle)+Y*sin(angle)*.971
        for j, (x, z) in enumerate(circle(m)):
            points.append(out*(.415+.114*x) + Z*(.165+.108*z))
            a, b = i*m+j, i*m+(j+1)%m
            faces.append((a, b, (b+m) % (n*m), (a+m) % (n*m)))
            colors.append('Buoy' if ((i+2)//3) % 2 else 'Sail')
    toy.solid('Rescue ring', points, faces, colors, smooth=True)


def polished(toy):
    """Keep divergent normals at thin creases from flattening their specular lines."""
    for joint, _ in toy.joints.values():
        for obj in joint.children:
            if obj.name.split('.')[0] not in {'Lower bill', 'Smile', 'Upper bill', 'Crown curl', 'Ducktail'}:
                continue
            bm = bmesh.new()
            bm.from_mesh(obj.data)
            bm.normal_update()
            for edge in bm.edges:
                edge.smooth = edge.calc_face_angle() < radians(26)
            bm.to_mesh(obj.data)
            bm.free()
            obj.data.update()


def duck_face(toy):
    # Cant the whole expression towards the playing angle. The face remains
    # readable from the seated camera without a billboard or a screen-space decal.
    tilt = radians(39)
    face = -Y*cos(tilt)+Z*sin(tilt)
    up = Y*sin(tilt)+Z*cos(tilt)
    center = Z*.693-Y*.062
    ball = [(.304*sin(a), .304*cos(a)) for a in
            (radians(-84+i*14) for i in range(13))]
    bead(toy, 'Duckling', center, up, X, face, 'Yellow', ball, 20)
    bead(toy, 'Diving strap', center, up, X, face, ['Mask', 'Strap', 'Mask'],
         [(0., .299), (.011, .311), (.073, .304), (.084, .290)], 20)
    box(toy, 'Goggle bridge', center+up*.049+face*.301,
        X*.055, up*.026, face*.019, 'Mask')

    for s in (-1, 1):
        n = (face+X*s*.382).normalized()
        across = (X-face*s*.382).normalized()
        origin = center+face*.241+X*s*.126+up*.044
        bead(toy, 'Dive mask', origin, n, across, up,
             ['Mask', 'Lining', 'Mint', 'Mask', 'Glass', 'Mint'],
             [(-.048, .100), (.009, .135), (.059, .135), (.078, .120),
              (.078, .105), (.068, .100), (.078, .087)], 16)
        pupil = origin+n*.076-across*(s*.016)
        bead(toy, 'Wide eyes', pupil, n, across*.77, up, 'Night',
             [(-.005, .063), (.012, .068), (.021, .051)], 12)
        disc(toy, 'Catchlight', pupil+n*.018-across*.016+up*.027,
             n, across, up, 'Pearl', .019, .008, 8)
        # Buckle and soft pink cheek patches are independent raised shapes.
        cheek = center + X*(s*.233) + face*.158 - up*.101
        a = (across-face*s*.73).normalized()
        disc(toy, 'Blush', cheek, a.cross(up), a, up*.48, 'Blusher', .049, .013)
        box(toy, 'Mask buckle', center+X*(s*.297)+up*.039+face*.018,
            X*.02, up*.043, face*.024, 'Lining')

    # A broad bill with upturned corners. The dark groove follows the upper
    # and lower shells so that it reads at gameplay resolution and in profile.
    def bill(name, profile, ink):
        rings = [[center+face*f+X*(a*w)+up*(h+b*v+.093*w*a*a) for a, b in circle(20)]
                 for f, w, h, v in profile]
        toy.loft(name, rings, ink, True)

    bill('Lower bill', [(.185, .114, -.167, .044), (.288, .174, -.158, .049),
                       (.377, .134, -.157, .033), (.402, .063, -.148, .015)],
         ['Melon', 'Tangerine', 'Feet'])
    bill('Smile', [(.214, .103, -.133, .021), (.289, .178, -.13, .027),
                  (.377, .149, -.132, .021), (.409, .069, -.134, .011)], ['Smile']*3)
    bill('Upper bill', [(.18, .117, -.088, .054), (.280, .154, -.083, .057),
                       (.335, .181, -.104, .037), (.397, .136, -.114, .03),
                       (.429, .049, -.114, .014)], ['Coating', 'Feet', 'Tangerine', 'Feet'])
    for s in (-1, 1):
        disc(toy, 'Nostril', center+face*.32+X*(s*.05)-up*.064, up,
             X*.70, face, 'Smile', .015, .011, 7)

    for x, size in ((-.061, 1.), (.067, .78)):
        bulb = center+up*.265+X*x
        toy.loft('Crown curl', [[bulb+up*(k*size)+X*(a*r+k*.31)-face*(b*r+k*k*3)
                 for a, b in circle(8)] for k, r in ((-.04, .047), (.046, .074),
                 (.108, .038), (.130, .011))], ['Lemon', 'Yellow', 'Butter'], True)


def duck(toy, pivots):
    buoy(toy)
    toy.joint('Duck', pivots['Duck'])
    length = [(-.204, .083), (-.167, .202), (-.076, .301), (.009, .328),
              (.098, .306), (.172, .224), (.218, .081)]
    bead(toy, 'Float', Z*.392+Y*.035, Z, X, Y*1.11,
         ['Wing', 'Wing', 'Lemon', 'Lemon', 'Yellow', 'Yellow'], length, 18)
    toy.loft('Ducktail', [[Y*y+Z*(z+b*r*.64)+X*(a*r) for a, b in circle(9)]
             for y, z, r in ((.24, .42, .134), (.34, .51, .133),
             (.427, .55, .079), (.489, .623, .014))], ['Wing', 'Lemon', 'Butter'], True)
    duck_face(toy)
    for s in (-1, 1):
        if s > 0:
            toy.joint('Flipper', pivots['Flipper'])
        rows = [(.19, .0, .42, .061), (.314, -.012, .405, .137),
                (.40, .014, .401, .118), (.45, .068, .409, .074),
                (.486, .107, .427, .017)]
        toy.loft('Wing', [[X*(s*x)+Y*(y+a*r)+Z*(h+b*r*.77) for a, b in circle(10)]
                 for x, y, h, r in rows], ['Wing', 'Wing', 'Lemon', 'Yellow'], True)
    polished(toy)


def plate(toy, name, profile, colors):
    """Closed tray profile including the inner faces of the open chest."""
    rings = []
    for z, x, y, cut in profile:
        corners = [(-x+cut, -y), (x-cut, -y), (x, -y+cut), (x, y-cut),
                   (x-cut, y), (-x+cut, y), (-x, y-cut), (-x, -y+cut)]
        rings.append([V((a, b, z)) for a, b in corners])
    toy.loft(name, rings, colors)


def sunken_island(toy):
    shoal = [(X*x+Y*y*.872)*(.565+.023*sin(i*tau*6/24)) for i, (x, y) in enumerate(circle(24))]
    toy.loft('Island', [[p*r+Z*h for p in shoal] for h, r in
             ((0., .871), (.033, 1.), (.056, .96), (.091, .866))],
             ['Bay', 'Surf', 'Sand'])
    bead(toy, 'Sand bar', -Y*.051, Z, X, Y*.842,
         ['Sand', 'Ground'], [(.052, .522), (.085, .497), (.102, .422)], 16)
    # A five-armed sea star and washed-up coins interrupt the rigid silhouette.
    hub = V((-.262, -.365, .105))
    rays = [(X*cos(a)+Y*sin(a)*.76)*(.124 if i%2 == 0 else .058)
            for i, a in enumerate(.535+tau*j/10 for j in range(10))]
    toy.loft('Sea star', [[hub+p*r+Z*h for p in rays] for h, r in
             ((-.035, 1.), (.017, 1.), (.038, .62), (.044, .24))],
             ['Oak', 'Coral', 'Shell'])
    for i in range(5):
        disc(toy, 'Star spot', hub+rays[i*2]*.535+Z*.025, Z, X, Y, 'Ground', .0095, .014, 5)
    for x, y, z in ((.106, -.375, .092), (.211, -.37, .094), (.161, -.387, .117),
                    (.278, -.337, .108), (.481, .096, .069), (-.069, .371, .091)):
        bead(toy, 'Doubloon', V((x, y, z)), Z, X, Y,
             ['Copper', 'Polished'], [(-.023, .057), (.014, .057), (.021, .048)], 9)


def chest_base(toy):
    sunken_island(toy)
    plate(toy, 'Hollow wood case', [
        (.078, .407, .24, .038), (.115, .47, .293, .057), (.157, .47, .293, .057),
        (.175, .449, .271, .047), (.265, .455, .275, .047), (.276, .448, .268, .047),
        (.287, .456, .276, .047), (.38, .464, .283, .047), (.395, .48, .299, .047),
        (.424, .48, .299, .047), (.439, .474, .29, .047), (.455, .474, .29, .047),
        (.468, .464, .281, .047), (.468, .424, .239, .036), (.163, .402, .221, .036), (.154, .386, .204, .036),
    ], ['Spruce', 'Gold', 'Brass', 'Lacquer', 'Oak', 'Ink', 'Cherry', 'Copper', 'Polished',
        'Copper', 'Spruce', 'Dusk', 'Gold', 'Ink', 'Gold'])
    # Metal bands and amber rivets on the front and back.
    for s in (-1, 1):
        for d in (-1, 1):
            o = V((s*.306, d*.278, .268))
            box(toy, 'Gold binding', o, X*.071, Y*.027, Z*.165, 'Gold')
            box(toy, 'Turquoise leather', o+Y*d*.023, X*.046, Y*.011, Z*.155, 'Enamel')
            for h in (-.091, .091):
                disc(toy, 'Rivet', o+Z*h+Y*d*.033, Y*d, X, Z, 'Polished', .023, .011, 7)
        # The hinge pin is behind the shell so it never crosses the rising lid.
        bead(toy, 'Pin', V((s*.309, .335, .421)), X*s, Y, Z, ['Brass', 'Polished', 'Gold'],
             [(-.09, .029), (-.069, .038), (.069, .038), (.09, .029)], 10)
        box(toy, 'Knuckle', V((s*.31, .306, .386)), X*.053, Y*.041, Z*.042, 'Brass')
        bead(toy, 'Handle mount', V((s*.451, 0., .274)), X*s, Y, Z, ['Spruce', 'Polished'],
             [(-.018, .095), (.028, .095), (.042, .068)], 8)
        box(toy, 'Bail', V((s*.498, 0., .275)), X*.028, Y*.128, Z*.026, 'Gold')
    # The lock stays on the lower shell, clear of the opening lid.
    center = V((0., -.296, .342))
    bead(toy, 'Lock', center, -Y, X, Z, ['Ink', 'Brass', 'Gold', 'Polished'],
         [(-.038, .115), (.014, .137), (.046, .137), (.059, .117), (.070, .101)], 8)
    disc(toy, 'Keyhole', center-Y*.066+Z*.025, -Y, X, Z, 'Dusk', .034, .011, 10)
    toy.loft('Slot', [[center-Y*h+X*a+Z*b for a, b in
             ((-.017, .017), (.017, .017), (.025, -.054), (-.025, -.054))]
             for h in (.064, .075)], ['Dusk'])
    # Leave the central 36 cm clear for the double-sided token to spin.
    for s in (-1, 1):
        for x, y, z, r, ink in [
            (.286, .104, .365, .101, ['Brass', 'Lining', 'Mint']),
            (.270, -.086, .299, .088, ['Brass', 'Cherry', 'Shell']),
            (.355, -.006, .236, .054, ['Copper', 'Gold', 'Polished']),
            (.372, -.147, .209, .048, ['Copper', 'Gold', 'Polished']),
        ]:
            rings = [[V((x*s+a*r*k, y+b*r*k, h)) for a, b in circle(6)]
                     for k, h in ((.46, .147), (1., z-.048), (.93, z-.028), (.59, z))]
            toy.loft('Sunken jewel', rings, ink)


def arched_lid(toy):
    # Planks and ribs share one elliptical arc. The flattened lower edge of
    # the lid sits immediately above the sealing strip. Each rib is solid.
    center = Z*.524-Y*.011
    steps = 10
    arc = [pi*i/steps for i in range(steps+1)]

    def panel(name, rows, colors, planks=False):
        rings = []
        for x, radius, foot in rows:
            curve = [Y*(-cos(a)*radius)+Z*(sin(a)*radius*.87) for a in arc]
            rings.append([center+X*x+p for p in [V((0, -radius, foot))]+curve+[V((0, radius, foot))]])
        if not planks:
            toy.loft(name, rings, colors)
            return
        n = len(rings[0])
        faces = [tuple(reversed(range(n)))]
        paint = ['Oak']
        for i, ink in enumerate(colors):
            for j in range(n):
                a, b = i*n+j, i*n+(j+1)%n
                faces.append((a, b, b+n, a+n))
                paint.append(ink if i != 1 else (['Gold']+['Lacquer', 'Cherry']*5+
                             ['Gold', 'Ink'])[j])
        faces.append(tuple(range(n*(len(rings)-1), n*len(rings))))
        toy.solid(name, [p for ring in rings for p in ring], faces, paint+['Oak'])

    panel('Vault', [(-.456, .257, -.044), (-.421, .283, -.045),
          (.421, .283, -.045), (.456, .257, -.044)], ['Ink', 'Oak', 'Ink'], planks=True)
    for s in (-1, 1):
        panel('Lipped ends', [(s*x, r, h) for x, r, h in ((.413, .285, -.05),
              (.432, .301, -.05), (.462, .301, -.05), (.477, .278, -.031),
              (.477, .239, -.025), (.468, .216, -.01))],
              ['Copper', 'Gold', 'Polished', 'Gold', 'Lacquer'])
        panel('Turquoise binding', [(s*x, r, -.05) for x, r in ((.236, .291), (.247, .31),
              (.267, .31), (.345, .31), (.365, .31), (.377, .291))],
              ['Brass', 'Polished', 'Enamel', 'Polished', 'Brass'])
        for i in (1, 3, 7, 9):
            direction = -Y*cos(arc[i])+Z*sin(arc[i])
            edge = Y*sin(arc[i])+Z*cos(arc[i])
            o = center+X*s*.306-Y*cos(arc[i])*.306+Z*sin(arc[i])*.266
            disc(toy, 'Lid stud', o, direction, X, edge, 'Polished', .025, .018, 6)
    # A cut aquamarine star in a gold bezel, canted towards the duel camera.
    normal = -Y*.5+Z*sin(pi/3)
    up = Y*sin(pi/3)+Z*.5
    at = center-Y*.116+Z*.222
    bead(toy, 'Sunburst', at, normal, X, up, ['Oak', 'Brass', 'Polished', 'Gold', 'Spruce'],
         [(-.055, .157), (-.018, .174), (.007, .174), (.034, .158),
          (.035, .143), (.027, .133)], 12)
    star = [(X*x+up*y)*(.144 if i%2 == 0 else .054) for i, (x, y) in enumerate(circle(8))]
    toy.loft('Sea glass', [[at+normal*h+p*r for p in star] for h, r in
             ((.017, 1.), (.046, 1.), (.075, .65), (.083, .22))],
             ['Lining', 'Seal', 'Pearl'])


def token(toy, center):
    # The game mark is a real double-sided relief. Keep it small enough to
    # disappear completely in the shell, including while tilted towards camera.
    out = -Y*cos(radians(38))+Z*sin(radians(38))
    up = Y*sin(radians(38))+Z*cos(radians(38))
    bead(toy, 'Reef token', center, out, X, up,
         ['Copper', 'Polished', 'Gold', 'Brass', 'Gold', 'Polished', 'Copper'],
         [(-.024, .121), (-.038, .135), (-.038, .151), (-.026, .165),
          (.026, .165), (.038, .151), (.038, .135), (.024, .121)], 16)
    for side in (-1, 1):
        o = center+out*side*.024
        bead(toy, 'Diamond', o, out*side, X, up, ['Spruce', 'Seal'],
             [(-.003, .124), (.012, .124), (.022, .110)], 4)
        for x in (-.037, .037):
            eye = o+X*x+out*side*.022
            box(toy, 'Eye', eye, X*.023, up*.032, out*.005, 'Night')
            box(toy, 'Shine', eye+up*.011+out*side*.006, X*.009, up*.019, out*.003, 'Pearl')


def chest(toy, pivots):
    chest_base(toy)
    toy.joint('Lid', pivots['Lid'])
    arched_lid(toy)
    toy.joint('Gem', pivots['Gem'])
    token(toy, pivots['Gem'])


def light_studio(scene, folder):
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 17
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Reef')
    scene.world.color = (.28, .315, .449)
    bpy.ops.mesh.primitive_plane_add(size=45, location=(0., 0., -.001))
    plane = bpy.context.object
    plane.name = 'Stage'
    plane.data.materials.append(pigment('Shadow'))
    for material in bpy.data.materials:
        if not material.node_tree:
            material.use_nodes = True
        shader = material.node_tree.nodes.get('Principled BSDF')
        shader.inputs['Base Color'].default_value = material.diffuse_color
        shader.inputs['Roughness'].default_value = .31 if material.name != 'Shadow' else .7
        shader.inputs['Specular IOR Level'].default_value = .17
        if material.name in ('Gold', 'Polished', 'Brass', 'Copper'):
            shader.inputs['Metallic'].default_value = .32
        if material.name in ('Mint', 'Surf', 'Seal'):
            shader.inputs['Emission Color'].default_value = material.diffuse_color
            shader.inputs['Emission Strength'].default_value = .42
    for position, power, tint, size in [
        ((-2.2, -3.3, 5.2), 346, (1., .92, .84), 3.5),
        ((1.7, 2., 2.8), 110, (.50, .92, 1.), 2.6),
        ((-3., 2., 2.3), 68, (.34, .55, 1.), 2.6),
    ]:
        bpy.ops.object.light_add(type='AREA', location=position)
        light = bpy.context.object
        light.data.energy = power
        light.data.color = tint
        light.data.size = size
        light.rotation_euler = (-light.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = 3.22
    scene.camera = camera
    width = 1360

    def render(title, elev, azimuth, dim):
        a, b = radians(elev), radians(azimuth)
        focus = Z*(.46 if elev == 60 else .50)
        camera.location = focus + 6*V((sin(b)*cos(a), -cos(b)*cos(a), sin(a)))
        camera.rotation_euler = (focus-camera.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.resolution_x = dim
        scene.render.resolution_y = round(dim*.586)
        scene.render.resolution_percentage = 100
        scene.render.filepath = str(folder/(title+'.png'))
        bpy.ops.render.render(write_still=True)

    render('reef-60-244', 60, 0, 244)
    render('reef-24', 24, 11, width)
    # Preview the animated range without baking or changing any rest transforms.
    parts = bpy.data.objects
    lid = parts['TreasureChest Lid']
    token = parts['TreasureChest Gem']
    wing = parts['RubberDuck Flipper']
    home = token.location.copy()
    lid.rotation_euler.x = -radians(98)
    token.location.z += .52
    wing.rotation_euler.y = -radians(53)
    render('reef-open', 42, -8, width)
    lid.rotation_euler.x = wing.rotation_euler.y = 0.
    token.location = home
    render('reef-60', 60, 0, width)


def from_editor(name):
    """Read local mesh transforms and viewport pigments from a saved source."""
    toy = Toy.__new__(Toy)
    toy.name, toy.joints = name, {}
    x, joints = TOYS[name]
    for key, pivot in joints.items():
        joint = bpy.data.objects[name+' '+key]
        if not joint.matrix_world.to_3x3().is_identity or (joint.location-X*x-pivot).length > 1e-5:
            raise ValueError(f'Put {joint.name} back at rest before exporting')
        toy.joints[key] = (joint, pivot)
        for obj in joint.children:
            if obj.type != 'MESH':
                raise ValueError(f'{obj.name} must be a mesh under {joint.name}')
            if not obj.matrix_local.is_identity:
                obj.data = obj.data.copy()
                obj.data.transform(obj.matrix_local)
                obj.data.update()
            for finish in obj.data.materials:
                pigment_rgb = bytes(round(max(0., min(1., c))**(1/2.2)*255)
                                    for c in finish.diffuse_color[:3])
                PIGMENTS[finish.name] = pigment_rgb.hex()
    return toy


def main(args):
    out = Path(args[0]).resolve() if args else OUTPUT
    out.mkdir(parents=True, exist_ok=True)
    if '--edited' in args:
        for name in TOYS:
            from_editor(name).export(out)
        return
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    for name, build in (('RubberDuck', duck), ('TreasureChest', chest)):
        x, pivots = TOYS[name]
        toy = Toy(name, x)
        build(toy, pivots)
        toy.export(out)

    if len(args) > 1:
        folder = Path(args[1]).resolve()
        folder.mkdir(parents=True, exist_ok=True)
        light_studio(scene, folder)
        scene.render.filepath = '//reef-preview.png'
        for area in bpy.context.screen.areas if bpy.context.screen else []:
            if area.type == 'VIEW_3D':
                view = area.spaces.active
                view.overlay.show_overlays = False
                view.shading.color_type = 'MATERIAL'
                view.region_3d.view_distance = 3.7
                view.region_3d.view_location = Z*.46
                view.region_3d.view_rotation = V((0, .5, -.866)).to_track_quat('-Z', 'Y')
        bpy.ops.object.select_all(action='DESELECT')
        bpy.context.view_layer.objects.active = None
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Coral-Bay.blend'), compress=True)


if __name__ == '__main__':
    main(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
