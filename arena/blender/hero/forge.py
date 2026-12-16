"""Blender mesh building tools for the articulated Atlas suit.

Authoring coordinates are metres in Unity's frame. Blender objects use
X right, -Y to the audience, Z up. The FBX importer bakes the axis conversion.
The first UV carries outline thickness in metres and surface finish.
"""

import math
from math import cos, sin, pi, tau, radians

import bpy
from mathutils import Matrix, Vector as V

ORIGIN = (0, 0, 0)
X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))
FUR, RUBBER, SHELL, METAL, GLASS, FLAT, LAMP, PULSE = -.75, .08, .32, .65, .93, 2., 3., 4.


def color(rgb):
    if isinstance(rgb, (list, tuple)):
        return tuple(rgb)
    return ((rgb >> 16) / 255, (rgb >> 8 & 255) / 255, (rgb & 255) / 255, 1.)


def mix(a, b, t):
    t = min(1., max(0., t))
    return tuple(p + (q - p) * t for p, q in zip(color(a), color(b)))


def rot(angles):
    x, y, z = map(radians, angles)
    return Matrix.Rotation(y, 3, 'Y') @ Matrix.Rotation(x, 3, 'X') @ Matrix.Rotation(z, 3, 'Z')


def xyz(p):
    return p[0], p[2], p[1]


def power(t, exponent):
    return 0. if abs(t) < 1e-7 else math.copysign(abs(t) ** exponent, t)


def superpoint(u, scale, exponent):
    return V(tuple(power(a, exponent) * b for a, b in zip(u, scale)))


def bezier(a, b, c, d, t):
    s = 1. - t
    return a*(s**3) + b*(3*t*s*s) + c*(3*t*t*s) + d*(t**3)


class Part:
    """One named transform, one combined mesh, one shared shader."""
    parts = []

    def __init__(self, name, parent=None, pivot=ORIGIN):
        self.name, self.parent, self.pivot = name, parent, pivot
        self.points, self.normals, self.faces = [], [], []
        self.paint, self.finish = [], []
        self.parts.append(self)

    def vert(self, p, n, col, rim, finish):
        self.points.append(V(p))
        self.normals.append(V(n).normalized())
        self.paint.append(color(col))
        self.finish.append((rim, finish))
        return len(self.points)-1

    def triangle(self, a, b, c):
        n = (self.points[b]-self.points[a]).cross(self.points[c]-self.points[a])
        if n.length_squared < 1e-18:
            return
        d = self.normals[a] + self.normals[b] + self.normals[c]
        # Swapping the second and third axes for Blender reverses handedness.
        self.faces.append((a, c, b) if n.dot(d) >= 0 else (a, b, c))

    def grid(self, cols, rows, sample, rim=0., finish=FLAT):
        for j in range(rows+1):
            for i in range(cols+1):
                k = self.vert(*sample(i / cols, j / rows), rim, finish)
                if i and j:
                    d = k - cols - 1
                    self.triangle(d-1, d, k)
                    self.triangle(d-1, k, k-1)

    def blob(self, center, size, col, exponent=1., sides=16, rim=.010,
             finish=SHELL, angles=ORIGIN, palette=None):
        q, p = rot(angles), V(center)
        inv = tuple(1 / a for a in size)

        def vertex(u, v):
            a, b = tau*u, pi*(v-.5)
            unit = V((sin(a)*cos(b), sin(b), -cos(a)*cos(b)))
            delta = q @ superpoint(unit, size, exponent)
            n = q @ superpoint(unit, inv, 2. - exponent)
            return p + delta, n, palette(unit) if palette else col

        self.grid(sides, max(6, sides//2), vertex, rim, finish)

    def plate(self, outline, z, thickness, col, bevel=.022, side=None,
              rim=.007, finish=SHELL, center=ORIGIN, angles=ORIGIN):
        """Convex extrusion with chamfered edges, facing the audience (-Z)."""
        q, origin = rot(angles), V(center)
        pts = [V((x, y, 0)) for x, y in outline]
        mid = sum(pts, V((0, 0, 0))) / len(pts)
        bevel = min(bevel, thickness*.46)
        side = side or mix(col, 0x060e30, .30)
        factor = min(.24, bevel / max(.001, min((p-mid).length for p in pts)))
        cut = [p.lerp(mid, factor) for p in pts]
        rings = ((cut,z), (pts,z+bevel), (pts,z+thickness-bevel), (cut,z+thickness))

        def add(p, n, shade):
            return self.vert(origin+q@p, q@n, shade, rim, finish)

        for i in (0,3):
            loop, depth = rings[i]
            normal = -Z if i == 0 else Z
            idx = [add(p+Z*depth, normal, col if i == 0 else side) for p in loop]
            for k in range(2,len(idx)):
                self.triangle(idx[0],idx[k-1],idx[k])

        for j in range(3):
            a, za = rings[j]
            b, zb = rings[j+1]
            shade = mix(col,side,.2) if j == 0 else side
            for i in range(len(a)):
                k = (i+1) % len(a)
                across = a[k] - a[i]
                n = across.cross(b[i]-a[i]+Z*(zb-za)).normalized()
                if n.dot((a[i]+a[k])*.5-mid) < 0:
                    n.negate()
                idx = [add(p, n, shade) for p in (a[i]+Z*za, a[k]+Z*za, b[k]+Z*zb, b[i]+Z*zb)]
                self.triangle(*idx[:3])
                self.triangle(idx[0], idx[2], idx[3])

    def disc(self, center, rx, ry, depth, col, sides=10, angles=ORIGIN,
             rim=.005, finish=METAL, turn=0., bevel=.014):
        outline = [(rx*sin(tau*i/sides+turn), ry*cos(tau*i/sides+turn)) for i in range(sides)]
        self.plate(outline, -depth*.5, depth, col, bevel=bevel,
                   rim=rim, finish=finish, center=center, angles=angles)

    def pipe(self, path, radius, col, rim=.005, finish=SHELL, steps=18, sides=8, loop=False):
        rows, last = [], Z
        for i in range(steps+1):
            t, dt = i/steps, .25/steps
            tangent = (path(t+dt if loop else min(1., t+dt))
                       - path(t-dt if loop else max(0., t-dt))).normalized()
            if i == 0 and abs(tangent.dot(last)) > .90:
                last = Y
            basis = tangent.cross(last).normalized()
            last = basis.cross(tangent).normalized()
            rows.append((path(t),basis,last,radius(t) if callable(radius) else radius,
                         col(t) if callable(col) else col))
        if loop:
            rows[-1] = rows[0]

        def vertex(u,v):
            p,a,b,r,c = rows[round(v*steps)]
            n = a*cos(tau*u) + b*sin(tau*u)
            return p+n*r,n,c

        self.grid(sides,steps,vertex,rim,finish)

    def ring(self, center, a, b, width, col, rim=.003, finish=SHELL, steps=22, sides=7):
        p, a, b = V(center), V(a), V(b)
        self.pipe(lambda t: p+a*cos(tau*t)+b*sin(tau*t),width,col,rim,finish,steps,sides,True)

    def arc(self, a,b,c,d,r0,r1,col,rim=.003,finish=SHELL,steps=16,sides=7):
        pts = tuple(map(V,(a,b,c,d)))
        self.pipe(lambda t: bezier(*pts,t), lambda t:r0+(r1-r0)*t,col,rim,finish,steps,sides)

    def bake(self, collection, material):
        mesh = bpy.data.meshes.new(self.name) if self.points else None
        node = bpy.data.objects.new(self.name, mesh)
        collection.objects.link(node)
        self.node = node
        if self.parent:
            node.parent = self.parent.node
        node.location = xyz(self.pivot)
        if not mesh:
            return
        mesh.from_pydata([xyz(p) for p in self.points], [], self.faces)
        mesh.update()
        mesh.polygons.foreach_set('use_smooth', [True]*len(mesh.polygons))
        mesh.normals_split_custom_set_from_vertices([xyz(n) for n in self.normals])
        paint = mesh.color_attributes.new(name='Paint', type='BYTE_COLOR', domain='POINT')
        for c, v in zip(paint.data, self.paint):
            c.color_srgb = v
        mesh.color_attributes.active_color = paint
        uv = mesh.uv_layers.new(name='Finish')
        uv.data.foreach_set('uv', [a for l in mesh.loops for a in self.finish[l.vertex_index]])
        mesh.materials.append(material)
        mesh.update()


def finish_scene(fbx_path, blend_path=None):
    scene = bpy.context.scene
    scene.name = 'Meme Duel | Atlas'
    collection = bpy.data.collections.new('Atlas - pose rig')
    scene.collection.children.link(collection)
    mat = bpy.data.materials.new('Atlas - enamel')
    mat.use_nodes = True
    tree = mat.node_tree
    surface = tree.nodes.get('Principled BSDF')
    attribute = tree.nodes.new("ShaderNodeVertexColor")
    attribute.layer_name = 'Paint'
    attribute.location = (-510, 60)
    tree.links.new(attribute.outputs['Color'], surface.inputs['Base Color'])
    surface.inputs['Roughness'].default_value = .35
    surface.inputs['Metallic'].default_value = .17
    for p in Part.parts:
        p.bake(collection, mat)
    bpy.context.view_layer.update()
    print('Atlas:', len(Part.parts), 'joints,', sum(len(p.faces) for p in Part.parts), 'triangles')
    if blend_path is not None:
        bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path), axis_forward='-Z', axis_up='Y',
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        use_space_transform=True, bake_space_transform=False,
        object_types={'MESH', 'EMPTY'}, use_mesh_modifiers=False, mesh_smooth_type='OFF',
        colors_type='SRGB', prioritize_active_color=True, add_leaf_bones=False,
        bake_anim=False, use_metadata=False)
