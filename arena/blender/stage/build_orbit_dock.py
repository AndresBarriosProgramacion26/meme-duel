"""Orbital landing dock for Trạm quỹ đạo. Front -Y in Blender, -Z in Unity.

blender -b --factory-startup -t 2 --python-exit-code 1 --python build_orbit_dock.py
After -- supply the export directory, then optionally the .blend and preview
directory. Reopen OrbitDock.blend and use -- OUTPUT --edited to export changes.
Keep the three pivots at the origin and apply mesh rotations and scales.
"""
from math import cos, radians, sin
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_orbit_edge import Orbital, SPECS, PIGMENTS, X, Y, Z, ZERO, OUTPUT, export, pigment
sys.path.pop(0)

NAME = 'OrbitDock'
SPECS[NAME] = (0., 5000, (2.30, 2.30, .4))
PIGMENTS.update(
    OdPlum='281952', OdNight='121335', OdIris='6041C3', OdViolet='8F73F2',
    OdDusk='4D31A6', OdAster='7253DA',
    OdAlloy='9597DA', OdSilver='E8EDFF', OdBronze='A94B36', OdGold='FFAC32',
    OdSun='FFE891', OdBlue='2852CB', OdLagoon='03BEDF', OdFloor='161738')


def frame(angle):
    """Tangent and outward radial axis. Zero faces the near player."""
    a = radians(angle)
    return X*cos(a)+Y*sin(a), X*sin(a)-Y*cos(a)


def arc(m, name, angle, half_span, steps, section, colors):
    """Sweep a solid, varying cross-section along a circular path."""
    rings = []
    for k in range(steps+1):
        u = k*2/steps-1
        _, r = frame(angle+half_span*u)
        rings.append([r*radius+Z*h for radius,h in section(u)])
    n = len(colors)
    assert all(len(row) == n for row in rings)
    faces = [tuple(range(n))]
    for k in range(steps):
        for i in range(n):
            a, b = k*n+i, k*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(reversed(range(steps*n,(steps+1)*n))))
    m.solid(name,[p for row in rings for p in row],faces,
            [colors[0]]+colors*steps+[colors[0]])


def sparkle(m, label, center, width, length, height, colors, u=X, v=Y):
    """Cut each point as a pair of facets sharing a ridge at the crown."""
    edge = [(1,0),(.28,.28),(0,1),(-.28,.28),(-1,0),(-.28,-.28),(0,-1),(.28,-.28)]
    vertices = [center+u*(x*width)+v*(y*length)+Z*z
                for z in (-.016,0.) for x,y in edge]+[center+Z*height]
    faces = [tuple(reversed(range(8)))]
    for i in range(8):
        j = (i+1)%8
        faces += [(i,j,j+8,i+8),(i+8,j+8,16)]
    m.solid(label, vertices, faces, [colors[0]]+[colors[0],colors[1],colors[0],colors[2]]*4)


def compass(m):
    # A flush compass rose shares its vertices with the landing surface.
    # There is no decal or overlapping face beneath the companion's feet.
    count = 40
    points,faces,inks = [],[],[]
    rays = [frame(i*360/count)[1] for i in range(count)]
    for radius,h in ((.614,.247),(.606,.28),(.546,.28),(.53,.28)):
        points.extend(r*radius+h*Z for r in rays)
    for i,r in enumerate(rays):
        radius = .484 if i%10==0 else .339 if i%5==0 else .196 if i%5 in (1,4) else .153
        points.append(radius*r+.28*Z)
    points.append(.28*Z)
    faces.append(tuple(reversed(range(count))))
    inks.append('OdPlum')
    for i in range(count):
        j = (i+1)%count
        for layer,ink in enumerate(('OdAlloy','OdDusk','OdAster','OdIris')):
            a,b = layer*count+i,layer*count+j
            faces.append((a,b,b+count,a+count))
            inks.append(ink)
        faces.append((4*count+i,4*count+j,5*count))
        inks.append('OdDusk' if i%5<2 else 'OdAster')
    m.solid('Inlaid compass',points,faces,inks)


def chassis(m):
    # The dark recess isolates the moving crescent from the flat landing deck.
    m.revolve('Landing deck',
              [(0,.692),(.035,.760),(.090,.836),(.126,.836),(.148,.805),
               (.182,.805),(.197,.83),(.228,.83),(.28,.788),(.28,.755),
               (.252,.748),(.252,.621)],
              ['OdNight','OdIris','OdPlum','OdLagoon','Core','OdNight','OdViolet',
               'OdIris','OdAlloy','OdPlum','OdNight'],40)
    compass(m)
    # A tapered bow, like the lip of a crescent moon, with a gold leading edge.
    def bow(u):
        out = 1.103-.233*u*u
        h = .314-.045*u*u
        return [(.804,.098),(out-.042,.107),(out,.159),(out,h-.037),
                (out-.028,h),(.823,h),(.804,h-.025)]
    arc(m,'Moon bow',0,42,16,bow,
        ['OdPlum','OdBronze','OdGold','OdSun','OdGold','OdBronze','OdNight'])
    for side in (-1,1):
        # Curving insets echo the ring without obscuring the centre emblem.
        arc(m,'Inlaid enamel',side*20,10,5,
            lambda u: [(.846,.246),(.959-.05*side*u,.246),
                       (.959-.05*side*u,.318-.01*side*u),(.846,.318-.01*side*u)],
            ['OdBronze','OdPlum','OdIris','OdPlum'])
        t,r = frame(side*19)
        sparkle(m,'Guiding star',.904*r+.321*Z,.061,.052,.014,
                ['OdGold','OdSun','Acid'],t,-r)
        # Forward-facing team identification lamps are kept off the walk surface.
        t,r = frame(side*10)
        m.box('Signal recess','OdNight',r*1.09+.211*Z,(.212,.041,.084),(t,r,Z),.016)
        m.box('Seat light','Beam',r*1.111+.211*Z,(.158,.025,.046),(t,r,Z),.009)
        # Cooling vanes follow the curved gold fascia, including its taper.
        for d in (21,25,29):
            t,r = frame(side*d)
            rim = 1.103-.233*(d/42)**2
            along = (t-side*r*(.466*d/42/radians(42)/rim)).normalized()
            m.box('Bow vent','OdBronze',rim*r+.206*Z,(.035,.019,.071),
                  (along,along.cross(Z),Z))
    p = -.955*Y
    m.revolve('Compass bezel',[(.269,.128),(.314,.159),(.342,.146),(.344,.130)],
              ['OdBronze','OdSun','OdNight'],12,p,Z,1.21*X,Y)
    sparkle(m,'Polaris',p+.355*Z,.177,.14,.04,['OdBlue','Core','OdLagoon'])


def observatory(m):
    # A miniature observatory at the far end with a ribbed, blue glass cupola.
    arc(m,'Observatory gallery',180,38,12,
        lambda u: [(.79,.089),(.976,.074),(1.02,.112),(1.02,.248),
                   (.971,.285),(.805,.285)],
        ['OdNight','OdPlum','OdAlloy','OdSilver','OdViolet','OdPlum'])
    p = .936*Y
    m.revolve('Rotunda',[(.075,.135),(.125,.179),(.202,.179),(.228,.154),
                         (.275,.154),(.30,.139)],
              ['OdPlum','OdSilver','OdAlloy','OdPlum','OdGold'],14,p)
    m.revolve('Glass dome',[(.294,.129),(.331,.119),(.37,.086),(.387,.044)],
              ['OdBlue','OdLagoon','Core'],16,p)
    for i in range(4):
        _,r = frame(45+i*90)
        m.beam('Glass rib','OdSilver',p+.13*r+.293*Z,p+.093*r+.368*Z,.011,5)
        m.beam('Glass rib','OdSilver',p+.093*r+.368*Z,p+.04*r+.388*Z,.011,5)
    for s in (-1,1):
        t,r = frame(180+24*s)
        m.box('Rear housing','OdNight',.913*r+.288*Z,(.289,.148,.04),(t,r,Z),.04)
        for j in (-1,0,1):
            m.box('Spectroscope slit','Acid' if j==0 else 'OdGold',
                  .911*r+.31*Z+j*t*.078,(.042,.095,.022),(t,r,Z))


def panels(m):
    # Hinged, swept photovoltaic wings. The bright transverse bus makes the
    # two banks of blue cells legible in the small overhead game view.
    for side in (-1,1):
        t,r = frame(90*side)
        m.box('Solar hinge','OdGold',r*.832+.19*Z,(.324,.20,.115),(t,r,Z),.047)
        outline = [(-.287,.797),(.287,.797),(.308,1.025),(.204,1.114),
                   (-.204,1.114),(-.308,1.025)]
        m.loft('Solar vane',[[t*(x*w)+r*(.952+(y-.952)*w)+Z*h for x,y in outline]
                            for w,h in ((.886,.136),(1.,.18),(1.,.254),(.94,.287))],
               ['OdPlum','OdIris','OdSilver'])
        m.box('Silicon','OdBlue',r*.952+.286*Z,(.505,.246,.023),(t,r,Z),.049)
        for j in (-1,0,1):
            m.box('Collector grid','OdAlloy',r*.952+.298*Z+t*(.126*j),
                  (.013,.239,.01),(t,r,Z))
        m.box('Current bus','Core',r*.952+.304*Z,(.50,.018,.011),(t,r,Z))
        m.box('Wingtip lamp','Beam',r*1.113+.217*Z,(.22,.024,.037),(t,r,Z))
        for sign in (-1,1):
            p = .879*r+t*(sign*.269)
            m.revolve('Wing rivet',[(.26,.035),(.30,.035),(.31,.024)],
                      ['OdGold','OdSun'],6,p)


def engines(m):
    # Four independent radial keels, with a recess for the rising ion fins.
    angles = (-130,-49,49,130)
    for a in angles:
        t,r = frame(a)
        outline = [(-.10,.788),(.10,.788),(.166,.994),(.118,1.104),
                   (-.118,1.104),(-.166,.994)]
        m.loft('Propulsion pod',[[t*(w*x)+r*(.94+w*(y-.94))+h*Z for x,y in outline]
                                for w,h in ((.68,.019),(.91,.057),(1.,.168),
                                            (1.,.246),(.855,.30))],
               ['OdPlum','OdIris','OdAlloy','OdSilver'])
        m.box('Fin well','OdPlum',r*.946+.298*Z,(.148,.219,.02),(t,r,Z),.039)
        throat = [(-.081,-.066),(.081,-.066),(.11,-.032),(.11,.036),
                  (.081,.066),(-.081,.066),(-.11,.036),(-.11,-.032)]
        m.loft('Plasma nozzle',[[t*(x*w)+r*d+Z*(.171+y*w) for x,y in throat]
                               for w,d in ((.93,1.075),(1.,1.116),(.88,1.132),
                                           (.71,1.133),(.58,1.141))],
               ['OdNight','OdAlloy','OdNight','OdLagoon'])
        m.box('Jet','Core',r*1.141+.171*Z,(.098,.007,.046),(t,r,Z))
        for s in (-1,1):
            m.box('Retainer','OdGold',r*.974+.29*Z+t*(s*.108),
                  (.026,.091,.038),(t,r,Z))
    m.joint('Pulse')
    for a in angles:
        t,r = frame(a)
        m.loft('Ion fin',[[t*(w*x)+r*(.946+w*y)+Z*(h+slope*y)
                          for x,y in [(-.045,-.079),(.045,-.079),(.061,.042),
                                      (0,.092),(-.061,.042)]]
                         for w,h,slope in ((1.,.255,0.),(1.,.327,.079),(.73,.349,.079))],
               ['OdLagoon','Core'])


def meter(m):
    m.joint('Meter')
    # The two tails taper independently. Their gap frames the leading star.
    for angle,span,inks in ((-37,93,['OdBronze','OdGold','OdSun','OdGold']),
                            (150,52,['OdBlue','OdLagoon','Core','OdLagoon'])):
        def crescent(u):
            d = .007+.043*(1.-u*u)
            return [(.686-d,.256),(.686+d,.256),(.686+d,.28),(.686-d,.28)]
        arc(m,'Orbit path',angle,span,22 if span>60 else 13,crescent,inks)
    for a in (73,216):
        t,r = frame(a)
        sparkle(m,'Transit',r*.686+Z*.272,.113,.053,.008,
                ['OdGold','OdSun','Acid'],t,-r)
        for side in (-1,1):
            _,r = frame(a+side*(13 if a==73 else 11.5))
            m.revolve('Track light',[(.256,.019),(.28,.019)],['Core'],7,.686*r)


def validate():
    joints = {o.name.removeprefix(NAME+' '):o for o in bpy.data.collections[NAME].objects
              if o.type == 'EMPTY'}
    assert set(joints) == {'Body','Meter','Pulse'}
    for part,joint in joints.items():
        assert joint.location.length == 0 and joint.rotation_euler.to_matrix().is_identity
        assert tuple(joint.scale) == (1.,1.,1.) and joint.children
        lift = .04 if part == 'Pulse' else 0.
        for obj in joint.children:
            geo = obj.data
            bm = bmesh.new()
            bm.from_mesh(geo)
            assert all(e.is_manifold and e.is_contiguous for e in bm.edges), obj.name
            assert bm.calc_volume(signed=True) > 0, obj.name
            bm.free()
            points = [v.co+obj.location for v in geo.vertices]
            assert all(0 <= p.z+1.e-6 and p.z+lift <= .4 and p.xy.length <= 1.15
                       for p in points), obj.name
            # Exclude the origin, then test the nearest point of each edge.
            # Rotation of the Meter preserves all these distances.
            geo.calc_loop_triangles()
            for tri in geo.loop_triangles:
                pts = [points[i] for i in tri.vertices]
                if max(p.z for p in pts)+lift > .281:
                    xy = [p.xy for p in pts]
                    radial = sum(xy,V((0.,0.))).normalized()
                    assert all(p.dot(radial)>0 for p in xy), obj.name
                    for a,b in zip(xy,xy[1:]+xy[:1]):
                        e = b-a
                        t = min(1.,max(0.,-a.dot(e)/max(e.length_squared,1.e-12)))
                        assert (a+t*e).length > .77, obj.name


def review(folder,draft):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 3 if draft else 14
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = 'Standard'
    scene.world = bpy.data.worlds.new('Orbital dusk')
    scene.world.color = (.205,.21,.37)
    bpy.ops.mesh.primitive_plane_add(size=18.,location=(0,0,-.003))
    bpy.context.object.data.materials.append(pigment('OdFloor'))
    for mat in bpy.data.materials:
        if mat.node_tree is None:
            mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = mat.diffuse_color
        bsdf.inputs['Metallic'].default_value = .22 if mat.name in ('OdSilver','OdGold','OdSun') else .06
        bsdf.inputs['Roughness'].default_value = .36
        if mat.name in ('Core','Acid','Beam'):
            bsdf.inputs['Emission Color'].default_value = mat.diffuse_color
            bsdf.inputs['Emission Strength'].default_value = .62
    for pos,col,power in (((-2.,-3.,4.),(1.,.93,.86),225),
                          ((2.,1.7,2.7),(.55,.74,1.),155),
                          ((-2.2,2.,1.8),(.81,.46,1.),88)):
        bpy.ops.object.light_add(type='AREA',location=pos)
        lamp = bpy.context.object
        lamp.data.energy,lamp.data.size,lamp.data.color = power,2.7,col
        lamp.rotation_euler = (-lamp.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add()
    camera = scene.camera = bpy.context.object
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = 2.45
    scene.render.image_settings.file_format = 'PNG'
    for elevation,size in ((0,864),(14,864),(60,138),(60,864)):
        aim = .20*Z
        a = radians(elevation)
        camera.location = aim+6*(-cos(a)*Y+sin(a)*Z)
        camera.rotation_euler = (aim-camera.location).to_track_quat('-Z','Y').to_euler()
        scene.render.resolution_x = size
        scene.render.resolution_y = size if elevation==60 else size//2 if elevation else size//4
        scene.render.resolution_percentage = 63 if draft and size>300 else 100
        scene.render.filepath = str(folder/f'dock-{elevation}-{size}.png')
        bpy.ops.render.render(write_still=True)
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'MATERIAL'
            view.region_3d.view_distance = 3.05
            view.region_3d.view_location = aim
            view.region_3d.view_rotation = camera.rotation_euler.to_quaternion()
    scene.render.filepath = '//OrbitDock.png'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'OrbitDock.blend'),compress=True)


def main():
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    destination = Path(args[0]).resolve() if args else OUTPUT
    destination.mkdir(parents=True,exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        m = Orbital(NAME)
        chassis(m)
        observatory(m)
        panels(m)
        engines(m)
        meter(m)
    validate()
    export(NAME,destination)
    if len(args)>1 and not args[1].startswith('--') and '--edited' not in args:
        folder = Path(args[1]).resolve()
        folder.mkdir(parents=True,exist_ok=True)
        review(folder,'--draft' in args)


if __name__ == '__main__':
    main()
