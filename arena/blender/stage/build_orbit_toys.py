"""Articulated toys for the orbital station. Blender metres, camera from -Y.

blender -b --factory-startup --python-exit-code 1 --python build_orbit_toys.py
After -- supply OUTPUT and optionally REVIEW for the editable source and renders.
Repack hand edits with blender -b Orbital-Station.blend --python-exit-code 1
--python build_orbit_toys.py -- OUTPUT --edited. Keep rest poses on the named
empties, apply transforms on their meshes. Pigments use viewport diffuse colours.
"""

from math import cos, sin, radians, pi, tau
from pathlib import Path
import sys

import bpy

# Keep the smooth normals, material encoding and dimensions consistent with
# the other round props. This script lives next to the arcade builder.
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_arcade_toys import (OUTPUT, PIGMENTS, Toy, X, Y, Z,
                               circle, patch, pigment, ribbon)
sys.path.pop(0)

PIGMENTS.update(
    Core='A4FFF1', Home='54FFBD', OrbitIce='67EDFA', OrbitIvory='EAF5FF',
    OrbitSteel='3861A3', OrbitNavy='29355F', OrbitGold='FFB848',
    OrbitCoral='FF8160', OrbitMoon='7356AA', OrbitChrome='9599EC',
    OrbitIndigo='3F27A6', OrbitMint='9DFF4B', OrbitFrog='30CC67',
    OrbitRed='F53230', OrbitAmber='FF731D', OrbitShade='941C49',
    OrbitAzure='087ACC', OrbitSky='31C9FD', OrbitGlow='FFF88D',
    OrbitRose='FF76AA', OrbitFloor='192547'
)

PIVOTS = {'Saucer': ('Body', 'Ray', 'Ship', 'Ring'),
          'MiniRocket': ('Body', 'Rocket', 'Fire')}


def star(toy, at, a, b, normal, radius, ink):
    # Four-point glints stay visible as the camera orbits the lacquer.
    points = [a*x+b*y for x,y in circle(8)]
    toy.loft('Flash', [[at + normal*h + s*radius*p*(1 if i%2==0 else .33)
                        for i,p in enumerate(points)]
                       for h,s in ((-.044,.63),(.002,1),(.008,.72))], [ink, ink])


def saucer():
    t = Toy('Saucer', -.74)
    t.revolve('Landing loop', [(0,.258),(.022,.293),(.066,.304),(.082,.281),
                               (.082,.254),(.068,.213),(.057,.180)],
              ['OrbitNavy','Beam','OrbitSteel','OrbitChrome','OrbitIndigo','Night'], 16)
    t.joint('Ray', Z*.06)
    # The emitter can stretch by up to 2.4x towards the rising ship.
    t.revolve('Capture beam', [(0,.195),(.031,.190),(.048,.158),(.095,.145),
                               (.107,.132),(.167,.101),(.216,.096)],
              ['OrbitIce','Core','OrbitSky','Core','OrbitIce','Core'], 12, Z*.06)

    ship = Z*.43
    t.joint('Ship', ship)
    t.revolve('Hull', [(.235,.095),(.253,.148),(.279,.148),(.305,.264),(.362,.395),
                       (.405,.407),(.495,.372),(.520,.326),(.491,.266)],
              ['OrbitNavy','Core','OrbitSteel','OrbitNavy','OrbitMoon','OrbitIndigo',
               'OrbitSteel','Night'], 20)

    # A polished outer shell around the pilot rather than a transparent disc.
    # The tilted bubble leaves a genuine opening at the eye line.
    tilt = radians(42)
    front = -Y*cos(tilt)+Z*sin(tilt)
    up = Y*sin(tilt)+Z*cos(tilt)
    p = Z*.695 - Y*.032
    t.revolve('Bubble', [(-.307,.055),(-.284,.152),(-.213,.249),(-.12,.300),
                         (-.026,.321),(.028,.323),(.059,.305),(.061,.286),(.033,.263)],
              ['OrbitSteel','OrbitSteel','OrbitAzure','OrbitSky','OrbitIce','Pearl',
               'OrbitAzure','Night'], 22, p, front, X, up*.98)
    t.revolve('Visitor', [(-.207,.105),(-.164,.160),(-.088,.216),(.018,.245),
                           (.101,.23),(.174,.18),(.215,.104),(.226,.049)],
              ['OrbitMint']*7, 20, p+front*.104, up, X, front*.75)

    for side in (-1,1):
        # Raised enamel with two tiny reflections baked into each lens.
        gaze = (front + side*X*.32).normalized()
        a = up.cross(gaze)
        eye = p + X*(side*.102) + up*.029 + front*.257
        t.revolve('Eye', [(-.048,.069),(-.007,.085),(.025,.079),(.049,.053),(.057,.022)],
                  ['OrbitFrog','Night','Night','Night'], 14, eye, gaze, a*.94, up*1.19)
        for dx,dy,r,z in ((-.022,.033,.026,.051),(.025,-.026,.012,.054)):
            t.revolve('Twinkle', [(-.014,r),(.006,r),(.011,.58*r)], ['Pearl']*2,
                      8, eye+a*dx+up*dy+gaze*z, gaze, a, up)
        t.revolve('Cheek', [(-.026,.026),(.009,.034),(.018,.024)],
                  ['OrbitRose']*2, 8, p+side*.162*X-up*.087+front*.195, gaze, a, up*.56)

        # Split-tipped antennae are clear against the cyan pilot's bubble.
        stalk = X*(side*.44)+up*.89
        base = p+X*(side*.082)+up*.154+front*.130
        t.revolve('Antenna', [(0,.018),(.104,.014)], ['OrbitFrog'],
                  7, base, stalk, stalk.cross(front), front)
        t.revolve('Receiver', [(.087,.011),(.10,.033),(.128,.033),(.144,.013)],
                  ['OrbitAmber','OrbitGold','Acid'], 9, base, stalk, stalk.cross(front), front)

    # A short, enamel catchlight along the crown.
    t.revolve('Pilot glint', [(-.019,.012),(.002,.013),(.007,.009)], ['Pearl']*2,
              8, p-X*.026+up*.141+front*.259, (front+up*.5).normalized(), X*2.35, up)

    patch(t, 'Grin', 'Night', lambda x,y,d: p+X*x+up*y+front*(.278-.97*x*x+.36*(y+.05)+d),
          ribbon(7,1,lambda u: ((.052*u,-.109+.042*u*u),(.052*u,-.085+.024*u*u))),
          (-.014,.013))

    t.joint('Ring', ship)
    # Asymmetrical orange guide lights reveal actual ring rotation.
    t.revolve('Spinning hub', [(.325,.300),(.368,.520),(.399,.563),(.407,.562),
                                (.431,.562),(.469,.543),(.520,.37),(.521,.319),(.499,.294)],
              ['OrbitNavy','OrbitIndigo','OrbitNavy','OrbitIce','OrbitMoon',
               'OrbitChrome','OrbitIvory','Night'], 32)
    for idx in range(8):
        yaw = idx*tau/8
        radial = X*sin(yaw)-Y*cos(yaw)
        a = X*cos(yaw)+Y*sin(yaw)
        b = radial*.955-Z*.298
        normal = radial*.298+Z*.955
        lamp = 'Acid' if idx in (0,1) else 'Core'
        t.revolve('Rotating lamp', [(-.016,.058),(.011,.063),(.023,.049),(.032,.037)],
                  ['OrbitNavy','OrbitSteel',lamp], 10, radial*.454+Z*.496, normal, a*1.19, b*.88)
    return t


def rocket():
    t = Toy('MiniRocket', .74)
    t.revolve('Dock', [(0,.405),(.033,.483),(.085,.508),(.111,.508),
                       (.144,.481),(.155,.416),(.121,.38),(.121,.337),(.105,.298)],
              ['OrbitIndigo','OrbitNavy','Beam','OrbitSteel','OrbitChrome',
               'OrbitNavy','OrbitIce','Night'], 12, a=X*1.117)
    for i in range(12):
        # Inset lamps indicate the round landing area on the launch deck.
        angle = (i+.5)*tau/12
        radial = X*cos(angle)+Y*sin(angle)
        tangent = -X*sin(angle)+Y*cos(angle)
        centre = X*(.481*cos(angle))+Y*(.429*sin(angle))
        t.loft('Running lights', [[centre+radial*y+tangent*x+Z*h
                                   for x,y in ((-.055,-.026),(.055,-.026),
                                               (.055,.026),(-.055,.026))]
                                  for h in (.133,.157)], ['Acid' if i%3==0 else 'OrbitNavy'])

    # Lean the launch axis away from the player so the front porthole
    # is visible even at the board camera's 60-degree elevation.
    tilt, yaw = radians(32), radians(13)
    left = X*cos(yaw)-Y*sin(yaw)
    away = X*sin(yaw)+Y*cos(yaw)
    front = Z*sin(tilt)-away*cos(tilt)
    axis = Z*cos(tilt)+away*sin(tilt)
    p = Z*.285-away*.188
    t.joint('Rocket', p)
    t.revolve('Engine', [(0,.142),(.034,.151),(.058,.136),(.112,.105),(.147,.116)],
              ['OrbitGold','OrbitNavy','OrbitSteel','Night'], 18, p, axis, left, front)
    t.revolve('Booster', [(.094,.115),(.131,.173),(.161,.173),(.215,.219),
                           (.27,.242),(.310,.251),(.492,.253),(.608,.236),
                           (.689,.211),(.714,.201),(.792,.163),(.86,.112),
                           (.916,.048),(.928,.016)],
              ['OrbitAmber','OrbitGold','OrbitShade','OrbitAmber','OrbitCoral',
               'OrbitIvory','OrbitIvory','OrbitIvory','OrbitGold','OrbitAmber',
               'OrbitAmber','OrbitAmber','OrbitAmber'], 24, p, axis, left, front)

    # Two curved reflections follow the cone's taper rather than floating
    # on a flat decal. The seam passes under the enamel on the second ring.
    def cap(u, z, d):
        if z < .792:
            radius = .201 - (z-.714)*(.038/.078)
        elif z <= .86:
            radius = .163 - .75*(z-.792)
        else:
            radius = .112 - (z-.86)*(.064/.056)
        return p+axis*z+(front*cos(u)+left*sin(u))*(radius+d)
    for mid,half,span in ((.833,.047,.117),(.759,.013,.071)):
        def spot(x):
            z = mid+x*half
            r = span*(1-.98*x*x)**.5
            return ((-.58-r,z),(-.58+r,z))
        patch(t, 'Nose gloss', 'OrbitIvory', cap, ribbon(9,1,spot),(-.011,.005))

    # Curving, tapered fins using two chamfers, a wide root and orange tips.
    outline = [(.128,.192),(.370,-.040),(.414,-.033),(.406,.159),
               (.374,.251),(.328,.34),(.212,.43),(.160,.363)]
    for a in (0, pi, -pi/2):
        radial = left*cos(a)+front*sin(a)
        tangent = front*cos(a)-left*sin(a)
        # Raise the rear fin to clear the pad at the launch angle.
        span = .49 if a<0 else 1
        t.loft('Fin', [[p+tangent*w+radial*(.3+(r-.3)*s)+axis*(.278+(z-.278)*s*span)
                        for r,z in outline]
                       for w,s in ((-.059,.87),(-.035,1),(.035,1),(.059,.87))],
               ['OrbitRed','OrbitShade','OrbitRed'])
    centre = p+axis*.479+front*.238
    t.revolve('Porthole', [(-.064,.174),(.008,.174),(.041,.157),(.045,.132),
                            (.032,.122),(.048,.114),(.073,.094),(.090,.053),(.093,.017)],
              ['OrbitShade','OrbitGold','OrbitGlow','OrbitNavy','OrbitIndigo',
               'OrbitAzure','OrbitSky','OrbitSky'], 20, centre, front, left, axis)
    star(t, centre+front*.097-left*.032+axis*.026, left, axis, front, .060, 'Pearl')
    star(t, centre+front*.093+left*.043-axis*.042, left, axis, front, .025, 'Core')
    for i in range(6):
        theta = tau*i/6
        at = centre+left*(.144*cos(theta))+axis*(.144*sin(theta))
        t.revolve('Rivet', [(.038,.012),(.050,.012),(.055,.008)],
                  ['OrbitSteel','OrbitIvory'], 6, at, front, left, axis)

    # Port and starboard capsule markings. They curve around the ivory hull.
    for sign in (-1,1):
        for j in range(2):
            offset = .355+.070*j
            t.revolve('Mission stripe', [(-.023,.038),(.006,.034)],
                      ['OrbitRed' if j else 'OrbitNavy'], 8,
                      p+axis*offset+left*(sign*.248), left*sign, front*(2.7-j), axis*.72)
    star(t, p+axis*.505-front*.252, left, axis, -front, .114, 'OrbitGold')

    t.joint('Fire', p)
    t.revolve('Jet', [(-.204,.009),(-.181,.035),(-.091,.079),(-.058,.103),
                      (-.021,.112),(.015,.083)],
              ['OrbitRed','OrbitAmber','Acid','OrbitGlow','Pearl'], 16, p, axis, left, front)
    for i in range(5):
        angle = i*tau/5
        u = left*cos(angle)+front*sin(angle)
        v = -left*sin(angle)+front*cos(angle)
        t.revolve('Jet tip', [(-.128,.006),(-.051,.037),(.008,.026)],
                  ['OrbitAmber','OrbitGlow'], 7, p+u*.090, axis, u, v)
    return t


def review(folder, quick=False):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 5 if quick else 18
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = 'Standard'
    scene.world = bpy.data.worlds.new('Orbit')
    scene.world.color = (.24, .29, .5)
    bpy.ops.mesh.primitive_plane_add(size=40., location=(0, 0, -.003))
    bpy.context.object.data.materials.append(pigment('OrbitFloor'))

    for mat in bpy.data.materials:
        if not mat.node_tree:
            mat.use_nodes = True
        surf = mat.node_tree.nodes.get('Principled BSDF')
        surf.inputs['Base Color'].default_value = mat.diffuse_color
        surf.inputs['Roughness'].default_value = .38
        surf.inputs['Metallic'].default_value = .24 if mat.name in (
            'OrbitSteel','OrbitChrome','OrbitGold') else .055
        surf.inputs['Specular IOR Level'].default_value = .18
        if mat.name in ('Core','Beam','Home','Acid','Away'):
            surf.inputs['Emission Color'].default_value = mat.diffuse_color
            surf.inputs['Emission Strength'].default_value = .65

    for xyz,color,power,width in [((-2.3,-3.3,5.4), (1.,.92,.88), 342, 3.8),
                                  ((2,2.,3.), (.36,.67,1.), 125, 3),
                                  ((-2.,3.,3.), (.5,.41,1.),82, 2.2)]:
        bpy.ops.object.light_add(type='AREA', location=xyz)
        light = bpy.context.object
        light.data.energy = power
        light.data.color = color
        light.data.size = width
        light.rotation_euler = (Z*.3-light.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 3.17
    scene.camera = cam
    scene.render.image_settings.file_format = 'PNG'
    for angle,yaw,w in [(60,0,218),(32,27,1480),(24,0,1480),(60,0,1480)]:
        aim = Z*.46
        theta = radians(angle)
        azimuth = radians(yaw)
        cam.location = aim + (X*sin(azimuth)-Y*cos(azimuth))*(7*cos(theta))+Z*(7*sin(theta))
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.resolution_x = w
        scene.render.resolution_y = int(w*.537)
        scene.render.resolution_percentage = 57 if quick and w>300 else 100
        scene.render.filepath = str(folder / f'orbit-{angle}-{w}.png')
        bpy.ops.render.render(write_still=True)
    scene.render.filepath = '//orbit-preview.png'
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'MATERIAL'
            view.region_3d.view_distance = 3.8
            view.region_3d.view_location = Z*.46
            view.region_3d.view_rotation = cam.rotation_euler.to_quaternion()
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Orbital-Station.blend'), compress=True)


def edited(name):
    model = Toy.__new__(Toy)
    model.name = name
    model.joints = {}
    for joint in PIVOTS[name]:
        holder = bpy.data.objects[name+' '+joint]
        model.joints[joint] = holder, holder.location
        if not holder.children:
            raise ValueError(f'{holder.name}: joint is empty')
        for obj in (holder, *holder.children):
            if tuple(obj.scale)!=(1.,1.,1.) or not obj.rotation_euler.to_matrix().is_identity:
                raise ValueError(f'{obj.name}: apply rotation and scale first')
        for mesh in holder.children:
            if mesh.location.length>1e-5 or mesh.type!='MESH':
                raise ValueError(f'{mesh.name}: apply location on all meshes before export')
            for m in mesh.data.materials:
                PIGMENTS[m.name] = bytes(round(max(0.,min(1.,v))**(1/2.2)*255)
                                        for v in m.diffuse_color[:3]).hex()
    return model


def main(args):
    output = Path(args[0]).resolve() if args else OUTPUT
    output.mkdir(parents=True, exist_ok=True)
    if '--edited' in args:
        for name in PIVOTS:
            edited(name).export(output)
        return

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    for model in (saucer(), rocket()):
        model.export(output)
        if len(args) > 1:
            root = bpy.data.objects.new(model.name, None)
            root.empty_display_size = .062
            root.location = model.offset
            model.collection.objects.link(root)
            for holder,pivot in model.joints.values():
                holder.parent, holder.location = root, pivot
    if len(args) > 1:
        folder = Path(args[1]).resolve()
        folder.mkdir(parents=True, exist_ok=True)
        review(folder, '--draft' in args)


if __name__ == '__main__':
    main(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
