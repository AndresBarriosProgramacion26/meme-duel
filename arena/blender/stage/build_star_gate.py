"""Aster station. Blender metres, front is -Y. Unity uses Y up and -Z forward.

blender -b --factory-startup -t 2 --python-exit-code 1 --python build_star_gate.py
Optional arguments after -- are the export directory and a review directory.
To regenerate the asset from the edited mesh open the supplied .blend in Blender
and run this script with -- OUTPUT --edited. Apply object rotations and scales.
Set the base pigments via viewport display colours. The named empties are pivots.
Rotor and Gimbal revolve independently about the aperture normal, while the
crystalline Core spins about the world vertical at up to 1.13x magnification.
"""
from math import cos, sin, tau, pi, radians
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector as V

# Share the orbital palette, split normal support, manifold checks and encoder.
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_orbit_edge import Orbital, SPECS, PIGMENTS, X, Y, Z, ZERO, OUTPUT, export, pigment
sys.path.pop(0)

NAME = 'StarGate'
SPECS[NAME] = (0., 14000, (2.16, 2.46, 1.65))
PIGMENTS.update(
    Deep='11112F', Indigo='33206F', IndigoRim='502AD2', Mali='6D53ED',
    Twilight='8170D4', Alloy='A69EE1', Frost='F4F1FF', Cool='D6DEF8',
    Bronze='8D3D3E', Copper='E36F34', Amber='FFAE47', Gold='FFE399',
    Umber='3F2347', Crust='504088', Lava='896DD3', Ash='AF9CD5',
    Cavity='281B4A', Glass='16378D', Teal='1555BB', Lagoon='157DE8',
    Turquoise='02CDFA', Mist='68FFFA', Reflection='FAFFFF', Grapefruit='FA6986',
    Cosmic='292369', Grape='8C3CCF', Lavender='D48DFD', Floor='12142D')

O = V((0., .05, .9))
A = X
B = V((0., sin(radians(42)), cos(radians(42))))
N = A.cross(B)
BASIS = (A, B, N)


class Station(Orbital):
    def sector(self, label, basis, profile, colors, start, end, steps=5, center=O):
        """Solid arc, profile in radius and axial displacement."""
        u, v, n = basis
        contour = len(profile)
        verts, faces = [], []
        for k in range(steps+1):
            angle = start + (end-start)*k/steps
            direction = cos(angle)*u + sin(angle)*v
            verts.extend(center + direction*r + n*h for r,h in profile)
            if not k:
                continue
            for i in range(contour):
                p = k*contour + i
                q = k*contour + (i+1) % contour
                faces.append((p-contour, q-contour, q, p))
        faces.append(tuple(range(contour)))
        faces.append(tuple(reversed(range(steps*contour, (steps+1)*contour))))
        self.solid(label, verts, faces, colors*steps+[colors[0], colors[0]])

    def bolt(self, center, basis=BASIS, radius=.027):
        a,b,n = basis
        self.revolve('Copper fastener',
                     [(-.009,radius),(.013,radius),(.021,.73*radius)],
                     ['Copper','Gold'], 6, center,n,a,b)

    def prism(self, label, at, radius, height, colors, sides=6, axes=(X,Y,Z)):
        """A tapered six-sided cut prism with alternating facets."""
        a,b,n = axes
        contour = [(-.45,.02),(-.06,.94),(.18,1.),(.55,.035)]
        points = [at + n*(height*z)+radius*r*(a*cos(t*tau/sides)+b*sin(t*tau/sides))
                  for z,r in contour for t in range(sides)]
        faces = [tuple(reversed(range(sides)))]
        paints = [colors[0]]
        for ring in range(3):
            for j in range(sides):
                p, q = ring*sides+j, ring*sides+(j+1)%sides
                faces.append((p,q,q+sides,p+sides))
                paints.append(colors[ring][j % len(colors[ring])] if isinstance(colors[ring],list) else colors[ring])
        faces.append(tuple(range(3*sides,4*sides)))
        paints[0] = paints[1]
        self.solid(label,points,faces,paints+['Reflection'])


def aperture(m):
    # Deep blue glass under the levitating crystal, facing the player.
    m.revolve('Telescope dish', [(-.416,.42),(-.407,.535),(-.36,.572),(-.342,.548),
                                 (-.332,.508),(-.343,.496),(-.366,.41),(-.38,.17)],
              ['ObMetal','ObSteel','Alloy','ObIce','Glass','Cosmic','Deep'],36,O,N,A,B)
    for k in range(8):
        a = k*tau/8
        r, t = A*cos(a)+B*sin(a), A*sin(a)-B*cos(a)
        m.box('Photon array','Twilight' if k%2 else 'Turquoise', O-.353*N+.416*r,
              (.021,.13,.017), (t,r,N))
        m.box('Rear chassis','ObMetal',O-.249*N+.618*r,(.163,.13,.319),(t,r,N),.029)
    m.band('Jump gate',O,BASIS,[(.663,-.146),(.775,-.146),(.829,-.078),(.829,.043),
                                (.799,.084),(.676,.084),(.663,.046)],
           ['ObMetal','ObSteel','Twilight','Alloy','ObMetal','Cool','Deep'],40)
    m.band('Induction coil',O,BASIS,[(.651,-.02),(.675,-.02),(.675,.04),(.651,.04)],
           ['ObSteel','Glass','Core','Turquoise'],32)
    # Twelve curved panels over a structural halo. The centre of each panel
    # follows the same true circular radius as the moving assembly.
    for i in range(12):
        theta = i*tau/12
        width = .229 if i%3 else .249
        colors = (['Indigo','Twilight','Cool','Frost','Alloy','ObSteel']
                  if i%3 else ['Bronze','Copper','Amber','Gold','Amber','Copper'])
        m.sector('Porcelain shell',BASIS,
                 [(.687,.049),(.835,.049),(.844,.084),(.813,.135),(.704,.135),(.687,.119)],
                 colors,theta-width,theta+width,5)
        r,t = A*cos(theta)+B*sin(theta), A*sin(theta)-B*cos(theta)
        if i%3:
            m.bolt(O+.751*r+.134*N)
            for s in (-1,1):
                m.box('Etched slits','Twilight',O+.749*r+.14*N+s*.102*t,
                      (.036,.067,.013),(t,r,N))
        else:
            m.box('Navigation block','ObMetal',O+.757*r+.132*N,(.18,.104,.042),(t,r,N),.022)
            m.box('Navigation filament','Core',O+.757*r+.156*N,(.13,.043,.024),(t,r,N),.01)


def wheels(m):
    m.joint('Rotor', O)
    m.band('Rotor axle', O, BASIS, [(.513,-.056),(.574,-.056),(.597,-.027),
                                    (.597,.026),(.579,.045),(.514,.045)],
           ['ObMetal','ObSteel','Indigo','Mali','IndigoRim','Twilight'],32)
    for k in range(4):
        a = tau*k/4+.28
        m.sector('Ion track', BASIS,[(.532,.034),(.593,.034),(.584,.069),(.527,.069)],
                 ['Teal','ObIce','Core','Turquoise'],a-.553,a+.553,7)
        a += pi/4
        r, t = A*cos(a)+B*sin(a), A*sin(a)-B*cos(a)
        m.box('Magnetic bearing','Copper',O+.563*r,(.161,.081,.135),(t,r,N),.024)
        m.box('Rotor key','Gold',O+.565*r+.066*N,(.097,.065,.023),(t,r,N),.009)
    m.joint('Gimbal',O)
    theta = radians(-33)
    p, q = (A+B).normalized(), (B-A).normalized()
    o = q*cos(theta)+N*sin(theta)
    normal = p.cross(o)
    basis = p, o, normal
    m.band('Gyroscopic stabilizer',O,basis,
           [(.372,-.033),(.418,-.033),(.441,-.014),(.441,.007),(.416,.037),(.372,.037)],
           ['ObGold','Amber','Copper','Gold','ObGold','Bronze'],32)
    for i in range(3):
        a = i*tau/3 - .43
        r, t = p*cos(a)+o*sin(a), p*sin(a)-o*cos(a)
        m.revolve('Runelight',[(-.043,.039),(-.017,.057),(.023,.057),(.053,.042)],
                  ['Indigo','Alloy','Core'],8,O+.408*r,normal,r,-t)
    m.joint('Core',O)
    m.prism('Vacuum crystal', O, .181, .478,
            [['Teal','Lagoon','Turquoise','Teal','Turquoise','Lagoon'],
             ['Turquoise','Mist','Turquoise','Mist','Core','Lagoon'],
             ['Core','ObIce','Turquoise','Mist','Reflection','Mist']],6)
    # A smaller family of orbiting crystal shards reinforces the silhouette.
    for k in range(3):
        a = k*tau/3 + radians(19)
        r, t = X*cos(a)+Y*sin(a), -X*sin(a)+Y*cos(a)
        m.prism('Spark', O+.226*r-.011*Z, .032, .16,
                ['Lagoon','Mist','Core'],4,(r,t,Z))


def moon(m):
    # Stepped basalt with a pale regolith cap. Major support feet are clear of
    # the sweep volume of both gyroscopes, including their raised bearing keys.
    outline = [(-.36,-1.116),(.51,-1.113),(.893,-.965),(1.024,-.654),
               (1.015,-.072),(.925,.631),(.804,.955),(.35,1.152),
               (-.475,1.125),(-.801,.933),(-.954,.543),(-1.018,-.135),
               (-1.024,-.82),(-.812,-.952)]
    m.loft('Lunar basalt',[[V((x*s,y*s,z)) for x,y in outline]
                         for s,z in ((.88,0.),(1.,.067),(.985,.139),(.942,.185))],
           ['Cavity','Crust','Lava'])
    m.box('Underpass','Cavity',(.01,.147,.185),(1.23,1.675,.071),cut=.18)
    m.box('Deflector plate','ObMetal',(.01,.023,.219),(.85,1.62,.043),cut=.18)
    for i in range(12):
        a = tau*(i+.45)/12
        r = X*cos(a)+Y*sin(a)
        if abs(r.x)<.51 and r.y<0:
            continue
        m.box('Station trim', 'ObMetal',.857*r+.102*Z,
              (.138,.205,.13),(-Y*cos(a)+X*sin(a),r,Z))
    # A mixture of asymmetric, faceted stones and tilted mineral needles.
    for k,(x,y,w,d,h) in enumerate([
        (-.812,-.725,.206,.231,.319),(-.621,-.835,.162,.136,.241),
        (-.421,-.896,.101,.127,.125),(-.827,-.417,.216,.19,.284),
        (.916,-.262,.132,.184,.286),(.942,-.528,.127,.194,.19),
        (-.796,.381,.202,.287,.276),(-.83,.662,.12,.134,.26),
        (-.606,.749,.224,.193,.24),(-.488,.932,.176,.152,.254),
        (.696,.71,.166,.232,.42),(.474,.864,.137,.174,.251),
        (.595,-.938,.107,.121,.143),(.834,.37,.145,.202,.312),
        (.263,1.013,.188,.125,.166),(-.228,.999,.135,.124,.156)]):
        cols = ['Cavity','Crust','Lava'] if k%2 else ['Crust','Lava','Ash']
        m.loft('Basalt cluster',[[V((x+s*w*cos(a),y+s*d*sin(a),.112+h*z))
                                  for a in (i*tau/5+.314*k+twist for i in range(5))]
                                  for s,z,twist in ((.824,0.,0.),(1.,.38,.12),(.692,.84,.11),(.32,1.,.13))],
               cols)
    for k, (x,y,tilt,h) in enumerate([(-.838,-.675,-.17,.554),(-.718,-.742,.29,.434),
                                      (-.906,-.786,-.34,.32),(.8,.564,.08,.382),
                                      (.911,.535,.38,.23),(-.671,.754,-.344,.314)]):
        axes = Matrix.Rotation(tilt,3,'Y')
        m.prism('Moonstone',V((x,y,.283+.23*h)),h*.22,h,
                ['Indigo',['Mali','Twilight','Lavender'],['Grape','Mali','Lavender','Alloy']],5,
                tuple(axes@axis for axis in (X,Y,Z)))


def plinth(m):
    # Each fork bracket meets the fixed shell at its copper cap.
    for side in (-1,1):
        p = side*.742*X + .057*Y
        m.box('Ground shoe','Deep',p+.25*Z,(.433,.509,.18),cut=.064)
        m.box('Isolation pad','Copper',p+.339*Z,(.395,.451,.053),cut=.061)
        m.box('Service pedestal','Cool',p+.421*Z,(.353,.428,.131),cut=.057)
        m.loft('Aperture fork',[[p+X*(w*x)+Y*(d*y)+Z*z
                                for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]]
                                for z,w,d in ((.45,.15,.197),(.54,.114,.126),(.92,.108,.10))],
               ['ObSteel','ObMetal'])
        m.box('Fork enamel','Twilight',p+.662*Z+side*.1*X,
              (.061,.153,.374),cut=.017)
        m.revolve('Axis housing',[(-.044,.128),(.074,.156),(.122,.112),
                                  (.136,.083),(.14,.069),(.161,.059)],
                  ['Indigo','Cool','Alloy','Indigo','ObIce'], 12, p+.829*Z,
                  side*X,Y,Z)
        for i in range(3):
            m.box('Radiator shelf','Amber',p+.203*side*X+Z*(.396+.034*i),
                  (.076,.23,.017))
        for dy in (-.126, .126):
            m.bolt(p+side*.144*X+dy*Y+.488*Z,(X,Y,Z),.022)
        # Two articulated-looking trusses link each fork to the service wall.
        for s in (-1,1):
            foot = p+.155*s*Y+.473*Z
            cap = p+.107*s*Y+.721*Z
            m.beam('Shock absorber','Copper',foot,cap,.041,7)
            m.beam('Damper head','Gold',cap-.071*Z,cap+.021*Z,.049,7)
    # Front servicing bridge with a hazard-striped access stair.
    m.box('Docking lock','ObMetal',(0,-.739,.22),(.654,.735,.118),cut=.062)
    m.box('Ramp','ObSteel',(0,-.79,.266),(.533,.644,.078),cut=.039)
    for i in range(5):
        m.box('Tread','Alloy' if i%2 else 'Cool',(0,-1.058+i*.096,.304),
              (.398,.064,.019))
        for sign in (-1,1):
            m.box('Lamp band','ObIce' if i%2 else 'Amber',(.249*sign,-1.061+i*.096,.309),
                  (.061,.062,.017))
    for s in (-1,1):
        for y in (-1.019,-.642):
            m.box('Stanchion','Copper',(s*.296,y,.344),(.031,.041,.173))
        m.box('Safety rail','Gold',(s*.296,-.838,.438),(.032,.426,.031))
    for x in (-.374, .374):
        m.revolve('Threshold lamp',[(.118,.056),(.206,.059),(.226,.052),(.248,.046)],
                  ['Cavity','Copper','ObIce'], 7,V((x,-1.021,0)))
    # Rear shutters and refuelling pipes are visible when turning the model.
    for i in range(7):
        m.box('Cooling bank','ObSteel' if i%2 else 'Twilight',
              ((i-3)*.092,.838,.206),(.06,.315,.083))
    for x in (-.355,.355):
        m.box('Sidelock','Copper',(x,.789,.24),(.042,.409,.103))
        m.box('Status LED','Beam',(x,.819,.29),(.026,.175,.022))


def observatory(m):
    p = V((.669,-.664,0))
    m.revolve('Outpost cylinder',[(.171,.265),(.243,.298),(.287,.303),
                                 (.301,.269),(.454,.25),(.47,.294),(.514,.287)],
              ['Deep','ObSteel','Copper','Cool','Frost','Alloy'],12,p)
    m.revolve('Viewing dome',[(.504,.244),(.567,.236),(.659,.197),(.714,.117),
                              (.729,.06)],['Glass','Teal','Lagoon','Turquoise'],16,p)
    m.revolve('Dome cap',[(.695,.14),(.716,.134),(.747,.074),(.751,.043)],
              ['ObMetal','Gold','Core'],10,p)
    for j in range(10):
        a = tau*j/10
        r,t = X*cos(a)+Y*sin(a), X*sin(a)-Y*cos(a)
        m.box('Porthole','Glass',p+.254*r+.374*Z,(.122,.023,.079),(t,r,Z))
        m.box('Lamp','Amber' if j%3 else 'ObIce',p+.27*r+.377*Z,
              (.08,.019,.038),(t,r,Z))
    for k in range(4):
        a = pi/4+k*pi/2
        r = X*cos(a)+Y*sin(a)
        for (d,h),(e,z) in zip([(.247,.503),(.218,.643)],[(.218,.643),(.122,.706)]):
            m.beam('Dome rib','Cool',p+d*r+h*Z,p+e*r+z*Z,.016)
    for angle in [pi/2, pi, 3*pi/2, 2*pi]:
        r, t = X*cos(angle)+Y*sin(angle), X*sin(angle)-Y*cos(angle)
        m.box('Brace','Amber',p+.265*r+.477*Z,(.065,.079,.049),(t,r,Z),.009)
    m.revolve('Telemetry',[(.249,.043),(.611,.043),(.667,.036),(.843,.019),
                            (.884,.047),(.934,.011)],
              ['ObMetal','Alloy','Cool','Copper','Gold'],7,p+.267*X+.23*Y)
    p = V((-.565,.747,.222))
    m.box('Rear junction','ObSteel',p,(.393,.316,.172),cut=.054)
    for i in range(3):
        x = -.318+i*.137
        m.revolve('Energy conduit',[(.179,.055),(.332,.055),(.367,.061),(.401,.048),
                                     (.54,.043),(.576,.051),(.589,.033)],
                  ['ObMetal','Copper','Gold','ObIce','Alloy','Cool'],7,V((x,.787,0)))
    for k in range(4):
        m.box('Spine filter','Cool' if k else 'Amber',p+X*(.082*k-.124)+Z*.084,
              (.04,.216,.044))


def station():
    model = Station(NAME)
    moon(model)
    plinth(model)
    observatory(model)
    aperture(model)
    wheels(model)
    return model


def review(folder, draft):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 4 if draft else 16
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 3
    scene.view_settings.view_transform = 'Standard'
    scene.world = bpy.data.worlds.new('Orbital twilight')
    scene.world.color = (.205,.237,.389)
    bpy.ops.mesh.primitive_plane_add(size=24.,location=(0,0,-.004))
    bpy.context.object.data.materials.append(pigment('Floor'))
    for mat in bpy.data.materials:
        if mat.node_tree is None:
            mat.use_nodes = True
        surface = mat.node_tree.nodes.get('Principled BSDF')
        surface.inputs['Base Color'].default_value = mat.diffuse_color
        surface.inputs['Roughness'].default_value = .35
        surface.inputs['Metallic'].default_value = .26 if mat.name in ('Gold','Copper','Amber','Alloy') else .08
        if mat.name in ('Turquoise','Core','Beam','ObIce','Mist'):
            surface.inputs['Emission Color'].default_value = mat.diffuse_color
            surface.inputs['Emission Strength'].default_value = .6
    for xyz,color,power,w in [((-2.4,-3.,5.),(1.,.87,.75),340,3.1),
                              ((2.,1.45,2.2),(.47,.6,1.),155,2.56),
                              ((-2.,3.,2.),(.8,.42,1.),119,2.)]:
        bpy.ops.object.light_add(type='AREA',location=xyz)
        lamp = bpy.context.object
        lamp.data.energy, lamp.data.size, lamp.data.color = power,w,color
        lamp.rotation_euler = (Z*.55-lamp.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    scene.render.image_settings.file_format = 'PNG'
    for elevation,pan,size in [(60,-18,185),(23,24,1040),(60,-18,1040)]:
        aim = Z*(.48 if elevation>40 else .77)
        theta = radians(elevation)
        cam.data.ortho_scale = 2.98 if elevation>40 else 2.94
        cam.location = aim+7*V((sin(radians(pan))*cos(theta),-cos(radians(pan))*cos(theta),sin(theta)))
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.resolution_x = scene.render.resolution_y = size
        scene.render.resolution_percentage = 55 if draft and size>300 else 100
        scene.render.filepath = str(folder/f'gate-{elevation}-{size}.png')
        bpy.ops.render.render(write_still=True)
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'MATERIAL'
            view.region_3d.view_distance = 3.55
            view.region_3d.view_location = Z*.51
            view.region_3d.view_rotation = cam.rotation_euler.to_quaternion()
    scene.render.filepath = '//gate.png'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'StarGate.blend'),compress=True)


def main():
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    destination = Path(args[0]).resolve() if args else OUTPUT
    destination.mkdir(parents=True, exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        station()
    joints = [obj for obj in bpy.data.collections[NAME].objects if obj.type=='EMPTY']
    assert {j.name for j in joints} == {NAME+' '+part for part in ('Body','Rotor','Gimbal','Core')}
    for j in joints:
        assert tuple(j.scale)==(1.,1.,1.) and j.rotation_euler.to_matrix().is_identity
        assert (j.location - (ZERO if j.name.endswith('Body') else O)).length < .0001
        for obj in j.children:
            for point in obj.data.vertices:
                x,y,z = j.location + obj.location + point.co
                assert abs(x)<=1.08 and abs(y)<=1.23 and -.00001<=z<=1.65, (obj.name,x,y,z)
    export(NAME, destination)
    if len(args)>1 and not args[1].startswith('--'):
        folder = Path(args[1]).resolve()
        folder.mkdir(parents=True, exist_ok=True)
        review(folder,'--draft' in args)


if __name__ == '__main__':
    main()
