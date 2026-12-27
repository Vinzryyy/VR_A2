"""Turns the shapes in sculpts.py into meshes with box-projected UVs and exports one FBX per model.

    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-exit-code 1 -P Blender/build_models.py -- [Name ...]
"""
import os
import sys

import bmesh
import bpy
import numpy as np
import openvdb

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import sculpts

OUT = os.path.join(HERE, '..', 'Game', 'Assets', 'Pharaoh', 'Art', 'Models')
COLORS = dict(basalt='#2a2a30', gold='#e0a93a', rose='#a3122a', leaf='#2f5a2c', glass='#cfe8f0', ebony='#2a1a14', stone='#b98d5c', bronze='#8a5a2c',
              clay='#a5603a', wood='#6b4426', bone='#dccda8', cloth='#a58d66', crystal='#9fdcf0')
TILE = dict(stone=2.0, basalt=2.0)  # metres covered by one repeat of the texture, others 1


def polygonize(p):
    h = p.voxel
    axes = [np.arange(a - h, b + 2 * h, h, dtype=np.float32) for a, b in zip(p.low, p.high)]
    parts = []
    for start in range(0, len(axes[0]), 48):  # slabs keep the memory use small
        grid = np.stack(np.meshgrid(axes[0][start:start + 48], axes[1], axes[2], indexing='ij'), -1)
        parts.append(np.asarray(p.field(grid), np.float32))
    field = np.concatenate(parts)
    for axis in range(3):
        edge = [slice(None)] * 3
        for end in (0, -1):
            edge[axis] = end
            field[tuple(edge)] = np.maximum(field[tuple(edge)], h)
    volume = openvdb.FloatGrid(h * 3)
    volume.copyFromArray(np.clip(field, -h * 3, h * 3))
    points, quads = volume.convertToQuads()
    return points * h + np.array([a[0] for a in axes]), quads


def material(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*[(int(COLORS[name][i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5)], 1)
    return m


def make(name, p):
    points, quads = polygonize(p)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(np.stack([points[:, 0], points[:, 2], points[:, 1]], 1).tolist(), [], quads.tolist())
    mesh.materials.append(material(p.material))
    ob = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(ob)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    ob.modifiers.new('Smooth', 'SMOOTH').iterations = 1
    if len(quads) * 2 > p.triangles:
        ob.modifiers.new('Decimate', 'DECIMATE').ratio = p.triangles / (len(quads) * 2)
    result = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    ob.modifiers.clear()
    ob.data = result
    project(result, TILE.get(p.material, 1.0))
    return ob


def project(mesh, tile):
    """Box projection. Neighbouring faces share an axis by a smoothed normal, which keeps seams few."""
    layer = mesh.uv_layers.new(name='UVMap').data
    for poly in mesh.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        for loop in poly.loop_indices:
            co = mesh.vertices[mesh.loops[loop].vertex_index].co
            u, w = ((co.y, co.z), (co.x, co.z), (co.x, co.y))[axis]
            layer[loop].uv = (u / tile, w / tile)


def build(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objects = [make(name, p) for p in sculpts.MODELS[name]]
    if len(objects) > 1:
        with bpy.context.temp_override(object=objects[0], active_object=objects[0], selected_objects=objects, selected_editable_objects=objects):
            bpy.ops.object.join()
    model = objects[0]
    model.name = model.data.name = name
    model.data.shade_smooth_by_angle(angle=.75) if hasattr(model.data, 'shade_smooth_by_angle') else model.data.shade_smooth()
    print(f'{name}: {sum(len(p.vertices) - 2 for p in model.data.polygons)} triangles, {tuple(round(v, 2) for v in model.dimensions)} m', flush=True)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Models', name + '.blend'), compress=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), object_types={'MESH'}, bake_anim=False, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='OFF')

    hide_home(os.path.join(OUT, name + '.fbx'))


def hide_home(path):
    """The exporter writes the full path of this folder. Same length, so the file stays valid."""
    user = os.path.basename(os.path.expanduser('~')).encode()
    with open(path, 'rb') as f:
        data = f.read()
    with open(path, 'wb') as f:
        f.write(data.replace(user, b'x' * len(user)))


if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    os.makedirs(os.path.join(HERE, 'Models'), exist_ok=True)
    for one in names or sculpts.MODELS:
        build(one)
