"""Render the layered sign lettering with Blender Workbench."""
import bpy,os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0,here)
import pack
pack.begin()
target=os.path.join(here,'..','Game','Assets','Resources','Type')
font=bpy.data.fonts.load(os.path.join(target,'Heavy.ttf'))
def label(color,offset,y,depth):
    bpy.ops.object.text_add(location=(0,y,depth))
    o=bpy.context.object
    d=o.data;d.font=font;d.body='Windwick';d.align_x='CENTER';d.align_y='CENTER'
    d.size=2.5;d.space_character=.927;d.shear=.085;d.resolution_u=12;d.offset=offset
    d.materials.append(pack.mat(str(depth),color))
    bpy.ops.object.convert(target='MESH')
    for p in o.data.vertices:
        p.co.y+=.076*p.co.x-.014*p.co.x*p.co.x
    return o
label('#113544',.090,-.13,0)
label('#145157',.084,-.07,.02)
label('#163f48',.078,0,.04)
label('#fab959',.008,-.055,.06)
top=label('#fff8d9',.008,0,.08)
bpy.ops.object.camera_add(location=(0,-.18,10))
camera=bpy.context.object
camera.data.type='ORTHO';camera.data.ortho_scale=top.dimensions.x+.58
s=bpy.context.scene
s.camera=camera
s.render.engine='BLENDER_WORKBENCH'
s.display.shading.light='FLAT';s.display.shading.color_type='MATERIAL'
s.display.shading.show_specular_highlight=False
s.display.shading.show_object_outline=False
s.view_settings.view_transform='Standard'
s.render.film_transparent=True
s.render.resolution_x=1800;s.render.resolution_y=540;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGBA'
s.render.filepath=os.path.join(target,'Wordmark.png')
bpy.ops.render.render(write_still=True)
