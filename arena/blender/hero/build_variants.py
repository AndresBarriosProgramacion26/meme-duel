"""Rebuild one of the optional mascot FBX files.

blender -b --factory-startup --python-exit-code 2 --python build_variants.py -- path/to/BitNova.fbx [out.blend]
Use the Unity asset's base name so the right design is selected.
"""
from pathlib import Path
import sys

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from forge import Part, finish_scene


def generate(path, blend=None):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.stem == 'BitNova':
        from bit_nova import build
    elif path.stem == 'YuzuZen':
        from yuzu_zen import build
    elif path.stem == 'QuacNitro':
        from quac_nitro import build
    else:
        raise ValueError(f'Unknown mascot {path.stem}')
    build(Part(path.stem))
    path.parent.mkdir(parents=True, exist_ok=True)
    finish_scene(path, blend)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:]
    generate(Path(args[0]), Path(args[1]) if len(args)>1 else None)
