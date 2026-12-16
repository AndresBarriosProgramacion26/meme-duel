"""ArcadeDock, the global field's gamepad and turntable.

blender -b --factory-startup --python-exit-code 1 --python build_arcade_dock.py
After -- pass the output directory and, optionally, a folder for ArcadeDock.blend.
Open that file in place of --factory-startup and use -- OUTPUT --edited to
re-export. Apply object rotation and scale before exporting. Blender -Y faces
the player. The turntable lights rotate around Z and the keys rise by .04 m.
"""
from math import cos, radians, sin, sqrt
from pathlib import Path
import sys

import bpy
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_prize_arcade import Arcade, FLAT, SIDES
from build_orbit_edge import OUTPUT, PIGMENTS, SPECS, X, Y, Z, export

MODEL = 'ArcadeDock'
SPECS[MODEL] = (0., 5000, (2.30, 2.30, .40))
PIGMENTS.update(PadShell='1C2E75', PadMat='192348', PadTrim='517FFF',
                PadMint='27EAD7', PadPink='CB195E', PadAmber='F98914')


def chassis(t):
    # Cut the corners back so the two thumb grips and the rear speakers
    # project beyond the octagon. A continuous team light runs under the lip.
    t.tier('Console', [(0,1.678,1.637,.473),(.049,1.836,1.773,.52),
           (.075,1.836,1.773,.52),(.096,1.885,1.811,.55),
           (.14,1.885,1.811,.55),(.16,1.941,1.861,.566),
           (.213,1.941,1.861,.566),(.245,1.873,1.797,.55)],
           ['Night','PadTrim','Night','Beam','PadShell','PadShell','Cobalt'])
    # The raised centre is a single unbroken, level cap. The chasing lights
    # run in the recessed track between the platter and the outer bezel.
    t.revolve('Slipmat',[(.222,.827),(.257,.822),(.273,.797),(.273,.769),
              (.258,.764),(.258,.699),(.280,.686),(.280,.661),(.280,.646)],
              ['Night','PadTrim','PadShell','Night','Night','PadShell',
               'PadShell','PadMat'],48)
    for side in SIDES:
        # The side bumpers split the luminous strip into three short dashes.
        a,b,n = side*Y,-side*X,Z
        p = .95*side*X
        t.tier('Side bumper',[(.041,.50,.147,.052),(.078,.594,.186,.062),
               (.124,.594,.186,.062),(.154,.583,.19,.058),
               (.22,.583,.19,.058),(.264,.532,.157,.048),(.274,.495,.131,.042)],
               ['PadShell','Night','PadMint','PadShell','Cobalt','Night'],p,(a,b,n))
        for i in (-1,0,1):
            t.box('Fader LED','Core' if i==0 else 'Beam',
                  p+i*.151*a+.275*Z,(.114,.067,.014),(a,b,n),.016)
        # A round woofer in each clipped rear shoulder.
        p = .665*(side*X+Y)
        t.revolve('Monitor',[(.039,.146),(.078,.193),(.153,.193),
                  (.177,.186),(.257,.18),(.285,.159),(.296,.136),
                  (.295,.12),(.267,.097),(.281,.054),(.299,.037)],
                  ['Night','PadShell','Beam','PadShell','Cobalt','PadTrim',
                   'Night','PadMat','Night','PadMint'],16,p)
        tangent = (X-side*Y)/sqrt(2)
        axis = (side*X+Y)/sqrt(2)
        for d in (-.273,-.214,.214,.273):
            t.box('Monitor slot','Night',.86*axis+d*tangent+.244*Z,
                  (.034,.079,.015),(tangent,axis,Z),.009)
    # Recessed sockets span the centre of the rear edge.
    t.tier('Transport panel',[(.092,.708,.216,.05),(.23,.774,.271,.069),
           (.265,.756,.271,.057),(.29,.709,.23,.048),(.296,.64,.156,.039)],
           ['PadShell','Beam','Cobalt','Night'],.905*Y)
    for i in (-1,0,1):
        t.box('Transport lamp',('Away','Acid','Core')[i+1],.194*i*X+.905*Y+.297*Z,
              (.146,.079,.018),cut=.02)


def equalizer(t):
    # The display tilts toward the player. Its upper edge clears the rotating
    # platter, and the lower edge folds into the fascia at low camera angles.
    angle = radians(37)
    frame = X,Y*cos(angle)+Z*sin(angle),Z*cos(angle)-Y*sin(angle)
    a,_,n = frame
    p = -.93*Y+.244*Z
    t.tier('Spectrum display',[(-.14,.722,.218,.042),(-.069,.813,.284,.05),
           (-.029,.813,.284,.05),(.001,.797,.262,.042),(.009,.761,.225,.036),
           (.005,.717,.195,.03)],
           ['Night','PadShell','Cobalt','PadTrim','Night'],p,frame)
    for i,h in enumerate((2,4,3,5,8,4,2,6,4,7,5,3,2)):
        tint = 'Away' if i in (4,9) else 'Acid' if h>=5 else 'Core'
        t.box('Spectrum bar',tint,p+(i-6)*.052*a+.011*n,
              (.034,.019*h,.019),frame)


def grips(t):
    for side in SIDES:
        a,b = (X+side*Y)/sqrt(2),(Y-side*X)/sqrt(2)
        p = -.948*b
        t.tier('Thumb grip',[(.014,.515,.235,.069),(.055,.59,.306,.088),
               (.132,.666,.336,.102),(.157,.666,.336,.102),(.191,.652,.33,.1),
               (.24,.641,.335,.099),(.268,.595,.318,.089),(.273,.549,.288,.093)],
               ['Night','PadShell','Beam','Night','Cobalt','PadTrim','PadShell'],
               p,(a,b,Z),2)
        if side < 0:
            t.revolve('Rocker seat',[(.251,.159),(.286,.156),(.292,.143)],
                      ['PadMat','Night'],16,p)
        else:
            for d in SIDES:
                t.revolve('Button socket',[(.249,.133),(.277,.131),(.292,.116),
                          (.286,.103)],['PadMat','Night','PadMat'],16,p+d*.139*a)


def keys(t):
    # Long stems stay inside their sockets even at the top of the tap.
    t.joint('Pulse')
    p = -.948*(Y+X)/sqrt(2)
    pad = [(-.048,.146),(.048,.146),(.048,.048),(.146,.048),
           (.146,-.048),(.048,-.048),(.048,-.146),(-.048,-.146),
           (-.048,-.048),(-.146,-.048),(-.146,.048),(-.048,.048)]
    t.badge('D-pad',pad,p,FLAT,[(.218,1),(.32,1),(.341,.951),(.346,.905)],
            ['PadMint','Core','Pearl'])
    for a,b in ((X,Y),(Y,-X),(-X,-Y),(-Y,X)):
        t.badge('Direction',[(-.024,.077),(.024,.077),(0,.112)],
                p,(a,b,Z),[(.343,1),(.35,1)],['PadShell'])
    for d in SIDES:
        p = .948*(X-Y)/sqrt(2)+d*.139*(X+Y)/sqrt(2)
        wall,cap = ('PadAmber','Acid') if d<0 else ('PadPink','Away')
        t.revolve('Action button',[(.217,.098),(.32,.098),(.341,.094),
                  (.351,.079),(.354,.052)], [wall,wall,cap,cap],16,p)
        t.revolve('Catchlight',[(.344,.024),(.355,.017)],['Pearl'],8,
                  p-.041*X+.035*Y,Z,X,.67*Y)


def meter(t):
    t.joint('Meter')
    # Each chase has a long light, a short tail, and a small tick. The arc
    # ends are capped too, so the meter is solid at every angle.
    for i in range(4):
        for start,end,count,ink in ((0,53,7,'Beam'),(59,72,2,'Core'),(78,83,1,'Core')):
            rings = []
            for j in range(count+1):
                angle = radians(90*i+start+(end-start)*j/count)
                ray = X*cos(angle)+Y*sin(angle)
                rings.append([r*ray+z*Z for r,z in
                              ((.712,.252),(.753,.252),(.753,.28),(.712,.28))])
            t.loft('Chase',rings,[ink]*count)


def check():
    bpy.context.view_layer.update()
    nodes = {o.name.removeprefix(MODEL+' '):o for o in bpy.data.collections[MODEL].objects
             if o.type == 'EMPTY'}
    assert set(nodes)=={'Body','Pulse','Meter'}
    for name,node in nodes.items():
        assert node.matrix_world.is_identity and node.children, name
        for obj in node.children:
            for vertex in obj.data.vertices:
                point = obj.matrix_world @ vertex.co
                r = point.xy.length
                high = point.z + (.04 if name=='Pulse' else 0.)
                assert r<=1.15 and 0<=point.z and high<=.40, (obj.name,point)
                assert r>.77 or high<=.281, (obj.name,point)


def main(args):
    out = Path(args[0]).resolve() if args else OUTPUT
    out.mkdir(parents=True,exist_ok=True)
    if '--edited' not in args:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        dock = Arcade(MODEL)
        for build in (chassis,equalizer,grips,keys,meter):
            build(dock)
    check()
    export(MODEL,out)
    if len(args)>1 and args[1]!='--edited':
        folder = Path(args[1]).resolve()
        folder.mkdir(parents=True,exist_ok=True)
        for area in bpy.context.screen.areas if bpy.context.screen else []:
            if area.type == 'VIEW_3D':
                view = area.spaces.active
                view.overlay.show_overlays = False
                view.shading.color_type = 'MATERIAL'
                view.region_3d.view_distance = 2.94
                view.region_3d.view_location = Z*.18
                view.region_3d.view_rotation = V((0,.5,-.866)).to_track_quat('-Z','Y')
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(folder/(MODEL+'.blend')),compress=True)


if __name__ == '__main__':
    main(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
