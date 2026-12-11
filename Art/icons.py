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
import decks
import mower

OUT = Path(__file__).resolve().parent.parent / 'Game' / 'Assets' / 'Resources' / 'Icons'
V = Vector
X, Y, Z = kit.X, kit.Y, kit.Z
PI = math.pi


def deck_icon(kind):
    decks.pickup(kind)
    def install(builder,offset):
        old=set(bpy.context.scene.objects)
        builder()
        for obj in set(bpy.context.scene.objects)-old:
            obj.location+=Vector(offset)
    install(lambda:decks.pickup_motion(kind),(0,.4,-.015))
    install(decks.roller,(0,.109,-.111))
    for side in (-1,1):
        install(decks.wheel,(side*.564,.174,-.054))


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
        ('head',lambda:deck_icon('Reel'),(-.60,1,.59),-9),
        ('fan',lambda:deck_icon('Vac'),(.64,1,.49),6),
        ('bag',mower.catcher,(.7,-1,.54),-5),
        ('press',lambda: island.make_mesh('press',island.press),(.57,-1,.40)),
        ('relay',lambda: island.make_mesh('relay',island.relay),(-.16,-1,.16)),
        ('mark',mark,(.31,-1,.23),-5,.94)
    ]
    for args in icons:
        if not requested or args[0] in requested:
            render(*args)
