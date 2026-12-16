"""Vịnh san hô • working watermill. Blender metres, forward -Y, export Unity -Z.

    blender -b --factory-startup -t 3 --python-exit-code 1 -P build_water_mill.py
    blender -b --factory-startup -t 3 -P build_water_mill.py -- STUDIO REVIEW
    blender -b WaterMill.blend -P build_water_mill.py -- STUDIO --edited

STUDIO receives WaterMill.bytes. REVIEW also gets the editable source and stills.
Model the four named joints in their rest pose. Edits to a child object's position,
rotation, scale or viewport pigment are baked in on export. Keep roots unscaled.
"""

import sys
from math import cos, sin, radians, pi, tau
from pathlib import Path
from struct import pack

import bpy
from mathutils import Vector as V

# Reuse the same closed solids, collection layout and rounded-surface normals.
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_arcade_toys import Toy, PIGMENTS, X, Y, Z, ZERO, OUTPUT, pigment

PIGMENTS.update({
    'Basalt': '172847', 'Navy': '142C39', 'Cave': '103845',
    'Reef': '284A63', 'Moss': '246670', 'Verdigris': '4D9591',
    'Jade': '17BB98', 'Ice': '7ADEC0', 'Celadon': 'AEF1C5',
    'Sand': 'E7AB58', 'Sandlight': 'FFE39D', 'Shell': 'FFF2C5',
    'Umber': '522635', 'Bark': '823529', 'Rust': 'BD511F',
    'Varnish': 'E77C31', 'Cedar': 'F6973E', 'Honey': 'FFBB53',
    'Brass': 'FFBF2E', 'Sun': 'FFE471', 'Salt': 'FAFFFF',
    'Brine': '0D4778', 'Sea': '006E94', 'Aqua': '04A7C3',
    'Lagoon': '00D0D9', 'Glass': '51EFE2', 'Foam': 'C6FFEC',
    'Core': 'C7FFF6', 'Lava': 'E6224A', 'Shrimp': 'FF4366',
    'Salmon': 'FF8662', 'Peach': 'FFC194', 'Orchid': 'C63E92',
    'Magenta': 'FF65AD', 'Fern': '056F5D', 'Leaf': '10A864',
    'Apple': '71CF38', 'Lime': 'CBED40', 'Sprout': 'B2FB67',
})

AXLE = V((0, -.125, .705))
WATER = .188


def local_ring(steps, offset=0.):
    return [(cos(offset+tau*k/steps), sin(offset+tau*k/steps)) for k in range(steps)]


def cut_rect(dx, dy, bevel):
    x, y = dx*.5, dy*.5
    if not bevel:
        return [(-x, -y), (x, -y), (x, y), (-x, y)]
    b = min(bevel, .85*x, .85*y)
    return [(-x+b, -y), (x-b, -y), (x, -y+b), (x, y-b),
            (x-b, y), (-x+b, y), (-x, y-b), (-x, -y+b)]


def block(name, ink, at, size, bevel=0, axes=(X, Y, Z)):
    a, b, c = axes
    w, d, h = size
    mill.loft(name, [[V(at)+a*i+b*j+c*z for i,j in cut_rect(w,d,bevel)]
                     for z in (-h/2,h/2)], [ink])


def pipe(name, inks, line, r, n=6, ref=Y):
    pts = list(map(V, line))
    if isinstance(inks, str):
        inks = [inks]*(len(pts)-1)
    rings = []
    for k, p in enumerate(pts):
        t = (pts[min(k+1,len(pts)-1)]-pts[max(0,k-1)]).normalized()
        u = ref.cross(t).normalized()
        v = t.cross(u)
        assert u.length > .99
        s = r[k] if isinstance(r, tuple) else r
        rings.append([p+(u*a+v*b)*s for a,b in local_ring(n)])
    mill.loft(name, rings, inks)


def pebble(name, inks, at, radii, n=7, angle=0., drift=.07):
    x,y,z = radii
    mill.loft(name, [[V(at)+V((x*(i*r+h*drift), y*j*r, z*h))
                      for i,j in local_ring(n,angle)]
                     for h,r in ((-1,.65),(-.14,1),(.71,.71),(1,.32))], inks)


def drop(name, ink, at, r):
    p = V(at)
    points = [p+Z*r.z,p-Z*r.z] + [p+X*i*r.x+Y*j*r.y for i,j in local_ring(5)]
    fs = [(cap,2+k,2+(k+1)%5) for cap in (0,1) for k in range(5)]
    mill.solid(name, points, fs, [ink]*len(fs))


def gear_band(name, origin, section, colors, steps):
    """Closed annulus in the vertical XZ plane. Profile is (radius, depth)."""
    n = len(section)
    points = [origin+V((x*r,d,z*r)) for x,z in local_ring(steps) for r,d in section]
    fs = []
    for i in range(steps):
        for j in range(n):
            a = i*n+j
            b = i*n+(j+1)%n
            fs.append((a,b,(b+n)%len(points),(a+n)%len(points)))
    mill.solid(name, points, fs, colors*steps)


def shore():
    # The perimeter follows an uneven tidepool. Layered, cut stone underneath.
    coast = [(-.55,-1.19),(.51,-1.18),(.82,-1.04),(.982,-.795),
             (1.035,-.488),(1.01,.04),(1.053,.64),(.854,1.026),
             (.51,1.164),(-.52,1.177),(-.862,.978),(-1.038,.668),
             (-1.023,.255),(-1.044,-.381),(-.97,-.819),(-.84,-1.009)]
    mill.loft('Obsidian shelf', [[V((x*r,y*r,h)) for x,y in coast] for h,r in
              ((0,.957),(.054,1),(.087,1),(.105,.986),(.127,.964))],
              ['Basalt','Reef','Ice','Sand'])
    pool = [(-.47,-1.103),(.24,-1.105),(.604,-.917),(.712,-.617),
            (.634,-.365),(.877,.027),(.876,.413),(.521,.658),
            (-.46,.651),(-.849,.472),(-.871,.052),(-.625,-.38),(-.752,-.73)]
    mill.loft('Lagoon', [[V((x*r,y*r,h)) for x,y in pool] for h,r in
              ((.121,1.028),(.174,1.018),(.179,1),(.187,.927),(.188,.85))],
              ['Glass','Foam','Lagoon','Aqua'])
    for side in (-1,1):
        pebble('Shore', ['Sand','Sandlight','Sandlight'],
               (.788*side,-.688,.157),(.237,.345,.088),8,.32*side)
        pebble('Grotto footing', ['Navy','Moss','Verdigris'],
               (.781*side,.596,.312),(.25,.514,.235),8,.24)
        for i,(x,y,r) in enumerate(((.929,-.215,.11),(.783,-.405,.139),
                                    (.641,-.703,.129),(.793,-.874,.108),
                                    (.57,-1.012,.065),(.865,.15,.154))):
            pebble('Tumbled stone', ['Reef','Moss','Verdigris'] if i%3 else
                   ['Sand','Sandlight','Shell'], (x*side,y,.176+r*.41),
                   (r*.95,r*1.16,r*.82), 6, i*1.12+side*.79)
    for i,(x,y,size) in enumerate(((-.301,-.941,.099),(.131,-1.023,.081),
                                   (.449,-.534,.049),(-.366,-.485,.061),
                                   (-.076,-.437,.081),(.451,-.878,.045))):
        block('Ripples','Foam' if i%2 else 'Glass',(x,y,.19),(size*2,.024,.009),.011)
        block('Ripples','Lagoon',(x+.033,y+.047,.19),(size,.017,.008),.007)


def bridge():
    # A bowed red timber footbridge lets the current run through under it.
    def deck(x):
        return .345-.102*(x/.574)**2

    for y in (-.907,-.575):
        path = [(x,y,deck(x)-.042) for x in (-.607,-.382,-.189,0,.189,.382,.607)]
        pipe('Underbeam','Umber',path,.052,6)
    for i in range(-4,5):
        x = .132*i
        tangent = (X-Z*x*.58).normalized()
        block('Teak plank',['Varnish','Cedar','Honey'][i%3],
              (x,-.74,deck(x)),(.13,.387,.056),.013,(tangent,Y,tangent.cross(Y)))
        for y in (-.888,-.59):
            block('Bronze rivet','Bark',(x,y,deck(x)+.029),(.019,.024,.008))
    for y in (-.927,-.562):
        for side in (-1,1):
            p = V((.547*side,y,0))
            mill.revolve('Bridge post',[(.173,.057),(.464,.053),(.472,.063),
                         (.503,.063),(.515,.046)],['Bark','Rust','Brass','Honey'],8,p)
            for k in range(2):
                block('Bound cord','Sandlight',p+Z*(.387+.027*k),(.117,.117,.018),.028)
        pipe('Seagrass rope','Sandlight',[(x,y,.418+.06*(x/.547)**2)
             for x in (-.547,-.365,-.18,0,.18,.365,.547)],.014,5)



def waterwheel():
    # The shaft rises clear of the lagoon. The paddle tips dip by 4 cm.
    mill.revolve('Stone bearing', [(.154,.122),(.418,.123),(.46,.19),(.55,.19)],
                 ['Umber','Rust','Brass'],12,AXLE,Y,X,Z)
    mill.joint('Wheel', AXLE)
    for i,(x,z) in enumerate(local_ring(12, pi/12)):
        ray = V((x,0,z))
        tangent = V((-z,0,x))
        if i%2:
            mill.loft('Wheel spoke',[[AXLE+ray*r+tangent*(a*w)+Y*d
                      for a,d in ((-1,-.09),(1,-.09),(1,.09),(-1,.09))]
                      for r,w in ((.061,.061),(.255,.031),(.441,.049))],
                      ['Varnish','Rust'])
            block('Inlaid gold','Brass',AXLE+ray*.28-Y*.095,
                  (.026,.016,.235),0.,(tangent,Y,ray))
        block('Oak paddle','Cedar' if i%2 else 'Varnish', AXLE+ray*.503,
              (.074,.324,.114),.021,(tangent,Y,ray))
        block('Copper edge','Honey',AXLE+ray*.552,
              (.085,.327,.027),.02,(tangent,Y,ray))
        block('Blade nose','Rust',AXLE+ray*.487-Y*.167,
              (.063,.019,.073),.014,(tangent,Y,ray))
        pipe('Brass rivet','Sun',[AXLE+ray*.442-Y*.145,AXLE+ray*.442-Y*.189],
             .022,6,X)
    for side in (-1,1):
        rim = AXLE+Y*.119*side
        gear_band('Oak band',rim,
                  [(.396,-.04),(.486,-.04),(.493,-.028),(.493,.026),(.484,.039),(.396,.039)],
                  ['Umber','Cedar','Varnish','Honey','Bark','Rust'],24)
        if side == -1:
            gear_band('Brass lining',rim,[(.39,-.043),(.422,-.043),(.422,-.028),(.39,-.028)],
                      ['Brass','Honey','Rust','Sun'],24)
    mill.revolve('Axle',[(-.234,.078),(-.212,.113),(-.202,.123),(-.158,.139),
                 (-.135,.161),(.099,.161),(.141,.129),(.153,.11)],
                 ['Glass','Jade','Brass','Sun','Bark','Rust','Honey'],12,AXLE,Y,X,Z)
    # A raised compass rose on the waterwheel and another gem on the arch
    # allow the player to see the precise rotational travel in close-up.
    compass = [V((x*s,0,z*s)) for j,(x,z) in enumerate(local_ring(8))
               for s in (.066 if j%2==0 else .023,)]
    mill.loft('Compass rose',[[AXLE+q*k-Y*d for q in compass]
              for d,k in ((.228,1.),(.239,1.),(.256,.29))],['Brass','Sun'])
    for x,z in local_ring(6,pi/4):
        drop('Axle bolt','Brass', AXLE+V((x*.148,-.145,z*.148)), V((.024,.021,.024)))
    mill.active, mill.origin = mill.joints['Body']


def arch():
    # Wrapped masonry uses a keystone and individual hand-cut voussoirs.
    for side in (-1,1):
        x = .744*side
        for k in range(4):
            block('Pier',['Moss','Reef','Verdigris','Moss'][k],
                  (x,.753,.321+k*.156),(.375-.024*(k%2),.6,.154),.063)
        for h,w,d in ((.344,.45,.7),(.751,.412,.646),(.834,.429,.67)):
            block('Stone collar','Moss' if h!=.751 else 'Verdigris',
                  (x,.751,h),(w,d,.086),.055)
            block('Gold stringer','Brass',(x,.751,h+.031),(w+.011,d+.014,.027),.051)
        # Emerald window cut into a stepped buttress.
        block('Carved niche','Cave',(x,.432,.585),(.218,.078,.245),.03)
        block('Emerald','Jade',(x,.387,.576),(.149,.045,.149),.013,
              ((X+Z).normalized(),Y,(-X+Z).normalized()))
        block('Gem','Ice',(x,.365,.576),(.073,.031,.073),0.,
              ((X+Z).normalized(),Y,(-X+Z).normalized()))
    for i in range(11):
        start = i*pi/11+.008
        end = (i+1)*pi/11-.008
        cap = .834 if i==5 else .808
        def stone(y,inner,outer):
            return [V((1.14*r*cos(a),y,.8+r*sin(a)))
                    for r,a in ((inner,start),(outer,start),(outer,end),(inner,end))]
        ink = ('Moss','Reef','Verdigris','Moss','Verdigris','Brass')[min(i,10-i)]
        mill.loft('Keystone' if i==5 else 'Arch stone',
                  [stone(y,r0,r1) for y,r0,r1 in
                   ((.422 if i==5 else .464,.52,cap-.026),(.502,.478,cap),
                    (1.035,.478,cap),(1.089,.517,cap-.047))],
                  ['Honey' if i==5 else 'Verdigris',ink,'Moss'])
        mill.loft('Drip edge',[stone(.446,.512,.549),stone(.477,.506,.56)],
                  ['Ice' if i%2 else 'Celadon'])
        if i!=5:
            mill.loft('Mosaic',[stone(.664,cap-.018,cap+.008),stone(.703,cap-.018,cap+.008)],
                      ['Sandlight' if i%2 else 'Jade'])
    for w,d,ink in ((.114,.412,'Rust'),(.088,.396,'Jade'),(.055,.379,'Glass')):
        block('Gate seal',ink,(0,d,1.457),(w,.031,w),0.,
              ((X+Z).normalized(),Y,(-X+Z).normalized()))
    for w,z,ink in ((.13,1.628,'Rust'),(.096,1.637,'Jade'),(.061,1.644,'Glass')):
        block('Gate inlay',ink,(0,.705,z),(w,w,.011),0.,
              ((X+Y).normalized(),(Y-X).normalized(),Z))
    block('Reservoir','Cave',(0,.935,.64),(1.275,.361,.964),.064)
    # The water enters under the arch from a raised stone aqueduct.
    block('Lintel','Navy',(0,.797,1.078),(1.172,.689,.142),.065)
    block('Runway','Aqua',(0,.815,1.144),(1.106,.58,.048),.041)


def falls():
    # Flow is a set of moving specular ridges over a stationary volume. Mirrored
    # chutes miss the paddle tips. The mouth stays open even at the lowest pose.
    def sheet(name, cyz, x, width, depth, inks):
        mill.loft(name,[[V((x+a*width*.5,y+b*depth,z)) for a,b in
                  ((-1,0),(1,0),(1,1),(-1,1))] for y,z in cyz],inks)
    chutes = [(0,.974,.522,.332,.184),(-.704,.232,.339,.141,-.022),
              (.704,.227,.337,.143,-.032)]
    for i,(x,w,top,middle,end) in enumerate(chutes):
        h = 1.171 if i==0 else .794
        path = [(top,h),(middle+.063,h-.028),(middle,h-.086),
                (middle-.042,h-.213),(end+.052,.384),(end,.181)]
        sheet('Surf curtain',path,x,w,.185,
              ['Glass','Lagoon','Aqua','Sea','Lagoon'])
        for k in range(5 if i==0 else 2):
            stripe = (k+.5)/(5 if i==0 else 2)-.5
            offset = .035 if k%2 else .019
            sheet('Spill channel', [(y-offset,z) for y,z in path],
                  x+stripe*w, w*(.178 if i==0 else .426),.064,
                  ['Foam','Glass','Lagoon','Aqua' if k%2 else 'Lagoon','Glass'])
        for j in range(6 if not i else 3):
            p = (x+w*((j+.5)/(6 if not i else 3)-.5), end-.042, .223+.013*(j%2))
            pebble('White water',['Glass','Foam','Salt'],p,
                   ((.097 if not i else .06),.092,.057+.028*(j%2)),6,j)
    mill.joint('Flow', V((0,.56,1.13)))
    for i,(x,w,top,middle,end) in enumerate(chutes):
        h = 1.145 if i==0 else .771
        for j in range(8 if i==0 else 3):
            a = (j+.5)/(8 if i==0 else 3)-.5
            if i==0 and abs(a)<.08:  # Leave space for the stone bearing.
                continue
            t = (j*.413)%1
            hi = h-.063-t*(.52 if i==0 else .211)
            lo = hi-.118-.065*(1-t)
            y = middle-.066-(h-hi)*.15
            sheet('Rolling light',[(y,hi),(y-.031,lo+.039),(y-.037,lo)],
                  x+a*w,.031+(j%3)*.011,.022,['Foam','Core' if j%2 else 'Glass'])
    mill.joint('Foam', V((0,-.28,WATER)))
    for side in (-1,1):
        for i in range(11):
            t = i*.879
            x = side*(.469+.173*cos(t))
            y = -.055+.138*sin(t)*cos(.413*i)
            h = .247+.086*(i%3)+.026*sin(t)
            s = .017+.007*(i%4)
            drop('Spray','Glass' if i%2 else 'Core',(x,y,h),V((s,s,s*1.43)))
        for i in range(5):
            drop('Splash','Foam',(.188*side+i*.059*side,-.329,.243+.06*(i%2)),
                 V((.033,.032,.045)))
    mill.active, mill.origin = mill.joints['Body']



def fan(at, radius, count, lean, cycle, tint, holes):
    """A palm frond is a shallow V with alternating notches and a ridged midrib."""
    for i,(x,y) in enumerate(local_ring(count,cycle)):
        d, u = V((x,y,0)),V((-y,x,0))
        length = radius*(.84+.14*cos(i*2.14))
        height = lean+.12*cos(i*1.97)
        rings = []
        for k,(t,w,bend) in enumerate(((0,.039,.0),(.28,.147,.168),(.55,.186,.189),
                                       (.61,.116 if holes else .161,.184),(.694,.166,.164),
                                       (.93,.068,.028),(1,.008,-.054))):
            p = V(at)+length*(d*t+Z*(bend+t*height))
            rings.append([p+u*(a*w*length)+Z*(b*w*length*.48)
                          for a,b in ((-1,0),(0,.9),(1,0),(0,.16))])
        a,b,c = tint[i%len(tint)]
        mill.loft('Palm leaf',rings,[a,a,b,b,b,c])


def greenery():
    # Place the stems to either side of the wheel so every viewing angle keeps
    # the hub and paddles clear, including when the player turns the display.
    line = [(-.865,.192,.198),(-.891,.125,.574),(-.866,.129,.886),(-.721,.095,1.211)]
    pipe('Palm stem',['Bark','Rust','Varnish'],line,(.081,.064,.057,.042),8)
    for a,b in zip(line,line[1:]):
        p,q = V(a),V(b)
        for t in (.36,.7):
            c = p.lerp(q,t)
            pipe('Palm bark','Honey',[c,c+(q-p)*.09],.072 if a[2]<.6 else .058,7)
    fan(line[-1],.381,9,.083,.29,
        [('Fern','Apple','Lime'),('Fern','Leaf','Apple'),('Leaf','Apple','Sprout')],True)
    for x,y in ((-.658,.067),(-.734,.017),(-.805,.042)):
        pebble('Coconut',['Rust','Varnish','Honey'],(x,y,1.177),(.064,.073,.073),6)
    for side in (-1,1):
        fan((side*.918,.818,.883),.154,5,.82,.18,
            [('Fern','Jade','Ice'),('Fern','Leaf','Apple')],False)
        fan((side*.886,-.655,.235),.178,5,.86,.34,
            [('Fern','Leaf','Apple'),('Leaf','Apple','Lime')],False)
    fan((.842,.122,.64),.241,7,.061,.17,
        [('Fern','Leaf','Apple'),('Leaf','Apple','Sprout')],True)
    pipe('Young palm','Fern',[(.881,.113,.239),(.842,.122,.652)],(.049,.034),7)


def coral(at, scale, twist, inks):
    f = V((cos(twist),sin(twist),0))
    g = Z.cross(f)

    def branch(offsets, r):
        line = [V(at)+scale*(f*a+g*b+Z*c) for a,b,c in offsets]
        pipe('Staghorn coral',inks,line,tuple(scale*v*r for v in (1,.79,.69,.44)),6,g)

    branch([(0,0,0),(-.017,0,.16),(.027,.025,.342),(.001,.039,.424)],.054)
    branch([(.001,0,.064),(.127,0,.107),(.157,.014,.19),(.151,0,.235)],.043)
    branch([(-.01,0,.146),(-.124,0,.187),(-.124,-.028,.268),(-.144,-.03,.312)],.045)
    branch([(-.01,0,.242),(.085,0,.27),(.12,.005,.332),(.112,.005,.377)],.032)
    branch([(-.014,0,.084),(-.041,.093,.139),(-.051,.104,.207),(-.08,.129,.249)],.039)


def details():
    red = ['Lava','Shrimp','Salmon']
    yellow = ['Rust','Varnish','Sun']
    pink = ['Orchid','Magenta','Peach']
    coral((.778,-.262,.214),1.43,.755,red)
    coral((-.728,-.246,.243),1.1,-.288,pink)
    coral((.871,.405,.876),1.03,-.52,pink)
    fan((.621,.779,1.36),.297,6,.12,.23,
        [('Fern','Jade','Ice'),('Fern','Leaf','Lime')],False)
    fan((-.593,.843,1.397),.223,5,.042,.785,
        [('Fern','Leaf','Apple'),('Leaf','Apple','Lime')],False)
    coral((.713,-.76,.232),.521,.13,yellow)
    coral((-.759,-.809,.238),.593,.078,red)
    for i in range(3):
        x, y = -.948+.059*i,-.407-.065*i
        h = .423-.057*i
        mill.revolve('Tube sponge',[(.208,.047),(h-.019,.052),(h,.058),(h+.016,.044)],
                     ['Orchid','Magenta','Peach'],7,V((x,y,0)))
        mill.revolve('Sponge opening',[(h,.034),(h+.018,.031)],['Orchid'],7,V((x,y,0)))
    for x,y,r,h in ((.334,-1.068,.094,.193),(-.491,-1.051,.079,.203),
                    (.927,-.53,.094,.23),(-.76,.502,.075,.898)):
        star = [(a*s,b*s) for j,(a,b) in enumerate(local_ring(10,.314))
                for s in (.4 if j%2 else 1.,)]
        mill.loft('Sea star',[[V((x+a*r*t,y+b*r*t,h+z)) for a,b in star]
                  for z,t in ((-.024,.94),(.012,1),(.032,.349))],['Shrimp','Salmon'])
        drop('Star crown','Sun',(x,y,h+.034),V((r*.18,r*.18,.012)))



def export(output):
    """Pack Blender Y-depth to a Unity Z-depth MDA1 grouped by joint and enamel."""
    parts, low, high = {}, V((10.,)*3), V((-10.,)*3)
    for part in ('Body','Wheel','Flow','Foam'):
        joint = bpy.data.objects['WaterMill '+part]
        if tuple(joint.scale)!=(1.,)*3 or not joint.rotation_euler.to_matrix().is_identity:
            raise ValueError(f'Restore the rest pose of {part} before export')
        for obj in sorted(joint.children, key=lambda o:o.name):
            geo = obj.data
            geo.calc_loop_triangles()
            tr = obj.matrix_local
            if tr.determinant() <= 0:
                raise ValueError(f'Apply scale on {obj.name} and fix its winding')
            normal_matrix = tr.inverted().transposed().to_3x3()
            for tri in geo.loop_triangles:
                assert tri.area > 1e-10 and tri.normal.length > .99, obj.name
                mat = geo.materials[tri.material_index]
                key = part,mat.name
                pivot,ink,points,indices = parts.setdefault(key,(joint.location,mat,{},[]))
                n = (normal_matrix @ tri.normal).normalized()
                for vi in reversed(tri.vertices):
                    p = tr @ geo.vertices[vi].co
                    for k in range(3):
                        a = p[k]+pivot[k]
                        low[k], high[k] = min(low[k],a),max(high[k],a)
                    vertex = (p.x,p.z,p.y,n.x,n.z,n.y)
                    indices.append(points.setdefault(vertex,len(points)))
    data = bytearray(b'MDA1'+pack('<I',len(parts)))
    triangles = 0
    for (part,ink),(p,mat,verts,indices) in parts.items():
        for tag in (part,ink):
            assert tag.isascii() and len(tag)<128
            data += bytes([len(tag)])+tag.encode('ascii')
        data += bytes(round(max(0.,min(1.,v))**(1/2.2)*255) for v in mat.diffuse_color[:3])
        data += pack('<3fII',p.x,p.z,p.y,len(verts),len(indices))
        for v in verts:
            data += pack('<6f',*v)
        data += pack(f'<{len(indices)}I',*indices)
        triangles += len(indices)//3
    print(f'WaterMill: {triangles} triangles, {len(parts)} pigments by joint, {len(data)} bytes')
    print(f'Blender-space extents: {low} to {high}',flush=True)
    assert abs(low.z)<1e-6 and high.z<=1.65 and triangles<=14_000
    assert low.x>=-1.08 and high.x<=1.08 and low.y>=-1.23 and high.y<=1.23
    (output/'WaterMill.bytes').write_bytes(data)


def review(folder, quick):
    folder.mkdir(parents=True,exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 6 if quick else 24
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 4
    scene.view_settings.view_transform = 'Standard'
    scene.world = bpy.data.worlds.new('Harbor air')
    scene.world.color = (.29,.36,.44)
    scene.render.image_settings.file_format = 'PNG'
    scene.render.resolution_percentage = 100
    scene.render.use_persistent_data = True
    # Stage objects are not children of a joint and will never reach the game.
    bpy.ops.mesh.primitive_plane_add(size=30,location=(0,0,-.001))
    bpy.context.object.name='Review only'
    bpy.context.object.data.materials.append(pigment('Basalt'))
    for mat in bpy.data.materials:
        if mat.node_tree is None:
            mat.use_nodes = True
        p = mat.node_tree.nodes.get('Principled BSDF')
        p.inputs['Base Color'].default_value = mat.diffuse_color
        p.inputs['Roughness'].default_value = .35 if mat.name in ('Lagoon','Aqua','Jade') else .49
        if mat.name in ('Brass','Sun'):
            p.inputs['Metallic'].default_value = .34
        if mat.name in ('Core','Foam'):
            p.inputs['Emission Color'].default_value = mat.diffuse_color
            p.inputs['Emission Strength'].default_value = .7
    for pos,color,power,size in (((-2.1,-4.3,5.2),(1.,.86,.71),460,3.6),
                                 ((3.62,1.89,4.),(.54,.85,1.),327,2.6),
                                 ((-.65,2.5,3.4),(.55,.86,.9),69,1.8)):
        bpy.ops.object.light_add(type='AREA',location=pos)
        lamp = bpy.context.object
        lamp.data.energy, lamp.data.size, lamp.data.color = power,size,color
        lamp.rotation_euler = (-lamp.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    for elevation,azimuth,pixels in ((25,-13,1200),(60,-18,176),(60,-18,1200)):
        if quick and pixels==176:
            continue
        a,b = radians(elevation),radians(azimuth)
        aim = V((0,.063,.541 if elevation==60 else .691))
        cam.location = aim+V((sin(b)*cos(a),-cos(b)*cos(a),sin(a)))*6
        cam.rotation_euler = (aim-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.data.ortho_scale = 3.03 if elevation==60 else 2.75
        px = 620 if quick else pixels
        scene.render.resolution_x = scene.render.resolution_y = px
        scene.render.filepath = str(folder/f'watermill-{elevation}-{px}.png')
        bpy.ops.render.render(write_still=True)
    if quick:
        return
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            view=area.spaces.active
            view.overlay.show_overlays=False
            view.shading.color_type='MATERIAL'
            view.region_3d.view_distance=3.8
            view.region_3d.view_location=(0,0,.59)
            view.region_3d.view_rotation=V((.38,.73,-.58)).to_track_quat('-Z','Y')
    scene.render.filepath='//watermill-preview.png'
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=None
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'WaterMill.blend'),compress=True)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    out = Path(args[0]).resolve() if args else OUTPUT
    out.mkdir(parents=True,exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system='METRIC'
        mill=Toy('WaterMill',0)
        shore()
        bridge()
        arch()
        falls()
        waterwheel()
        greenery()
        details()
    bpy.context.view_layer.update()
    export(out)
    if len(args)>1 and '--edited' not in args:
        review(Path(args[1]).resolve(),'--quick' in args)
