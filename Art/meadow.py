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

# Six-point variegated foliage. Every rooted clump fans outward and turns
# towards the tip. A short middle tier keeps soil from showing between roots.
for variant in range(4):
    pack.begin()
    v=[]; f=[]; c=[]
    for j in range(18 if variant!=3 else 8):
        group=j//3
        if j%3==0:
            x,y=rng.uniform(-.177,.177),rng.uniform(-.177,.177)
            phase=rng.uniform(0,tau)
        a=phase+j*2.4+rng.uniform(-.4,.4)
        dx,dy=cos(a),sin(a)
        h=rng.uniform(.32,.685) * (1 if j%3 else .78)
        w=rng.uniform(.015,.032) * (1.43 if variant==3 else 1)
        lean=rng.uniform(.065,.22)
        angle=a+pi/2
        k=len(v)
        for t,wf,curve in [(0,1,0),(.48,.83,.17),(.83,.48,.55)]:
            b=angle+t*.83
            for side in [-1,1]:
                v.append((x+dx*(.032+lean*curve)+side*w*wf*cos(b),
                          y+dy*(.032+lean*curve)+side*w*wf*sin(b),h*t-.008))
        v.append((x+dx*(lean+.032),y+dy*(lean+.032),h))
        f.extend([(k,k+1,k+3,k+2),(k+2,k+3,k+5,k+4),(k+4,k+5,k+6)])
        c.extend([rng.choice(['#ffffff','#dfe4dc','#edf3ef','#c5d2c1'])]*3)
    mesh('grass',v,f,c)
    pack.capture('grass'+str(variant))

# A low windrow of severed blades. Dark blades form a bed underneath the
# curled, straw-tipped stems that catch the light at pickup height.
pack.begin()
v=[]; f=[]; c=[]
for j in range(9):
    a=rng.uniform(-.83,.83)
    x,y=rng.uniform(-.05,.05),rng.uniform(-.085,.085)
    length=rng.uniform(.112,.173)
    height=rng.uniform(.10,.158)+j*.007
    dx,dy=cos(a),sin(a)
    k=len(v)
    for t,z,width in [(-1,.048,.008),(-.19,height,.025),(.61,height*.76,.014)]:
        for side in (-1,1):
            v.append((x+t*length*dx-dy*width*side,y+t*length*dy+dx*width*side,
                      z+side*.011))
    v.append((x+length*dx,y+length*dy,.072+height*.37))
    f.extend([(k,k+1,k+3,k+2),(k+2,k+3,k+5,k+4),(k+4,k+5,k+6)])
    c.extend([rng.choice(['#6e9a29','#629526','#a4bc33']),
              rng.choice(['#d0dd42','#ffe65b','#b9da43','#e4df4b']), '#fff498'])
mesh('piles',v,f,c)
pack.capture('piles')
# Paired leaf fragments catch light on opposite planes as each tuft tumbles.
pack.begin()
mesh('chaff',[(0,-.081,0),(-.017,0,.026),(.017,0,.013),(.004,.082,0),
              (-.039,-.031,.01),(.011,.016,.047),(.02,.029,.01),(.048,.051,.057)],
     [(0,1,2),(1,3,2),(4,5,6),(5,7,6)],['#9acc40','#f7ed72','#8ac949','#e5ed6c'])
pack.capture('chaff')
rng=random.Random(702)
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
obj.scale=(1.15,.769,.113)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
m=obj.modifiers.new('edges','BEVEL');m.width=.023;m.segments=2
obj.data.materials.append(pack.mat('limestone','#9f9684'))
pack.capture('paver')

pack.begin()
for j in range(3):
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=[.115,.081,.05][j],depth=[.037,.05,.063][j],location=(0,0,0),rotation=(pi/2,0,0))
    bpy.context.object.data.materials.append(pack.mat('part'+str(j),['#a3642b','#ffe47a','#65ecdd'][j]))
bpy.ops.mesh.primitive_torus_add(major_radius=.13,minor_radius=.014,major_segments=16,minor_segments=6,rotation=(pi/2,0,0))
bpy.context.object.data.materials.append(pack.mat('trim','#ffc540'))
pack.capture('contact')
pack.save('meadow')
