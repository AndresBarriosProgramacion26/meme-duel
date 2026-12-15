"""Quạc Nitro. Racing scarf, trailing ribbons, swept aerofoils and twin fan motors."""

from math import pi, tau, sin, cos, sqrt
from forge import Part, V, X, Y, Z, rot, mix, superpoint, bezier, RUBBER, SHELL, METAL, GLASS, LAMP, PULSE, FLAT
from atlas_face import INK, MID, NOIR, MINT, CREAM, BLUE, SUN, ROSE, STEEL, LILAC, CYAN
from build_headliner import SIDES, COBALT, IRON, fastener, mirror
from variant_armor import armor, feet, gloves, resize

RED, WINE, TANGERINE, CORN, LEMON = 0xfb2441, 0x9d1754, 0xff8521, 0xffbe1a, 0xffeb37
POOL, PACIFIC, AZURE = 0x25bcf4, 0x2558b6, 0x4b66ff
PALETTE = {BLUE:PACIFIC, COBALT:0x202e7e, IRON:0x245c9c, SUN:RED,
           STEEL:0x87b5ed, LILAC:CREAM, ROSE:CORN}
RADIUS=(.814,.704,.742)


def eye(g,s,wink):
    angle=(0,-s*23,0)
    q=rot(angle)
    center=V((s*.383,.019,-.676))
    point=lambda x,y,z:center+q@V((x,y,z))
    if wink:
        g.arc(point(-.141,0,-.054),point(-.033,.091,-.079),point(.054,.11,-.079),
              point(.134,.004,-.047),.025,.02,NOIR,.001,FLAT)
        return
    g.blob(center,(.139,.174,.074),NOIR,.85,22,.009,RUBBER,angle)
    g.blob(point(0,-.017,-.023),(.117,.141,.061),POOL,.84,21,.003,GLASS,angle,
           palette=lambda u:mix(CYAN,INK,.735+.761*u.y))
    g.blob(point(-s*.009,.01,-.055),(.084,.118,.039),NOIR,.89,17,0.,RUBBER,angle)
    g.blob(point(-.042,.076,-.079),(.049,.052,.018),0xffffff,.92,15,0.,FLAT,angle)
    g.blob(point(.059,-.031,-.074),(.021,.02,.011),0xc2f7ff,.92,12,0.,FLAT,angle)


def beak(g):
    def curve(center,size,col,bend,finish,rim):
        inv=tuple(1/n for n in size)
        def vertex(u,v):
            a,b=tau*u,pi*(v-.5)
            unit=(sin(a)*cos(b),sin(b),-cos(a)*cos(b))
            p=superpoint(unit,size,.834)-Y*.014
            n=superpoint(unit,inv,1.166)
            n.x-=n.y*2*bend*p.x/(size[0]**2)
            p.y+=bend*(p.x/size[0])**2
            return V(center)+p,n,col
        g.grid(34,17,vertex,rim,finish)
    curve((0,-.433,-.744),(.305,.075,.226),0xfa7214,.147,SHELL,.011)
    curve((0,-.331,-.748),(.308,.147,.217),0x510e37,.112,RUBBER,.007)
    curve((0,-.397,-.932),(.175,.058,.061),0xff6f8d,.041,RUBBER,.004)
    curve((0,-.231,-.742),(.337,.098,.302),TANGERINE,.052,SHELL,.013)
    for s,_ in SIDES:
        g.blob((.278*s,-.219,-.693),(.074,.044,.081),TANGERINE,.9,14,.005,SHELL,(0,-s*21,s*17))
        g.blob((.098*s,-.162,-.933),(.022,.013,.031),0x7c3028,.83,13,0.,RUBBER,(22,-s*18,0))


def headband(g):
    def stripe(u,v):
        a=tau*u
        y=.274+.215*v-.023*sin(a)+.033*cos(a)
        ring=sqrt(1-(y/RADIUS[1])**(2/.897))
        p=superpoint((sin(a)*ring,0,-cos(a)*ring),RADIUS,.897)
        return p*(1.044+.009*sin(pi*v))+Y*y
    def vertex(u,v):
        p=stripe(u,v)
        return p,V((p.x,p.y*.88,p.z)),mix(WINE,RED,.23+v*1.22)
    g.grid(53,10,vertex,.012,SHELL)
    for v in (0,1):
        g.pipe(lambda t:stripe(t,v),.027,RED,.006,SHELL,54,9,True)
    g.pipe(lambda t:stripe(t,.178),.017,CREAM,.001,SHELL,54,8,True)
    g.blob((.708,.352,.078),(.167,.156,.143),RED,.78,19,.012,GLASS,(0,0,27))
    q=(24,-5,-9)
    for z,y,r,c in ((-.673,.403,.182,WINE),(-.702,.416,.156,CREAM),
                    (-.729,.429,.099,RED),(-.748,.436,.052,SUN)):
        g.disc((.049,y,z),r,r*.86,.047,c,4,q,.005,METAL if c!=SUN else LAMP)


def streamer(g,s):
    start,end=V((0,0,.031)),V((.616 if s==1 else .493,.171*s,.229))
    at=lambda v:bezier(start,V((.252,.188*s,.186)),V((.382,.026*s,.317)),end,v)
    width=lambda v:rot((9+21*v,-14,12*s*v))@Y
    def vertex(u,v):
        a=tau*u
        w=width(v)
        d=X.cross(w).normalized()
        n=w*sin(a)+d*(2.8*cos(a))
        taper=1-max(0.,(v-.881)/.119)
        p=at(v)+taper*(w*(.053+.062*sin(.85*pi*v))*sin(a)+d*.035*cos(a))
        return p,n,RED if s==1 else mix(WINE,RED,v+.186)
    g.grid(14,21,vertex,.008,SHELL)
    g.pipe(lambda t:at(.913*t)-width(.913*t)*.036-Z*.031,.012,CREAM,.001,SHELL,16,7)


def face(core):
    g=Part('Face',core,(0,1.537,-.018))
    g.blob((0,0,0),RADIUS,LEMON,.897,44,.022,RUBBER,palette=lambda u:mix(CORN,LEMON,.596+.966*u.y))
    for s,k in SIDES:
        eye(Part('Iris_'+k,g),s,False)
        eye(Part('Blink_'+k,g),s,True)
        streamer(Part('Ear_'+k,g,(.714,.351,.081)),s)
        g.blob((.511*s,-.18,-.537),(.149,.077,.041),0xff8858,.88,18,0.,RUBBER,(-8,-s*32,0))
        for n in (-1,0,1):
            g.blob((s*(.507+n*.047),-.174,-.591+.029*n),(.011,.027,.009),0xffcc8d,
                   .82,10,0.,FLAT,(0,-s*32,-s*21))
        start=(s*.185,.199,-.701)
        g.arc(start,(s*.267,.191,-.692),(s*.397,.292,-.639),(s*.481,.214,-.569),
              .031,.011,0x6c302c,.004,RUBBER,17)
        g.blob(start,(.03,.03,.03),0x6c302c,.89,12,.002,RUBBER)
    headband(g)
    beak(g)
    tuft=Part('Charm',g,(-.046,.632,-.055))
    tuft.arc((-.084,-.081,.006),(-.268,.128,-.074),(-.216,.248,.011),
             (-.404,.259,.101),.161,.004,CORN,.007,RUBBER,19,14)
    tuft.arc((.137,-.098,0),(.216,.091,-.021),(.217,.154,-.019),
             (.357,.171,.009),.137,.005,LEMON,.008,RUBBER,17,14)
    tuft.arc((.017,-.074,-.086),(.036,.191,-.088),(-.062,.361,-.107),
             (-.238,.383,.058),.194,.004,LEMON,.009,RUBBER,18,16)


def racer(core,s,k):
    g=Part('Wing_'+k,core,(.614*s,.768,.448))
    shape=lambda pts:mirror(pts,s)
    g.arc((0,0,0),(.31*s,.217,.007),(.52*s,.083,.225),(.93*s,.218,.181),
          .216,.188,INK,.012,SHELL,17,12)
    # Upper wing, angled red endplate, and independently sprung trailing fairing.
    main=Part('Vane0_'+k,g,(.101*s,.129,.105))
    main.plate(shape([(-.055,.018),(.151,.341),(.79,.77),(1.533,1.071),(2.076,1.156),
                      (1.991,.636),(1.691,.258),(.521,-.235),(.104,-.163)]),
               -.065,.304,INK,.052,rim=.012)
    main.plate(shape([(.024,.092),(.214,.346),(.795,.758),(1.538,1.034),(2.016,1.112),
                      (1.877,.670),(1.712,.454),(.618,-.047),(.184,-.064)]),
               -.112,.214,CREAM,.046,rim=.008)
    main.plate(shape([(.267,.343),(.803,.745),(1.557,1.014),(1.998,1.093),
                      (1.87,.831),(.829,.482)]),-.149,.111,RED,.026,rim=.005)
    main.plate(shape([(.375,.141),(.851,.426),(1.838,.764),(1.648,.455),(.952,.109)]),
               -.169,.154,BLUE,.031,rim=.005)
    main.plate(shape([(.698,.251),(1.158,.461),(1.639,.619),(1.539,.495),(.91,.245)]),
               -.191,.064,CYAN,.009,rim=.003,finish=PULSE)
    for i in range(9):
        x=.675+i*.112
        y=.491+i*.037-.094*(i%2)
        main.plate(shape([(x,y),(x+.106,y+.035),(x+.133,y+.141),(x+.027,y+.105)]),
                   -.193,.078,INK,.005,rim=0.,finish=RUBBER)
    for i in range(3):
        x=.793+i*.182
        y=.698+i*.056
        main.plate(shape([(x,y),(x+.103,y+.033),(x+.16,y+.115),(x+.051,y+.083)]),
                   -.201,.084,CREAM,.006,rim=.001)
    main.plate(shape([(.196,.095),(.617,.567),(1.391,.926),(1.874,1.045),(1.7,.551),(.679,.052)]),
               .215,.088,AZURE,.017,rim=.003)
    main.plate(shape([(.431,.266),(.766,.612),(1.664,.941),(1.504,.735),(.751,.302)]),
               .274,.062,CREAM,.012,rim=.003)
    main.plate(shape([(.624,.237),(.746,.335),(1.644,.769),(1.583,.594),(.912,.286)]),
               .293,.042,MINT,.011,rim=.002,finish=PULSE)
    fin=Part('Vane1_'+k,g,(1.754*s,.637,.174))
    fin.plate(shape([(-.226,-.14),(-.16,.312),(.226,.864),(.388,.895),(.448,.319),(.34,-.159),(.129,-.283)]),
              -.179,.312,WINE,.044,rim=.009)
    fin.plate(shape([(-.21,-.127),(-.117,.322),(.233,.826),(.363,.866),(.414,.311),(.307,-.133),(.133,-.24)]),
              -.235,.177,RED,.035,rim=.008)
    fin.plate(shape([(-.135,.143),(.265,.631),(.371,.731),(.33,.474),(.013,.116)]),
              -.267,.085,CREAM,.011,rim=.003)
    fin.plate(shape([(-.139,.011),(.025,.154),(.281,.414),(.271,.201),(.109,.001),(-.015,-.079)]),
              -.273,.094,SUN,.011,rim=.003)
    fastener(fin,(s*.229,-.014,-.271),.046)
    lower=Part('Vane2_'+k,g,(s*.516,-.041,.242))
    for i in range(3):
        length=1.542-.227*i
        y=-.147*i
        lower.plate(shape([(-.227,.011),(.246,.317),(length,.274+y),(length-.11,.023+y),
                           (length-.34,-.109+y),(.204,-.297+y)]),
                    -.189+.147*i,.132,PACIFIC,.032,rim=.007)
        lower.plate(shape([(.593,.126+y),(length-.016,.229+y),(length-.175,-.003+y),(.378,-.139+y)]),
                    -.217+.147*i,.112,CREAM,.022,rim=.005)
        lower.plate(shape([(.711,.061+y),(length-.134,.167+y),(length-.224,.056+y),(.664,-.053+y)]),
                    -.236+.147*i,.073,RED if i==0 else CYAN,.013,rim=.001,finish=LAMP)
        lower.plate(shape([(.471,.126+y),(length-.064,.224+y),(length-.214,.018+y),(.439,-.123+y)]),
                    -.079+.147*i,.073,RED if i!=1 else CREAM,.017,rim=.003)
    center=V((1.153*s,.131,-.133))
    for radius,z,col,finish in ((.557,0,INK,METAL),(.509,.108,RED,METAL),
                                (.443,.201,CREAM,SHELL),(.394,.297,PACIFIC,METAL),(.352,.337,INK,SHELL)):
        g.disc(center-Z*z,radius,radius,.157,col,18,rim=.007,finish=finish,bevel=.031)
    g.ring(center-Z*.412,X*.301,Y*.301,.023,MINT,.003,PULSE,32,8)
    g.disc(center+Z*.617,.407,.407,.182,INK,16,rim=.007)
    g.disc(center+Z*.715,.359,.359,.105,RED,16,rim=.006)
    g.disc(center+Z*.791,.294,.294,.095,PACIFIC,16,rim=.006)
    g.ring(center+Z*.833,X*.218,Y*.218,.028,CYAN,.003,LAMP)
    g.disc(center+Z*.847,.161,.161,.038,SUN,8,rim=.004,finish=PULSE)
    rotor=Part('Rotor_'+k,g,center-Z*.431)
    for j in range(8):
        rotor.plate([(-.025,.022),(.068,.121),(.084,.257),(-.059,.269),(-.09,.19)],
                    -.027,.068,STEEL if j%2 else POOL,.013,rim=.003,finish=GLASS,angles=(0,0,j*45))
    rotor.disc((0,0,-.059),.151,.15,.086,INK,12,rim=.005)
    rotor.disc((0,0,-.108),.113,.111,.055,SUN,8,rim=.003,finish=GLASS)
    rotor.disc((0,0,-.147),.061,.064,.033,CREAM,4,rim=.002,finish=LAMP)


def build(root):
    main=armor(root,PALETTE,(.993,.992,.981))
    main.ring((0,.861,.024),X*.528,Z*.446,.094,RED,.008,SHELL,37,11)
    main.ring((0,.835,.024),X*.617,Z*.531,.024,CREAM,.004,SHELL,37,8)
    face(main)
    for s,k in SIDES:
        b=feet(root,s,k,{**PALETTE,CREAM:TANGERINE})
        for i in (-1,0,1):
            b.blob((.148*i,.105,-.486+.039*abs(i)),(.127,.086,.194),TANGERINE,
                   .831,15,.007,SHELL,(0,-i*21,0))
        a,guard,cuff,paw=gloves(main,s,k,{**PALETTE,CREAM:LEMON,ROSE:TANGERINE})
        resize(guard,(1.063,1.077,1.05))
        racer(main,s,k)
