"""Windwick walk-behind harvester attachments. Units here are millimetres.

blender -b --factory-startup --python-exit-code 1 -P Art/decks.py

The deck frame starts at the rectangular 500 x 170 mm duct, 170 mm above
the grass. +Y is forward. Wheel, roller and moving tools all use local pivots.
"""
import os
import sys
import math
from mathutils import Vector as V, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import pack
from equipment import (X, Y, Z, TAU, cos, sin, box, bolt, lathe, drum, ring, shell, shape,
                       hose, IVORY, BRASS, CHROME, COPPER, STEEL, GRIP, RED, GOLD)

PETROL, ENAMEL, EDGE, DEEP = '#085258', '#117b79', '#229894', '#073c42'
SUN, AMBER, RUBBER, METAL, NIGHT = '#f7ac22', '#d66517', '#182128', '#66757d', '#0c161b'
SCARLET, BLUE, INDIGO, ICE = '#cb4630', '#2867a1', '#554283', '#83cddf'
ROTOR = V((0,400,-15))
WHEEL = V((0,174,-54))


def around(n, axis='X', phase=0):
    for i in range(n):
        yield Matrix.Rotation(i*TAU/n+phase, 3, axis)


def wheel():
    # Broad tyre, chamfered tread blocks and a pressed, double-sided steel rim.
    lathe(V(),X,[(-31,73),(-33,92),(-27,105),(-19,110),(19,110),(27,105),
                 (33,92),(31,73)], [NIGHT,RUBBER,RUBBER,GRIP,RUBBER,RUBBER,NIGHT],28)
    for i,rot in enumerate(around(22)):
        box(rot@(Z*111),(48,20,9),RUBBER,3,
            rot @ Matrix.Rotation(.19 if i%2 else -.19,3,'Z'),1)
    for d in (-X,X):
        lathe(V(),d,[(25,75),(34,79),(37,71),(32,61),(30,57),(34,41),(43,33),(44,13)],
              [METAL,STEEL,SUN,AMBER,SUN,GOLD,PETROL],20)
        ring(d*34,d,85,2,3,GRIP,24)
        for rot in around(5):
            bolt(d*34+rot@(Z*49),d,7,METAL)
        bolt(d*45,d,13,CHROME)


def roller():
    drum(V(),X,25,986,METAL,n=16)
    drum(V(),X,56,911,GRIP,5,20)
    for i in range(-6,7):
        drum(X*(i*71),X,59,13,RUBBER,n=20)
    for s in (-1,1):
        drum(X*s*451,X,59,18,STEEL,4,18)


def duct(width, reach, body, accent, front_height, front_floor, corrugated=False):
    """Inside and outside skins of the flared rectangular vacuum plenum."""
    def section(t, height=0):
        half = 256+(width-256)*t + height
        floor = -91+(front_floor+91)*t - height
        roof = 91+(front_height-91)*t + height
        side = reach*t
        if reach==232:
            # Leave a channel for the rear roller underneath the chute.
            floor=max(floor,-37-.009*(side-109)**2-height)
        return [V((x,side,z)) for x,z in [(-half+18,roof),(half-18,roof),
            (half,roof-18),(half,floor+17),(half-17,floor),(-half+17,floor),
            (-half,floor+17),(-half,roof-18)]]
    stops=[0,.12,.225,.34,.47,.60,.72,.82,.925,1] if reach==232 else [0,.12,.925,1]
    loops=[section(t) for t in stops]
    inner=[[p+V((-p.x*.024,0,(-8 if i in (0,1,2,7) else 8)))
            for i,p in enumerate(line)] for line in loops]
    shell(loops+inner[::-1],[PETROL]+[body]*(len(stops)-2)+[accent,DEEP]+
          [NIGHT]*(len(stops)-2)+[METAL],closed=True)
    for t in ([.04,.224,.398,.572,.746,.92] if corrugated else [.05,.934]):
        shell([section(t-.025,-2),section(t-.025,6),section(t+.027,6),section(t+.027,-2)],
              [DEEP,accent if t<.1 else PETROL,DEEP],closed=True)
    for s in (-1,1):
        if not corrugated:
            for k in (.51,.71):
                a,b=section(.16),section(.84)
                p=V((s*k*a[1].x,a[1].y,a[1].z))
                q=V((s*k*b[1].x,b[1].y,b[1].z))
                hose([p,q],8,PETROL,7)
        # Front-projecting fork arms end in recessed wheel-carrier bearings.
        d = X*s
        p=WHEEL+d*493
        box((s*481,164,-54),(51,92,123),PETROL,14)
        box((s*505,174,-50),(29,130,131),body,11)
        drum(p+d*24,d,55,30,METAL,6,16)
        drum(p+d*41,d,26,48,BRASS,3,12)
        bolt((s*504,168,16),Z,11,STEEL)
        hose([(s*251,19,19),(s*348,66,27),(s*471,94,35),(s*496,166,-26)],
             14,body,8,25)
        for x in (68,210):
            bolt((s*x,reach*.054,96+(front_height-91)*.054),Z,7,STEEL)


def hood_vents(x,y,z,col,number=5):
    for i in range(number):
        p=V((x+21*(i-(number-1)*.5),y,z))
        box(p,(13,57,7),NIGHT,2,seg=1)
        box(p+X*4+Z*2,(6,55,9),col,2,seg=1)


def comb():
    duct(457,295,ENAMEL,SUN,-49,-128)
    # The drop box at left houses the eccentric that drives the reciprocator.
    box((0,310,-67),(1067,74,26),DEEP,11)
    box((0,310,-56),(1060,71,17),SUN,8)
    box((0,321,-130),(1084,103,18),METAL,6)
    for s in (-1,1):
        box((s*487,289,-49),(76,201,91),PETROL,21)
        box((s*487,305,-7),(73,161,17),ENAMEL,8)
        drum((s*487,333,3),Z,37,19,BRASS,5,16)
        bolt((s*487,333,15),Z,12,STEEL)
        # Turned-up runners carry the outer divider points over uneven soil.
        hose([(s*535,293,-94),(s*535,334,-154),(s*535,483,-154),
              (s*535,554,-104)],15,SUN,8,22)
        for j in range(3):
            x=s*(307+j*42)
            box((x,310,-46),(19,67,7),PETROL,2,Matrix.Rotation(.406,3,'Z'),1)
    for i in range(17):
        x=(i-8)*62
        # The ledger is below the moving knives. The separate tip and
        # hold-down bridge leave a slot for the shear to move through.
        loops=[]
        for y,w,z,h in ((352,20,-128,9),(415,16,-128,8),(536,10,-125,7),
                        (551,8,-116,10),(579,3,-102,4)):
            loops.append([V((x+u*w,y,z+v*h)) for u,v in [(-1,1),(1,1),(1,-1),(-1,-1)]])
        shell(loops,[METAL,STEEL,METAL,CHROME])
        box((x,355,-88),(24,48,22),PETROL,5,seg=1)
        hose([(x,344,-69),(x,372,-79),(x,441,-88)],8,IVORY,6,11)
        bolt((x,350,-61),Z,8,METAL)


def comb_motion():
    box((0,-9,0),(1027,38,14),METAL,4)
    for i in range(16):
        x=(i-7.5)*62
        loops=[]
        for y,w in ((-12,28),(25,28),(129,9),(141,4)):
            loops.append([V((x+a*w,y,z)) for a,z in
                          [(-.8,6),(.8,6),(1,1),(1,-5),(-1,-5),(-1,1)]])
        shell(loops,[(STEEL,CHROME,METAL,PETROL,METAL,CHROME)])
        bolt((x,7,6),Z,5,GRIP)


# Paint is complemented by a different intake, rotor and row spacing per job.
# Name, shell color, safety edge, working radius in millimetres.
TRIM={
    'Reel': (ENAMEL,SUN,137),
    'Vac': (PETROL,SUN,146),
    'Rake': (BLUE,IVORY,147),
    'Auger': (SCARLET,IVORY,135),
    'Magnet': ('#244263',BRASS,141),
    'Prism': (INDIGO,'#d2bcf3',136),
    'Jet': ('#285677',ICE,139)
}


def pickup(kind):
    body,accent,radius=TRIM[kind]
    duct(461,232,body,accent,53,-123,kind=='Vac')
    for s in (-1,1):
        d=X*s
        p=ROTOR+d*489
        # Sealed outboard chain case with a machined cap and grease nipple.
        box((s*488,299,-29),(50,270,148),body,22)
        drum(p,d,103,58,body,11,22)
        drum(p+d*29,d,79,16,PETROL,5,18)
        ring(p+d*39,d,67,5,11,accent,20)
        bolt(p+d*41,d,21,STEEL)
        for rot in around(4):
            bolt(p+d*37+rot@(Z*41),d,6,BRASS)
        box((s*488,291,39),(43,207,21),accent,9)
        bolt((s*488,251,51),Z,9,STEEL)
        # Outboard roller bearing is carried directly by the side plate.
        box((s*478,126,-90),(49,99,95),body,14)
        drum((s*478,109,-111),X,42,49,PETROL,5,16)
    # A continuous stationary bed and a bright contrasting line at the inlet.
    bar_z=-min(166,radius+20)
    box((0,326,bar_z),(931,167,6),GRIP if kind=='Vac' else METAL,2)
    box((0,409,bar_z),(920,17,7),RUBBER if kind=='Vac' else STEEL,2)
    # Continuation of the floor sheet from the collector to the bedknife.
    dz=bar_z+121
    box((0,239,(bar_z-121)*.5),(930,math.hypot(16,dz),6),
        METAL,0,Matrix.Rotation(math.atan2(dz,16),3,'X'))
    if kind=='Vac':
        # Sloped vacuum skirt with a rubber trailing seal and two gauge rollers.
        box((0,245,-130),(920,15,27),RUBBER,5)
        box((0,236,50),(930,36,27),SUN,8)
        for s in (-1,1):
            hose([(s*476,416,-34),(s*487,522,-69),(s*487,534,-121)],17,ENAMEL,8,17)
            drum((s*488,534,-125),X,45,58,RUBBER,6,16)
            bolt((s*520,534,-125),s*X,12,STEEL)
    elif kind=='Rake':
        # Forward-running crop dividers keep tangled straw off the bearings.
        for s in (-1,1):
            hose([(s*478,302,47),(s*487,488,76),(s*501,574,-113)],
                 14,accent,8,31)
    elif kind=='Magnet':
        for s in (-1,1):
            p=X*s*232 + Y*158 + Z*66
            box(p,(238,72,53),DEEP,14)
            for j in range(8):
                box(p+X*(j-3.5)*24,(13,79,59),COPPER if j%2 else BRASS,5,seg=1)
            for j in (-1,1):
                box(p+X*j*99,(24,76,62),SCARLET if j>0 else BLUE,8)
    elif kind=='Jet':
        for s in (-1,1):
            for j in range(9):
                box((s*(123+j*25),154,79),(15,81,62),AMBER,6,seg=1)
            hose([(s*77,156,64),(s*104,156,115),(s*351,156,115),
                  (s*372,156,58)],11,BRASS,8,15)
    else:
        for s in (-1,1):
            # Directional ribs and a service panel with punched louvres.
            p=V((s*289,182,68))
            box(p,(190,84,18),body,8)
            hood_vents(p.x,182,77,PETROL)
            for j in (-1,1):
                bolt(p+X*79*j+Z*9,Z,8,STEEL)
    for i in range(9):
        bolt(((i-4)*100,219,61),Z,7,STEEL)


def shaft(body,radius):
    drum(V(),X,26,984,METAL,n=16)
    drum(V(),X,47,886,GRIP,4,18)
    for s in (-1,1):
        d=X*s
        drum(d*441,X,radius-10,16,body,5,24)
        drum(d*451,X,radius*.55,12,BRASS,3,16)


def spiral(kind,body,accent,radius):
    # A thin raised cutting edge rides above a reinforced curved backing strip.
    count=6 if kind=='Reel' else 10
    for x in (-227,0,227):
        drum(X*x,X,radius-27,10,PETROL,n=20)
        drum(X*x,X,59,26,BRASS,3,14)
    for blade in range(count):
        loops=[]
        for j in range(25):
            t=j/24
            wave=.154*sin(t*2*TAU) if kind=='Prism' else 0
            angle=blade*TAU/count-1.17*t+wave
            out=Y*cos(angle)+Z*sin(angle)
            tangent=X.cross(out)
            p=X*(880*t-440)
            loops.append([p+out*(radius-depth)+tangent*u for depth,u in
                          [(36,-16),(5,-4),(0,3),(3,10),(16,8),(39,-6)]])
        shell(loops,[(body,STEEL,CHROME,accent,body,PETROL)])


def auger(body,accent,radius):
    for s in (-1,1):
        for phase in (0,math.pi):
            loops=[]
            for i in range(45):
                t=i/44
                a=phase-TAU*1.23*t
                d=Y*cos(a)+Z*sin(a)
                p=X*s*(59+376*t)
                loops.append([p+d*r+X*s*x for r,x in
                              ((42,-9),(42,9),(radius-9,9),(radius,3),(radius,-5))])
            shell(loops,[(PETROL,body,accent,CHROME,body)])
    for rot in around(5):
        box(rot@(Z*83),(111,23,87),SUN,6,rot,1)


def brush(kind,body,accent,radius):
    drum(V(),X,76,870,RUBBER,5,22)
    if kind=='Magnet':
        for j in range(8):
            p=X*((j-3.5)*107)
            drum(p,X,123,99,body,5,22)
            drum(p+X*51,X,128,7,accent,n=22)
            for rot in around(13,phase=.12*(j%2)):
                orient=rot@Matrix.Rotation(.31 if j%2 else -.31,3,'Z')
                box(p+rot@(Z*131),(89,31,17),METAL,5,orient,1)
    elif kind=='Jet':
        for j in range(16):
            p=X*((j-7.5)*54)
            drum(p,X,94,42,AMBER,5,16)
            drum(p,X,97,16,SUN,3,16)
        for rot in around(8):
            box(rot@(Z*115),(865,24,44),ICE,6,rot,1)
            box(rot@(Z*137),(871,24,6),STEEL,2,rot,1)
    elif kind=='Vac':
        for row,rot in enumerate(around(11)):
            box(rot@(Z*79),(866,28,21),body,5,rot,1)
            for j in range(21):
                # Dense bundles of bristles pitched back toward their roots.
                p=rot@(Z*85+X*((j-10)*40))
                d=rot@V((.06*sin(j),.263,1)).normalized()
                lathe(p,d,[(0,13),(57,22)],RUBBER if row%3 else GOLD,5,aspect=.58)
    else:
        for row,rot in enumerate(around(7)):
            box(rot@(Z*74),(861,28,19),body,4,rot,1)
            for j in range(14):
                x=(j-6.5)*59
                hose([rot@V((x-9,0,70)),rot@V((x-9,0,114)),rot@V((x-9,24,140)),
                      rot@V((x+9,24,140)),rot@V((x+9,0,114)),rot@V((x+9,0,70))],
                     5,STEEL,5)


def pickup_motion(kind):
    body,accent,radius=TRIM[kind]
    shaft(body,radius)
    if kind in ('Reel','Prism'):
        spiral(kind,body,accent,radius)
    elif kind=='Auger':
        auger(body,accent,radius)
    else:
        brush(kind,body,accent,radius)


def rotary(mulcher):
    body = ENAMEL if not mulcher else '#163f58'
    trim = SUN if not mulcher else BRASS
    duct(391,150,body,trim,37,-74)
    # A single deep drawn shell wraps two overlapping circular blade wells.
    center=Y*370
    rim=[]
    for side in (1,-1):
        for i in range(15):
            a=math.pi*(i/14-.5)
            rim.append(V((side*(284+245*cos(a)),side*239*sin(a),0)))
    levels=[(1,-138),(1.009,-125),(1.009,-100),(1,-96),(1,-17),
            (.987,3),(.944,25),(.905,32)]
    skin=[[center+p*scale+Z*z for p in rim] for scale,z in levels]
    # The deck opens below, with a rear slot leading into the vacuum plenum.
    faces,colors=[],[]
    for j,color in enumerate([RUBBER,METAL,RUBBER,body,PETROL,body,body]):
        for k in range(len(rim)):
            if k==0 and j>=3:
                continue
            n=len(rim)
            a=j*n+(k-1)%n
            b=j*n+k
            faces.append((a,b,b+n,a+n))
            colors.append(color)
    faces.append(tuple(range(n*(len(skin)-1),n*len(skin))))
    shape('Skirt',[v for row in skin for v in row],faces,colors+[body])
    # Belt transmission, serviceable spindle covers and anti-scalping castors.
    for s in (-1,1):
        p=X*s*242+center
        drum(p-Z*48,Z,38,114,METAL,5,14)
        lathe(p,Z,[(29,170),(39,175),(68,155),(79,139),(84,104)],
              [DEEP,body,trim,body],26)
        box((s*161,370,61),(267,133,63),PETROL,27,seg=3)
        box((s*163,370,89),(255,102,13),trim,6)
        drum(p+Z*90,Z,87,22,DEEP,6,22)
        drum(p+Z*102,Z,73,13,body,5,22)
        for rot in around(6,'Z'):
            bolt(p+rot@(X*115)+Z*81,Z,7,STEEL)
        hood_vents(p.x,370,109,EDGE)
        box((s*426,455,10),(76,129,61),body,18)
        hose([(s*432,471,21),(s*508,511,14),(s*532,555,-101)],18,trim,9,19)
        drum((s*535,555,-112),X,58,60,RUBBER,9,18)
        bolt((s*567,555,-112),s*X,15,METAL)
        for j in range(3):
            box((s*(126+42*j),573,30),(17,41,8),trim,3,Matrix.Rotation(s*.35,3,'Z'),1)
    # Open cooling impeller below a guarded circular inspection grille.
    lathe(center,Z,[(30,123),(47,135),(117,135),(126,124),(126,110),
                    (115,106),(70,106),(69,21)],
          [DEEP,body,trim,IVORY,DEEP,NIGHT,METAL],30)
    ring(center+Z*127,Z,113,7,9,trim,28)
    for radius in (56,90):
        ring(center+Z*130,Z,radius,6,5,METAL,24)
    for rot in around(3,'Z'):
        box(center+Z*131,(225,8,8),METAL,2,rot,1)
    drum(center+Z*136,Z,26,13,PETROL,4,16)
    bolt(center+Z*144,Z,12,BRASS)
    if mulcher:
        # Raised recirculation rail and an adjustable rear discharge baffle.
        hose([(-416,334,9),(-408,217,39),(-295,176,79),(295,176,79),
              (408,217,39),(416,334,9)],14,BRASS,9,42)
        for i in range(7):
            box(((i-3)*45,158,57),(29,65,37),METAL,9,seg=1)


def blade():
    drum(V(),Z,38,28,METAL,4,14)
    bolt((0,0,-16),-Z,16,STEEL)
    for s in (-1,1):
        loops=[]
        for r,w,tilt in [(26,24,0),(109,27,0),(214,33,14),(229,24,18)]:
            loops.append([V((s*r,s*w*u,z+tilt*(u+1)/2))
                          for u,z in [(-1,-3),(1,-3),(1,3),(-1,3)]])
        shell(loops,[(METAL,GRIP,METAL,STEEL)])


def impeller(mulcher):
    drum(V(),Z,31,44,BRASS,4,16)
    for rot in around(11 if mulcher else 7,'Z'):
        loops=[]
        for j in range(5):
            a=.12*j
            d=rot@(X*cos(a)+Y*sin(a))
            t=Z.cross(d)
            loops.append([d*(26+18*j)+t*u+Z*h for u,h in
                          [(-8,-21),(9,-20),(16,17),(6,20)]])
        shell(loops,[DEEP,SUN,IVORY if mulcher else SUN,AMBER])


def build(name, builder, *args):
    pack.begin()
    builder(*args)
    pack.capture(name)


if __name__ == '__main__':
    build('deckWheel',wheel)
    build('deckRoller',roller)
    build('deckBlade',blade)
    build('deckComb',comb)
    build('deckCombMotion',comb_motion)
    for kind in TRIM:
        build('deck'+kind,pickup,kind)
        build('deck'+kind+'Motion',pickup_motion,kind)
    for kind in ('Crown','Star'):
        build('deck'+kind,rotary,kind=='Star')
        build('deck'+kind+'Motion',impeller,kind=='Star')
    pack.save('decks')
