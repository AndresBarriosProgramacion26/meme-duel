"""PrizeArcade, the interactive crane at the corner of the global field.

blender -b --factory-startup --python-exit-code 1 --python build_prize_arcade.py
Optional arguments following -- are OUTPUT and an editable .blend path.
For hand edits, open the saved .blend in place of --factory-startup and supply
-- OUTPUT --edited. Apply object rotation and scale, leave the pivots at rest.

Metres. The cabinet faces -Y in Blender and -Z in Unity. Five sibling pivots:
Claw descends .34 m, closes to .86 in XZ and returns with Prize. Cable extends
about the top eyelet by 1 + descent/.175. The Sign can pop up .03 on a win.
"""
from math import cos, pi, radians, sin, sqrt, tau
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_arcade_toys import X, Y, Z, ZERO, PIGMENTS, circle
from build_orbit_edge import Orbital, OUTPUT, SPECS, export

MODEL = 'PrizeArcade'
SPECS[MODEL] = (0., 13000, (2.16, 2.46, 1.6))
PIGMENTS.update(Core='A4FFF1', PrSteel='4766A8', PrSlate='222E5C',
                PrMilk='FFF7EC', PrIce='B9E0FF', PrMint='28F6EB',
                PrAqua='0093CF', PrIndigo='4331C0', PrLilac='935EFF',
                PrBerry='BE1465', PrRose='FF5A91', PrPetal='FFB7CE',
                PrHoney='FFB927', PrOrange='FF7C2A', PrCake='FFF0A1')
PIVOTS = dict(Body=ZERO, Claw=V((0,-.13,1.135)), Cable=V((0,-.13,1.31)),
              Prize=V((0,-.13,.45)), Sign=V((0,.785,1.26)))
FLAT = (X, Y, Z)
FRONT = (X, Z, -Y)
SIDES = (-1, 1)


def facing(pitch=42, yaw=-12, roll=0):
    rot = (Matrix.Rotation(radians(yaw), 3, 'Z') @
           Matrix.Rotation(radians(-pitch), 3, 'X') @
           Matrix.Rotation(radians(roll), 3, 'Y'))
    return tuple(rot@v for v in FRONT)


def rect(w, d, r, steps):
    for side in range(4):
        x = (w/2-r)*(1 if side in (0,3) else -1)
        y = (d/2-r)*(1 if side < 2 else -1)
        for i in range(steps+1):
            a = (side + i/steps)*pi/2
            yield x+r*cos(a), y+r*sin(a)


class Arcade(Orbital):
    """Share the split-normal loft and MDA1 packing with the other field props."""

    def tier(self, name, rows, colors, p=ZERO, frame=FLAT, steps=1):
        a,b,n = frame
        self.loft(name, [[p+x*a+y*b+z*n for x,y in rect(w,d,r,steps)]
                         for z,w,d,r in rows], colors, steps>=3)

    def dome(self, name, color, at, r, sides=10, frame=FLAT, scale=(1.,1.,1.),
             latitudes=(-80,-48,-17,17,48,80)):
        a,b,n = frame
        u,v,w = scale
        self.revolve(name, [(w*r*sin(radians(t)), r*cos(radians(t))) for t in latitudes],
                     [color]*(len(latitudes)-1), sides, at, n, u*a, v*b)

    def badge(self, name, points, at, frame, rows, colors):
        a,b,n = frame
        self.loft(name, [[at+size*(a*x+b*y)+h*n for x,y in points]
                         for h,size in rows], colors)


def star(count=5, inner=.55):
    return [((inner if i%2 else 1)*sin(i*pi/count),
             (inner if i%2 else 1)*cos(i*pi/count)) for i in range(count*2)]

def cabinet(t):
    # A chamfered plinth, inset coin return and stepped sides form the terrain.
    t.tier('Floating plinth', [(0,1.98,2.28,.19),(.037,2.095,2.385,.22),
           (.068,2.095,2.385,.22),(.091,2.123,2.405,.224),(.123,2.123,2.405,.224),
           (.146,2.063,2.344,.2),(.146,1.947,2.267,.17)],
           ['Night','Beam','PrSteel','PrSlate','PrSteel','Night'],steps=2)
    t.tier('Prize bay',[(.137,1.93,2.254,.145),(.175,1.99,2.306,.171),
           (.245,1.99,2.306,.171),(.274,1.96,2.29,.166),(.284,1.774,2.15,.145)],
           ['PrIndigo','PrSlate','KeyTop','KeyWall'],steps=2)
    t.tier('Grab mat',[(.275,1.663,1.587,.108),(.29,1.642,1.576,.101)],
           ['Night'],Y*.093,steps=2)
    # The ring is the actual claw target. Its inner surface meets the kitten.
    home = -.13*Y
    t.band('Target',home,FLAT,[(.184,.289),(.299,.289),(.299,.30),(.284,.308),
           (.263,.306),(.236,.306),(.194,.304),(.18,.298)],
           ['PrIndigo','PrIndigo','PrAqua','PrSlate','PrMint','PrSteel','PrSlate','Night'],24)
    for i in range(3):
        angle = radians(72+i*120)
        d = X*cos(angle)+Y*sin(angle)
        v = -X*sin(angle)+Y*cos(angle)
        t.box('Drop mark','Acid',home+.269*d+.307*Z,(.053,.089,.016),(d,v,Z))
    chute = V((0,-1.151,.227))
    t.tier('Coin return', [(-.04,.785,.153,.045),(.025,.783,.154,.045),
           (.041,.745,.138,.036),(.041,.656,.094,.029),(.024,.606,.066,.017)],
           ['PrIndigo','PrIce','PrAqua','Night'],chute,FRONT)
    for side in SIDES:
        # Tapered banks descend from the marquee toward the controls.
        def row(label, color, x, y, z, w, d, h, cut=0.):
            t.box(label,color,(side*x,y,z),(w,d,h),cut=cut)
        row('Outer wing','PrSteel',.92,.125,.34,.245,1.925,.29,.066)
        row('Rail light','PrMint',.92,.125,.484,.24,1.928,.042,.069)
        row('Rub rail','PrSlate',.922,.14,.54,.237,1.924,.087,.07)
        row('Low crown','PrIce',.918,.15,.587,.234,1.915,.035,.064)
        row('Side riser','PrIndigo',.93,.595,.663,.225,1.033,.181,.046)
        row('Summer stripe','PrRose',.926,.592,.764,.236,1.053,.046,.049)
        row('Rear post','PrSlate',.91,.839,.925,.27,.608,.345,.056)
        row('Rear crown','PrSteel',.91,.837,1.104,.278,.621,.049,.063)
        for i in range(3):
            row('Toe lamps','Acid' if i == 0 else 'PrIce',
                .527+.102*i,-1.155,.211,.066,.031,.044)
            row('Breather','Night',.921,-.643+.11*i,.603,.143,.058,.033)
        row('Front guard','PrIndigo',.813,-.554,.375,.042,.429,.204)
        row('Plastic lip','PrLilac',.813,-.554,.478,.056,.439,.046)
        # White gantry rails with real side openings. Keep the player's view
        # into the capsule bed clear from both the low and steep cameras.
        x = side*.875
        shell = [(-.344,.506),(-.33,1.264),(-.184,1.432),(.833,1.432),
                 (.99,1.273),(.99,1.04),(.719,1.04),(.641,1.214),
                 (-.048,1.214),(-.13,1.109),(-.13,.506)]
        frame = (Y,Z,X*side)
        origin = X*x
        t.badge('Cantilever',shell,origin,frame,
                [(-.091,1),(-.052,1),(.034,1),(.08,1)],['PrIndigo','PrIce','Pearl'])
        row('Boot','PrIndigo',.875,-.249,.637,.215,.235,.129,.026)
        row('Trim','Away',.875,-.249,.71,.213,.24,.05,.025)
        row('Vertical inlay','PrSteel',.875,-.345,.947,.101,.023,.398)
        row('Tower LED','Core',.875,-.36,.971,.055,.014,.323)
        row('Roof stripe','Away',.878,.394,1.438,.088,.768,.021,.022)
        row('Sill','PrIce',.911,.274,.828,.195,.41,.103,.038)
        # Recessed speaker and three narrow vents break up the low side wall.
        t.tier('Side grille',[(-.016,.877,.19,.051),(.008,.845,.171,.047),
               (.012,.755,.135,.042)],['PrSteel','Night'],
               side*1.042*X-.223*Y+.338*Z,frame)
        for j in range(5):
            row('Sound slit','PrMint' if j==0 else 'PrSteel',1.057,-.495+j*.129,
                .338,.016,.058,.066 if j in (0,4) else .098)
        t.badge('Energy',star(4,.376),side*1.045*X+.817*Y+.951*Z,frame,
                [(-.01,.123),(.008,.117),(.017,.089)],['PrIndigo','PrLilac'])
        axle = V((x,-.158,1.278))
        t.revolve('Winch wheel',[(-.124,.109),(.083,.148),(.131,.14),
                  (.147,.103),(.174,.092),(.179,.069),(.186,.048)],
                  ['PrSlate','PrIndigo','KeyTop','Away','PrRose','PrBerry'],
                  12,axle,side*X,Y,Z)
        t.badge('Winch star',star(),axle,frame,[(.179,.065),(.19,.061)],['Acid'])
        for y,h in ((.22,.282),(.371,.209),(.518,.15)):
            row('Heat sink','PrSteel',1.032,y,.588,.047,.074,h)

    # Recessed rear panel and sliding bridge.
    t.tier('Service tower',[(.21,1.793,.716,.086),(.909,1.793,.69,.086),
           (.932,1.789,.684,.069),(.957,1.722,.631,.052)],
           ['PrIndigo','PrBerry','PrSlate'],Y*.802)
    for side in SIDES:
        t.band('Marquee sleeve',V((side*.465,.994,0)),FLAT,
               [(.053,.939),(.09,.939),(.09,1.079),(.077,1.096),(.053,1.096)],
               ['PrSlate','PrSteel','PrMint','PrIce','Night'],12)
    t.tier('Scoreboard inset',[(-.08,1.554,.48,.087),(.006,1.562,.477,.08),
           (.034,1.502,.438,.067),(.034,1.414,.395,.043),(.022,1.389,.366,.035)],
           ['PrSlate','PrSteel','KeyTop','Night'],V((0,.46,.666)),FRONT)
    for i,h in enumerate((1,2,3,1,4,2,1,3,2,4,3,2,1)):
        t.box('Sound bars',('PrAqua','PrLilac','PrRose')[i%3],
              (-.63+.105*i,.431,.529+.036*h),(.064,.026,.072*h))
    bridge = V((0,-.13,1.379))
    t.tier('Overhead rail',[(-.053,1.762,.118,.023),(-.029,1.762,.128,.027),
           (.035,1.762,.128,.027),(.064,1.762,.085,.023)],
           ['Night','PrSteel','PrIce'],bridge)
    t.box('Belt','Night',bridge+.066*Z,(1.682,.041,.017))
    for side in SIDES:
        t.box('Slider LED','Core',bridge+side*.512*X-.067*Y,(.451,.016,.027))
    t.tier('Carriage',[(-.054,.346,.239,.047),(-.024,.369,.269,.061),
           (.072,.369,.269,.061),(.09,.33,.237,.055)],
           ['PrSlate','PrIndigo','PrLilac'],bridge)
    for i in (-1,0,1):
        t.box('Skid', 'Acid' if i == 0 else 'Away',
              bridge+i*.085*X+.092*Z, (.056,.15,.022))
    t.band('Eyelet',PIVOTS['Cable'],FLAT,
           [(.034,-.035),(.046,-.035),(.079,.015),(.079,.037),(.031,.037)],
           ['PrSteel','PrSlate','Night','Night','PrIndigo'],12)


def controls(t):
    at = V((0,-.932,.337))
    f = (X,Y*.976+Z*.218,-Y*.218+Z*.976)
    a,b,n = f
    t.tier('Control deck',[(-.118,1.74,.376,.079),(-.016,1.793,.469,.097),
           (.009,1.798,.47,.098),(.045,1.742,.436,.085),(.048,1.656,.377,.073)],
           ['PrIndigo','Away','PrIce','Pearl'],at,f,2)
    t.tier('Fascia',[(.042,1.418,.341,.116),(.054,1.389,.322,.101)],
           ['PrSlate'],at,f,3)
    # A real ball top and thick push buttons with separate expanding bezels.
    stick = at-.464*a
    t.revolve('Stick boot',[(.04,.162),(.076,.152),(.082,.118),(.1,.113),(.129,.082),
              (.14,.056),(.257,.042)],['PrIndigo','Core','Night','PrSteel','Night','PrIce'],
              14,stick,n,a,b)
    t.dome('Ball top','Away',stick+n*.279,.131,14,f,latitudes=(-83,-56,-29,0,29,56,83))
    t.dome('Stick reflection','Pearl',stick-.054*a+n*.395,.024,7,f,(1.46,.88,.52))
    for x,c,r in ((.244,'PrMint',.109),(.521,'Acid',.143)):
        t.revolve('Plunger',[(.047,r),(.082,r),(.095,r*.83),(.092,r*.78),
                  (.142,r*.78),(.163,r*.65),(.169,r*.42)],
                  ['Night','PrIce','Night',c,c,c],14,at+x*a,n,a,b)
    for i in range(3):
        t.badge('Play', [(-.038,.061),(.018,0),(-.038,-.061),
                (.006,-.061),(.06,0),(.006,.061)], at+(.105*i-.166)*a,
                f,[(.051,1),(.067,1)],['Acid' if i==2 else 'PrMint'])

def marquee(t):
    center = PIVOTS['Sign']
    t.joint('Sign', center)
    a,b,n = facing(42,0)
    a = a*.924
    frame = a,b,n
    for s in SIDES:
        # Twin guide rods slide inside the rear sleeves without touching the frame.
        t.revolve('Sign shaft',[(.983,.044),(1.269,.044)],['PrIce'],12,
                  s*.465*X+.994*Y)
        # The marquee echoes the cat waiting directly under the claw.
        ear = [(-.197,.147),(.008,.381),(.089,.381),(.154,.331),
               (.217,.079),(-.169,.08)]
        p = center+s*.53*a
        t.badge('Cat ear',ear,p,(s*a,b,n),[(-.13,.967),(-.025,1),(.019,.924)],
                ['PrBerry','PrRose'])
        t.badge('Inner ear',ear,p+s*.021*a+.11*b,(s*a,b,n),
                [(.01,.567),(.035,.567)],['PrCake'])
    t.tier('Cat marquee',[(-.162,1.53,.491,.184),(-.123,1.623,.565,.211),
           (-.059,1.65,.596,.232),(-.013,1.649,.597,.24),(.044,1.6,.559,.221),
           (.065,1.512,.492,.192),(.073,1.457,.452,.174),(.059,1.398,.415,.149)],
           ['PrIndigo','PrBerry','Away','PrRose','PrPetal','Acid','PrSlate'],
           center,frame,4)
    t.tier('LED panel',[(.044,1.406,.421,.15),(.077,1.382,.404,.144)],
           ['Night'],center,frame,4)
    for side in SIDES:
        # Raised pixel strips are sized to survive the gameplay camera.
        def led(x,y,w,h,color='PrMint'):
            t.box('LED', color, center+side*x*a+y*b+.084*n, (w,h,.023), frame)
        led(.287,.059,.117,.133)
        led(.372,.028,.052,.073)
        led(.202,.028,.052,.073)
        t.box('Glint','Core',center+side*.309*a+.084*b+.096*n,(.041,.042,.019),frame)
        led(.146,-.044,.049,.062,'PrCake')
        led(.096,-.097,.051,.057,'PrCake')
        for pos in (.408,.494):
            led(pos,-.054,.057,.073,'Away')
        t.badge('Marquee glint',star(4,.32),center+side*.584*a+.044*b,frame,
                [(.071,.076),(.102,.076)],['Acid'])
    t.box('Smile', 'PrCake', center-.125*b+.084*n, (.141,.055,.023), frame)

def marbles(t):
    # Side capsules do not enter the centre's .37 metre grab cylinder.
    for x,y,r,c in ((-.603,-.512,.109,'PrMint'),(-.351,-.522,.125,'PrLilac'),
                    (.605,-.537,.1,'PrOrange'),(.309,-.53,.123,'PrAqua'),
                    (-.645,.039,.106,'PrRose'),(.641,-.018,.112,'PrLilac'),
                    (-.17,.275,.138,'PrMint'),(.151,.274,.138,'Away')):
        f = facing(40,52*x,211*x)
        a,b,n = f
        # Seat even the tilted, faceted shells directly into the foam bed.
        shell = [(z*r,w*r) for z,w in
                 ((-.957,.29),(-.589,.81),(-.123,.98),(.095,1),(.602,.8),(.96,.28))]
        bottom = min((z*b+w*(i*a+j*n)).z for z,w in shell for i,j in circle(9))
        at = V((x,y,.288-bottom))
        t.revolve('Capsule',shell,
                  ['PrIce','Pearl','Night',c,c],9,at,b,a,n)
        t.dome('Tab','Acid',at+.973*n*r,.023,6,(a,b,n),(1,1,.62),(-63,2,73))

    # Individually sculpted silhouettes avoid flat stickers in the prize bin.
    for heart in (False, True):
        p = V((.478,-.254,.453)) if heart else V((.475,.213,.475))
        f = facing(57, -23, 21 if heart else -15)
        path = [(-.988,.135),(-.989,.467),(-.706,.797),(-.324,.836),
                (0,.548),(.324,.836),(.706,.797),(.989,.467),(.988,.135),
                (.747,-.249),(0,-.937),(-.747,-.249)] if heart else star(5,.58)
        t.badge('Heart' if heart else 'Star',path,p,f,
                [(-.154,.111),(-.053,.193),(.033,.203),(.085,.168),(.099,.114)],
                ['PrBerry','Away','PrRose','PrRose'] if heart else
                ['PrOrange','PrHoney','Acid','Acid'])
        a,b,n = f
        if heart:
            t.dome('Glint','Pearl',p-.082*a+.071*b+.097*n,.025,7,f,
                   (1.,1.46,.42),(-71,2,73))
        else:
            for s in SIDES:
                t.dome('Dot','Night',p+s*.042*a+.097*n,.016,7,f,
                       (1.,1.9,.62),(-71,2,73))

    # Duck, then a tiny blue octopus tucked in the back corner.
    at = V((-.485,-.194,.452))
    f = facing(40,7,9)
    a,b,n = f
    t.dome('Ducky','Joy',at,.166,12)
    for s in SIDES:
        t.dome('Duck eye','Night',at+s*.076*a+.043*b+.139*n,.022,8,f)
    t.dome('Bill','PrOrange',at-.034*b+.155*n,.061,10,f,(1.38,.571,.72))
    t.dome('Tuft','Acid',at+.152*b-.036*n,.048,8,f,(.74,1.26,.92))
    at = V((-.455,.207,.449))
    f = facing(56,-21,-8)
    a,b,n = f
    t.dome('Octopus','Soda',at,.156,12)
    for s in SIDES:
        t.dome('Jelly eye','Night',at+s*.072*a+.042*b+.131*n,.021,7,f)
    t.revolve('Jelly mouth',[(.139,.025),(.167,.041),(.187,.036),
              (.187,.019),(.159,.014)],['PrAqua','Core','Core','Night'],
              8,at-.015*b,n,a,b)
    for i in range(4):
        t.dome('Tentacle','PrAqua',at+(i-1.5)*.076*X-.112*Z-.063*Y,
               .054,8,scale=(.86,1.139,1.),latitudes=(-73,-20,32,78))


def kitten(t):
    at = PIVOTS['Prize']
    t.joint('Prize',at)
    f = facing(46,-13)
    a,b,n = f
    r = .16
    # Plush belly with a flattened foot resting on the grab mat.
    t.revolve('Lucky cat',[(-.1598,.025)]+[(r*sin(radians(q)),r*cos(radians(q)))
              for q in (-63,-42,-23,0,21,42,63,81)],['PrMilk']*8,16,at)
    for side in SIDES:
        ear = [(-.062,-.02),(.022,.074),(.045,.068),(.064,-.03)]
        pt = at+b*.103+side*.087*a
        t.badge('Ear',ear,pt,(a*side,b,n),
                [(-.06,.867),(.002,1),(.058,.87)],['PrHoney','PrOrange'])
        t.badge('Pink',ear,pt+.003*b,(a*side,b,n),
                [(.052,.527),(.069,.49)],['PrPetal'])
        eye = at+side*.067*a+.017*b+sqrt(r*r-.067**2-.017**2)*n
        t.dome('Eye','Night',eye,.026,10,f,(.93,1.22,.62),(-62,-11,32,76))
        t.dome('Shine','Pearl',eye-.006*a+.009*b+.015*n,.0072,6,f,
               latitudes=(-69,0,72))
        cheek = at+side*.101*a-.031*b+.121*n
        t.dome('Cheek','PrRose',cheek,.026,8,(a*.76-side*n*.64,b,n*.76+side*a*.64),
               (1.,.61,.31),(-64,9,68))
        for j in range(2):
            t.beam('Whisker','Giggle',at+side*.091*a-(.055+j*.017)*b+.111*n,
                   at+side*.119*a-(.055+j*.029)*b+.078*n,.0054,5)
        lip = [at+side*(.002+.012*k)*a+(.005*(k-1.5)**2-.048)*b+.153*n
               for k in range(4)]
        for p,q in zip(lip,lip[1:]):
            t.beam('Mouth','Giggle',p,q,.0054,6)
    t.dome('Nose','Giggle',at-.023*b+.158*n,.013,7,f,(1.,.65,.62),(-77,0,77))
    for j in (-1,0,1):
        p = at+j*.034*a+.109*b+.109*n
        t.dome('Tabby spot','PrOrange',p,.028,8,(a,(b-n)*.707,(n+b)*.707),
               (.583,1.7 if j==0 else 1.16,.4),(-73,-5,71))

def arm(t):
    anchor = PIVOTS['Cable']
    t.joint('Cable',anchor)
    t.revolve('Lift cable',[(-.175,.023),(.003,.023)],['PrIndigo'],10,anchor)
    t.joint('Claw',PIVOTS['Claw'])
    center = PIVOTS['Claw']
    t.revolve('Grab hub',[(-.088,.079),(-.075,.112),(-.047,.128),(-.023,.143),
              (.017,.143),(.047,.115),(.055,.077),(.068,.065),(.086,.05),(.086,.038),(-.01,.037)],
              ['Night','PrMint','PrAqua','PrSteel','Pearl','PrIce','PrHoney','PrOrange','PrHoney','Night'],
              16,center)
    for i in range(3):
        angle = radians(72)+i*tau/3
        r = X*cos(angle)+Y*sin(angle)
        v = -X*sin(angle)+Y*cos(angle)
        # The toe just clears the widest part of the capsule as it closes.
        f = (r,Z,v)
        hook = [(.101,-.023),(.129,.018),(.28,-.058),(.318,-.126),
                (.323,-.263),(.297,-.314),(.215,-.373),(.191,-.365),
                (.198,-.347),(.267,-.274),(.266,-.14),(.238,-.101)]
        t.badge('Finger',hook,center,f,
                [(-.037,1),(-.023,1),(.024,1),(.037,1)],
                ['PrSteel','PrIce','Pearl'])
        t.revolve('Hinge',[(-.056,.03),(-.032,.053),(.039,.053),
                  (.056,.039),(.058,.026)],['PrHoney','PrSteel','PrOrange','Acid'],
                  10,center+.164*r-.03*Z,v,r,Z)
        t.box('Grip LED','Away', center+.32*r-.194*Z,
              (.015,.058,.109),(r,v,Z))
        shoe = [(.202,-.342),(.229,-.36),(.211,-.382),
                (.192,-.382),(.19,-.359)]
        t.badge('Toe',shoe,center,f,[(-.044,1),(.044,1)],['PrOrange'])

def check_bounds():
    bpy.context.view_layer.update()
    for name,pivot in PIVOTS.items():
        joint = bpy.data.objects[MODEL+' '+name]
        assert (joint.location-pivot).length < 1e-6
        for obj in joint.children:
            for point in obj.data.vertices:
                v = obj.matrix_world @ point.co
                assert abs(v.x) <= 1.08 and abs(v.y) <= 1.23 and -.0001 <= v.z <= 1.60, (obj.name,v)


def main(args):
    out = Path(args[0]).resolve() if args else OUTPUT
    out.mkdir(parents=True,exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        t = Arcade(MODEL)
        for build in (cabinet,controls,marbles,kitten,marquee,arm):
            build(t)
    check_bounds()
    export(MODEL,out)
    if len(args)>1 and args[1]!='--edited':
        for area in bpy.context.screen.areas if bpy.context.screen else []:
            if area.type == 'VIEW_3D':
                view = area.spaces.active
                view.overlay.show_overlays = False
                view.shading.color_type = 'MATERIAL'
                view.region_3d.view_distance = 3.88
                view.region_3d.view_location = Z*.80
                view.region_3d.view_rotation = V((.16,.48,-.866)).to_track_quat('-Z','Y')
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(args[1]).resolve()),compress=True)


if __name__ == '__main__':
    main(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
