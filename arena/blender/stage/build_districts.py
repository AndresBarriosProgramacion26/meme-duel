"""Build two repeatable Blender streets for Meme Duel's outer ledge.

blender -b --factory-startup --python-exit-code 1 --python build_districts.py
Optional arguments after -- are the export folder and an editable .blend file.
A module occupies a 2.30 m run on X. Its front is -Y in Blender, -Z in Unity.
The two pivots per module let the game batch pigments and animate only Lights.
"""
from math import cos, pi, sin, tau
from pathlib import Path
from struct import pack
import sys

import bpy
import bmesh
from mathutils import Matrix, Vector

STUDIO = Path(__file__).resolve().parents[3] / "unity/MemeDuel/Assets/Resources/Studio"
# Separate names keep the materials independent of existing props in StudioModel.
PALETTE = {
    "BlockInk": "111634", "BlockViolet": "443584", "BlockGlass": "23376A",
    "BlockRecess": "181E46", "BlockLip": "46598B", "BlockAqua": "54D5E9",
    "BlockBerry": "EE558C", "BlockBlue": "728AFF", "BlockOrchid": "B072E9",
    "PierNight": "26152E", "PierTile": "123E53", "PierVerdigris": "24616F",
    "PierRidge": "317780", "PierGilt": "D89739", "PierLacquer": "922639",
    "PierShade": "531C31", "PierRed": "DA4231", "PierEmber": "FA7826",
    "PierHoney": "FFAC42",
}


class District:
    def __init__(self, name, preview_x, light_hinge=(0, 0, 0)):
        self.name = name
        self.preview_x = preview_x
        self.origins = {"Body": Vector(), "Lights": Vector(light_hinge)}
        self.parts = {}

    def loft(self, pigment, rings, pivot="Body"):
        """Sweep a closed polygon along any sequence of parallel cross-sections."""
        mesh = self.parts.setdefault((pivot, pigment), ([], []))
        points, faces = mesh
        start = len(points)
        n = len(rings[0])
        for ring in rings:
            assert len(ring) == n
            points.extend(Vector(p)-self.origins[pivot] for p in ring)
        faces.append(tuple(reversed(range(start, start+n))))
        for base in range(start, len(points)-n, n):
            for k in range(n):
                a, b = base+k, base+(k+1) % n
                faces.append((a, b, b+n, a+n))
        faces.append(tuple(range(len(points)-n, len(points))))

    def slab(self, pigment, center, width, depth, height, chamfer=0., pivot="Body"):
        x, y, z = center
        u, v, c = width*.5, depth*.5, chamfer
        corners = [(-u, -v), (u, -v), (u, v), (-u, v)]
        if c:
            corners = [(-u+c, -v), (u-c, -v), (u, -v+c), (u, v-c),
                       (u-c, v), (-u+c, v), (-u, v-c), (-u, -v+c)]
        self.loft(pigment, [[(x+a, y+b, h) for a, b in corners]
                            for h in (z-height*.5, z+height*.5)], pivot)

    def lathe(self, pigment, x, y, levels, sides=8, pivot="Body"):
        rays = [(cos((i+.5)*tau/sides), sin((i+.5)*tau/sides)) for i in range(sides)]
        self.loft(pigment, [[(x+r*cx, y+r*cy, z) for cx, cy in rays]
                            for z, r in levels], pivot)

    def export(self, folder):
        collection = bpy.data.collections.new(self.name)
        bpy.context.scene.collection.children.link(collection)
        nodes = {}
        for part, origin in self.origins.items():
            node = bpy.data.objects.new(self.name+" "+part, None)
            node.empty_display_size = .055
            node.location = origin + Vector((self.preview_x, 0, 0))
            collection.objects.link(node)
            nodes[part] = node

        raw = bytearray(b"MDA1" + pack("<I", len(self.parts)))
        triangles = 0
        bounds = []
        for (part, pigment), (points, faces) in self.parts.items():
            origin = self.origins[part]
            bm = bmesh.new()
            verts = [bm.verts.new(p) for p in points]
            for face in faces:
                bm.faces.new([verts[i] for i in face])
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
            bm.normal_update()
            assert all(e.is_manifold for e in bm.edges)
            assert bm.calc_volume(signed=True) > 0
            geo = bpy.data.meshes.new(self.name+" "+part+" "+pigment)
            bm.to_mesh(geo)
            bm.free()
            geo.update()
            geo.materials.append(bpy.data.materials[pigment])
            item = bpy.data.objects.new(geo.name, geo)
            item.parent = nodes[part]
            collection.objects.link(item)
            # Blender retains the editable quads. Unity gets reversed winding
            # for the Y/Z reflection, with a separate normal on each hard edge.
            geo.calc_loop_triangles()
            unique, indices = {}, []
            for tri in geo.loop_triangles:
                assert tri.area > 1e-10
                nx, ny, nz = tri.normal
                for vertex in reversed(tri.vertices):
                    p = geo.vertices[vertex].co
                    bounds.append(p+origin)
                    k = p.x, p.z, p.y, nx, nz, ny
                    indices.append(unique.setdefault(k, len(unique)))
            for label in (part, pigment):
                assert label.isascii() and len(label) < 128
                raw.extend(bytes([len(label)]) + label.encode("ascii"))
            raw.extend(bytes.fromhex(PALETTE[pigment]))
            raw.extend(pack("<3fII", origin.x, origin.z, origin.y, len(unique), len(indices)))
            for v in unique:
                raw.extend(pack("<6f", *v))
            raw.extend(pack(f"<{len(indices)}I", *indices))
            triangles += len(indices)//3

        low, high = [Vector(tuple(fn(axis) for axis in zip(*bounds))) for fn in (min, max)]
        assert abs(low.z) < .0001 and high.z <= 1.251
        assert max(abs(low.x), abs(high.x)) <= 1.1501
        assert max(abs(low.y), abs(high.y)) <= .5751
        assert triangles <= 1200, (self.name, triangles)
        (folder/(self.name+".bytes")).write_bytes(raw)
        print(f"{self.name} {triangles} triangles, {len(raw)} bytes, {low} to {high}")


def arcade_block():
    m = District("ArcadeBlock", -1.28)
    m.slab("BlockInk", (0, 0, .017), 2.30, 1.12, .034, .065)
    # A staggered street, with the shortest frontage in front of the relay tower.
    # Each window is a solid bar, sized for a projected width of 140 px per block.
    towers = [
        (-.902, .052, .392, .736, .553, "BlockGlass", "BlockAqua", [3, 4, 7, 1]),
        (-.388, .236, .528, .538, .922, "BlockViolet", "BlockBerry", [5, 2, 3, 7]),
        (.225, .113, .544, .716, .694, "BlockGlass", "BlockBlue", [2, 3, 6, 7, 1]),
        (.858, .047, .452, .844, .477, "BlockRecess", "BlockOrchid", [4, 6, 3]),
        (-.399, -.287, .543, .388, .342, "BlockViolet", "BlockAqua", [5, 7]),
    ]
    for i, (x, y, w, d, h, glass, neon, windows) in enumerate(towers):
        # A pair of unequal octagons and an inset lid form the parapet.
        m.slab(glass, (x, y, h*.5+.011), w, d, h-.022, .043)
        m.slab("BlockLip", (x, y, h), w+.043, d+.043, .038, .06)
        m.slab("BlockInk", (x, y, h+.024), w-.052, d-.055, .023, .042)
        edge = y-d*.5
        m.slab(neon, (x, edge-.018, h-.042), w-.071, .029, .036, pivot="Lights")
        for j, pattern in enumerate(windows):
            z = h-.147-.100*j
            # Adjacent panes share one strip, retaining the rhythm at tiny scales.
            a, cell = 0, (w-.102)/3.
            while a < 3:
                if pattern & (1 << a):
                    b = a+1
                    while b < 3 and pattern & (1 << b):
                        b += 1
                    color = neon if (i+j+a) % 3 == 0 else "BlockBlue"
                    m.slab(color, (x+(a+b-3)*cell/2, edge-.005, z),
                           (b-a)*cell-.022, .017, .047, pivot="Lights")
                    a = b
                else:
                    a += 1
        # Turn the lighting round the corner so the towers still read on side runs.
        side = -1 if i % 2 else 1
        m.slab(neon, (x+side*w*.5, y+d*.21, h*.53),
               .018, .052, h*.72, pivot="Lights")

    m.slab("BlockRecess", (-.386, .255, .995), .366, .314, .097)
    m.slab("BlockBerry", (-.386, .255, 1.047), .343, .282, .022, pivot="Lights")
    m.slab("BlockGlass", (-.386, .255, 1.076), .226, .18, .045)
    m.lathe("BlockLip", -.452, .251, [(1.094, .026), (1.218, .012)], 5)
    m.lathe("BlockAqua", -.452, .251, [(1.204, .024), (1.244, .021)], 5, "Lights")
    # Roof details create an asymmetric skyline from the steep gameplay camera.
    for i in range(3):
        m.slab("BlockViolet", (-.9, .034+.128*i, .608+i*.024), .247, .091, .093+i*.048)
        m.slab("BlockOrchid", (-.9, .029+.128*i, .661+i*.048),
               .191, .039, .016, pivot="Lights")
    for i in range(3):
        m.slab("BlockAqua" if i != 1 else "BlockBerry",
               (-.538+i*.137, -.287, .386), .080, .152, .029, pivot="Lights")
    for i in range(2):
        m.slab("BlockGlass", (.86, .043+.259*i, .555), .248, .209, .109)
        m.slab("BlockOrchid", (.86, .043+.259*i, .614), .158, .045, .012, pivot="Lights")

    # A sloped, double-chevron roof sign reads from both oblique and top views.
    tilt = .61
    def sign_point(u, v, n):
        return .225+u, .079+v*cos(tilt)-n*sin(tilt), .851+v*sin(tilt)+n*cos(tilt)

    border = [(-.247, -.178), (.247, -.178), (.247, .178), (-.247, .178)]
    m.loft("BlockViolet", [[sign_point(u, v, n) for u, v in border] for n in (-.07, .011)])
    m.loft("BlockInk", [[sign_point(.89*u, .86*v, n) for u, v in border]
                         for n in (.008, .027)])
    arrow = [(-.085, -.11), (-.012, -.11), (.089, 0),
             (-.012, .11), (-.085, .11), (.009, 0)]
    for shift, color in [(-.093, "BlockBerry"), (.088, "BlockAqua")]:
        m.loft(color, [[sign_point(shift+u, v, n) for u, v in arrow] for n in (.025, .045)],
               "Lights")
    return m

def canal_eaves():
    # All three drops swing around a common X hinge just below the fixed brackets.
    m = District("CanalEaves", 1.28, (0, -.437, .651))
    m.slab("PierNight", (0, .104, .021), 2.30, .811, .042, .038)
    m.slab("PierGilt", (0, -.273, .045), 2.221, .036, .023)
    m.slab("PierShade", (0, .154, .317), 2.22, .502, .566)
    for x in (-.988, -.346, .346, .988):
        m.slab("PierLacquer", (x, -.132, .334), .115, .136, .603)
        m.slab("PierGilt", (x, -.132, .113), .129, .145, .041)
        m.slab("PierGilt", (x, -.138, .573), .193, .174, .054)
    m.slab("PierLacquer", (0, -.208, .626), 2.246, .193, .086)
    m.slab("PierTile", (0, -.119, .342), 2.107, .033, .304)
    m.slab("PierLacquer", (0, -.156, .182), 2.204, .059, .047)

    # The edge swoops upwards at the two ends. Curved roof, fascia and
    # individual ceramic caps all share the same set of sample positions.
    xs = (-1.14, -1.038, -.793, 0, .793, 1.038, 1.14)

    def lift(x):
        x = abs(x)
        for a, b, lo, hi in ((0, .793, 0, .024), (.793, 1.038, .024, .099),
                             (1.038, 1.14, .099, .205)):
            if x <= b:
                return lo+(hi-lo)*(x-a)/(b-a)
        raise ValueError(x)

    def sweep_y(x, y):
        # Curl in plan as well as elevation, keeping the upsweep visible at 60°.
        return y+lift(x)*(.41-.48*y)

    def strip(color, path, factor=1.):
        m.loft(color, [[(x, sweep_y(x, y), z+factor*lift(x)) for y, z in path] for x in xs])

    slope = [(-.318, .705), (-.094, .758), (.093, .866), (.185, .935)]
    roof = slope+[(.506, .739), (.506, .671), (.171, .831), (-.318, .641)]
    m.loft("PierTile", [[(x, sweep_y(x, y), z+lift(x)*(.43 if .04 < y < .3 else 1.))
                         for y, z in roof] for x in xs])
    strip("PierGilt", [(-.334, .677), (-.307, .666), (-.307, .707), (-.334, .715)])
    strip("PierRidge", [(.128, .898), (.199, .972), (.251, .926), (.241, .881)], .43)
    for i in range(9):
        x = .254*(i-4)
        # Ceramic barrel caps meet the ridge at the same height as the roof.
        m.loft("PierVerdigris" if i % 2 else "PierRidge",
               [[(x+dx, sweep_y(x+dx, y), z+lift(x+dx)*(.43 if y > .04 else 1.)+dz)
                 for dx, dz in ((-.052, -.008), (0, .035), (.052, -.008))]
                for y, z in slope])
    for x in (-1.056, 1.056):
        m.lathe("PierGilt", x, sweep_y(x, .184), [(.957, .049), (1.018, .054), (1.077, .011)], 6)
    for i, x in enumerate((-.668, 0., .668)):
        m.slab("PierShade", (x, -.364, .656), .067, .233, .045)
        m.slab("PierGilt", (x, -.438, .683), .077, .082, .032)
        r, z = (.143, .332) if i == 1 else (.125, .42)
        m.slab("PierGilt", (x, -.437, (z+r+.652)/2), .017, .016, .653-z-r,
               pivot="Lights")
        # Two silk tones, two hexagonal collars and an underhanging tassel.
        m.lathe("PierEmber" if i == 1 else "PierRed", x, -.437,
                [(z+r*dz, r*size) for dz, size in ((-1, .545), (-.64, .91),
                                                   (0, 1), (.64, .91), (1, .545))],
                8, "Lights")
        for sign in (-1, 1):
            m.lathe("PierHoney", x, -.437,
                    [(z+sign*r-.016, .619*r), (z+sign*r+.016, .619*r)], 6, "Lights")
        m.lathe("PierRed", x, -.437, [(z-r-.112, .034), (z-r-.012, .014)], 5, "Lights")
    return m


def main():
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    folder = Path(args[0]).resolve() if args else STUDIO
    folder.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    for swatch, rgb in PALETTE.items():
        mat = bpy.data.materials.new(swatch)
        mat.diffuse_color = tuple((n/255)**2.2 for n in bytes.fromhex(rgb))+(1.,)
        mat.roughness = .38
    for model in (arcade_block(), canal_eaves()):
        model.export(folder)
    if len(args) > 1:
        for area in bpy.context.screen.areas if bpy.context.screen else []:
            if area.type == "VIEW_3D":
                view = area.spaces.active
                view.overlay.show_overlays = False
                view.shading.color_type = "MATERIAL"
                view.region_3d.view_distance = 4.42
                view.region_3d.view_location = (0., 0., .492)
                view.region_3d.view_rotation = Matrix.Rotation(pi/6, 4, 'X').to_quaternion()
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(args[1]).resolve()), compress=True)


if __name__ == "__main__":
    main()
