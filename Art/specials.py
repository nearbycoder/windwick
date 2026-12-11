"""Later Windwick attachments and field machines, in millimetres.

blender -b --factory-startup --python-exit-code 1 -P Art/specials.py
Each stationary casing is mounted 505 mm ahead of the grip. The separate
moving meshes rotate at their own bearings. Blender +Y becomes the Unity forward axis.
"""
import math
import os
import sys

from mathutils import Vector as V, Matrix

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack
from equipment import (
    X, Y, Z, TAU, sin, cos, shape, shell, drum, lathe, orb, bolt, box, ring, hose,
    DARK, INK, GRIP, IRON, STEEL, CHROME, PEARL, IVORY, TEAL, OCEAN, MINT,
    SKY, GLOW, GOLD, BRASS, SUN, LEMON, COPPER, RED, CORAL,
)

NAVY, LAPIS, AZURE, POOL = '#193265', '#2251ab', '#248cf7', '#49dafa'
POPPY, WINE, FIRE, HOT = '#ef3521', '#771b32', '#ff7418', '#fffca1'
PLUM, IRIS, VIOLET, LILAC = '#432264', '#7652ca', '#bf7aff', '#edc2ff'
MOSS, FERN, LIME = '#306e43', '#64ae3d', '#bfe04b'


def radial(count, start=0, axis=Z):
    for i in range(count):
        yield Matrix.Rotation(start + TAU*i/count, 3, axis)


# All moving geometry below is in bearing-local coordinates. The rake hinge is
# at (0,74,0), horizontal rollers at (0,128,-24), and star arbor at (0,118,-70).
# The pickup rollers are held from the ends, leaving a clear path to the throat.
HUB = V((0, 128, -24))


def socket(col, trim):
    lathe(V(), Y, [(-62,45),(-58,52),(-51,54),(-45,54),(-33,49),(-11,41),(5,37)],
          [DARK,IRON,trim,col,col,DARK], 24)
    for s in (-1, 1):
        bolt((s*51,-44,0),s*X,7,CHROME)


def throat(span, body, lip, trim, front=24):
    """Tapered intake, reinforced back and a two-piece motor coupler."""
    socket(body, trim)
    box((0,-6,-12), (2*span+6,61,68), body, 16)
    box((0,-6,-39), (2*span,58,24), DARK, 10)
    box((0,-9,15), (2*span+4,56,18), lip, 8)
    box((0,front-7,-14), (2*span-10,16,51), INK, 7)
    box((0,front-6,-43), (2*span+2,19,10), STEEL, 4)
    box((0,front-9,14), (2*span,15,14), trim, 5)
    for s in (-1,1):
        bolt((s*(span-32),-4,23), Z, 7, CHROME)
        for j in range(5):
            p = V((s*(span-54-j*15),-36,-7))
            box(p,(8,6,31),DARK,2,seg=1)
            box(p-Y*3-Z*3,(4,3,19), trim, 1, seg=1)


def forks(span, body, cap, stripe, radius=50):
    """Two stamped cheeks connect the bearing blocks to the pickup mouth."""
    for s in (-1,1):
        d = s*X
        p = HUB + d*span
        box((s*span,55,-16), (27,166,70), body, 11)
        box((s*span,56,14), (25,160,15), stripe, 6)
        box((s*(span+12),45,-17),(8,99,26),DARK,3)
        box((s*(span+16),45,-17),(5,80,9),stripe,2)
        drum(p,d,radius,37,body,6,20)
        drum(p+d*18,d,radius*.84,10,cap,3,18)
        ring(p+d*24,d,radius*.71,4,5,stripe,18)
        drum(p+d*26,d,19,11,DARK,3,14)
        bolt(p+d*32,d,11,CHROME)
        for y in (15,83):
            bolt((s*span,y,21),Z,6,STEEL)


def axle(span, radius, color, trim):
    # The shaft penetrates the fixed bearings. The drum shoulders have 5mm play.
    drum(V(),X,17,2*span,IRON,2,16)
    drum(V(),X,radius,2*(span-25),color,3,24)
    for s in (-1,1):
        p = X*s*(span-29)
        drum(p,X,radius+9,11,trim,3,24)
        drum(p+s*X*6,X,radius-5,5,DARK,1,20)


def rake():
    throat(225,NAVY,AZURE,POOL)
    for s in (-1,1):
        x = s*225
        box((x,24,-6),(29,130,66),LAPIS,11)
        box((x,32,21),(27,108,18),POOL,7)
        drum((x,74,0),X,40,31,NAVY,5,16)
        drum((x+s*16,74,0),X,31,10,BRASS,3,16)
        bolt((x+s*22,74,0),s*X,14,CHROME)
        for j in range(4):
            box((s*(91+j*27),-12,25),(12,36,9),NAVY,4,seg=1)
        # Spring return linkage running from the motor to the outboard hinge.
        hose([(s*54,-22,22),(s*76,-28,36),(s*208,-28,36),(s*221,62,24)],
             6,STEEL,8,13)
        drum((s*145,-28,36),X,9,56,GRIP,2,12)


def rakeMotion():
    drum(V(),X,16,450,IRON,2,16)
    box((0,0,-1),(411,46,39),LAPIS,11)
    box((0,2,14),(409,38,18),AZURE,8)
    for i in range(13):
        x = (i-6)*31
        flare = (i-6)/6
        p = X*x
        q = p+V((flare*94,153-11*flare**2,-27))
        knee = p+V((flare*10,48,46))
        bow = p+V((flare*51,113,49-7*flare**2))
        hose([p,knee,bow,q],8,STEEL,8,19)
        grip = bow-knee
        drum(knee+grip*.5,grip,11,28,AZURE,2,8)
        bolt(p+Z*23,Z,6,CHROME)
        d = V((flare*.137,.31,-1)).normalized()
        lathe(q,d,[(-24,8),(-20,13),(-3,14),(4,11)],[COPPER,BRASS,IVORY],8)
        # Replaceable, splayed nylon toe brushes actually face the turf.
        for j in (-1,0,1):
            direction = (d + X*j*.144 + Y*abs(j)*.085).normalized()
            lathe(q+X*j*5,direction,[(0,5),(24,6),(62-abs(j)*7,8)],
                  [LAPIS,AZURE] if j else [AZURE,POOL],6)


def auger():
    throat(256,WINE,POPPY,IVORY)
    forks(256,WINE,POPPY,IVORY,56)
    for s in (-1,1):
        drum((s*105,-7,12),X,32,164,POPPY,7,16)
        for j in (76,93,175):
            drum((s*j,-7,12),X,33,7,IVORY if j>90 else BRASS,2,16)
        # Chevrons follow the direction of each auger flight.
        for j in (121,145):
            hose([(s*(j+10),-19,42),(s*j,-7,45),(s*(j+10),5,42)],3,PEARL,6)
        hose([(s*182,-10,13),(s*237,-10,13),(s*248,56,11)],
             11,BRASS,8,12)


def augerMotion():
    axle(256,33,IRON,WINE)
    drum(V(),X,41,48,DARK,3)
    for s in (-1,1):
        drum(X*s*217,X,78,8,RED,2,24)
        ring(X*s*221,X,73,4,10,IVORY,24)
        for phase in (0,math.pi):
            loops = []
            for i in range(41):
                t = i/40
                # Opposite handed flights drive clippings from both ends in.
                a = phase - t*TAU*1.19
                d = Y*cos(a)+Z*sin(a)
                p = s*X*(26+189*t)
                loops.append([p+d*r+X*s*w for r,w in
                              [(30,-8),(30,9),(70,9),(87,5),(87,-3),(72,-7)]])
            shell(loops,[(WINE,RED,CORAL,IVORY,POPPY,POPPY)])
    # Rubber paddles at the center feed the combined windrow up the slot.
    for rot in radial(6,axis=X):
        box(rot@(Z*57),(42,14,48),GOLD,4,rot,1)


def magnet():
    throat(239,NAVY,IRON,BRASS)
    forks(239,NAVY,STEEL,BRASS)
    for s in (-1,1):
        # Curved iron keepers, alternate pole shoes and tight copper windings.
        p = X*s*130
        hose([p-X*46-Z*15,p-X*46+Z*61,p+X*46+Z*61,p+X*46-Z*15],
             16,IRON,10,29)
        for sign in (-1,1):
            q = p+X*sign*46
            col = POPPY if sign<0 else AZURE
            box(q+Z*19-Y*5,(56,54,55),col,9)
            box(q+Z*44,(54,49,13),CHROME,5)
            box(q-Z*24-Y*6,(58,62,49),STEEL,7)
            for k in range(4):
                box(q-Z*(6+8*k)-Y*10,(61,66,6),BRASS if k%2 else COPPER,2,seg=1)
        box(p+Z*58,(37,35,35),GRIP,8)
        box(p+Z*58-Y*18,(20,5,9),GLOW,2)
        bolt(p-Y*36,-Y,11,BRASS)


def magnetMotion():
    axle(239,76,GRIP,CHROME)
    # Six alternating diagonal tread bands. Raised blocks carry damp clippings,
    # while the non-rotating magnetic shoes catch stray hardware at the mouth.
    for i in range(6):
        p = X*((i-2.5)*64)
        drum(p,X,78,58,LAPIS if i%2 else NAVY,4,24)
        for rot in radial(14,start=.094*(i%2),axis=X):
            orient = rot @ Matrix.Rotation(.33 if i%2 else -.33,3,'Z')
            box(p+rot@(Z*82),(56,17,17),STEEL if i%2 else IRON,4,orient,1)
    for i in range(7):
        drum(X*((i-3)*64),X,82,7,BRASS,2,24)


def prism():
    throat(266,PLUM,IRIS,LILAC)
    forks(266,PLUM,IRIS,LILAC,55)
    for s in (-1,1):
        # A faceted polycarbonate inspection window trapped under a brass bezel.
        p = X*s*139-Y*7
        box(p+Z*22,(168,58,25),BRASS,11)
        box(p+Z*31,(159,55,17),PLUM,8)
        loops = []
        for j in range(10):
            x = (j-4.5)*16
            q = p+X*x
            rise = 5 if j%2 else 0
            loops.append([q+Y*y+Z*z for y,z in
                          ((-24,34),(24,34),(20,47),(6,60+rise),(-13,55),(-24,43))])
        shell(loops,[(PLUM,IRIS,VIOLET,LILAC,IRIS,VIOLET),
                     (PLUM,IRIS,LILAC,VIOLET,SKY,IRIS)])
        for x in (-69,0,69):
            hose([p+X*x+V((0,-28,29)),p+X*x+V((0,-19,57)),
                  p+X*x+V((0,7,66)),p+X*x+V((0,28,39)),p+X*x+V((0,28,28))],
                 4,BRASS,7,7)


def prismMotion():
    axle(266,37,PLUM,BRASS)
    for j in (-1,1):
        drum(X*j*227,X,72,12,IRIS,4,24)
        ring(X*j*234,X,66,4,7,LILAC,24)
    for phase in range(7):
        loops = []
        for i in range(33):
            t = i/32
            a = phase*TAU/7 + .347*sin(t*TAU*2)
            d = Y*cos(a)+Z*sin(a)
            sweep = X.cross(d)
            p = X*(448*t-224)
            loops.append([p + d*r + sweep*lead for r, lead in
                          [(33,-5),(62,-5),(85,1),(87,9),(80,13),(61,5),(33,5)]])
        shell(loops,[(IRIS,VIOLET,LILAC,PEARL,VIOLET,IRIS,PLUM)])


def jet():
    throat(251,NAVY,AZURE,CHROME)
    forks(251,NAVY,AZURE,POOL,52)
    # Fin banks shed excess heat behind the heated front feed roller.
    for s in (-1,1):
        drum((s*125,-8,20),X,35,172,IRON,4,20)
        for j in range(9):
            p = V((s*(69+16*j),-9,23))
            box(p,(9,67,78),POPPY,4,seg=1)
            box(p+Z*38,(9,58,8),FIRE,3,seg=1)
        hose([(s*38,-22,24),(s*56,-15,68),(s*215,-15,68),(s*232,-15,13)],
             8,BRASS,8,18)
        hose([(s*48,-29,3),(s*67,-45,32),(s*191,-45,32),(s*225,-28,8)],
             5,FIRE,8,16)
        for x in (61,208):
            drum((s*x,-8,20),X,39,11,CHROME,3,16)
        box((s*251,54,24),(18,91,11),POOL,4)


def jetMotion():
    axle(251,55,IRON,CHROME)
    for i in range(12):
        x = X*(i-5.5)*34
        drum(x,X,61,32,RED,3,16)
        drum(x,X,63,19,FIRE,3,16)
        drum(x,X,64,7,HOT,2,16)
    # Open flutes let warm air escape through the gently curved intake vanes.
    for i,rot in enumerate(radial(9,axis=X)):
        d = rot@Z
        box(d*74,(427,17,27),LAPIS,5,rot,1)
        box(d*87,(423,16,9),POOL if i%3 else IVORY,3,rot,1)
        for x in (-210,210):
            box(d*65+X*x,(12,21,30),STEEL,4,rot,1)


def star():
    socket(NAVY,BRASS)
    p = Y*118
    # Cast crown gearbox and a swept crescent guard over the operator's side.
    box((0,51,1),(104,154,65),NAVY,24,seg=3)
    box((0,63,30),(81,153,16),SUN,7)
    lathe(p,Z,[(-71,29),(-58,31),(-52,94),(-36,122),(-15,122),
               (8,94),(23,84),(44,59),(51,39)],
          [STEEL,IRON,COPPER,NAVY,GOLD,SUN,NAVY,BRASS],32)
    ring(p+Z*16,Z,91,8,14,IVORY,32)
    drum(p+Z*50,Z,46,15,NAVY,5,24)
    drum(p+Z*58,Z,32,9,SUN,3,18)
    bolt(p+Z*64,Z,15)
    for rot in radial(8):
        q = p+rot@(X*76)
        bolt(q+Z*26,Z,7,CHROME)
    arcs = []
    for i in range(31):
        a = -.26 + (math.pi+.52)*i/30
        d = X*cos(a)-Y*sin(a)
        # Recess the rear skirt to clear the motor coupling.
        arcs.append([p+d*(r-42*max(0,sin(a))**16*max(0,(r-148)/51))+Z*z for r,z in
                     ((95,-43),(166,-43),(193,-52),(199,-51),(199,-38),
                      (185,-28),(162,-21),(95,-21))])
    shell(arcs,[(IRON,NAVY,BRASS,GOLD,IVORY,SUN,NAVY,PLUM)])
    for side in (-1,1):
        for j in range(4):
            a = .115+j*.285
            rot = Matrix.Rotation(-a*side,3,'Z')
            box(p+rot@(X*side*144)-Z*18,(49,15,10),BRASS,4,rot)
            bolt(p+rot@(X*side*156)-Z*12,Z,5,STEEL)


def starMotion():
    drum(V(),Z,68,21,NAVY,5,24)
    ring(V(),Z,79,17,16,BRASS,24)
    for i,rot in enumerate(radial(8,math.pi/8)):
        d, t = rot@X,rot@Y
        lobes = []
        for r,lead,half in [(47,0,29),(108,13,40),(179,26,34),(215,38,16),(222,41,9)]:
            lobes.append([d*r + t*(lead+u*half) + Z*h for u,h in
                          [(-1,-9),(1,-9),(1,2),(.76,10),(-.76,10),(-1,2)]])
        shell(lobes,[(COPPER,GOLD,IVORY,SUN,LEMON,BRASS)])
        bolt(d*173+t*25+Z*11,Z,6,STEEL)
        for j in range(5):
            for side in (-1,1):
                q = d*(92+26*j)+t*(11+5*j+side*12)-Z*7
                axis = (d*(.14+.066*j) + t*(side*.19-.27)-Z).normalized()
                lathe(q,axis,[(0,9),(10,10),(49,14),(59,13)],
                      [COPPER,BRASS,IVORY] if i%2 else [NAVY,TEAL,SKY],6)


def wheel(c, s):
    d = X*s
    drum(c,d,180,155,GRIP,25,20)
    for rot in radial(10,axis=X):
        box(c+rot@(Z*180),(164,86,29),DARK,9,rot,1)
    ring(c+d*73,d,131,23,26,INK,18)
    drum(c+d*87,d,109,36,TEAL,10,16)
    drum(c+d*107,d,70,22,SUN,6,12)
    bolt(c+d*121,d,37,STEEL)


def cart(assembled=True):
    # A compact, cheerful field rover with chunky treads and a pickup brush.
    box((0,-20,221),(757,918,205),DARK,69)
    box((0,-38,374),(812,917,254),TEAL,88)
    box((0,-38,485),(821,914,92),IVORY,39)
    for s in (-1,1):
        for y in (-320,255):
            if assembled: wheel(V((s*449,y,194.5)),s)
        box((s*407,-45,428),(124,914,76),OCEAN,29)
        box((s*417,-25,466),(124,933,52),SUN,24)
        for y in (-271,-72,127,326):
            bolt((s*410,y,495),Z,17)
    # Intrinsically lit visor and amber beacon.
    box((0,162,576),(670,418,285),SUN,107,seg=3)
    box((0,334,581),(602,148,218),DARK,70,seg=3)
    for s in (-1,1):
        orb((117*s,405,603),(38,17,60),GLOW,12,6)
        orb((s*205,405,559),(42,10,14),CORAL,10,5)
        box((s*300,219,698),(63,119,67),GOLD,23)
    hose([(-44,408,568),(-18,412,549),(18,412,549),(44,408,568)],9,SKY,8)
    drum((0,143,715),Z,71,47,OCEAN,10,16)
    lathe((0,143,727),Z,[(0,63),(35,63),(72,53),(84,32)], [RED,CORAL,LEMON],16)
    # Brass straps hold the bin of freshly lifted grass.
    box((0,-267,531),(654,399,139),OCEAN,29)
    box((0,-256,625),(685,385,113),MINT,21)
    box((0,-256,686),(696,402,44),TEAL,20)
    box((0,-256,708),(610,332,12),MOSS)
    for x in (-243,243):
        box((x,-462,603),(65,26,207),GOLD,9)
        bolt((x,-479,657),-Y,15)
        box((x,-483,421),(112,48,66),RED,15)
        box((x,-505,422),(84,19,32),CORAL,8)
    for i in range(25):
        x,y = -222+(i%5)*113, -375+(i//5)*57
        d = V((.3*sin(i*2),.37*cos(i*3.6),1)).normalized()
        lathe((x,y,680),d,[(0,49),(60,55),(116+48*sin(i*4),6)],
              [FERN,LIME if i%3 else MOSS],5,aspect=.65)
    # Segmented pickup roller, broad guard, and brass end cheeks.
    if assembled: brush(V((0,554,167)))
    box((0,474,289),(1020,266,73),SUN,32)
    for s in (-1,1):
        p = V((s*496,554,167))
        box((s*463,422,216),(98,312,146),TEAL,35)
        drum(p,X,147,93,TEAL,17,20)
        drum(p+X*s*44,X,93,40,DARK,12,16)
        bolt(p+X*s*68,X*s,48)
    for i in range(6):
        x = (i-2.5)*145
        box((x,496,323),(52,162,14),OCEAN,3,Matrix.Rotation(.54,3,'Z'),1)


def post():
    # Travel compressor. The envelope, signal flag and lit intake are visible
    # from across a field. The enamel hood protects the front transfer slot.
    lathe(V(),Z,[(0,256),(54,256),(79,234),(89,178),(133,151),(342,130),
                 (396,158),(411,210)], [DARK,IRON,TEAL,SUN,OCEAN,TEAL,BRASS],20)
    for z,r,w,c in [(106,176,21,BRASS),(158,159,23,DARK),(203,147,13,GLOW),
                    (231,144,13,GLOW),(259,143,13,GLOW),(322,148,37,SUN),(397,222,43,DARK)]:
        drum((0,0,z),Z,r,w,c,5,20)
    for rot in radial(4,math.pi/4):
        box(rot@V((150,0,233)),(32,52,217),OCEAN,9,rot)
        bolt(rot@V((216,0,85)),Z,18,BRASS)
    box((0,0,562),(531,443,315),TEAL,64,seg=3)
    box((0,0,647),(544,456,72),IVORY,28)
    hood = []
    for y,r in [(-208,227),(-178,257),(192,257),(222,227)]:
        hood.append([V((r*cos(i*math.pi/16),y,674+r*sin(i*math.pi/16)))
                     for i in range(16,-1,-1)])
    shell(hood,POPPY)
    drum((0,-204,673),Y,226,42,WINE,13,28)
    drum((0,-222,673),Y,206,28,CORAL,10,28)
    box((0,-226,597),(471,76,245),DARK,31)
    box((0,-267,598),(387,14,138),INK,6)
    for k in (-1,0,1):
        box((0,-277,595+k*39),(335-24*abs(k),11,16),GLOW,5)
    box((0,-289,491),(446,181,52),BRASS,20)
    box((0,-270,719),(491,118,50),SUN,20)
    for s in (-1,1):
        for z in (548,657):
            bolt((s*203,-267,z),-Y,13)
        p = V((s*264,35,545))
        drum(p,X,102,41,DARK,12,20)
        drum(p+X*18*s,X,86,28,SUN,11,20)
        drum(p+X*37*s,X,58,19,OCEAN,6,16)
        for k in (-1,0,1):
            box(p+X*48*s+Z*(22*k),(12,65-abs(k)*14,10),SKY,4)
    # Folded envelope on the front of the hood.
    box((0,-238,801),(162,16,91),IVORY,7)
    hose([(-76,-250,839),(0,-250,791),(76,-250,839)],8,GOLD,6)
    for x in (-148,148):
        box((x,-208,749),(20,82,150),BRASS,9)
    # Raised dispatch flag on the right wall.
    p = V((272,25,646))
    box(p+Z*164,(36,45,321),BRASS,15)
    box(p+Y*79+Z*287,(43,196,108),SUN,19)
    drum(p,X,41,55,TEAL,12,16)
    bolt(p+X*29,X,20)
    # Rear transfer mechanism and vent slots.
    box((0,220,633),(407,56,272),OCEAN,24)
    for k in range(5):
        box((0,247,566+35*k),(310,28,15),MINT,6)
    for s in (-1,1):
        bolt((s*163,243,734),Y,17)
        bolt((s*163,243,535),Y,17)


def brush(p):
    drum(p,X,91,962,DARK,n=24)
    for i,rot in enumerate(radial(10,axis=X)):
        box(p+rot@(Z*106),(951,23,49),GOLD if i%2 else IVORY,7,rot,1)
        for j in range(12):
            box(p+rot@(Z*138)+X*(j*75-414),(61,13,22),GRIP,0,rot,1)


if __name__ == '__main__':
    for name, fn in [('cart',lambda:cart(False)), ('cartL',lambda:wheel(V(),-1)),
                     ('cartR',lambda:wheel(V(),1)), ('cartBrush',lambda:brush(V())), ('post',post)]:
        pack.begin()
        fn()
        pack.capture(name)
    pack.save('specials')
