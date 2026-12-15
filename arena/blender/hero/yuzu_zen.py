"""Yuzu Zen. Rounded caramel muzzle, folding shades and articulated citrus fans."""

from math import sin, cos, tau, pi, radians
from forge import Part, V, X, Y, Z, mix, rot, RUBBER, SHELL, METAL, GLASS, LAMP, PULSE, FLAT
from atlas_face import INK, MID, ROSE, MINT, CREAM, BLUE, SUN, CYAN, STEEL, LILAC, NOIR
from build_headliner import SIDES, COBALT, IRON, fastener
from variant_armor import armor, feet, gloves, resize

MALT, HONEY, MOCHA, PLUM = 0x984627, 0xffba6d, 0x652f32, 0x33192d
GOLD, JADE, REEF, BAMBOO, LIME = 0xffbf31, 0x098980, 0x105467, 0x1ab879, 0xb9ed53
PULP, PEEL, RUSSET, TEA = 0xff9d13, 0xff7512, 0xb6510e, 0x39263e
PALETTE = {BLUE:JADE, COBALT:REEF, MID:0x293842, ROSE:PEEL, SUN:GOLD, IRON:REEF,
           STEEL:0x65979a, LILAC:0xffedc5}


def leaf(g,center,length,width,angles):
    q=rot(angles)
    p=V(center)
    def at(t):
        return p+q@V((t*length,.063*sin(pi*t)-.019*t,0))
    def surface(u,v):
        w=width*sin(pi*v)**.85
        n=q@V((-.11*cos(pi*v),1.9*cos(tau*u),sin(tau*u)))
        point=at(v)+q@V((0,.34*w*cos(tau*u),w*sin(tau*u)))
        return point,n,mix(JADE,LIME,v*.82+cos(tau*u)*.27)
    g.grid(12,13,surface,.005,SHELL)
    g.pipe(lambda t:at(t)+q@Y*width*.32*sin(pi*t),
           lambda t:.011-.009*t,MINT,0.,SHELL,15,6)


def fruit(g):
    def skin(u,v):
        a,b=tau*u,pi*(v-.5)
        x,z=sin(a),-cos(a)
        radius=.308*cos(b)*(.988+.019*cos(9*a))
        point=V((x*radius,.254*sin(b)-.036*abs(sin(b))**10,z*radius))
        n=V(((x+.08*z*sin(9*a))*cos(b),sin(b),(z-.08*x*sin(9*a))*cos(b)))
        return point,n,mix(RUSSET,PULP,(v-.031)*2.3)
    g.grid(44,20,skin,.014,SHELL)
    g.blob((0,.215,0),(.076,.044,.073),JADE,.83,14,.004,SHELL)
    g.arc((0,.21,0),(0,.257,0),(.017,.307,0),(.054,.324,0),.024,.015,MOCHA,.003)
    leaf(g,(.009,.234,.004),.344,.107,(12,23,25))
    leaf(g,(.003,.241,.005),.263,.091,(-16,197,-19))
    g.blob((-.128,.139,-.214),(.058,.022,.017),SUN,.67,14,0.,FLAT,(21,35,27))
    g.blob((-.066,.17,-.219),(.019,.019,.019),CREAM,.87,10,0.,FLAT)


def shades(g):
    for s,_ in SIDES:
        angles=(0,-s*19,s*4)
        q=rot(angles)
        c=V((s*.407,0,-.703))
        at=lambda x,y,z: c+q@V((x,y,z))
        g.blob(c,(.371,.241,.082),INK,.53,28,.016,METAL,angles)
        g.blob(at(0,.004,-.064),(.324,.205,.044),0x8a41e0,.52,26,.007,GLASS,angles,
               palette=lambda u:mix(0xcd5ada,0x140f34,.53+.56*u.y))
        g.blob(at(0,.183,-.018),(.406,.056,.097),INK,.41,22,.008,METAL,angles)
        g.blob(at(0,.219,-.043),(.379,.019,.067),GOLD,.44,18,.004,METAL,angles)
        g.blob(at(.362*s,.159,-.112),(.049,.042,.022),SUN,.52,13,.003,LAMP,angles)
        g.blob(at(-.111,0,-.109),(.037,.159,.007),CYAN,.44,13,0.,FLAT,(0,-s*19,s*4-28))
        g.blob(at(-.011,0,-.111),(.015,.149,.008),0xdbffff,.43,11,0.,FLAT,(0,-s*19,s*4-28))
        g.arc(at(.319*s,.155,.012),(s*.831,.105,-.433),(s*.778,.067,-.138),
              (s*.761,.025,.221),.051,.030,INK,.007,METAL)
    g.arc((-.147,.091,-.768),(-.044,.167,-.799),(.055,.167,-.799),
          (.147,.091,-.768),.049,.049,INK,.008,SHELL)
    g.disc((0,.142,-.801),.044,.044,.034,MINT,4,rim=.002,finish=LAMP)


def face(parent):
    g=Part('Face',parent,(0,1.491,-.025))
    g.blob((0,0,0),(.842,.657,.661),HONEY,.793,43,.019,RUBBER,
           palette=lambda u:mix(MALT,HONEY,.605*min(1.,.56+.78*u.y)))
    for s,k in SIDES:
        g.blob((s*.584,-.124,-.417),(.184,.102,.121),0xf9875d,.91,18,.001,RUBBER,(0,32*s,0))
        g.arc((s*.286,.307,-.606),(s*.351,.392,-.595),(s*.461,.393,-.534),
              (s*.537,.311,-.476),.024,.012,MOCHA,.003,RUBBER)
        ear=Part('Ear_'+k,g,(s*.628,.441,.081))
        ear.blob((0,0,0),(.20,.229,.173),MOCHA,.801,23,.012,RUBBER,(0,-s*19,-s*26))
        ear.blob((.034*s,.031,-.103),(.162,.171,.079),MALT,.83,18,.006,RUBBER)
        ear.blob((.039*s,.032,-.164),(.111,.13,.041),0xe48862,.89,16,.002,RUBBER)
        ear.ring((.032*s,.021,-.153),X*.138,Y*.145,.021,GOLD,.003,METAL)
        ear.blob((.057*s,-.111,-.162),(.041,.052,.041),MINT,.56,12,.004,LAMP)

        eye=Part('Iris_'+k,g)
        p=V((s*.457,.123,-.607))
        eye.blob(p,(.083,.093,.054),NOIR,.85,16,.005,SHELL,(0,-s*22,0))
        eye.blob(p+V((-.026,.038,-.045)),(.025,.024,.014),CREAM,.93,11,0.,FLAT)
        blink=Part('Blink_'+k,g)
        blink.arc(p+V((-.125,0,-.069)),p+V((-.088,.087,-.048)),p+V((.088,.087,-.048)),
                  p+V((.125,0,-.069)),.016,.016,NOIR,.002,FLAT)
    g.blob((0,-.188,-.58),(.484,.311,.403),MOCHA,.72,32,.012,RUBBER,
           palette=lambda u:mix(MOCHA,MALT,.72*max(0.,u.y+.14)))
    g.blob((0,-.12,-.895),(.371,.162,.138),MOCHA,.711,28,.007,SHELL)
    for s,_ in SIDES:
        g.blob((s*.216,-.097,-1.011),(.065,.072,.028),PLUM,.84,16,0.,SHELL,(0,s*18,s*14))
        g.blob((s*.206,-.083,-1.031),(.028,.027,.012),NOIR,.86,13,0.,FLAT)
        g.arc((0,-.301,-.976),(s*.079,-.352,-.973),(s*.16,-.351,-.946),
              (s*.219,-.292,-.945),.015,.011,NOIR,0.,FLAT)
        g.blob((s*.041,-.358,-.945),(.039,.049,.034),CREAM,.51,14,.004,RUBBER,(11,0,-s*5))
        for i in range(3):
            g.blob((s*(.274+i*.038),-.307+.017*(i%2),-.918+.031*i),
                   (.012,.013,.012),PLUM,.83,9,0.,FLAT)
    g.arc((0,-.119,-1.031),(0,-.175,-1.055),(0,-.266,-1.003),
          (0,-.306,-.978),.017,.014,PLUM,0.,FLAT)
    fruit(Part('Citrus',g,(.009,.854,.031)))
    shades(Part('Charm',g,(0,.194,.035)))
    return g


def folding_fan(parent,s,k):
    root=Part('Wing_'+k,parent,(s*.749,.693,.481))
    root.arc((-.347*s,.035,-.012),(-.17*s,.022,0),(-.101*s,-.031,.009),
             (s*.115,0,0),.179,.227,REEF,.009,METAL)
    for j in range(3):
        g=Part(f'Vane{j}_'+k,root,(0,0,(2-j)*.138))
        beta=(46.,17.,-12.)[j]
        half=radians(15.3)
        angle=lambda u:radians(beta)+half*(2*u-1)
        span=lambda r,u,z: V((s*r*cos(angle(u)),r*sin(angle(u)),z))

        def wedge(r0,r1,u0,u1,depth,thick,col,finish=SHELL,outline=.004):
            sample=lambda u:u0+(u1-u0)*u
            for front in (True,False):
                at=depth if front else depth+thick
                n=-Z if front else Z
                def vertex(u,v):
                    tint=col(v) if callable(col) else col
                    return span(r0+(r1-r0)*v,sample(u),at),n,tint
                g.grid(15,5 if callable(col) else 1,vertex,outline,finish)
            for r,sign in ((r0,-1),(r1,1)):
                g.grid(15,1,lambda u,v:(span(r,sample(u),depth+thick*v),
                        span(1,sample(u),0)*sign,col(.5) if callable(col) else col),outline,finish)
            for t,sign in ((u0,-1),(u1,1)):
                n=V((-s*sin(angle(t))*sign,cos(angle(t))*sign,0))
                g.grid(1,1,lambda u,v:(span(r0+(r1-r0)*u,t,depth+thick*v),n,
                       col(.5) if callable(col) else col),outline,finish)

        outer=(1.874,1.992,1.841)[j]
        wedge(.121,outer,0,1,-.099,.144,REEF,METAL,.009)
        wedge(.311,outer-.067,.039,.961,-.121,.045,JADE,METAL)
        wedge(.35,outer-.206,.068,.932,-.148,.052,CREAM)
        wedge(.408,outer-.281,.111,.889,-.172,.044,lambda v:mix(RUSSET,PULP,.28+v),SHELL)
        wedge(.498,outer-.342,.476,.524,-.191,.037,SUN,LAMP,.001)
        wedge(outer-.131,outer-.087,.091,.904,-.156,.061,MINT,PULSE,.002)
        wedge(outer-.264,outer-.208,.08,.92,-.181,.056,GOLD,METAL)
        for i in (0,1):
            at=span(outer-.511,.274+.443*i,-.191)
            g.blob(at,(.088,.024,.012),SUN,.79,13,.001,LAMP,(0,0,s*(beta+i*12)))
            fastener(g,span(outer-.106,.038+.924*i,-.162),.029,tint=GOLD)
        if j!=1:
            edge=1 if j==0 else 0
            sign=1 if j==0 else -1
            axis=span(1,edge,0)
            direction=V((-s*axis.y,axis.x*s,0))*sign
            at=span(outer-.669,edge,-.161)
            def center(t):
                return at+axis*.606*t+direction*(.223*t+.074*sin(pi*t))+Z*(.061*t)
            def sprig(u,v):
                width=.147*sin(pi*v)**.934
                n=direction*cos(u*tau)+Z*2.63*sin(u*tau)
                p=center(v)+direction*width*cos(u*tau)+Z*width*.39*sin(u*tau)
                return p,n,mix(JADE,LIME,.227+.625*v+.233*cos(u*tau))
            g.grid(14,14,sprig,.005,SHELL)
            g.pipe(lambda t:center(t)-Z*.061*sin(pi*t),lambda t:.012-.009*t,
                   MINT,.001,GLASS,15,6)
        wedge(.303,outer-.201,.064,.93,.039,.032,BAMBOO,METAL)
        wedge(.414,outer-.343,.21,.79,.061,.026,JADE)
        wedge(.463,outer-.429,.453,.55,.085,.024,MINT,LAMP)

    cen=V((s*.282,.121,-.258))
    root.disc(cen,.437,.437,.28,INK,16,rim=.011)
    root.disc(cen-Z*.152,.388,.387,.141,GOLD,16,rim=.006,finish=METAL)
    root.disc(cen-Z*.227,.347,.349,.095,REEF,16,rim=.004)
    root.ring(cen-Z*.291,X*.301,Y*.301,.017,MINT,.003,PULSE,29)
    rotor=Part('Rotor_'+k,root,cen-Z*.302)
    for i in range(6):
        p=rot((0,0,i*60))@V((0,.185,0))
        rotor.blob(p,(.066,.095,.046),SUN if i%2==0 else PULP,.75,13,.004,GLASS,(0,0,i*60))
    rotor.disc((0,0,-.011),.117,.117,.074,INK,8,rim=.004)
    rotor.disc((0,0,-.052),.089,.089,.031,MINT,6,rim=.002,finish=LAMP)


def build(root):
    main=armor(root,PALETTE,(1.11,.974,1.046))
    face(main)
    main.ring((0,.88,-.031),X*.627,Z*.446,.141,CREAM,.009,RUBBER,34,12)
    main.ring((0,.845,-.031),X*.742,Z*.567,.037,JADE,.003,SHELL,34)
    main.ring((0,.947,-.031),X*.739,Z*.558,.034,MINT,.002,SHELL,34)
    for s,k in SIDES:
        feet(root,s,k,PALETTE,(1.07,.98,1.09))
        shoulder,guard,cuff,paw=gloves(main,s,k,{**PALETTE,CREAM:0x995c3a})
        shoulder.pivot=(s*.762,.615,-.028)
        resize(guard,(1.13,1.14,1.09))
        resize(paw,(1.069,1.102,1.057))
        folding_fan(main,s,k)
