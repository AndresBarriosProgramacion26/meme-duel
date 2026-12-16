"""Build and reopen independent, editable companion files with Blender 5.3.

blender -b --factory-startup --disable-autoexec --offline-mode -t 1 --python-exit-code 1 --python scripts/arena/familiars/blender-companions.py -- --out <empty folder>
Add --verify-only to check existing files. Use --model Muop to process just one.
"""
import argparse
import hashlib
import json
import struct
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

MODELS = ('Muop', 'Bit', 'Yuzu', 'Quac', 'Turbo', 'Lion', 'Octopus', 'Luna')
CLIPS = ('Tap', 'Defend', 'Knockout')
SOURCE = Path(__file__).resolve().parents[3] / 'arena/out/guide/companions'


class Model:
    """Read the standalone GLBs produced by export-glb.mjs, including COLOR_0 at full precision."""

    def __init__(self, path):
        self.path = path
        raw = path.read_bytes()
        self.digest = hashlib.sha256(raw).hexdigest()
        magic, version, size, length, tag = struct.unpack_from('<4sIII4s', raw)
        assert (magic, version, size, tag) == (b'glTF', 2, len(raw), b'JSON')
        self.doc = json.loads(raw[20:20 + length])
        self.bin = memoryview(raw)[28 + length:]
        self.nodes = self.doc['nodes']
        self.names = [node['name'] for node in self.nodes]
        self.clips = self.doc['animations']
        meta = self.nodes[0]['extras']
        self.label, self.fps, self.frames = meta['label'], meta['sampleRate'], meta['samples']
        assert self.names[0] == path.stem and len(set(self.names)) == len(self.names)
        assert [a['extras']['clip'] for a in self.clips] == [s.lower() for s in CLIPS]
        assert self.nodes[0]['children'] == list(range(1, len(self.nodes)))

    def values(self, i):
        a = self.doc['accessors'][i]
        v = self.doc['bufferViews'][a['bufferView']]
        assert 'byteStride' not in v
        dtype = {5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]
        return np.frombuffer(self.bin, dtype=dtype, count=v['byteLength'] // np.dtype(dtype).itemsize,
                             offset=v['byteOffset']).reshape(a['count'], -1)

    def geometry(self, node):
        primitive, = self.doc['meshes'][node['mesh']]['primitives']
        attributes = primitive['attributes']
        return (self.values(attributes['POSITION']), self.values(attributes['COLOR_0']),
                self.values(primitive['indices']).reshape(-1, 3))

    def markers(self):
        for i, clip in enumerate(self.clips):
            start = i * self.frames + 1
            yield CLIPS[i], start
            if 'contactFrame' in clip['extras']:
                yield 'Hit ' + str(i), start + clip['extras']['contactFrame']


def set_vertex_paint(mesh, rgb):
    # The default importer quantizes to sRGB8. Replace it with the exact linear
    # vertex values under the name already referenced by the imported material.
    previous = mesh.color_attributes[0]
    name = previous.name
    mesh.color_attributes.remove(previous)
    paint = mesh.color_attributes.new(name=name, type='FLOAT_COLOR', domain='POINT')
    rgba = np.ones((len(rgb), 4), dtype=np.float32)
    rgba[:, :3] = rgb
    paint.data.foreach_set('color', rgba.ravel())
    mesh.color_attributes.active_color_index = mesh.color_attributes.render_color_index = 0
    mesh.update()


def sequence(obj, model):
    # The importer stashes the three actions on muted tracks. Reuse each
    # multi-object action and its original slot, with no resampling or blending.
    anim = obj.animation_data
    if not anim:
        return
    slots = {}
    for track in anim.nla_tracks:
        strip, = track.strips
        slots[track.name] = strip.action, strip.action_slot
    anim.action_slot = None
    anim.action = None
    for track in list(anim.nla_tracks):
        anim.nla_tracks.remove(track)
    track = anim.nla_tracks.new()
    track.name = model.label
    for i, clip in enumerate(model.clips):
        action, slot = slots[clip['name']]
        strip = track.strips.new(CLIPS[i], 1 + i * model.frames, action)
        strip.action_slot = slot
        strip.name = CLIPS[i]
        strip.extrapolation = 'HOLD'
        strip.use_auto_blend = False
        strip.blend_in = strip.blend_out = 0


def paint_view(shading):
    shading.light = 'STUDIO'
    shading.studio_light = 'paint.sl'
    shading.color_type = 'VERTEX'
    shading.show_specular_highlight = False
    shading.show_cavity = True
    shading.cavity_type = 'SCREEN'
    shading.background_type = 'VIEWPORT'
    shading.background_color = (.028, .041, .072)


def set_view(scene):
    # Frame all three clips in one fixed orthographic view near the game's
    # original 22-degree presentation angle. Do not add cameras or lights.
    rotation = Vector((-.13, 1., -.40)).to_track_quat('-Z', 'Y')
    inverse = rotation.inverted().to_matrix().to_4x4()
    corners = []
    for frame in range(scene.frame_start, scene.frame_end + 1, 4):
        scene.frame_set(frame)
        for obj in scene.objects:
            if obj.type == 'MESH':
                transform = inverse @ obj.matrix_world
                corners.extend(tuple(transform @ Vector(c)) for c in obj.bound_box)
    scene.frame_set(1)
    lo, hi = np.min(corners, axis=0), np.max(corners, axis=0)
    center = rotation @ Vector((lo + hi) / 2)
    extent = hi - lo
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                space = area.spaces.active
                space.shading.type = 'SOLID'
                paint_view(space.shading)
                space.overlay.show_floor = space.overlay.show_axis_x = space.overlay.show_axis_y = False
                space.overlay.show_relationship_lines = space.overlay.show_cursor = False
                space.overlay.show_extras = False
                view = space.region_3d
                view.view_perspective = 'ORTHO'
                view.view_location = center
                view.view_rotation = rotation
                view.view_distance = max(extent[0] * .96, extent[1] * 1.36)
            elif screen == bpy.context.screen and area.ui_type == 'TIMELINE':
                region = next(r for r in area.regions if r.type == 'WINDOW')
                with bpy.context.temp_override(area=area, region=region):
                    if bpy.ops.action.view_all.poll():
                        bpy.ops.action.view_all()


def build(model, destination):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = model.fps, 1
    scene.frame_start, scene.frame_end = 1, model.frames * len(CLIPS)
    scene.frame_set(1)
    if bpy.ops.import_scene.gltf(filepath=str(model.path), merge_vertices=False,
                                 import_shading='NORMALS') != {'FINISHED'}:
        raise RuntimeError(str(model.path))

    scene.name = f'{model.label} · {model.fps} fps'
    scene['Source GLB'] = model.path.name
    scene['SHA-256'] = model.digest
    scene.view_settings.view_transform = 'Standard'
    paint_view(scene.display.shading)
    for name, number in model.markers():
        scene.timeline_markers.new(name, frame=number)
    for node in model.nodes:
        obj = scene.objects[node['name']]
        if obj.type == 'MESH':
            _, rgb, _ = model.geometry(node)
            set_vertex_paint(obj.data, rgb)
        sequence(obj, model)
        obj.select_set(False)
    parent = scene.objects[model.names[0]]
    parent.empty_display_size = .07
    bpy.context.view_layer.objects.active = parent
    parent.select_set(True)

    guide = bpy.data.texts.new('Đọc trước · ' + model.label)
    guide.use_fake_user = True
    guide.write(f'{model.label} · Meme Duel · {model.fps} fps\n\n')
    for i, clip in enumerate(model.clips):
        start = i * model.frames + 1
        contact = clip['extras'].get('contactFrame')
        note = f' · chạm đòn ở khung {start + contact}' if contact is not None else ''
        guide.write(f'{CLIPS[i]} · {start}–{start + model.frames - 1}{note}\n')
    guide.write('\nNhấn Space để phát cả ba đoạn. Chọn từng bộ phận trong khung nhìn hoặc Outliner.\n'
                'Nhấn Tab để sửa lưới. Dùng Vertex Paint để sửa màu trên thuộc tính Color.\n'
                'Muốn sửa cử động, chọn bộ phận, mở Nonlinear Animation, chọn đoạn rồi nhấn Tab.\n'
                'Các chuyển động đã được lấy mẫu từ game. Tệp này có thể chỉnh riêng trong Blender.\n')
    set_view(scene)
    status = bpy.ops.wm.save_as_mainfile(filepath=str(destination), check_existing=False,
                                         compress=True, relative_remap=False)
    if status != {'FINISHED'}:
        raise RuntimeError(str(destination))


def transform(p, q, s):
    # glTF (X, Y, Z) to Blender (X, -Z, Y), preserving right-handed rotations.
    return Matrix.LocRotScale(Vector((p[0], -p[2], p[1])),
                              Quaternion((q[3], q[0], -q[2], q[1])).normalized(),
                              Vector((s[0], s[2], s[1])))


def verify(model, path):
    bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=True, use_scripts=False)
    scene = bpy.context.scene
    assert (scene.frame_start, scene.frame_end, scene.frame_current) == (1, model.frames * len(CLIPS), 1)
    assert scene.render.fps / scene.render.fps_base == model.fps
    assert dict(model.markers()) == {m.name: m.frame for m in scene.timeline_markers}
    assert scene['SHA-256'] == model.digest and not bpy.data.libraries
    assert not any(i.source == 'FILE' and not i.packed_file for i in bpy.data.images)
    assert set(scene.objects.keys()) == set(model.names)
    assert len(bpy.data.actions) == len(CLIPS)
    assert all(a.spaces.active.shading.color_type == 'VERTEX'
               for a in bpy.context.screen.areas if a.type == 'VIEW_3D')
    objects = [scene.objects[name] for name in model.names]
    vertices = triangles = 0
    for node, obj in zip(model.nodes[1:], objects[1:]):
        assert obj.parent == objects[0]
        pos, rgb, faces = model.geometry(node)
        mesh = obj.data
        actual = np.empty_like(pos)
        mesh.vertices.foreach_get('co', actual.ravel())
        assert np.array_equal(actual, pos[:, [0, 2, 1]] * (1, -1, 1))
        loops = np.empty(len(mesh.loops), dtype=np.int32)
        mesh.loops.foreach_get('vertex_index', loops)
        assert np.array_equal(loops, faces.ravel())
        paint = mesh.color_attributes.active_color
        assert paint.domain == 'POINT' and paint.data_type == 'FLOAT_COLOR'
        rgba = np.empty((len(pos), 4), dtype=np.float32)
        paint.data.foreach_get('color', rgba.ravel())
        assert np.array_equal(rgba[:, :3], rgb) and np.all(rgba[:, 3] == 1.)
        mat = mesh.materials[0]
        assert any(n.type == 'ATTRIBUTE' and n.attribute_name == paint.name and n.outputs['Color'].is_linked
                   for n in mat.node_tree.nodes)
        vertices += len(pos)
        triangles += len(faces)

    # Check every animated or hidden joint after saving and reopening. Evaluate
    # directly from source samples so a one-frame shift at either cut is visible.
    error = 0.
    for i, clip in enumerate(model.clips):
        tracks = [{key: [node[key]] * model.frames for key in ('translation', 'rotation', 'scale')}
                  for node in model.nodes]
        for channel in clip['channels']:
            target = channel['target']
            sampler = clip['samplers'][channel['sampler']]
            tracks[target['node']][target['path']] = model.values(sampler['output'])
        for f in range(model.frames):
            scene.frame_set(1 + i * model.frames + f)
            for j, (obj, track) in enumerate(zip(objects, tracks)):
                local = transform(track['translation'][f], track['rotation'][f], track['scale'][f])
                if j == 0:
                    root = local
                expected = root @ local if j else root
                error = max(error, float(np.abs(np.array(obj.matrix_world) - np.array(expected)).max()))
    assert error < .00002, (model.path, error)
    return dict(model=model.path.stem, fps=model.fps, markers=dict(model.markers()), frames=scene.frame_end,
                parts=len(objects) - 1, vertices=vertices, triangles=triangles, exactVertexColors=True,
                maxWorldMatrixError=error, glbSHA256=model.digest, blendSHA256=hashlib.sha256(path.read_bytes()).hexdigest())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--input', type=Path, default=SOURCE)
    parser.add_argument('--out', type=Path, required=True)
    parser.add_argument('--model', choices=MODELS)
    parser.add_argument('--verify-only', action='store_true')
    parser.add_argument('--report', type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    names = [args.model] if args.model else MODELS
    jobs = [(args.input.resolve() / (n + '.glb'), args.out.resolve() / (n + '.blend')) for n in names]
    for source, dest in jobs:
        if not source.is_file():
            raise FileNotFoundError(source)
        if dest.exists() and not args.verify_only:
            raise FileExistsError(f'Choose an empty destination. Preserving {dest}')
    args.out.mkdir(parents=True, exist_ok=True)
    report = dict(blender=bpy.app.version_string, models=[])
    for source, dest in jobs:
        model = Model(source)
        if not args.verify_only:
            build(model, dest)
        row = verify(model, dest)
        report['models'].append(row)
        print('Verified', dest.name, row['frames'], 'frames, max matrix error', row['maxWorldMatrixError'], flush=True)
    if args.report:
        with args.report.open('x', encoding='utf-8') as handle:
            json.dump(report, handle, indent=2, ensure_ascii=False)


if __name__ == '__main__':
    main()
