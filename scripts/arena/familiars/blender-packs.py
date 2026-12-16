"""Combine the local actor and pedestal .blend sources into editable, self-contained sets.

blender -b --factory-startup --disable-autoexec --offline-mode -t 1 --python-exit-code 1 --python scripts/arena/familiars/blender-packs.py -- --input <Blender> --out <new-folder>
The source folder contains <Dock>.blend and Linh-thu/<Pet>.blend. --verify-only rechecks existing sets.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

# Stable style order, Swatch.Pet accents and Podiums.cs angular speed.
PACKS = (
    ('Turbo', 'ArcadeDock', 'Turbo', 'Bệ máy thùng', 'd0ff65', 19),
    ('Lion', 'SilkDock', 'Lân', 'Trống hội', 'ff9161', 6),
    ('Octopus', 'CoralDock', 'Mực', 'Bệ vỏ sò', 'ff9cba', -10),
    ('Luna', 'OrbitDock', 'Luna', 'Bệ quỹ đạo', 'c9b5ff', 14),
)
SEAT = .285
EVENTS = (1, 129, 227)
FRAMES = 294
FPS = 60


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def array(items, prop, width, dtype=np.float32):
    data = np.empty(width * len(items), dtype=dtype)
    items.foreach_get(prop, data)
    return data.reshape(-1, width)


def actor_reference(path):
    bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=True, use_scripts=False)
    scene = bpy.context.scene
    assert (scene.frame_start, scene.frame_end, scene.render.fps / scene.render.fps_base) == (1, FRAMES, FPS)
    markers = {m.name: m.frame for m in scene.timeline_markers}
    assert (markers['Tap'], markers['Hit 1'], markers['Hit 2']) == EVENTS
    objects = sorted(scene.objects, key=lambda o: o.name)
    matrices = np.empty((FRAMES, len(objects), 4, 4), dtype=np.float32)
    for frame in range(1, FRAMES + 1):
        scene.frame_set(frame)
        matrices[frame - 1] = [np.array(o.matrix_world) for o in objects]
    scene.frame_set(1)
    matrices[:, :, 2, 3] += SEAT
    return [o.name for o in objects], actor_hash(objects), matrices, markers


def actor_hash(objects):
    h = hashlib.sha256()
    for obj in objects:
        if obj.type == 'MESH':
            mesh = obj.data
            h.update(array(mesh.vertices, 'co', 3))
            h.update(array(mesh.loops, 'vertex_index', 1, np.int32))
            h.update(array(mesh.color_attributes.active_color.data, 'color', 4))
    return h.hexdigest()


def dock_colors(mesh):
    # In Vertex mode the original dock materials would be invisible. A corner
    # attribute keeps crisp boundaries even when a vertex has multiple colors.
    palette = np.array([mat.diffuse_color[:] for mat in mesh.materials], dtype=np.float32)
    indices = array(mesh.polygons, 'material_index', 1, np.int32).ravel()
    lengths = array(mesh.polygons, 'loop_total', 1, np.int32).ravel()
    return np.repeat(palette[indices], lengths, axis=0)


def paint(mesh, accent):
    for material in mesh.materials:
        if material.name == 'Beam':
            rgb = [((v / 255 + .055) / 1.055) ** 2.4 for v in bytes.fromhex(accent)]
            material.diffuse_color = (*rgb, 1.)
        for node in material.node_tree.nodes if material.node_tree else ():
            if node.type == 'BSDF_PRINCIPLED':
                node.inputs['Base Color'].default_value = material.diffuse_color
                if node.inputs['Emission Strength'].default_value > 0:
                    node.inputs['Emission Color'].default_value = material.diffuse_color
    color = mesh.color_attributes.new(name='Dock paint', type='FLOAT_COLOR', domain='CORNER')
    color.data.foreach_set('color', dock_colors(mesh).ravel())
    mesh.color_attributes.active_color_index = mesh.color_attributes.render_color_index = 0
    mesh.update()


def dock_joints(scene, dock):
    # Silk uses three pivot meshes. The others use empty parents with individual solids.
    return {k: scene.objects.get(dock + ' ' + k) or scene.objects[dock + '.' + k]
            for k in ('Body', 'Meter', 'Pulse')}


def movement(style):
    # The game rotates continuously while the ring briefly accelerates after
    # each tap or direct hit. Reflect Unity's Y yaw to Blender's Z rotation.
    speed = -math.radians(PACKS[style][-1]) / FPS
    angle = 0.
    for frame in range(1, FRAMES + 1):
        elapsed = (frame - max(e for e in EVENTS if e <= frame)) / FPS
        u = min(1., elapsed / (.61 if style == 1 else .83))
        if style == 1:
            power = abs(math.sin(10.9 * u)) * (1 - u)
        elif style == 2:
            power = math.sin(math.pi * u) * (.8 + .2 * math.cos(13 * u)) if u < 1 else 0.
        else:
            power = math.sin(math.pi * min(1., u * 1.12)) * (1 - u) * 1.26
        if frame > 1:
            angle += speed * (1 + 8 * power)
        yield frame, angle, .04 * power


def animate(joints, style):
    meter, pulse = joints['Meter'], joints['Pulse']
    for joint in joints.values():
        assert joint.matrix_world.is_identity
    meter.rotation_mode = 'XYZ'
    for frame, angle, height in movement(style):
        meter.rotation_euler.z = angle
        pulse.location.z = height
        meter.keyframe_insert(data_path='rotation_euler', index=2, frame=frame)
        pulse.keyframe_insert(data_path='location', index=2, frame=frame)
    for obj in (meter, pulse):
        anim = obj.animation_data
        anim.action.name = obj.name
        bag = anim.action.layers[0].strips[0].channelbag(anim.action_slot)
        for curve in bag.fcurves:
            for point in curve.keyframe_points:
                point.interpolation = 'LINEAR'


def frame_set(scene, actor_names):
    rotation = Vector((-.14, 1., -.47)).to_track_quat('-Z', 'Y')
    inverse = rotation.inverted().to_matrix().to_4x4()
    corners = []
    for frame in range(1, FRAMES + 1, 4):
        scene.frame_set(frame)
        for obj in scene.objects:
            if obj.type != 'MESH' or (frame != 1 and obj.name not in actor_names):
                continue
            transform = inverse @ obj.matrix_world
            corners.extend(tuple(transform @ Vector(c)) for c in obj.bound_box)
    scene.frame_set(1)
    lo, hi = np.min(corners, axis=0), np.max(corners, axis=0)
    center = rotation @ Vector((lo + hi) / 2)
    extent = hi - lo
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != 'VIEW_3D':
                continue
            space = area.spaces.active
            space.shading.type = 'SOLID'
            space.shading.color_type = 'VERTEX'
            view = space.region_3d
            view.view_perspective = 'ORTHO'
            view.view_rotation = rotation
            view.view_location = center
            view.view_distance = max(extent[0] * .96, extent[1] * 1.36)


def build(style, source, dest, names):
    actor, dock, label, title, tint, _ = PACKS[style]
    scene = bpy.context.scene
    scene.name = f'{label} + {title} · {FPS} fps'
    scene.unit_settings.system = 'METRIC'
    scene['Pedestal source'] = source.name
    scene['Pedestal SHA-256'] = digest(source)
    cast = bpy.data.collections.new('01 · ' + label)
    scene.collection.children.link(cast)
    cast.color_tag = 'COLOR_05'
    for name in names:
        obj = scene.objects[name]
        cast.objects.link(obj)
        scene.collection.objects.unlink(obj)
    anchor = bpy.data.objects.new('Seat +0.285 m', None)
    anchor.empty_display_size = .075
    anchor.location.z = SEAT
    cast.objects.link(anchor)
    scene.objects[actor].parent = anchor

    # Append only the named collection. Review cameras, test planes and
    # lighting in the source scene stay out of the finished set.
    with bpy.data.libraries.load(str(source), link=False) as (data, out):
        assert dock in data.collections
        out.collections = [dock]
    collection, = out.collections
    scene.collection.children.link(collection)
    collection.name = '02 · ' + title
    collection.color_tag = 'COLOR_03'
    seen = set()
    for obj in collection.objects:
        obj.select_set(False)
        if obj.type == 'MESH' and obj.data not in seen:
            seen.add(obj.data)
            paint(obj.data, tint)
    bpy.context.view_layer.update()
    animate(dock_joints(scene, dock), style)
    frame_set(scene, set(names))
    guide = next(text for text in bpy.data.texts if text.name.startswith('Đọc trước'))
    guide.write(f'\n{label} + {title}\n'
                'Hai bộ phận nằm trong hai collection riêng. Gốc nhân vật cao 0,285 m so với gốc bệ.\n'
                'Meter quay quanh trục Z. Pulse nhấc lên sau khi chạm ở các khung 1, 129 và 227.\n'
                'Chế độ Solid hiển thị màu Color của nhân vật và Dock paint của bệ.\n')
    status = bpy.ops.wm.save_as_mainfile(filepath=str(dest), compress=True, check_existing=False, relative_remap=False)
    if status != {'FINISHED'}:
        raise RuntimeError(str(dest))


def deck_surface(meshes, body):
    vertices, polygons = [], []
    for obj in meshes:
        if obj != body and obj.parent != body:
            continue
        offset = len(vertices)
        polygons.extend([[i + offset for i in polygon.vertices] for polygon in obj.data.polygons])
        vertices.extend(obj.matrix_world @ vertex.co for vertex in obj.data.vertices)
    return BVHTree.FromPolygons(vertices, polygons)


def sample_feet(surface, points, matrices):
    # Measure the lowest vertex over its actual supporting face, retaining the
    # source motion even when a squash dips slightly below the top of the pad.
    candidates = []
    for i, name, pos in points:
        matrix = matrices[i]
        heights = pos @ matrix[2, :3] + matrix[2, 3]
        j = heights.argmin()
        candidates.append((float(heights[j]), name, matrix[:2, :3] @ pos[j] + matrix[:2, 3]))
    bottom, part, xy = min(candidates, key=lambda pair: pair[0])
    hit = surface.ray_cast((xy[0], xy[1], 1.), (0, 0, -1))[0]
    if hit is None:
        raise ValueError('Lowest point is outside the seating surface')
    return dict(lowestPart=part, xM=float(xy[0]), yM=float(xy[1]), bottomZM=bottom,
                deckZM=float(hit.z), clearanceM=float(bottom - hit.z))


def verify(style, path, refs):
    names, geometry, matrices, markers = refs
    actor, dock, *_ = PACKS[style]
    bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=True, use_scripts=False)
    scene = bpy.context.scene
    assert not bpy.data.libraries and not any(o.library for o in scene.objects)
    assert not any(i.source == 'FILE' and not i.packed_file for i in bpy.data.images)
    assert (scene.frame_start, scene.frame_end, scene.frame_current, scene.render.fps / scene.render.fps_base) == (1, FRAMES, 1, FPS)
    assert {m.name: m.frame for m in scene.timeline_markers} == markers
    assert all(a.spaces.active.shading.color_type == 'VERTEX' for a in bpy.context.screen.areas if a.type == 'VIEW_3D')
    objects = [scene.objects[name] for name in names]
    assert actor_hash(objects) == geometry
    dock_meshes = [o for o in scene.objects if o.type == 'MESH' and o.name not in names]
    for obj in dock_meshes:
        mesh = obj.data
        color = mesh.color_attributes.active_color
        assert color.domain == 'CORNER' and color.data_type == 'FLOAT_COLOR'
        assert np.array_equal(array(color.data, 'color', 4), dock_colors(mesh))
    joints = dock_joints(scene, dock)
    surface = deck_surface(dock_meshes, joints['Body'])
    center = surface.ray_cast((0, 0, 1.), (0, 0, -1))[0]
    points = [(i, obj.name, array(obj.data.vertices, 'co', 3)) for i, obj in enumerate(objects) if obj.type == 'MESH']
    samples = []
    actor_error = dock_error = 0.
    for frame, angle, height in movement(style):
        scene.frame_set(frame)
        actual = np.array([np.array(obj.matrix_world) for obj in objects])
        measurement = sample_feet(surface, points, actual)
        measurement.update(frame=frame, meterDeg=math.degrees(joints['Meter'].rotation_euler.z),
                           pulseM=float(joints['Pulse'].location.z))
        samples.append(measurement)
        actor_error = max(actor_error, float(np.abs(actual - matrices[frame - 1]).max()))
        dock_error = max(dock_error, abs(joints['Meter'].rotation_euler.z - angle),
                         abs(joints['Pulse'].location.z - height))
    assert actor_error < .00001 and dock_error < .00001
    assert joints['Body'].matrix_world.is_identity
    gaps = [item['clearanceM'] for item in samples]
    if min(gaps) < -1e-5:
        raise ValueError(f'{path.name} crosses the stand at frame {1 + gaps.index(min(gaps))}')
    return dict(name=path.stem, frames=FRAMES, fps=FPS, seatZ=SEAT, markers=markers,
                actorMeshes=len(objects) - 1, dockMeshes=len(dock_meshes), exactActorColors=True,
                exactDockPaint=True, actorMatrixMaxError=actor_error, dockMotionMaxError=dock_error,
                firstFrameClearanceM=gaps[0], minClearanceM=min(gaps), minClearanceFrame=1 + gaps.index(min(gaps)),
                centerDeckZM=float(center.z) if center else None, frameSamples=samples,
                sha256=digest(path), independent=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--input', type=Path, required=True)
    parser.add_argument('--out', type=Path, required=True)
    parser.add_argument('--model', choices=[p[0] for p in PACKS])
    parser.add_argument('--report', type=Path)
    parser.add_argument('--verify-only', action='store_true')
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    if args.report and args.report.exists():
        raise FileExistsError(f'Existing report preserved. Choose another name for {args.report}')
    jobs = []
    for style, (actor, dock, *_) in enumerate(PACKS):
        if args.model and actor != args.model:
            continue
        pet_file = args.input.resolve() / 'Linh-thu' / (actor + '.blend')
        dock_file = args.input.resolve() / (dock + '.blend')
        destination = args.out.resolve() / f'{actor}-{dock}.blend'
        if destination.exists() and not args.verify_only:
            raise FileExistsError(f'Existing file preserved. Choose another output folder for {destination}')
        jobs.append((style, pet_file, dock_file, destination))
    args.out.mkdir(parents=True, exist_ok=True)
    report = dict(blender=bpy.app.version_string, packs=[])
    for style, pet_file, dock_file, destination in jobs:
        hashes = [digest(pet_file), digest(dock_file)]
        reference = actor_reference(pet_file)
        if not args.verify_only:
            build(style, dock_file, destination, reference[0])
        row = verify(style, destination, reference)
        assert bpy.context.scene['Pedestal SHA-256'] == hashes[1]
        assert hashes == [digest(pet_file), digest(dock_file)]
        row.update(actorSourceSHA256=hashes[0], dockSourceSHA256=hashes[1])
        report['packs'].append(row)
        print('Verified', destination.name, row['frames'], 'frames, maximum error', row['actorMatrixMaxError'],
              'minimum clearance', round(row['minClearanceM'] * 1000, 3), 'mm at', row['minClearanceFrame'], flush=True)
    if args.report:
        with args.report.open('x', encoding='utf-8') as out:
            json.dump(report, out, indent=2, ensure_ascii=False)


if __name__ == '__main__':
    main()
