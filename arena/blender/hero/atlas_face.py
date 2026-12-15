"""Expressive curved face, earpieces, comms boom and reinforced ear shells."""

from math import pi, sin, cos, sqrt
from forge import (Part, V, X, Y, Z, mix, rot, FUR, FLAT, GLASS, LAMP, METAL,
                   PULSE, RUBBER, SHELL)

CREAM, SUN, ROSE, INK, MINT, BLUE = 0xfff9ea, 0xffe339, 0xff3978, 0x070f2b, 0x54ffbd, 0x3757ff
MID, LILAC, STEEL, CYAN = 0x272a53, 0xb6cfff, 0x565985, 0x24e4ff
COCOA, NOIR, GINGER, PINK = 0x623447, 0x10091f, 0xff8c1e, 0xff7696

# Surfaces are specified in head-local metres. The visor details follow a superellipsoid.
RADIUS = (.824, .653, .622)
POWER = .916


def skull(x,y,layer=0):
    rx, ry, rz = RADIUS
    d = 2 / POWER
    return V((x,y,-rz*max(0.,1-abs(x/rx)**d-abs(y/ry)**d)**(1/d)-layer))


def patch(g, x_at, top, bottom, col, layer, steps=21, rows=4, shade=FLAT):
    def vertex(u,v):
        x = x_at(u)
        p = skull(x,bottom(u)*(1-v) + top(u)*v,layer)
        n = V((p.x*1.2,p.y*1.6,p.z*2.))
        return p,n,col(u,v) if callable(col) else col
    g.grid(steps,rows,vertex,0.,shade)


def spot(g,x,y,rx,ry,col,layer,steps=16):
    def vertex(u,v):
        p = skull(x+rx*cos(2*pi*u)*v,y+ry*sin(2*pi*u)*v,layer)
        return p,V((p.x*1.2,p.y*1.6,p.z*2.)),col
    g.grid(steps,3,vertex)


def eye(g,s,wink=False):
    sine = lambda t: sin(pi*min(1.,max(t,0.)))
    x = lambda u: s*(.082+.497*u)
    top = lambda u: .009+.165*u+.078*sine(u)
    low = lambda u: .009+.165*u-.172*sine(u)
    if wink:
        patch(g,x,lambda u:.012+.122*sine(u)+.027*u,
              lambda u:.008+.057*sine(u)+.021*u,NOIR,.035,24)
        patch(g,lambda t:s*(.381+.172*t),lambda t:.083+.071*t,
              lambda t:.035+.119*t,NOIR,.037,12)
        return
    patch(g,x,lambda u:top(u)+.032*sine(u),lambda u:low(u)-.021*sine(u),NOIR,.009,28,8)
    patch(g,x,top,low,0xfffef6,.015,26,7)

    def iris(rx, ry, col, depth):
        def edge(u,high):
            dx = 2*u-1.
            point = (.305+dx*rx-.082)/.497
            y = .05 + high*ry*sqrt(max(0.,1.-dx*dx))
            return min(top(point),max(y,low(point)))
        patch(g,lambda u:s*(.305+rx*(2*u-1)),lambda u:edge(u,1),lambda u:edge(u,-1),
              col,depth,24,7)
    iris(.167,.196,INK,.022)
    iris(.148,.176,lambda u,v:mix(MINT,0x006755,v*v),.029)
    iris(.079,.129,NOIR,.037)
    spot(g,s*.305-.027,.084,.038,.040,0xffffff,.043)
    spot(g,s*.305+.036,.018,.014,.014,0xffffff,.043,10)
    patch(g,lambda t:s*(.075+.555*t),lambda t:.010+.244*t+.074*sine(t),
          lambda t:top(min(1.,max(0.,(.555*t-.007)/.497)))-.018*sine(t)+.08*max(0.,(t-.905)/.095),
          NOIR,.049,29,5)
    patch(g,lambda t:s*(.433+.154*t),lambda t:.17+.083*t,
          lambda t:.148+.105*t,NOIR,.05,12,3)


def smile(g):
    upper = lambda x:-.123-.042*sin(pi*abs(x)/.215)
    lower = lambda x:-.124-.254*max(0.,1-x*x/(.215*.215))**.82
    patch(g,lambda u:.215*(2*u-1),lambda u:upper(.215*(2*u-1)),
          lambda u:lower(.215*(2*u-1)),NOIR,.013,26,10)
    patch(g,lambda u:.145*(2*u-1),lambda u:-.275+.048*sin(pi*u),
          lambda u:lower(.145*(2*u-1))+.02,lambda u,v:mix(0xff90a3,ROSE,.82*v),.021,23,6)
    for s in (-1,1):
        patch(g,lambda u:s*(.114+.064*u),lambda u:upper(.114+.064*u)-.008,
              lambda u:upper(.114+.064*u)-.008-.068*(1.-abs(2*u-1)),CREAM,.029,10,3)
        patch(g,lambda u:s*.232*u,lambda u:upper(.215*u)+.008,
              lambda u:upper(.215*u)-.014,NOIR,.030,17,3)
    nose = skull(0,-.063,.013)
    g.blob(nose,(.065,.035,.025),COCOA,.78,18,.003,RUBBER)
    g.blob(nose+V((0,.006,-.017)),(.050,.027,.014),PINK,.85,16,0.,GLASS)
    g.arc((0,-.068,-.647),(0,-.101,-.644),(0,-.117,-.631),
          (0,-.133,-.628),.011,.009,NOIR,0.,FLAT,9,6)


def emblem(g, origin, radius, angles=(0,0,0), animated=False):
    """Mint diamond and square white catchlights, derived from the deck back."""
    q, c = rot(angles), V(origin)
    lamp = PULSE if animated else LAMP
    g.disc(c,radius,radius,.12*radius,MINT,4,angles,.004,lamp,bevel=.015)
    for s in (-1,1):
        p = c+q@V((.290*s,.005,-.09))*radius
        g.blob(p,(.21*radius,.29*radius,.047*radius),NOIR,.27,12,0.,FLAT,angles)
        g.blob(p+q@V((-.055,.066,-.055))*radius,
               (.082*radius,.119*radius,.022*radius),0xffffff,.24,10,0.,FLAT,angles)


def ear(g,s):
    scale = lambda values:[(x*s,y) for x,y in values]
    armor = GINGER if s<0 else 0x32263f
    g.plate(scale([(-.302,.052),(.201,-.107),(.246,.406),(.212,.624),(.143,.598),(-.214,.251)]),
            -.043,.245,INK,.042,rim=.012)
    g.plate(scale([(-.284,.079),(.167,-.056),(.206,.361),(.189,.602),(.145,.585),(-.189,.226)]),
            -.088,.136,armor,.033,rim=.006)
    g.plate(scale([(-.211,.075),(.117,.009),(.160,.332),(.163,.527),(-.12,.213)]),
            -.122,.088,NOIR,.016,rim=.004)
    g.plate(scale([(-.19,.074),(.101,.015),(.145,.303),(.150,.472),(-.105,.197)]),
            -.152,.048,PINK,.014,rim=.002)
    g.plate(scale([(.136,.065),(.245,.099),(.244,.330),(.221,.362)]),
            -.141,.168,BLUE,.016,rim=.005)
    g.plate(scale([(.176,.15),(.228,.184),(.229,.279),(.199,.302)]),
            -.157,.042,MINT,.007,rim=0.,finish=LAMP)
    for k in range(3):
        p = V((-.109*s+.038*k*s,.058+.035*k,-.151))
        g.arc(p,p+Y*.077,p+Y*.129+X*s*.041,p+V((s*(.141-.015*k),.162,-.026)),
              .055,.003,CREAM,.003,RUBBER,10,7)


def headset(g,s):
    angles = (0,-s*65,0)
    q = rot(angles)
    origin = V((s*.768,.021,-.107))
    outward = q@(-Z)
    across = q@X
    g.blob(origin,(.292,.346,.153),NOIR,.68,24,.015,RUBBER,angles)
    for along,w,h,d,col,finish in [
        (.104,.306,.354,.107,MID,METAL),(.165,.289,.341,.094,INK,SHELL),
        (.214,.267,.322,.119,BLUE,METAL),(.261,.252,.299,.119,MINT,LAMP),
        (.333,.226,.266,.092,INK,SHELL),(.366,.207,.241,.042,MID,METAL),
        (.386,.167,.193,.049,INK,SHELL)]:
        g.disc(origin+outward*along,w,h,d,col,12,angles,.006,finish,pi/12,.018)
    g.ring(origin+outward*.411,across*.159,Y*.18,.014,MINT,.002,LAMP,26)
    emblem(g,origin+outward*.421,.113,angles)
    for k in (-1,0,1):
        g.blob(origin+outward*(.193+k*.046)-Y*.05-across*s*.278,
               (.022,.084,.018),MINT if k!=0 else CREAM,.4,10,.002,LAMP,angles)


def head(parent):
    g = Part('Face',parent,(0,1.585,-.058))
    def fur(u):
        if u.y>.56-.36*abs(u.x) or u.z>.195:
            return GINGER if u.x<0 else 0x352c47
        return CREAM
    g.blob((0,0,0),RADIUS,CREAM,POWER,58,.020,FUR,palette=fur)
    for s,k in ((-1,'L'),(1,'R')):
        eye(Part('Iris_'+k,g),s)
        eye(Part('Blink_'+k,g),s,True)
        patch(g,lambda u:s*(.11+.166*u),lambda u:.176+.146*u+.024*sin(pi*u),
              lambda u:.176+.146*u-.023*sin(pi*u),NOIR,.012,15,3)
        patch(g,lambda u:s*(.083+.034*u),lambda u:.163+.072*u+.004,
              lambda u:.163+.072*u-.004,COCOA,.012,8,2)
        for k2 in range(3):
            x,y = (.438+.063*k2)*s,-.154+.012*k2
            patch(g,lambda u:x+.033*u,lambda u:y+.042*u+.012*sin(pi*u),
                  lambda u:y+.042*u-.012*sin(pi*u),0xdf5877,.009,9,2)
            spot(g,s*(.256+.018*(k2%2)),-.125-k2*.028,.008,.008,COCOA,.008,9)
            p = skull((.311+.014*k2)*s,-.10-k2*.043,.014)
            end = (.934,.968,.874)[k2]
            delta = (.071,-.044,-.143)[k2]
            g.arc(p,(s*.527,p.y+.039,-.606),(s*.772,p.y+delta*.4,-.568),
                  (s*end,p.y+delta,-.526),.012,.001,NOIR,0.,FLAT,13,6)
        headset(g,s)
        ear(Part('Ear_'+k,g,(s*.504,.358,.038)),s)
    smile(g)
    for i in (-1,0,1):
        g.arc((i*.117,.592,-.098),(i*.128,.656,-.09),
              (i*.146+.027,.703,-.124),(i*.177+.114,.732-.031*abs(i),-.15),
              .092,.004,GINGER if i<0 else CREAM,.006,RUBBER,12,8)
    band = lambda u: V((.854*cos(u*pi),.051+.714*sin(u*pi),.13))
    g.pipe(band,.093,INK,.012,SHELL,42,10)
    g.pipe(lambda u:band(u)+Y*.061,.053,STEEL,.005,METAL,34,8)
    g.pipe(lambda u:band(u)+Y*.102-Z*.022,.019,MINT,.002,LAMP,35,7)
    g.arc((.882,-.122,-.21),(.952,-.341,-.578),(.685,-.343,-.713),
          (.445,-.306,-.731),.032,.025,INK,.007,METAL,22,8)
    g.blob((.409,-.309,-.731),(.138,.079,.074),MID,.59,20,.010,METAL,(0,0,6))
    g.blob((.318,-.316,-.731),(.047,.073,.069),NOIR,.57,14,.005,RUBBER)
    g.blob((.397,-.296,-.807),(.031,.019,.011),MINT,.52,12,0.,LAMP)
    return g
