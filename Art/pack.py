"""Windwick mesh interchange. Run the model scripts in background Blender."""
import bpy
import os
import struct
import mathutils

_models = {}

def begin():
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)

def mat(name, color):
    material = bpy.data.materials.new(name)
    c = bytes.fromhex(color.lstrip('#'))
    def linear(v):
        v /= 255
        return v / 12.92 if v <= .04045 else ((v+.055)/1.055)**2.4
    material.diffuse_color = tuple(linear(v) for v in c[:3]) + (1.0,)
    return material

def _rgb(v):
    v = 12.92*v if v <= .0031308 else 1.055*max(0,v)**(1/2.4)-.055
    return round(min(1,max(0,v))*255)

def capture(name):
    graph = bpy.context.evaluated_depsgraph_get()
    records, indices, unique = bytearray(), bytearray(), {}
    for raw in bpy.context.scene.objects:
        if raw.type not in ('MESH','CURVE','FONT','SURFACE') or raw.hide_render or raw.hide_get():
            continue
        obj = raw.evaluated_get(graph)
        mesh = obj.to_mesh()
        mesh.calc_loop_triangles()
        m = obj.matrix_world.copy()
        n = m.to_3x3().inverted_safe().transposed()
        reverse = m.to_3x3().determinant() >= 0
        colors = [tuple(_rgb(c) for c in mat.diffuse_color[:3]) if mat else (255,255,255) for mat in mesh.materials]
        normals = mesh.corner_normals
        for tri in mesh.loop_triangles:
            col = colors[tri.material_index] if colors else (255,255,255)
            for corner in (reversed(tri.loops) if reverse else tri.loops):
                p = m @ mesh.vertices[mesh.loops[corner].vertex_index].co
                a = (n @ normals[corner].vector).normalized()
                record = struct.pack('<3f3b3B', p.x,p.z,p.y,*(round(t*127) for t in (a.x,a.z,a.y)), *col)
                index = unique.get(record)
                if index is None:
                    index = len(unique)
                    unique[record] = index
                    records.extend(record)
                indices.extend(struct.pack('<I',index))
        obj.to_mesh_clear()
    assert len(indices), name
    print(name,len(unique),'vertices,',len(indices)//12,'triangles')
    _models[name]=struct.pack('<B',len(name))+name.encode('ascii')+struct.pack('<II',len(unique),len(indices)//4)+records+indices

def save(group):
    folder = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..','Game','Assets','Resources','Models')
    os.makedirs(folder,exist_ok=True)
    with open(os.path.join(folder,group+'.bytes'),'wb') as file:
        file.write(b'WND1'+struct.pack('<I',len(_models)))
        for data in _models.values():
            file.write(data)
