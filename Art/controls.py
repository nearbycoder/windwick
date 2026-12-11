"""Upper section of Windwick's walk-behind mower, in millimetres.

    blender -b --factory-startup --python-exit-code 1 -P Art/controls.py

The origin is directly under the operator. +Y points to the mower's deck.
A separate needle sits over the catcher dial so the game can drive it.
"""
import os
import sys
from math import sin, cos, tau, pi, radians

import bpy
from mathutils import Vector as V, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import pack
from equipment import (
    X, Y, Z, shape, shell, box, lathe, hose, bolt, drum, ring, DARK, INK,
    OCEAN, TEAL, MINT, GOLD, SUN, BRASS, COPPER, IVORY, IRON, STEEL, CORAL, RED,
)
from glove import soft, sweep, stitches, blend_palm, CUFF, EDGE, ECRU, CANVAS, FOLD, LIGHT

RUBBER, RIB, MATTE = '#1B252C', '#374349', '#465658'
GRAIN, HONEY, PALM = '#DF9A47', '#F4AD56', '#B76B32'
WELT, BINDING = '#814131', '#A45129'
CREAM = '#FFF2C5'
GRIP = V((300,375,1074))
PIVOT = V((304,512,1110))
GAUGE = Matrix.Rotation(radians(-25),3,'Z') @ Matrix.Rotation(radians(-35),3,'X')
RIGHT, UP, FRONT = GAUGE @ X, GAUGE @ Z, GAUGE @ (-Y)


def shaft():
    # The low relief in the crossbar keeps the deck and chute in view.
    center=[(229,375,1074),(194,375,1074),(162,319,977),
            (-162,319,977),(-194,375,1074),(-229,375,1074)]
    hose(center,14,DARK,16,22)
    drum((0,319,977),X,16,194,RUBBER,2,18)
    for s in (-1,1):
        # Ferrules sleeve the base section's 28 mm steel rails.
        mount=V((s*310,600,930))
        d=V((0,-1,1)).normalized()
        lathe(mount,d,[(-34,14.8),(-31,17),(-27,18),(-7,18),(-5,16),
                       (3,16),(5,18),(26,18),(30,15)],
              [IRON,STEEL,DARK,IRON,STEEL,IRON,DARK,IRON],16)
        for t in (-20,17):
            ring(mount+t*d,d,18.6,4,1.9,BRASS,16)
            bolt(mount+t*d+16*X*s,s*X,5,STEEL)
        bends=[mount,(s*310,526,1004),(s*321,502,1028),
               (s*385,485,1064),(s*431,451,1074),(s*431,375,1074),
               (s*369,375,1074)]
        hose(bends,14,DARK,14,32)
        # Textured nitrile cushion with rolled lips, rubber ribs and end stops.
        axis=X*s
        q=V((300*s,375,1074))
        lathe(q,axis,[(-112,14.1),(-109,18),(-103,20),(-95,22),
                      (-89,21),(-82,19.7),(-58,19.4),(51,19.4),
                      (76,19),(85,21),(91,22.5),(97,20),(101,14)],
              [IRON,TEAL,OCEAN,TEAL,DARK,RUBBER,RUBBER,RUBBER,DARK,TEAL,OCEAN,TEAL],20)
        for k in (-82,-76,-70,-64,61,67,73,79):
            ring(q+k*axis,axis,20.6,2.64,1.8,RIB,16)
        for k in (-99,93):
            ring(q+k*axis,axis,22.7,3,3.3,BRASS,18)
        for angle in [i*pi/5 for i in range(10)]:
            spoke=Y*cos(angle)+Z*sin(angle)
            for x in (-71,69):
                drum(q+x*axis+spoke*19.39,axis,1.391,22,MATTE,n=6)
        # Bowden cables tucked behind the frame, with captive spring clips.
        hose([(s*429,442,1061),(s*405,462,1029),(s*325,515,1001),
              (s*294,557,986),(s*292,604,937)],4.42,INK,8,28)
        if s>0:
            hose([PIVOT-FRONT*34,(273,545,1048),(281,579,961),
                  (292,611,929)],3.5,GOLD,7,24)
        for t in (62,85):
            ring(mount+t*d,d,16.4,5.9,3.2,INK,14)
        # Hinged safety bail at its held-in position. The hand squeezes both
        # rods, and the centre is low enough to see through the two shoulders.
        pivot=V((s*429,442,1073))
        drum(pivot,axis,22,39,RUBBER,3,16)
        drum(pivot+axis*19,axis,17,7,IRON,2,16)
        bolt(pivot+axis*23,axis,8,STEEL)
        hose([(s*432,441,1065),(s*426,428,1041),(s*401,405,1038),
              (s*355,394,1055),(s*202,394,1055),
              (s*153,349,989),(s*108,349,989)],6.4,RED,10,19)
        for t in (368,211):
            drum((s*t,394,1055),axis,7.31,22,CORAL,1.11,10)
    drum((0,349,989),X,6.49,228,RED,1.74,12)
    drum((0,349,989),X,7.62,131,CORAL,1.17,12)
    for s in (-1,1):
        drum((s*62,349,989),X,8.4,9.1,IVORY,1.22,12)


def dial():
    # The gauge housing and its bracket are fixed. Only the pointer moves.
    p=PIVOT
    n=FRONT
    hose([(310,534,987),(293,504,1022),p-n*33],14,IRON,12,18)
    drum(p-n*46,n,32,29,DARK,4,18)
    lathe(p,n,[(-43,39),(-39,51),(-31,58),(-23,62),(-9,62),
               (-7,63),(-2,63),(2,61),(3,57),(0,54),(-3,53)],
          [DARK,OCEAN,TEAL,TEAL,IRON,DARK,BRASS,STEEL,IRON,INK],40)
    drum(p-n*3,n,54,4,CREAM,n=40)
    ring(p-n*.32,n,51,1.36,1.211,COPPER,40)
    def ray(t):
        a=radians(-118+236*t)
        return UP*cos(a)+RIGHT*sin(a)
    for j in range(32):
        a,b=ray(j/32),ray((j+.937)/32)
        color=TEAL if j<21 else (GOLD if j<27 else RED)
        shape('Enamel scale',[p+a*36,p+a*47,p+b*47,p+b*36],
              [(3,2,1,0)],color)
    for j in range(17):
        a,b=ray((j-.083)/16),ray((j+.083)/16)
        h=24.8 if j%4==0 else 29.5
        shape('Graduation',[p+a*h,p+a*34,p+b*34,p+b*h],[(3,2,1,0)],DARK)
    # The clipping basket emblem and E/F markings stay readable at small sizes.
    def face(x,y,h=.732):
        return p+x*RIGHT+y*UP+h*n
    for side in (-1,1):
        u,v=33*side,-26
        for dy in ((5,0,-5) if side<0 else (5,0)):
            box(face(u,v+dy),(7.5,1.1,1.86),INK,rot=GAUGE)
        box(face(u-3.4,v),(1.8,1.2,11.84),INK,rot=GAUGE)
    shape('Basket',[face(-12,-24),face(-8,-38),face(8,-38),face(12,-24)],
          [(0,1,2,3)],OCEAN)
    for x in (-5,0,5):
        box(face(x,-31,1.61),(2,1.14,8),CREAM,rot=GAUGE)
    box(face(0,-23,1.39),(28,1.47,3.31),OCEAN,rot=GAUGE)
    for side in (-1,1):
        shape('Leaf',[face(0,-22),face(1*side,-16),face(11*side,-13),face(7*side,-19)],
              [(0,1,2,3) if side<0 else (3,2,1,0)],TEAL)
    for s in (-1,1):
        bolt(p+s*RIGHT*58-n*4,n,3.96,DARK)


def bagneedle():
    # Model-local +Z points at 12 o'clock. The face looks down -Y.
    shape('Pointer',[(-4,-3,-12),(4,-3,-12),(1.342,-3,40),
                     (-1.342,-3,40)],[(0,1,2,3)],RED)
    shape('Pointer tip',[(-2.181,-3.21,23),(2.181,-3.21,23),
                          (1.38,-3.21,41),(-1.38,-3.21,41)],[(0,1,2,3)],INK)
    drum((0,-4,0),-Y,7.64,3.71,DARK,1,16)
    drum((0,-6,0),-Y,4.449,2.57,BRASS,.74,12)


def pod():
    # Opposite-hand engine control. A detented slider, red stop button and
    # moulded green pilot light, all tilted towards the operator.
    m=Matrix.Rotation(radians(23),3,'Z') @ Matrix.Rotation(radians(-37),3,'X')
    front=m@(-Y)
    origin=V((-315,509,1081))
    def p(x,z,h=0):
        return origin+m@V((x,-h,z))
    hose([(-311,554,975),(-314,517,1012),p(0,0,-37)],14,IRON,12,12)
    box(p(0,0,-19),(137,69,93),DARK,18,m,3)
    box(p(0,0,-5),(141,42,94),TEAL,13,m,3)
    box(p(0,0,14),(133,13,84),OCEAN,6,m,2)
    box(p(0,0,18),(123,9,73),RUBBER,4,m,2)
    drum(p(-31,4,25),front,23,9,GOLD,2.4,20)
    drum(p(-31,4,32),front,17.743,10,INK,1.87,20)
    drum(p(-31,4,41),front,17.2,15,RED,3.72,20)
    drum(p(-31,4,49),front,14.15,3,CORAL,1.2,20)
    box(p(-31,4,51),(14.3,1.33,3.46),IVORY,.61,m)
    box(p(24,0,24),(53,7,13),INK,3,m)
    for i in range(5):
        box(p(7+i*8.43,-14,24),(2.75,2,5.3+1.36*i),IVORY,.54,m,1)
    box(p(31,0,29),(17,18,24),GOLD,4,m)
    for i in (-1,0,1):
        box(p(31,i*5.8,38),(12,2.78,2.31),SUN,.823,m,1)
    for i in range(4):
        box(p(9+i*10.4,21,24),(6.3,4.1,7.6),MINT if i<3 else MATTE,1.26,m,1)
    for s in (-1,1):
        bolt(p(52*s,-27,22),front,3.32,STEEL)
    hose([p(-19,-24,-33),p(-33,-86,-34),(-320,576,946),(-310,593,937)],5.4,INK,8,33)


def right_hand():
    """A curled glove in grip-local millimetres, mirrored for the other hand."""
    sweep('Palm',[(17,-103,-5,29,27),(11,-86,1,37,29),
                  (8,-72,3,42,31),(6,-56,8,47,30),(4,-39,13,51,27),
                  (1,-23,21,53,22),(0,-10,27,51,17),
                  (0,-3,29,46,15),(0,4,30,39,10)],GRAIN,sides=22)
    sweep('Thenar pad',[(-12,-80,-2,17,26),(-19,-67,-6,23,25),
                        (-26,-54,-6,24,27),(-31,-44,-6,19,23),
                        (-34,-36,-7,14,18)],GRAIN)
    sweep('Heel welt',[(23,-84,-4,20,22),(26,-69,-3,25,26),
                       (31,-48,0,25,24),(32,-31,7,22,19),
                       (31,-24,13,16,13)],GRAIN)
    thumb=sweep('Thumb',[(-9,-76,1,24,24),(-24,-67,1,25,24),
                         (-39,-57,2,23,22),(-51,-47,1,20,21),
                         (-57,-36,-3,17,19),(-59,-25,-9,16,17),
                         (-58,-15,-17,16,16),(-55,-2,-26,15,15),
                         (-52,7,-30,13,14),(-49,14,-31,11,11),
                         (-47,18,-31,6,6)],GRAIN,sides=18)
    blend_palm()
    # Welt on the thumb faces inwards, towards the operator.
    hose([q[1] for q in thumb[2:]],1.13,WELT,6)
    stitches([q[2] for q in thumb[2:-1]],.773)
    # Knuckles are highest on the middle finger. Each finger reaches over
    # the bar then curves back underneath the red safety bail.
    for j,(x,w,d) in enumerate(((-37,12.98,0),(-12,13.4,1.81),(13,12.75,.37),(36,11,-3.93))):
        def finger(y,z,k=1,dx=0):
            return (x+dx,y,z,w*k,w*k*.981)
        fingerline=[finger(-17,28+d,1.17),finger(-4,31+d,1.096),
                    finger(6,31+d,1.054),finger(15,29+d,.997),
                    finger(24,24+d,.967),finger(30,17+d,.999),
                    finger(34,7+d,1.03),finger(35,-2+d,.921),
                    finger(35,-13+d,.913),finger(32,-23+d,.906),
                    finger(26,-31+d,.919),finger(16,-35+d,.881),
                    finger(6,-34+d,.827),finger(-3,-30+d,.736),
                    finger(-8,-27+d,.388)]
        if j==3:
            fingerline=fingerline[:-2]+[finger(1,-34,.379)]
        tones=[GRAIN,GRAIN,HONEY,GRAIN,GRAIN,HONEY,GRAIN,PALM,PALM,
               PALM,PALM,WELT,WELT,WELT]
        curves=sweep('Finger '+str(j),fingerline,tones,sides=14)
        hose([q[1] for q in curves[2:-2]],.867,BINDING,5)
        hose([q[5] for q in curves[3:-2]],.766,PALM,5)
    # Padded dorsal panel, lower border binding and hand-sewn lockstitch.
    palm=bpy.data.objects['Palm']
    def skin(x,y,offset=2.47):
        hit,q,_,_=palm.ray_cast((x*.001,y*.001,.09),(0,0,-1))
        if not hit:
            raise ValueError(f'Saddle outside palm at {x} {y}')
        return q*1000+Z*offset
    sections=[(-71,14,21),(-69,13,26),(-64,10,33),(-54,8,37),
              (-43,6,40),(-31,4,41),(-23,3,39),(-18,2,36),(-16,1,30)]
    loops=[]
    for y,x,r in sections:
        row=[]
        for j in range(13):
            s=2*j/12-1
            row.append(skin(x+s*r,y))
        loops.append(row+[p-4.5*Z for p in row[::-1]])
    soft(shell(loops,HONEY,label='Saddle patch',capped=False))
    for row,sign in ((loops[0],-1),(loops[-1],1)):
        # Close the curved ends with quads to avoid skinny triangles at the tips.
        shape('Saddle edging',row,[(j,j+1,24-j,25-j)[::sign] for j in range(12)],PALM)
        hose(row[:13],1.181,BINDING,6)
    for k in (0,12):
        hose([row[k] for row in loops],1.181,BINDING,6)
    for k in (1,11):
        stitches([row[k]+Z*.41 for row in loops],.744)
    for y in (-66,-20):
        stitches([skin(x,y,2.796) for x in range(-21 if y==-20 else -13,
                                                  29 if y==-20 else 34,5)],.744)
    # Interrupted flex creases and a three-leaf grower's stamp in the hide.
    for x in (-22,2,26):
        hose([skin(x+(i*.59),-27-4*i,2.411) for i in range(5)],.84,PALM,5)
    for j in range(3):
        x=5+(j-1)*7
        yy=-59+2.5*(j%2)
        delta=(j-1)*3
        shape('Embossed leaf',[skin(x-delta,yy-3,3.08),skin(x+2,yy,3.08),
                              skin(x+delta,yy+5,3.08),skin(x-2,yy,3.08)],[(0,1,2,3)],WELT)
    # Wrist section and jacket bunch at the hook-and-loop cuff.
    base=V((12,-81,-2))
    axis=V((.274,-.954,-.129)).normalized()
    outer=V((-.577,-.042,.827))
    outer=(outer-outer.dot(axis)*axis).normalized()
    side=axis.cross(outer)
    def cuff(name,profile,c,n=18,fold=0):
        rings=[]
        for t,r,h in profile:
            loop=[]
            for i in range(n):
                a=tau*i/n
                f=fold*(.44*sin(5*a+t*.021)+.55*cos(8*a+t*.012))
                loop.append(base+t*axis+cos(a)*(r+f)*outer+sin(a)*(h+f)*side)
            rings.append(loop)
        soft(shell(rings,c,label=name))
    cuff('Gauntlet',[(-7,36,39),(-1,45,46),(4,45,46),(10,41,44),
                     (32,41,45),(41,42,45)], [PALM,HONEY,BINDING,GRAIN,PALM])
    cuff('Knit cuff',[(12,39,42),(15,44,45),(21,44,45),(27,44,46),
                      (49,49,49),(55,49,49),(61,49,51),(66,43,47)],
         [EDGE,CUFF,ECRU,CUFF,ECRU,CUFF,EDGE],22)
    # Adjustable pull tab and brass snap.
    strap=[]
    for j in range(13):
        a=-.743+j*.14
        n=outer*cos(a)+side*sin(a)
        b=base+36*axis+46.52*n
        w=11.5 if j not in (0,12) else 6.17
        strap.append([b-axis*w-n*2,b+axis*w-n*2,b+axis*w+4*n,b-axis*w+4*n])
    soft(shell(strap,BINDING,label='Adjuster'))
    p=base+36*axis+51*outer
    drum(p,outer,8.3,4.35,COPPER,1.2,12)
    drum(p+outer*2.773,outer,6.653,2.741,BRASS,.966,12)
    drum(p+outer*4.14,outer,2.581,.926,WELT,n=8)
    cuff('Sleeve',[(42,39,42),(56,43,46),(65,52,54),
                   (75,57,58),(83,58,58),(96,54,56),
                   (127,62,61),(141,65,64),(154,67,65),
                   (177,64,63),(208,69,71),(277,74,78),
                   (359,76,83),(421,82,91)],
         [FOLD,FOLD,CANVAS,LIGHT,CANVAS,FOLD,CANVAS,CANVAS,
          CANVAS,CANVAS,CANVAS,CANVAS,CANVAS],22,3.811)


def hands():
    before=set(bpy.context.scene.objects)
    right_hand()
    # Mirror in mesh space via object transform. pack.capture corrects winding.
    for obj in sorted(set(bpy.context.scene.objects)-before,key=lambda o:o.name):
        obj.location=GRIP*.001
        twin=obj.copy()
        bpy.context.collection.objects.link(twin)
        twin.scale.x=-1
        twin.location.x=-.300


def controls():
    shaft()
    dial()
    pod()


def assembled():
    """Fit check for the gauge and bar. The game animates the pointer itself."""
    controls()
    hands()
    before=set(bpy.context.scene.objects)
    bagneedle()
    angle=GAUGE @ Matrix.Rotation(radians(43),3,'Y')
    for obj in set(bpy.context.scene.objects)-before:
        obj.matrix_world=Matrix.Translation(PIVOT*.001) @ angle.to_4x4()


if __name__=='__main__':
    for build in (controls,bagneedle,hands):
        pack.begin()
        build()
        pack.capture(build.__name__)
    pack.save('controls')
