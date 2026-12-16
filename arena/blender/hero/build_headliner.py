"""Rebuild the Muop Atlas outfit for the Meme Duel familiar gallery in Blender.

blender -b --factory-startup --python-exit-code 2 --python build_headliner.py -- [out.fbx] [out.blend]
The default FBX goes into Unity Resources. Existing import settings belong to Unity.
Headliner.cs samples the display pose at a fixed time for gallery playback and scrubbing.
"""
from pathlib import Path
import sys
from math import cos, sin, pi, radians

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from forge import (Part, V, X, Y, Z, rot, finish_scene, GLASS, LAMP, METAL,
                   PULSE, RUBBER, SHELL)
from atlas_face import (head, emblem, INK, CREAM, BLUE, MINT, ROSE, SUN, MID,
                        LILAC, STEEL, CYAN)

COBALT, IRON, FOAM = 0x23329d, 0x364075, 0xa7fff7
SIDES = ((-1, 'L'), (1, 'R'))


def mirror(points, sign):
    return [(sign*x,y) for x,y in points]


def fastener(g, center, radius=.035, angles=(0,0,0), tint=LILAC):
    g.disc(center,radius,radius,.022,INK,8,angles,.002,METAL,pi/8,.005)
    g.disc(V(center)+rot(angles)@(-Z*.012),radius*.65,radius*.65,.013,tint,6,angles,.001,METAL,0.,.003)


def chassis(root):
    g = Part('Chassis',root,(0,1.15,0))
    g.blob((0,.09,0),(.494,.365,.323),MID,.74,24,.013,METAL)
    g.blob((0,.47,0),(.641,.497,.397),INK,.75,30,.016,SHELL)
    g.blob((0,.49,.26),(.578,.401,.246),IRON,.55,20,.012,METAL)
    # Floating ribs nest behind the breastplate and expose blue flex joints.
    for i in range(3):
        h = .035+.125*i
        # Split the shallow chevron into a pair of convex facets.
        for s,_ in SIDES:
            g.plate(mirror([(0,h-.047),(.227,h-.016),(.37,h+.102),(.312,h+.148),(0,h+.092)],s),
                    -.364-.033*i,.101,BLUE if i==1 else IRON,.016,rim=.004)
    g.blob((0,.790,0),(.545,.181,.396),INK,.68,28,.012,SHELL)
    g.ring((0,.869,0),.504*X,.402*Z,.087,MID,.008,RUBBER,34,9)
    g.ring((0,.843,0),.568*X,.467*Z,.032,MINT,.003,LAMP,32,8)
    for s,_ in SIDES:
        side = lambda points:mirror(points,s)
        g.plate(side([(.06,.656),(.327,.836),(.657,.815),(.759,.646),(.442,.277),(.265,.247)]),
                -.386,.388,BLUE,.052,rim=.014)
        g.plate(side([(.102,.665),(.352,.816),(.665,.741),(.668,.621),(.453,.451),(.272,.465)]),
                -.445,.163,SUN,.032,rim=.008)
        g.plate(side([(.176,.646),(.338,.733),(.596,.722),(.599,.669),(.433,.567),(.313,.551)]),
                -.493,.091,INK,.013,rim=.004)
        g.plate(side([(.245,.642),(.371,.694),(.542,.689),(.425,.622),(.291,.597)]),
                -.514,.048,MINT,.008,rim=.002,finish=LAMP)
        g.plate(side([(.265,.278),(.469,.359),(.671,.581),(.675,.421),(.525,.221),(.390,.157)]),
                -.361,.218,LILAC,.037,rim=.007,finish=METAL)
        for k in range(3):
            x=.432+k*.048
            y=.261+k*.048
            g.blob((s*x,y,-.369),(.014,.043,.019),INK,.34,9,.001,RUBBER,(0,0,s*32))
        fastener(g,(s*.576,.549,-.451),.029)
    # The game's diamond crest stays legible even when the shoulder plates move.
    for radius, depth, z, col, finish in [
        (.398,.175,-.397,INK,METAL),(.338,.132,-.482,STEEL,METAL),
        (.295,.083,-.539,INK,SHELL),(.259,.047,-.577,0x121b49,GLASS)]:
        g.disc((0,.509,z),radius,radius,depth,col,4,rim=.006,finish=finish,bevel=.03)
    emblem(g,(0,.509,-.608),.217,animated=True)

    # Belt with two slotted hip guards and a magenta power indicator.
    g.blob((0,-.121,0),(.515,.166,.354),INK,.53,24,.011,RUBBER)
    g.disc((0,-.079,-.354),.201,.126,.084,STEEL,6,rim=.006)
    g.disc((0,-.079,-.398),.149,.086,.042,INK,6,rim=.004)
    for i in (-1,0,1):
        g.blob((.061*i,-.079,-.422),(.019,.041,.014),ROSE,.24,10,.001,LAMP,(0,0,-18))
    for s,_ in SIDES:
        g.plate(mirror([(.214,-.191),(.268,.041),(.546,.052),(.688,-.243),(.51,-.338),(.28,-.277)],s),
                -.304,.433,BLUE,.034,rim=.009)
        g.plate(mirror([(.304,-.057),(.498,-.023),(.581,-.178),(.429,-.234),(.296,-.211)],s),
                -.351,.119,SUN,.028,rim=.006)
        g.plate(mirror([(.344,-.101),(.506,-.074),(.528,-.118),(.356,-.148)],s),
                -.376,.056,INK,.011,rim=.003)
    return g


def boots(root,s,k):
    # The ankle pivot is well above the sole. The contact point remains at table y=0.
    g = Part('Boot_'+k,root,(s*.411,0,-.11 if s==1 else .115))
    g.blob((0,.659,.065),(.183,.406,.189),INK,.58,18,.011,RUBBER,(0,0,s*13))
    g.blob((-s*.058,.920,.047),(.214,.203,.222),MID,.78,16,.009,METAL)
    g.blob((0,.799,-.091),(.19,.139,.163),INK,.61,16,.006,RUBBER)
    g.blob((0,.451,.018),(.263,.307,.258),BLUE,.58,22,.013,SHELL)
    g.blob((0,.124,-.106),(.329,.119,.419),INK,.51,26,.013,METAL)
    g.blob((0,.183,-.103),(.342,.052,.445),MINT,.46,28,.007,LAMP)
    g.blob((0,.289,-.103),(.323,.110,.435),CREAM,.501,28,.010,SHELL)
    g.blob((0,.359,-.048),(.291,.167,.357),BLUE,.64,20,.009,SHELL)
    for j in (-1,1):
        g.plate([(-.147,.266),(-.122,.334),(.206,.335),(.185,.253)],
                -.317,.105,COBALT,.017,rim=.004,center=(0,0,-.114),angles=(0,-90*j,0))
        for x in (-.082,-.008,.066):
            g.blob((.320*j,.295,-.09+x),(.012,.021,.016),MINT,.39,9,.001,LAMP)
    g.plate([(-.226,.155),(-.26,.290),(-.189,.335),(.188,.335),(.26,.290),(.226,.155)],
            -.554,.258,SUN,.033,rim=.009)
    g.plate([(-.175,.184),(-.218,.249),(-.166,.283),(.166,.283),(.218,.249),(.175,.184)],
            -.577,.098,INK,.022,rim=.004)
    for x in (-.12,0,.12):
        g.blob((x,.232,-.58),(.022,.032,.013),MINT,.43,10,.001,LAMP)
    g.plate([(-.24,.676),(-.156,.851),(.156,.851),(.24,.676),(.195,.488),(0,.424),(-.195,.488)],
            -.275,.256,INK,.042,rim=.009)
    g.plate([(-.211,.674),(-.139,.805),(.139,.805),(.211,.674),(.155,.524),(0,.471),(-.155,.524)],
            -.316,.145,LILAC,.027,rim=.007,finish=METAL)
    g.disc((0,.653,-.308),.146,.156,.094,BLUE,6,rim=.005)
    g.disc((0,.651,-.361),.088,.096,.031,MINT,4,rim=.003,finish=LAMP)
    for j in (-1,1):
        angle = (0,-j*90,0)
        g.disc((j*.247,.421,.031),.151,.167,.112,INK,10,angle,.007)
        g.disc((j*.309,.421,.031),.112,.125,.049,STEEL,10,angle,.004)
        g.disc((j*.338,.421,.031),.062,.070,.022,ROSE,8,angle,.002,LAMP)
    g.ring((0,.825,.06),X*.178,Z*.189,.042,IRON,.004,METAL)
    g.ring((0,.876,.06),X*.176,Z*.188,.019,MINT,.002,LAMP)
    return g


def arm(parent,s,k):
    shoulder = Part('Arm_'+k,parent,(s*.666,.648,-.015))
    shoulder.blob((0,-.238,0),(.209,.317,.197),INK,.76,20,.012,RUBBER)
    shoulder.ring((0,-.226,0),X*.187,Z*.193,.039,STEEL,.005,METAL)
    shoulder.ring((0,-.316,0),X*.187,Z*.193,.025,MINT,.003,LAMP)
    shoulder.blob((0,-.444,0),(.197,.188,.192),IRON,.79,18,.009,METAL)
    guard = Part('Guard_'+k,shoulder)
    guard.blob((0,.01,.005),(.300,.249,.291),MID,.61,20,.011,SHELL)
    p = lambda points:mirror(points,s)
    guard.plate(p([(-.211,.217),(.063,.313),(.315,.21),(.435,-.099),(.282,-.213),(-.121,-.101)]),
                -.241,.508,INK,.051,rim=.011)
    guard.plate(p([(-.188,.221),(.044,.309),(.295,.215),(.415,-.069),(.226,-.118),(-.096,-.034)]),
                -.289,.438,SUN,.048,rim=.010)
    guard.plate(p([(-.061,.197),(.072,.226),(.239,.144),(.345,-.022),(.192,-.016),(-.025,.083)]),
                -.321,.153,BLUE,.028,rim=.004)
    guard.plate(p([(.044,.146),(.167,.129),(.252,.029),(.164,.056),(.068,.089)]),
                -.344,.062,MINT,.011,rim=.003,finish=PULSE)
    fastener(guard,(-.098*s,.126,-.300),.033)
    guard.disc((s*.309,.012,-.007),.155,.148,.124,INK,10,(0,-s*90,0),.005)
    guard.disc((s*.383,.011,-.008),.102,.103,.036,ROSE,10,(0,-s*90,0),.003,LAMP)

    gauntlet = Part('Cuff_'+k,shoulder,(0,-.457,0))
    gauntlet.blob((0,-.184,0),(.249,.260,.239),INK,.59,20,.011,METAL)
    gauntlet.blob((0,-.198,0),(.278,.198,.259),BLUE,.62,22,.008,SHELL)
    gauntlet.ring((0,-.297,0),X*.263,Z*.249,.043,INK,.006,METAL)
    gauntlet.ring((0,-.309,0),X*.285,Z*.278,.022,MINT,.002,LAMP)
    gauntlet.plate(p([(-.193,-.018),(-.093,.039),(.197,.021),(.248,-.152),(.133,-.259),(-.162,-.221)]),
                   -.239,.296,CREAM,.043,rim=.007)
    gauntlet.plate(p([(-.143,-.052),(.123,-.034),(.181,-.114),(.076,-.214),(-.098,-.171)]),
                   -.269,.137,INK,.024,rim=.004)
    for i in range(-1,2):
        gauntlet.blob((s*(i*.067+.016),-.118,-.275),(.017,.042,.014),
                      MINT if i<1 else ROSE,.35,10,.002,LAMP,(0,0,s*-21))
    paw = Part('Paw_'+k,gauntlet,(0,-.389,0))
    paw.blob((0,-.164,.01),(.277,.222,.185),INK,.72,19,.011,RUBBER)
    paw.blob((0,-.157,-.054),(.271,.207,.163),CREAM,.73,20,.009,SHELL)
    for finger in (-1,0,1):
        x = finger*.152*s
        y = -.34+.059*abs(finger)
        tilt = (0,0,s*16*finger)
        paw.blob((x,y,-.017),(.112,.149,.144),CREAM,.62,16,.008,SHELL,tilt)
        paw.blob((x,y-.036,-.143),(.07,.079,.041),INK,.72,14,.004,METAL,tilt)
        paw.blob((x,y-.037,-.177),(.050,.059,.017),ROSE,.77,12,.001,LAMP,tilt)
    paw.blob((-.219*s,-.123,-.099),(.101,.137,.116),CREAM,.63,16,.006,SHELL,(0,0,-47*s))
    paw.blob((-.232*s,-.114,-.195),(.058,.077,.039),ROSE,.74,14,.003,GLASS,(0,0,-47*s))
    paw.disc((0,-.159,-.208),.147,.110,.067,INK,10,rim=.004,finish=METAL)
    paw.disc((0,-.161,-.25),.108,.078,.022,ROSE,10,rim=.003,finish=LAMP)
    paw.blob((-.021,-.177,-.261),(.043,.018,.006),0xff9abc,.76,10,0.,LAMP)
    paw.plate([(-.192,-.084),(.196,-.084),(.218,-.214),(0,-.343),(-.206,-.215)],
              .128,.093,SUN,.021,rim=.006)
    return shoulder


def wing(parent,s,k):
    mount = Part('Wing_'+k,parent,(s*.518,.71,.387))
    mount.blob((s*.168,.113,.073),(.378,.327,.262),MID,.67,18,.009,METAL)
    mount.disc((s*.326,.23,.352),.247,.241,.098,INK,10,rim=.009)
    mount.disc((s*.326,.23,.414),.182,.187,.082,BLUE,10,rim=.006)
    mount.ring((s*.326,.23,.455),X*.134,Y*.134,.018,MINT,.003,LAMP)
    mount.disc((s*.326,.23,.455),.083,.086,.035,ROSE,8,rim=.003,finish=LAMP)
    mount.arc((0,0,0),(s*.252,.23,.002),(s*.414,.33,-.081),(s*.705,.389,-.053),
              .143,.119,INK,.012,SHELL,14,11)
    # Individually articulated, rounded polygon flight vanes. Their tips stop just
    # short of three metres on each side even with the outer pivots fully deployed.
    dimensions=((1.987,.274,37,.415,.416,.091),
                (1.791,.25,16,.546,.324,.206),
                (1.50,.203,-5,.552,.189,.298))
    for j,(length,wide,degrees,x,y,z) in enumerate(dimensions):
        g=Part(f'Vane{j}_{k}',mount,(s*x,y,z))
        a=radians(degrees)
        def span(u,v):
            return (s*(u*length*cos(a)-wide*v*sin(a)),
                    u*length*sin(a)+wide*v*cos(a))
        def skin(points,depth,thick,col,edge=.015,finish=SHELL,rim=.006):
            g.plate([span(u,v) for u,v in points],depth,thick,col,edge,rim=rim,finish=finish)
        skin([(-.096,-.42),(.042,.73),(.184,1.06),(.80,.93),(.965,.70),(1.,.141),
              (.858,-.439),(.581,-.807),(.103,-.88)],-.068,.229,INK,.045)
        skin([(.029,.19),(.153,.862),(.767,.828),(.947,.545),(.957,.21),
              (.705,-.269),(.173,-.48)],-.113,.157,BLUE,.026,METAL)
        skin([(.088,.418),(.212,.976),(.775,.892),(.963,.562),(.964,.317),
              (.578,.398),(.201,.315)],-.143,.136,CREAM if j!=1 else SUN,.019)
        skin([(.212,.678),(.256,.811),(.744,.761),(.887,.55),(.434,.594)],
             -.161,.071,INK,.009,SHELL,.002)
        skin([(.278,.712),(.63,.682),(.75,.612),(.304,.634)],-.176,.048,MINT,.006,LAMP,.001)
        skin([(.156,.151),(.284,.297),(.953,.238),(.828,-.17),(.554,-.452),(.229,-.417)],
             -.139,.092,INK,.012)
        skin([(.222,.057),(.311,.177),(.898,.109),(.772,-.139),(.474,-.28),(.272,-.233)],
             -.166,.078,MINT if j!=1 else CYAN,.012,PULSE,.002)
        skin([(.293,.097),(.407,.139),(.826,.061),(.636,-.044),(.319,-.064)],
             -.182,.05,FOAM,.005,LAMP,.001)
        skin([(.094,-.47),(.21,-.476),(.654,-.505),(.503,-.685),(.161,-.718)],
             -.113,.142,ROSE if j==1 else COBALT,.013)
        # A staggered checker stripe ties the wing to the race graphics in the menu.
        if j==0:
            for stripe in range(6):
                u=.255+stripe*.045
                v=.428 if stripe%2 else .669
                skin([(u,v),(u+.047,v),(u+.069,v+.189),(u+.021,v+.189)],
                     -.182,.046,BLUE,.004,SHELL,0.)
            skin([(.702,.430),(.745,.430),(.792,.784),(.75,.801)],-.181,.052,ROSE,.005,LAMP,.001)
            skin([(.778,.422),(.814,.418),(.854,.711),(.818,.744)],-.182,.049,ROSE,.005,LAMP,.001)
        else:
            skin([(.717,.347),(.746,.345),(.805,.77),(.773,.793)],
                 -.176,.063,BLUE,.005,SHELL,.001)
            skin([(.788,.319),(.812,.323),(.875,.67),(.84,.70)],
                 -.176,.063,COBALT,.005,SHELL,.001)
        # Behind the wing, a structural spar and a polished return edge.
        skin([(.11,-.069),(.21,.693),(.818,.633),(.903,.153),(.697,-.32),(.235,-.59)],
             .115,.076,IRON,.012,METAL)
        skin([(.205,.083),(.756,.213),(.821,.048),(.374,-.216),(.228,-.182)],
             .157,.056,MINT,.009,LAMP,.001)
        for i in range(3):
            u=.119+.050*i
            skin([(u-.011,.119),(u+.011,.125),(u-.023,-.807),(u-.048,-.809)],
                 -.191,.078,SUN if i==0 else BLUE,.005,SHELL,.003)
        p=span(.124,.598)
        fastener(g,(p[0],p[1],-.138),.03)
    span = lambda points:mirror(points,s)
    mount.plate(span([(.124,.207),(.363,.664),(.668,.755),(.932,.527),(.888,.094),(.495,-.192),(.184,-.138)]),
                -.149,.339,INK,.069,rim=.014)
    mount.plate(span([(.237,.272),(.412,.672),(.674,.689),(.863,.487),(.825,.189),(.458,.012),(.258,.084)]),
                -.196,.268,BLUE,.043,rim=.009)
    mount.plate(span([(.297,.398),(.416,.636),(.645,.643),(.851,.483),(.793,.378),(.548,.501)]),
                -.242,.156,SUN,.025,rim=.005)
    # Turbine concentric rings, six swept cells and a pink hub.
    cen=V((s*.599,.271,-.211))
    mount.disc(cen,.287,.287,.148,INK,12,rim=.010,bevel=.028)
    mount.disc(cen-Z*.072,.243,.243,.117,LILAC,12,rim=.007,bevel=.025)
    mount.disc(cen-Z*.149,.214,.214,.071,MID,12,rim=.005)
    mount.ring(cen-Z*.191,X*.19,Y*.19,.018,MINT,.003,PULSE,26)
    fan = Part('Rotor_'+k,mount,cen-Z*.187)
    for j in range(6):
        fan.plate([(.012,.035),(.055,.077),(.041,.154),(-.044,.141),(-.015,.061)],
                  -.026,.045,STEEL,.007,rim=.002,finish=METAL,angles=(0,0,j*60))
    fan.disc((0,0,-.043),.084,.084,.051,INK,8,rim=.004)
    fan.disc((0,0,-.071),.056,.056,.021,ROSE,8,rim=.002,finish=LAMP)
    return mount


def thruster_pack(g):
    g.blob((0,.523,.536),(.466,.514,.222),INK,.41,18,.015,METAL)
    g.blob((0,.523,.682),(.392,.431,.134),BLUE,.52,18,.008,METAL)
    emblem(g,(0,.569,.817),.239,(0,180,0))
    for s,_ in SIDES:
        g.blob((.331*s,.229,.59),(.174,.289,.172),IRON,.63,16,.008,SHELL)
        g.ring((s*.334,.077,.589),X*.147,Z*.147,.036,INK,.005,METAL)
        g.ring((s*.334,.034,.589),X*.129,Z*.129,.027,ROSE,.004,PULSE)
        g.disc((s*.334,.027,.589),.135,.135,.091,MINT,10,(-90,0,0),.002,LAMP)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    root = Part('Atlas')
    core = chassis(root)
    head(core)
    for s,k in SIDES:
        boots(root,s,k)
        arm(core,s,k)
        wing(core,s,k)
    thruster_pack(core)
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    project = Path(__file__).resolve().parents[3]
    target = Path(args[0]) if args else project / 'unity/MemeDuel/Assets/Resources/Headliner/MuopAtlas.fbx'
    target.parent.mkdir(parents=True,exist_ok=True)
    finish_scene(target, Path(args[1]) if len(args)>1 else None)


if __name__ == '__main__':
    main()
