"""Transparent Windwick interface art. Run from the root with
blender -b --factory-startup --python-exit-code 1 -P Art/icons.py
Optionally append -- followed by a space-separated list of icon names.
"""
import math
import os
import sys
from pathlib import Path

import bpy
from mathutils import Vector, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack
import equipment as kit
import island
import specials

OUT = Path(__file__).resolve().parent.parent / 'Game' / 'Assets' / 'Resources' / 'Icons'
V = Vector
X, Y, Z = kit.X, kit.Y, kit.Z
PI = math.pi


def bag():
    # Waxed teal canvas, a rolled lid, and two leather keepers.
    b, hose = kit.box, kit.hose
    brown, caramel, barley = '#723621', '#be5522', '#ffbc4a'
    b((0,0,7), (316,170,264), kit.OCEAN, 50, seg=6)
    b((0,0,-83), (322,172,96), brown, 34, seg=5)
    b((0,-22,8), (308,163,219), kit.TEAL, 39, seg=5)
    for s in (-1,1):
        b((s*153,0,-35),(61,133,141), kit.OCEAN, 26, seg=5)
        b((s*159,0,10),(62,145,45), barley, 16, seg=4)
        b((s*161,0,26),(58,127,12), kit.IVORY, 5)
        kit.drum((s*156,0,81), X, 28, 27, brown, 6)
        kit.drum((s*165,0,81), X, 21, 16, kit.SUN, 4)
        kit.bolt((s*176,0,81), X*s, 11)
    hose([(-85,25,100),(-85,25,201),(85,25,201),(85,25,100)],20,brown,16,42)
    kit.drum((0,25,202),X,23,104,caramel,6)
    b((0,-10,102),(331,206,90),kit.IVORY,40,seg=6)
    b((0,-91,59),(316,76,126),kit.IVORY,26,seg=5)
    b((0,-93,69),(320,80,121),kit.MINT,27,seg=5)
    b((0,-11,116),(335,203,78),kit.TEAL,36,seg=6)
    b((0,-44,-45),(255,136,124),kit.OCEAN,29,seg=5)
    for s in (-1,1):
        x = s*97
        b((x,-8,149),(46,155,21),brown,9)
        b((x,-109,48),(45,55,186),brown,21,seg=4)
        b((x,-131,33),(38,18,125),caramel,8,seg=4)
        b((x,-139,16),(63,21,58),kit.SUN,8,seg=3)
        b((x,-149,15),(42,8,34),brown,3)
        b((x,-152,9),(10,10,29),kit.LEMON,3)
        kit.drum((x,-139,70),Y,8,9,barley,2)
    # Embroidered sprout patch.
    kit.drum((0,-131,66),Y,47,13,kit.GOLD,5,32)
    kit.drum((0,-138,66),Y,41,8,kit.IVORY,3,32)
    for s in (-1,1):
        contour = [(0,48),(1,68),(10,80),(30,85),(27,65),(19,55)]
        pts = [(s*x,-145,z) for x,z in contour]
        kit.shape('Leaf',pts,[tuple(range(len(pts)))[::-s]],kit.OCEAN)


def mark():
    # Rolled orange edge, recessed sunburst, raised four-point star.
    rim, shade, amber, gold, light = '#da6410','#ab440a','#ff9211','#ffca22','#fff69c'
    kit.lathe(V(), -Y, [(-32,135),(-29,148),(-20,155),(13,155),(22,151),(28,141),
                        (28,123),(20,115),(12,113),(13,107),(16,98)],
              [shade,rim,amber,rim,gold,light,amber,shade,rim,amber], 64)
    kit.drum((0,-15,0),Y,100,6,gold,2,48)
    # Vertical lobes slightly longer than horizontal ones.
    rings = []
    for depth, scale in ((16,1.08),(23,1.08),(34,.98),(40,.83)):
        ring = []
        for j in range(8):
            a = j*PI/4
            radius = 40 if j%2 else (94 if j%4==0 else 106)
            ring.append(V((math.cos(a)*radius*scale, -depth, math.sin(a)*radius*scale)))
        rings.append(ring)
    kit.shell(rings,[shade,rim,light])
    for i in range(8):
        kit.shape('Star facet',[rings[-1][i],rings[-1][(i+1)%8],V((0,-56,0))],
                  [(0,1,2)], [gold,light,light,'#fffedd',gold,amber,amber,gold][i])


def enamel():
    # Cycles uses surface shaders. The models for Unity store the same paint
    # colours directly on the diffuse material, in scene-linear RGB.
    for m in bpy.data.materials:
        if m.users:
            if m.node_tree is None:
                m.use_nodes = True
            shader = m.node_tree.nodes.get('Principled BSDF')
            shader.inputs['Base Color'].default_value = m.diffuse_color
            if m.name in ('Kit ' + kit.GLOW, 'Kit ' + kit.SKY, island.light, island.sun):
                shader.inputs['Emission Color'].default_value = m.diffuse_color
                shader.inputs['Emission Strength'].default_value = .52
            shader.inputs['Roughness'].default_value = .53
            shader.inputs['Specular IOR Level'].default_value = .22


def frame(scene, direction, roll, fill):
    rot = V(direction).to_track_quat('Z','Y').to_matrix() @ Matrix.Rotation(math.radians(roll),3,'Z')
    inv = rot.transposed()
    pts = [inv @ (obj.matrix_world @ v.co) for obj in scene.objects if obj.type == 'MESH'
           for v in obj.data.vertices]
    corners = [V(f(p[i] for p in pts) for i in range(3)) for f in (min,max)]
    span = max(corners[1] - corners[0])/fill
    center = rot @ ((corners[0]+corners[1])*.5)
    bpy.ops.object.camera_add(location=center+rot@Z*(span*4), rotation=rot.to_euler())
    scene.camera = bpy.context.object
    scene.camera.data.type = 'ORTHO'
    scene.camera.data.ortho_scale = span
    # Studio key above the upper-left corner, cool fill, and a honey rim light.
    for pos,tint,energy,size in [((-1.1,1.5,1.55), (1,.92,.8), 114,1.26),
                                 ((1.5,.2,1.5), (.62,.85,1), 34,1.5),
                                 ((.8,1.4,-1.1), (1,.78,.46), 104,.95)]:
        offset = rot@V(pos)*span
        bpy.ops.object.light_add(type='AREA',location=center + offset,
                                 rotation=offset.to_track_quat('Z','Y').to_euler())
        data = bpy.context.object.data
        data.shape = 'DISK'
        data.size = span*size
        data.energy = span*span*energy*.34
        data.color = tint


def render(name, build, direction, roll=0, fill=.935):
    pack.begin()
    build()
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.image_settings.color_depth = '8'
    scene.render.resolution_x = scene.render.resolution_y = 512 if name=='bee' else 256
    scene.render.resolution_percentage = 100
    scene.cycles.samples = 48
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = 'Standard'
    if scene.world.node_tree is None:
        scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs['Color'].default_value = (.37,.44,.53,1)
    enamel()
    frame(scene, direction, roll, fill)
    scene.render.filepath = str(OUT / (name+'.png'))
    bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    requested = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    icons = [
        ('cart',specials.cart,(-.68,1,.52),-5),
        ('post',specials.post,(.6,-1,.36),-5),
        ('bee',kit.bee,(-.54,-1,.24),-6,.956),
        ('head',kit.reel,(.78,-1,.53),-9),
        ('fan',kit.turbine,(-.63,1,.51),6),
        ('bag',bag,(.42,-1,.32),-5),
        ('press',lambda: island.make_mesh('press',island.press),(.57,-1,.40)),
        ('relay',lambda: island.make_mesh('relay',island.relay),(-.16,-1,.16)),
        ('mark',mark,(.31,-1,.23),-5,.94)
    ]
    for args in icons:
        if not requested or args[0] in requested:
            render(*args)
