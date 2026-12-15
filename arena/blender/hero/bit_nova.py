"""Bit Nova. A crown, an arcade visor and six orbiting sequencer carriages."""

from math import cos, sin, pi, tau
from forge import Part, V, X, Y, Z, rot, mix, RUBBER, SHELL, METAL, GLASS, FLAT, LAMP, PULSE
from atlas_face import INK, MID, MINT, CREAM, ROSE, BLUE, SUN, STEEL, CYAN, LILAC
from build_headliner import SIDES, COBALT, IRON
from variant_armor import armor, gloves, resize

JELLY = 0x8746f2
BAUBLE = 0x442694
SODA = 0x47ecff
BERRY = 0xb42879
MELON = 0xff4692
ICE = 0xddffff
TAPE = 0x100c2c
PALETTE = {BLUE:JELLY, COBALT:BAUBLE, SUN:MELON, IRON:0x543096, STEEL:0x8858c8,
           LILAC:ICE, MID:0x32215c, ROSE:SUN}


def visor(x,y,offset=0):
    d = 2/.51
    ratio = max(0.,1-abs(x/.774)**d-abs((y+.038)/.437)**d)
    return V((x,y,-.548-.177*ratio**(1/d)-offset))


def pixel(g,x,y,r,col,offset=.017):
    g.blob(visor(x,y,offset),(r,r,.016),col,.27,9,0.,FLAT)


def bit_eye(g,s,wink):
    x,y=s*.317,.047
    if wink:
        for i in range(-2,3):
            pixel(g,x+.062*i,y+.044-.057*abs(i),.038,MINT)
        return
    p=visor(x,y,.019)
    g.blob(p,(.159,.195,.023),BLUE,.55,22,0.,FLAT)
    g.blob(p+V((0,.008,-.021)),(.135,.165,.031),MINT,.50,20,0.,LAMP)
    g.blob(p+V((-.009,.002,-.043)),(.066,.111,.024),TAPE,.47,16,0.,FLAT)
    pixel(g,x-.061,y+.094,.048,0xffffff,.091)
    pixel(g,x+.043,y-.066,.021,ICE,.086)


def crown(g):
    g.blob((0,0,0),(.403,.095,.234),0xff8a28,.49,19,.011,METAL)
    g.blob((0,.055,0),(.391,.096,.231),SUN,.44,20,.008,GLASS)
    for i in (-1,0,1):
        p=V((i*.289,.209-.047*abs(i),0))
        g.blob(p,(.102,.192-.02*abs(i),.207),SUN,.36,17,.009,GLASS,(0,0,-i*14))
        g.disc(p+V((i*.026,.145,-.151)),.099,.103,.156,MELON if i==0 else SUN,
               4,rim=.007,finish=GLASS)
        g.blob((i*.241,.079,-.220),(.031,.032,.017),CREAM,.42,9,.001,LAMP)
    g.disc((0,.061,-.225),.126,.118,.059,BERRY,4,rim=.006,finish=METAL)
    g.disc((0,.067,-.261),.087,.084,.037,ROSE,4,rim=.004,finish=LAMP)


def audio(g,s):
    angle=(0,-s*62,0)
    q=rot(angle)
    axis=q@(-Z)
    across=q@X
    g.blob((0,0,0),(.301,.364,.158),TAPE,.71,22,.014,RUBBER,angle)
    g.blob(axis*.125,(.294,.36,.169),JELLY,.56,24,.009,SHELL,angle)
    g.blob(axis*.191,(.242,.314,.145),MELON,.46,22,.008,GLASS,angle)
    g.blob(axis*.327,(.179,.224,.046),TAPE,.54,20,.006,SHELL,angle)
    c=axis*.375
    if s==1:
        g.blob(c,(.037,.135,.021),SUN,.28,12,0.,LAMP,angle)
        g.blob(c,(.111,.045,.022),SUN,.28,12,0.,LAMP,angle)
    else:
        for i in range(4):
            p=c+across*(.079*sin(.5*i*pi))+Y*(.112*cos(.5*i*pi))
            g.blob(p,(.044,.044,.043),MINT if i%2 else SUN,.91,11,.003,LAMP)
    tip=axis*.238+Y*.615
    g.arc(axis*.09+Y*.211,axis*.103+Y*.338,axis*.148+Y*.52,tip,
          .043,.031,MID,.004,METAL)
    g.blob(tip,(.083,.084,.08),SUN,.48,14,.008,GLASS)
    g.ring(tip,X*.094,Z*.092,.012,ROSE,.002,LAMP,18,6)


def face(core):
    g=Part('Face',core,(0,1.453,-.045))
    g.blob((0,0,0),(.91,.669,.619),SODA,.714,40,.019,GLASS,
           palette=lambda u:mix(BLUE,SODA,.56+.95*u.y))
    g.blob((0,-.041,-.431),(.842,.493,.234),JELLY,.574,33,.016,METAL)
    g.blob((0,-.036,-.485),(.82,.468,.219),ICE,.561,33,.006,LAMP)
    g.blob((0,-.038,-.548),(.774,.437,.177),TAPE,.51,42,.007,SHELL,
           palette=lambda u:mix(TAPE,0x443468,u.y*.83))
    for s,k in SIDES:
        bit_eye(Part('Iris_'+k,g),s,False)
        bit_eye(Part('Blink_'+k,g),s,True)
        audio(Part('Ear_'+k,g,(s*.845,-.018,0)),s)
        for i in range(3):
            p=visor((.368+i*.071)*s,-.175+.013*(i-1),.014)
            g.blob(p,(.024,.041,.013),MELON,.32,10,0.,FLAT,(0,0,-16))
    for i in range(-2,3):
        pixel(g,.063*i,-.208+.066*max(0,abs(i)-1),.036,ICE)
    for i in (0,1): pixel(g,.051*i,-.267,.028,MELON)
    for i in (0,1):
        x=-.638+i*.253
        g.arc(visor(x,.255,.016),visor(x+.056,.326,.015),visor(x+.112,.323,.015),
              visor(x+.201,.322,.013),.016-.005*i,.006,0x9da6ee,0.,FLAT,14,6)
    for i in range(3):
        g.blob(visor(.425+i*.076,.278,.011),(.025,.015+i*.013,.015),
               SUN if i==2 else MINT,.35,9,0.,FLAT)
    crown(Part('Charm',g,(-.109,.612,.013)))
    g.blob((0,-.043,.609),(.407,.177,.062),INK,.47,18,.009,SHELL)
    for i in range(-4,5):
        h=.034+.073*abs(sin(i*1.43+.34))
        g.blob((i*.079,-.051,.674),(.026,h,.014),MINT if i<1 else MELON,.34,10,0.,LAMP)


def ribbons(root,s,k):
    g=Part('Boot_'+k,root,(s*.225,.951,.039))
    for j in range(3):
        x=(j-1)*.167
        start=V((s*x,.074,.037*j))
        end=V((s*(x*1.55+.211),-.727+.071*j,-.174+.153*j))
        g.arc(start,start+V((s*.285,-.31,-.081)),
              end+V((-s*.278,.243,.048)),end,.124,.085,JELLY,.011,SHELL,19,10)
        g.ring(end+Y*.071,X*.089,Z*.089,.029,INK,.003,METAL,18,6)
        g.blob(end,(.103,.127,.105),MINT if j!=1 else MELON,.581,14,.005,GLASS,(0,0,s*26))
        g.blob(end-Y*.085,(.081,.062,.084),ICE,.864,12,.002,LAMP)


def orbital(core,s,k):
    g=Part('Wing_'+k,core,(s*.623,.711,.461))
    p=V((s*1.251,.17,.038))
    g.arc((0,0,0),(s*.264,-.14,0),(s*.647,-.2,.01),
          (s*.844,.14,.061),.162,.104,MID,.011,METAL,17,9)
    g.arc((0,.105,0),(s*.264,-.046,0),(s*.647,-.134,.01),
          (s*.844,.214,.061),.061,.072,MINT,.004,LAMP,17,8)
    for dx,dy,dz,w,c in ((.857,.857,0,.117,INK),(.834,.834,-.10,.052,JELLY),
                          (.861,.861,-.156,.015,MINT),(.723,.723,.091,.044,MELON)):
        g.ring(p+Z*dz,X*dx,Y*dy,w,c,.005,METAL if c in (JELLY,INK) else LAMP,56,10)
    g.disc(p,.536,.536,.125,BAUBLE,12,rim=.009)
    g.disc(p-Z*.088,.457,.457,.119,TAPE,12,rim=.006)
    g.ring(p-Z*.151,X*.392,Y*.392,.031,CYAN,.003,PULSE,36)
    rotor=Part('Rotor_'+k,g,p-Z*.139)
    for i in range(4):
        q=rot((0,0,i*90))
        rotor.blob(q@V((0,.226,0)),(.097,.108,.056),SUN if i%2 else MELON,
                   .306,14,.005,GLASS,(0,0,i*90))
        rotor.blob(q@V((0,.226,-.058)),(.045,.049,.025),ICE,.29,11,0.,LAMP)
    rotor.disc(-Z*.053,.125,.125,.066,MINT,4,rim=.003,finish=PULSE)
    for j in range(3):
        vane=Part(f'Vane{j}_'+k,g,p)
        phi=s*(j*2*pi/3+.24)
        at=lambda r,t: V((r*cos(phi+t),r*sin(phi+t),-.157))
        vane.pipe(lambda t: at(.947,.748*(t-.5)),.107,BAUBLE,.007,SHELL,16,10)
        vane.pipe(lambda t: at(.949,.712*(t-.5))-.093*Z,.043,MINT if j!=1 else SUN,.002,PULSE,15,7)
        vane.blob(at(.945,0)-Z*.125,(.148,.146,.112),MELON if j!=1 else SUN,.40,15,.007,GLASS,(0,0,45))
        vane.disc(at(.945,0)-Z*.245,.088,.088,.036,ICE,4,rim=.003,finish=LAMP)
        for i in (-1,1):
            vane.blob(at(.746,.226*i)-Z*.081,(.052,.052,.061),SUN if i==1 else MINT,.4,9,.002,LAMP)


def build(root):
    main=armor(root,PALETTE,(.916,.921,.948))
    main.ring((0,-.137,0),X*.514,Z*.399,.106,BAUBLE,.01,SHELL)
    main.ring((0,-.167,0),X*.606,Z*.493,.036,MELON,.006,LAMP)
    face(main)
    for s,k in SIDES:
        ribbons(root,s,k)
        orbital(main,s,k)
        a,guard,cuff,paw=gloves(main,s,k,PALETTE)
        resize(guard,(.93,.91,.94))
        a.pivot=(s*.594,.583,-.037)
        cuff.pivot=(0,-.418,0)
        paw.pivot=(0,-.377,0)
