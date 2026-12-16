"""Shared Atlas sockets. Variant paint and body proportions are set before baking."""

from forge import Part, V, color
from build_headliner import chassis, boots, arm, thruster_pack


def dye(part, colors):
    source = {color(key):color(value) for key,value in colors.items()}
    part.paint = [source.get(c,c) for c in part.paint]


def resize(part, axes):
    sx,sy,sz = axes
    part.points = [V((p.x*sx,p.y*sy,p.z*sz)) for p in part.points]
    part.normals = [V((n.x/sx,n.y/sy,n.z/sz)).normalized() for n in part.normals]


def armor(root, colors, size=(1,1,1)):
    g = chassis(root)
    thruster_pack(g)
    dye(g,colors)
    resize(g,size)
    return g


def feet(root,s,k,colors,size=(1,1,1)):
    g=boots(root,s,k)
    dye(g,colors)
    resize(g,size)
    return g


def gloves(core,s,k,colors):
    start=len(Part.parts)
    arm(core,s,k)
    group=Part.parts[start:]
    for part in group:
        dye(part,colors)
    return group
