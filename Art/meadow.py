"""Field kit for Windwick. blender -b -t 4 -P Art/meadow.py"""
import os, sys, random, math
import bpy
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import pack
from math import sin,cos,pi,tau
rng=random.Random(112)
def mesh(name, verts, faces, colors):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    obj=bpy.data.objects.new(name,data)
    bpy.context.collection.objects.link(obj)
    palette=list(dict.fromkeys(colors))
    for col in palette:
        data.materials.append(pack.mat(name+col,col))
    for poly,col in zip(data.polygons,colors):
        poly.material_index=palette.index(col)
    data.update()

# Wind and harvesting use vertex elevation relative to the root plane.
for variant in range(4):
    pack.begin()
    v=[]; f=[]; c=[]
    for j in range(15 if variant!=3 else 6):
        a=rng.uniform(0,tau)
        x,y=rng.uniform(-.205,.205),rng.uniform(-.205,.205)
        dx,dy=cos(a),sin(a)
        h=rng.uniform(.48,.93)
        w=rng.uniform(.026,.051)
        lean=rng.uniform(-.22,.23)
        k=len(v)
        v.extend([(x-dx*w,y-dy*w,-.01),(x+dx*w,y+dy*w,-.01),
          (x-dx*w*.58-dy*lean*.33,y-dy*w*.58+dx*lean*.33,h*.60),
          (x+dx*w*.58-dy*lean*.33,y+dy*w*.58+dx*lean*.33,h*.60),
          (x-dy*lean,y+dx*lean,h)])
        f.extend([(k,k+1,k+3,k+2),(k+2,k+3,k+4)])
        c.extend([rng.choice(['#ffffff','#dfe4dc','#edf3ef','#c5d2c1'])]*2)
    mesh('grass',v,f,c)
    pack.capture('grass'+str(variant))

pack.begin()
v=[]; f=[]; c=[]
for j in range(10):
    a=rng.uniform(0,tau)
    x,y=rng.uniform(-.12,.12),rng.uniform(-.12,.12)
    z=.09+.01*j
    dx,dy=cos(a),sin(a)
    k=len(v)
    v.extend([(x-dx*.13,y-dy*.13,z-.04),(x-dy*.055,y+dx*.055,z+.02),
              (x+dx*.13,y+dy*.13,z-.04),(x+dy*.05,y-dx*.05,z)])
    f.append((k,k+1,k+2,k+3))
    c.append(rng.choice(['#d0e653','#f0f984','#ffdc5d','#94bb34']))
mesh('piles',v,f,c)
pack.capture('piles')
pack.begin()
mesh('chaff',[(-.03,0,0),(.03,0,0),(.032,0,.09),(-.024,0,.09),(0,.06,.2)],[(0,1,2,3),(3,2,4)],['#c6ed46','#fff677'])
pack.capture('chaff')

pack.begin()
# Unity stretches each ray to its shoreline. Radius 0..1 is normalized meadow,
# while every radius past 1 encodes metres from the lip. Never jitter angles.
v=[(0,0,0)];f=[];c=[]
n=128
# radius, elevation, horizontal variation, height variation, painted facets
shore=[
    (.825,  0,     .054, 0,    ['#84b848']),
    (.944,  0,     .032, 0,    ['#84b848','#85b948','#83b747']),
    (1.,    0,     0,    0,    ['#89bb49','#86ba48','#89bc4b']),
    (1.12, -.058,  .039, .021, ['#82b344','#80ad42','#8bb646']),
    (1.23, -.168,  .061, .047, ['#709539','#7aa13e','#73913f']),
    (1.34, -.282,  .071, .044, ['#bc965e','#b78a57','#c89e61']),
    (1.56, -.394,  .118, .043, ['#e0b677','#dfb072','#edbf80']),
    (1.84, -.458,  .151, .035, ['#f1ce8d','#f9d696','#f7d393']),
    (2.40, -.543,  .220, .031, ['#f7dc9f','#ffe1a6','#fbdda4']),
    (2.87, -.618,  .230, .029, ['#ffe9b8','#ffe4ac','#ffeab6']),
    (3.17, -.699,  .195, .014, ['#efd297','#f3d49d','#efce96']),
    (3.32, -.744,  .200, .007, ['#ffebc3','#fff0cd','#fae6bc']),
    (3.45, -.769,  .200, .002, ['#fffde0','#e5ffef','#fff5d6']),
    (3.59, -.800,  .200, .002, ['#9ae6db','#aceede','#b3f2e4']),
    (4.10, -.937,  .237, .034, ['#72d2c5','#6bccbe','#7ddac3']),
    (4.82, -1.25,  .275, 0,    ['#52bab6','#57bcb1','#51b6b8']),
]
for r,(radius,z,spread,relief,colors) in enumerate(shore):
    for j in range(n):
        a=tau*j/n
        # Broad coves align across the sand bands. Smaller ripples at the
        # waterline create an irregular foam edge just above sea level (-.78).
        sweep=.48*sin(5*a+.7)+.31*cos(9*a)+.16*sin(18*a-.31*r)
        shelf=.47*cos(7*a)+.27*sin(12*a+.28*r)+.22*cos(21*a)
        factor=radius+spread*(sweep+.13*sin(37*a+r))
        v.append((factor*cos(a),factor*sin(a),z+relief*shelf))
        p=1+r*n+j;q=1+r*n+(j+1)%n
        f.append((0,p,q) if r==0 else (p-n,p,q,q-n))
        shade=.5+.23*cos(8*a+.73*r)+.16*sin(17*a-.31*r)+.10*sin(45*a)
        c.append(colors[int(shade*len(colors))])
mesh('island',v,f,c)
pack.capture('ground')

pack.begin()
mesh('water',[(-1,-1,0),(1,-1,0),(1,1,0),(-1,1,0)],[(0,1,2,3)],['#ffffff'])
pack.capture('water')
pack.begin()
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1)
pack.capture('orb')

pack.begin()
bpy.ops.mesh.primitive_cube_add(size=1)
obj=bpy.context.object
obj.scale=(1.25,.84,.12)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
m=obj.modifiers.new('edges','BEVEL');m.width=.052;m.segments=2
obj.data.materials.append(pack.mat('limestone','#efd9aa'))
pack.capture('paver')

pack.begin()
for j in range(3):
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=[.115,.081,.05][j],depth=[.037,.05,.063][j],location=(0,0,0),rotation=(pi/2,0,0))
    bpy.context.object.data.materials.append(pack.mat('part'+str(j),['#a3642b','#ffe47a','#65ecdd'][j]))
bpy.ops.mesh.primitive_torus_add(major_radius=.13,minor_radius=.014,major_segments=16,minor_segments=6,rotation=(pi/2,0,0))
bpy.context.object.data.materials.append(pack.mat('trim','#ffc540'))
pack.capture('contact')
pack.save('meadow')
