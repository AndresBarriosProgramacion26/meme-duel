"""Blender source for Meme Duel's modular orbit station, planet and radio dish.

blender -b --factory-startup -t 2 --python-exit-code 1 --python build_orbit_edge.py
Optional arguments after -- are the export folder and the review folder.
The review contains an editable .blend with named pivots, camera and lighting.
Reopen it with --python build_orbit_edge.py -- OUTPUT --edited to re-export.
Apply rotation and scale to changed shapes before exporting. Use viewport colors.
Coordinates are metres in Blender. Negative Y faces the player, negative Z in Unity.
"""
from math import cos, pi, radians, sin, sqrt, tau
from pathlib import Path
from struct import pack
import sys

import bpy
from mathutils import Matrix, Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_arcade_toys import PIGMENTS, Toy, X, Y, Z, ZERO, circle, pigment

OUTPUT = Path(__file__).resolve().parents[3] / 'unity/MemeDuel/Assets/Resources/Studio'
PIGMENTS.update(
    ObInk='131837', ObMetal='29355F', ObSteel='3861A3', ObHull='AECBE6',
    ObFrost='EAF5FF', ObIce='67EDFA', ObPanel='254EBF', ObCell='6598FF',
    ObCobalt='0B65A6', ObSky='22B8E4', ObSpark='CBF9FF', ObGold='FFB848',
    ObHoney='FFE8A0', ObOrange='F5712C', ObRose='FF8160', ObRust='BA3935',
    ObPeach='FFAA6B', ObMelon='FFCA86', ObCheek='FF555C', ObMouth='66203A',
    ObSoil='483678', ObDust='7356AA', ObRock='9D81C6', Core='A4FFF1')
# x offset in the editable scene, triangle budget, maximum X/Y/Z extents.
SPECS = {
    'RadarDish': (-1.87, 2500, (1.07, 1.01, .975)),
    'OrbitStation': (0., 1500, (2.301, 1.13, 1.252)),
    'RingPlanet': (1.87, 2500, (1.09, 1.00, .90))
}


class Orbital(Toy):
    def __init__(self, name):
        super().__init__(name, SPECS[name][0])

    def box(self, label, color, center, size, frame=(X, Y, Z), cut=0.):
        u, v, h = [x*.5 for x in size]
        a, b, axis = frame
        outline = [(-u,-v), (u,-v), (u,v), (-u,v)]
        if cut:
            outline = [(-u+cut,-v), (u-cut,-v), (u,-v+cut), (u,v-cut),
                       (u-cut,v), (-u+cut,v), (-u,v-cut), (-u,-v+cut)]
        self.loft(label, [[V(center)+a*x+b*y+axis*z for x,y in outline]
                          for z in (-h,h)], [color])

    def beam(self, label, color, p, q, width, sides=6):
        axis = (V(q)-V(p)).normalized()
        u = axis.orthogonal().normalized()
        self.revolve(label, [(0,width), ((V(q)-V(p)).length,width)], [color],
                     sides, V(p), axis, u, axis.cross(u))

    def band(self, label, center, basis, profile, colors, steps=28):
        # A closed annulus with a real opening, including the underside.
        u, v, n = basis
        vertices = [center+r*(x*u+y*v)+z*n for x,y in circle(steps) for r,z in profile]
        k = len(profile)
        faces = []
        for i in range(steps):
            a, b = i*k, ((i+1)%steps)*k
            for j in range(k):
                nxt = (j+1)%k
                faces.append((a+j, b+j, b+nxt, a+nxt))
        self.solid(label, vertices, faces, colors*steps, True)

    def foot(self, r):
        self.revolve('Magnetic collar',
                     [(0,r*.84), (.033,r), (.075,r), (.094,r*.95), (.126,r*.94),
                      (.155,r*.79), (.157,r*.66), (.147,r*.60)],
                     ['ObMetal','ObInk','ObSteel','ObHull','ObFrost','ObSteel','ObCobalt'], 16)
        self.revolve('Flux emitter', [(.138,r*.62), (.163,r*.60), (.18,r*.49), (.18,r*.41)],
                     ['ObSky','Core','ObMetal'], 16)
        for k in range(6):
            a = k*tau/6
            radial = X*sin(a)-Y*cos(a)
            tangent = X*cos(a)+Y*sin(a)
            self.box('Power contacts', 'Beam' if k == 0 else 'ObGold',
                     radial*(r*.972)+.059*Z, (.107,.023,.036), (tangent,-radial,Z))


def radar():
    m = Orbital('RadarDish')
    m.foot(.408)
    center = .435*Z
    m.revolve('Azimuth bearing', [(.147,.181),(.198,.167),(.242,.138),(.246,.102)],
              ['ObMetal','ObGold','ObInk'], 12)
    m.joint('Dish', center)
    # The round stand turns with the yoke, about the same vertical axis.
    m.revolve('Yoke', [(.236,.114),(.274,.11),(.404,.071),(.457,.095)],
              ['ObSteel','ObFrost','ObSteel'], 10)
    turn = Matrix.Rotation(radians(19),3,'Z') @ Matrix.Rotation(radians(52),3,'X')
    u,v,n = [turn@axis for axis in (X,Y,Z)]
    for sign in (-1,1):
        m.beam('Arm', 'ObMetal', .237*Z+sign*.062*u, center+sign*.187*u-.073*n, .051)
        m.revolve('Elevation dial',
                  [(.132,.072),(.185,.085),(.217,.085),(.226,.065),(.231,.042),(.235,.035)],
                  ['ObSteel','ObGold','ObOrange','ObMetal','Core'], 10,
                  center-.073*n,sign*u,v,n)
    # A deep parabolic dish, dark sky bands below the lip, bright ceramic bowl.
    m.revolve('Antenna', [(-.034,.090),(-.025,.162),(.011,.242),(.085,.351),(.168,.447),
                          (.193,.468),(.211,.471),(.231,.458),(.231,.418),
                          (.189,.397),(.157,.365),(.081,.263),(.047,.165),(.042,.098)],
              ['ObMetal','ObHull','ObSteel','ObFrost','ObGold','ObOrange','ObHoney',
               'ObFrost','ObSky','ObCobalt','ObHull','ObFrost','ObHull'],
              24,center,n,u,v)
    m.revolve('Receiver', [(.035,.11),(.060,.11),(.079,.084),(.118,.062),
                           (.286,.030),(.323,.048),(.365,.041)],
              ['ObMetal','ObSteel','Core','ObMetal','ObGold','ObGold'], 12,center,n,u,v)
    for a in (pi/2, pi*7/6, pi*11/6):
        ray = u*cos(a)+v*sin(a)
        m.beam('Tripod','ObSteel', center+.179*n+.384*ray, center+.364*n+.032*ray, .014)
        m.revolve('Clamp', [(.168,.029),(.208,.027),(.217,.021)],
                  ['ObInk','ObGold'], 7, center+.383*ray, n,u,v)
    m.revolve('Radio horn', [(.337,.055),(.358,.086),(.385,.091),(.427,.077),
                             (.439,.071),(.453,.051),(.457,.041)],
              ['ObSteel','ObOrange','ObGold','ObHoney','ObSteel','Core'],
              12,center,n,u,v)


def planet():
    m = Orbital('RingPlanet')
    m.foot(.376)
    c, r = .55*Z, .292
    # The painted latitude bands follow a tilted axis. The smile points to
    # the default field camera and stays visible above the foreground ring.
    n = (.84*Z-.54*Y).normalized()
    up = n.cross(X)
    m.joint('Planet', c)
    latitudes = [-84,-64,-50,-38,-30,-20,-6,11,23,34,42,50,64,78,86]
    bands = ['ObRust','ObRose','ObOrange','ObGold','ObRose','ObPeach','ObPeach',
             'ObPeach','ObPeach','ObMelon','ObGold','ObPeach','ObMelon','ObHoney']
    m.revolve('Apricot', [(r*sin(radians(t)), r*cos(radians(t))) for t in latitudes],
              bands, 24,c,up,X,-n)
    def surface(x,y):
        return c+x*X+y*up+sqrt(r*r-x*x-y*y)*n
    for sign in (-1,1):
        eye = surface(.102*sign,.048)
        m.revolve('Eye', [(-.021,.031),(.006,.034),(.017,.029),(.024,.021)],
                  ['ObInk']*3, 10,eye,n,X,1.34*up)
        m.revolve('Gleam', [(.019,.011),(.026,.010)], ['ObFrost'], 7,
                  eye-.009*X+.010*up,n,X,up)
        cheek = surface(.157*sign,-.01)
        normal = (cheek-c).normalized()
        m.revolve('Rouge', [(-.014,.049),(.004,.047),(.009,.034)],
                  ['ObCheek','ObCheek'], 10,cheek,normal,up.cross(normal),.48*up)
    # Curved lip is embedded in the sphere, not a billboard.
    arch = []
    for i in range(9):
        a = pi*i/8
        right = X*cos(a)-up*sin(a)
        point = surface(.045*cos(a),.005-.04*sin(a))
        arch.append([point+.012*(x*right+y*n) for x,y in circle(6)])
    m.loft('Smile', arch, ['ObMouth']*8, True)

    axis = V((.25,.54,.80)).normalized()
    u = Y.cross(axis).normalized()
    v = axis.cross(u)
    m.joint('Ring', c)
    m.band('Saturn belt',c,(u,v,axis),
           [(.338,-.012),(.463,-.012),(.468,.004),(.457,.013),
            (.406,.013),(.384,.013),(.338,.013)],
           ['ObOrange','ObOrange','ObGold','ObHoney','ObGold','ObRose','ObOrange'], 32)
    m.band('Ice belt',c,(u,v,axis),
           [(.482,-.008),(.516,-.008),(.516,.007),(.482,.007)],
           ['ObCobalt','ObSky','ObIce','ObSky'], 32)
    m.joint('Moon', c)
    sat = c+.453*u+.086*axis
    m.revolve('Satellite', [(-.058,.015),(-.035,.049),(.004,.063),(.043,.045),(.061,.017)],
              ['ObSteel','ObSky','ObIce','ObFrost'], 10,sat)

def station():
    m = Orbital('OrbitStation')
    # Chamfered rock plinth with an uneven regolith ridge along the seam.
    m.box('Basalt','ObSoil',(0,0,.051),(2.30,1.12,.102),cut=.086)
    m.box('Dust shelf','ObDust',(.016,.026,.113),(2.231,1.059,.051),cut=.118)
    for i,(x,y,r,h) in enumerate(((-.921,.329,.184,.305),(-.787,.272,.123,.327),
                                    (.337,-.328,.082,.201),
                                    (1.015,.208,.119,.289),(.952,-.359,.113,.254))):
        m.revolve('Moon rock',[(.117,r),(.78*h,r*.878),(h,r*.461)],
                  ['ObSoil','ObRock' if i%2 else 'ObDust'], 5,x*X+y*Y)
    m.revolve('Crater', [(.131,.149),(.179,.111),(.190,.085),(.147,.058)],
              ['ObSoil','ObRock','ObSoil'], 9, .142*X-.317*Y)
    dome = -.224*X+.105*Y
    m.revolve('Observatory',[(.102,.339),(.184,.362),(.22,.35),(.426,.306),(.477,.35),
                             (.557,.35),(.611,.326),(.64,.285)],
              ['ObMetal','ObHull','ObFrost','ObSteel','ObMetal','ObFrost','ObGold'], 12,dome)
    m.revolve('Glass dome',[(.612,.282),(.726,.259),(.838,.181),(.89,.082)],
              ['ObCobalt','ObSky','ObIce'], 12,dome)
    # Front airlock and pressure tube to the relay station.
    m.box('Airlock','ObSteel',(-.208,-.269,.249),(.310,.317,.258),cut=.051)
    m.box('Gantry','ObHull',(-.208,-.26,.392),(.323,.315,.064),cut=.048)
    m.box('Threshold','ObMetal',(-.208,-.428,.153),(.295,.221,.061))
    m.box('Gate','ObInk',(-.208,-.433,.255),(.209,.021,.155))
    m.box('Passage','ObMetal',(.225,.156,.284),(.455,.192,.239))
    for x in (.111,.264,.409):
        m.box('Cable arch','ObHull',(x,.156,.292),(.061,.23,.279))
    radio = .618*X+.133*Y
    m.revolve('Signal mast',[(.123,.246),(.396,.246),(.428,.218),(.558,.139),
                             (.626,.139),(.714,.078),(.987,.053),(1.135,.017)],
              ['ObSteel','ObHull','ObFrost','ObMetal','ObGold','ObFrost','ObSteel'], 8,radio)
    # The panel frames tilt toward the front of the field. One bank has a
    # different angle to break up the silhouette in a repeated street.
    plates = []
    for x,y,z,w,d,angle,pan in ((-.816,-.122,.492,.528,.537,29,13),
                                 (.634,-.283,.357,.487,.338,23,-8)):
        center = V((x,y,z))
        axes = Matrix.Rotation(radians(pan),3,'Z') @ Matrix.Rotation(radians(angle),3,'X')
        u,v,n = [axes@axis for axis in (X,Y,Z)]
        m.box('Solar column','ObMetal',(x,y,z*.48),(.114,.114,z*.96))
        m.box('Frame','ObHull',center,(w,d,.067),(u,v,n))
        m.box('Cells','ObPanel',center+.036*n,(w-.043,d-.042,.034),(u,v,n))
        plates.append((center,u,v,n,w,d))
    for side in (-1,1):
        # Low flanking receivers preserve the stepped silhouette of the tower.
        m.box('Relay fin','ObSteel',radio+side*.085*X+.775*Z,(.071,.058,.172))
    m.box('Porch','ObSteel',(-.208,-.26,.428),(.208,.165,.032))
    m.joint('Lights')
    for side in (-1,1):
        m.box('Fin lamp','ObIce',radio+side*.085*X+.869*Z,(.070,.057,.035))
        m.box('Caution','ObGold',V((-.208+side*.05,-.26,.447)),(.061,.117,.016))
    for center,u,v,n,w,d in plates:
        for offset in (-1,0,1):
            m.box('Busbar','ObCell',center+.054*n+offset*w*.213*u,
                  (.018,d-.053,.012),(u,v,n))
        m.box('String','ObIce',center+.061*n,(w-.037,.018,.009),(u,v,n))
    for i in range(8):
        a = (i-3.5)*tau/12
        t = X*cos(a)+Y*sin(a)
        rad = X*sin(a)-Y*cos(a)
        m.box('Window','ObHoney' if i%3==1 else 'ObIce', dome+.344*rad+.507*Z,
              (.122,.02,.045),(t,-rad,Z))
    m.box('Pressure seal','ObGold',(-.208,-.446,.318),(.188,.026,.037))
    m.box('Seal','ObIce',(-.208,-.448,.252),(.043,.026,.096))
    m.revolve('Helmet',[(.884,.084),(.918,.059)], ['ObSpark'], 8,dome)
    m.revolve('Beacon',[(1.104,.031),(1.17,.071),(1.245,.018)],
              ['ObGold','ObHoney'], 7,radio)
    m.revolve('Telemetry',[(.548,.151),(.603,.151)], ['ObGold'], 8,radio)
    for y in (-.425,-.306):
        m.box('Taxi lights','ObIce',(-.542,y,.157),(.072,.059,.058))


def export(name, folder):
    """Read meshes from the edit scene, preserving split normals and pigments."""
    groups, bounds = {}, []
    origin_x, budget, limits = SPECS[name]
    collection = bpy.data.collections[name]
    for node in sorted(collection.objects, key=lambda o:o.name):
        if node.type != 'EMPTY':
            continue
        part = node.name.removeprefix(name+' ')
        # Each joint is independent in StudioModel. The offset is only for display.
        pivot = node.location-origin_x*X
        for obj in sorted(node.children, key=lambda o:o.name):
            if tuple(obj.scale) != (1.,1.,1.) or not obj.rotation_euler.to_matrix().is_identity:
                raise ValueError(f'Apply rotation and scale on {obj.name} before exporting')
            geo = obj.data
            geo.calc_loop_triangles()
            normals = geo.corner_normals
            for tri in geo.loop_triangles:
                assert tri.area > 1e-10, obj.name
                paint = geo.materials[tri.material_index]
                positions, indices, _ = groups.setdefault((part,paint), ({},[],pivot))
                # MDA1 is Y up. Swapping Y and Z reflects the triangle winding.
                for loop in reversed(tri.loops):
                    p = geo.vertices[geo.loops[loop].vertex_index].co + obj.location
                    n = normals[loop].vector
                    assert n.dot(tri.normal) > .80 and abs(n.length-1.) < 1.e-4, obj.name
                    bounds.append(p+pivot)
                    key = (p.x,p.z,p.y,n.x,n.z,n.y)
                    indices.append(positions.setdefault(key,len(positions)))
    raw = bytearray(b'MDA1' + pack('<I',len(groups)))
    tris = 0
    for (part,paint), (positions,indices,p) in groups.items():
        for word in (part,paint.name):
            assert word.isascii() and len(word) < 128
            raw.extend(bytes([len(word)])+word.encode('ascii'))
        raw.extend(bytes(round(max(0., min(v,1.))**(1/2.2)*255) for v in paint.diffuse_color[:3]))
        raw.extend(pack('<3fII', p.x,p.z,p.y,len(positions),len(indices)))
        for point in positions:
            raw.extend(pack('<6f', *point))
        raw.extend(pack(f'<{len(indices)}I', *indices))
        tris += len(indices)//3
    lo, hi = [V(tuple(fn(axis) for axis in zip(*bounds))) for fn in (min,max)]
    size = hi-lo
    print(f'{name}: {tris} triangles, {len(groups)} parts, {len(raw)} bytes, '
          f'width {size.x:.4f}, height {size.z:.4f}, depth {size.y:.4f}', flush=True)
    assert abs(lo.z)<.0001 and all(dim<=limit for dim,limit in zip(size,limits)), (lo,hi)
    assert tris <= budget, (name,tris)
    (folder/(name+'.bytes')).write_bytes(raw)

def review(folder):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 12
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 3
    scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Space')
    scene.world.color = (.38,.40,.56)
    pigment('ObInk')
    for mat in bpy.data.materials:
        if mat.node_tree is None:
            mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = mat.diffuse_color
        bsdf.inputs['Roughness'].default_value = .365
        bsdf.inputs['Metallic'].default_value = .165
        if mat.name in ('ObIce','Core','Beam','ObHoney'):
            bsdf.inputs['Emission Color'].default_value = mat.diffuse_color
            bsdf.inputs['Emission Strength'].default_value = .6
    bpy.ops.mesh.primitive_plane_add(size=30.,location=(0,0,-.003))
    bpy.context.object.data.materials.append(pigment('ObInk'))
    for pos,col,power in (((-2,-3,5),(1.,.91,.82),290),((1,2,2.5),(.58,.82,1.),135)):
        bpy.ops.object.light_add(type='AREA',location=pos)
        light = bpy.context.object
        light.data.energy, light.data.size, light.data.color = power, 3., col
        light.rotation_euler = (-light.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 5.28
    for elevation,width,height in ((60,341,142),(60,1584,660),(24,1584,660)):
        a = radians(elevation)
        aim = V((0,0,.44 if elevation == 60 else .54))
        cam.location = aim+6*V((0,-cos(a),sin(a)))
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z','Y').to_euler()
        scene.render.resolution_x, scene.render.resolution_y = width,height
        scene.render.resolution_percentage = 100
        scene.render.filepath = str(folder/f'orbit-edge-{elevation}-{width}.png')
        bpy.ops.render.render(write_still=True)
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'MATERIAL'
            view.region_3d.view_location = (0.,0.,.42)
            view.region_3d.view_distance = 4.8
            view.region_3d.view_rotation = Matrix.Rotation(pi/6,4,'X').to_quaternion()
    scene.render.filepath = '//orbit-edge.png'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Orbit-Edge.blend'),compress=True)


def main():
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    folder = Path(args[0]).resolve() if args else OUTPUT
    folder.mkdir(parents=True, exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        radar()
        station()
        planet()
    for name in SPECS:
        export(name,folder)
    if len(args)>1 and args[1] != '--edited':
        target = Path(args[1]).resolve()
        target.mkdir(parents=True,exist_ok=True)
        review(target)


if __name__ == '__main__':
    main()
