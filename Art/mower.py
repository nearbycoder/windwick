"""Windwick walk-behind power unit. Run with:
blender -b --factory-startup --python-exit-code 1 -P Art/mower.py

All dimensions below are millimetres. Ground lies at Z=0. The operator looks
toward +Y, the deck's open receiver is on Y=1200, and the two handle tubes
terminate at (+/-310,600,930). Each rotating assembly has its own local origin.
"""
import os
import sys

import bpy
from mathutils import Matrix, Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack
from equipment import (
    X, Y, Z, TAU, sin, cos, shape, shell, drum, lathe, bolt, box, ring, hose,
    GRIP, IRON, STEEL, IVORY, OCEAN, GLOW, GOLD, BRASS, CORAL,
)

PETROL, ENAMEL, EDGE, DEEP = '#085258', '#117B79', '#229894', '#073C42'
SAFFRON, AMBER, RUBBER, METAL, NIGHT = '#F7AC22', '#D66517', '#182128', '#66757D', '#0C161B'
TREAD, BELT, CANVAS = '#263137', '#303E46', '#29343C'
THREAD, SEAM, BRIGHT, SILVER = '#53636D', '#384751', '#FFCB46', '#C9D7D5'
MOTOR = V((0,965,386))
WINDOW = V((-128,708,438))
WHEELS = [V((s*311,814,145)) for s in (-1,1)]


def brace(a,b,w,c,thick=None):
    a,b = V(a),V(b)
    d = b-a
    if thick:
        box((a+b)*.5, (thick,w,d.length), c, min(5,thick*.26), Z.rotation_difference(d))
    else:
        drum((a+b)*.5,d,w/2,d.length,c,n=12)


def rail_sleeve(a,b,t,r,w,color):
    a,b = V(a),V(b)
    drum(a.lerp(b,t),b-a,r,w,color,min(w*.2,2),n=14)


def chute():
    # A fabricated rectangular transition joins the implement to the impeller.
    # At the mating plane there is a 500 x 170 opening with a 20 mm rim.
    def section(y,w,b,t):
        return [V((-w,y,t)),V((w,y,t)),V((w,y,b)),V((-w,y,b))]
    shell([section(*s) for s in [
        (1022,187,91,217),(1132,259,73,267),(1174,262,72,268),
        (1178,270,65,275),(1200,270,65,275),(1200,250,85,255),
        (1180,250,85,255),(1134,246,87,252),(1022,174,103,206)]],
        [PETROL,ENAMEL,DEEP,RUBBER,SAFFRON,AMBER,DEEP,NIGHT],closed=True)
    box((0,1034,156),(382,8,163),NIGHT)
    for x in range(-150,151,50):
        box((x,1048,167),(10,34,130),DEEP,3)
    # Quick-release toggles, safety pins and tie bars.
    for side in (-1,1):
        x=side*222
        box((x,1133,264),(57,83,13),DEEP,5)
        box((x,1137,273),(31,92,12),METAL,4)
        drum((x,1103,282),X,9,51,SILVER,2,10)
        box((x,1136,286),(38,68,14),SAFFRON,5)
        box((x,1158,294),(41,24,11),BRIGHT,4)
        for dx in (-16,16):
            box((x+dx,1170,278),(5,40,9),SILVER,2)
        bolt((side*258,1186,276), Z,6,SILVER)
        bolt((side*267,1179,257), side*X,9,SILVER)
        # Roll-up guard on the outside of the front casting.
        hose([(side*242,979,133),(side*296,1016,137),(side*296,1129,153),
              (side*256,1153,162)],12,METAL,10,23)
    for i in (-1,0,1):
        x = 70*i
        hose([(x-20,1129,268),(x,1150,270),(x+20,1129,268)],5,IVORY,7)


def mowerWheel():
    # A broad, soft shoulder keeps the wheel on the turf. The two rows of
    # alternating raised lugs overlap across the center of the tread.
    lathe(V(),X,[(-43,92),(-43,116),(-37,131),(-23,137),(23,137),(37,131),(43,116),(43,92)],
          [RUBBER,TREAD,RUBBER,RUBBER,RUBBER,TREAD,RUBBER],40)
    for s in (-1,1):
        d=X*s
        for i in range(24):
            rot = Matrix.Rotation(TAU*(i+.20*s)/24,3,'X')
            box(d*18 + rot@(Z*138),(38,26,14),TREAD,3,
                rot@Matrix.Rotation(.39*s,3,'Z'),1)
        ring(d*43,d,117,3,3,BELT,36)
        ring(d*43,d,99,4,4,NIGHT,36)
        lathe(V(),d,[(20,89),(35,95),(44,91),(44,80),(35,73),(35,25)],
              [DEEP,PETROL,EDGE,ENAMEL,PETROL],28)
        for i in range(8):
            rot=Matrix.Rotation(TAU*i/8,3,'X')
            box(d*38+rot@(Z*54),(13,15,53),ENAMEL,4,rot,1)
        drum(d*40,d,39,12,RUBBER,3,18)
        drum(d*46,d,32,11,SAFFRON,3,16)
        bolt(d*51,d,16,SILVER)


def transmission():
    # Sealed reduction drive around the through axle, skid plate and two rails.
    box((0,954,104),(477,323,78),RUBBER,25)
    box((0,840,167),(427,178,149),METAL,37)
    drum((0,814,145),X,37,500,IRON,5,16)
    for side in (-1,1):
        x=side*221
        drum((x,814,145),X,83,53,DEEP,9,22)
        drum((side*245,814,145),X,56,9,RUBBER,6,18)
        box((x,974,146),(57,303,135),PETROL,20)
        box((x,1010,118),(65,281,28),AMBER,7)
        for i in range(6):
            box((side*263,978+i*24,171),(17,12,72),DEEP,4,seg=1)
    box((0,937,214),(516,374,94),PETROL,35,seg=3)
    box((0,939,250),(526,368,55),DEEP,23)
    box((0,941,270),(518,360,49),ENAMEL,20)
    for side in (-1,1):
        x=side*246
        box((x,948,282),(18,265,21),EDGE,8)
        for y in (795,1083):
            bolt((side*235,y,296),Z,8,SILVER)
        # Oil inspection port.
        drum((side*206,791,296),Z,20,12,DEEP,3,14)
        bolt((side*206,791,304),Z,12,SILVER)


def mowerFan():
    # The rotor turns inside the fixed inlet screen.
    drum(V(),Z,31,19,RUBBER,5,20)
    for i in range(11):
        loops=[]
        for j in range(9):
            a=i*TAU/11+j*.055
            r=X*cos(a)+Y*sin(a)
            t=Z.cross(r)
            loops.append([r*(22+j*10)+t*w+Z*h for w,h in
                          ((-11,-7),(16,1),(18,4),(15,7),(-12,-3))])
        shell(loops,[(AMBER,GOLD,BRIGHT,SAFFRON,AMBER)])
    drum(Z*9,Z,24,10,BRASS,3,18)


def motor():
    # Round brushless unit. Raised annular guard, fin stack and visible fan.
    p=MOTOR
    lathe(p,Z,[(-105,122),(-89,143),(-71,143),(-62,129),(-20,129),
               (-11,142),(-4,142),(9,135),(17,124),(17,111),(-19,111),(-21,90)],
          [RUBBER,DEEP,PETROL,METAL,PETROL,AMBER,SAFFRON,BRIGHT,BELT,NIGHT,NIGHT],36)
    for z in (-62,-50,-38,-26):
        ring(p+Z*z,Z,141,6,15,STEEL,32)
    drum(p-Z*19,Z,109,6,NIGHT,n=32)
    for i in range(12):
        a=TAU*i/12
        d=X*cos(a)+Y*sin(a)
        t=Z.cross(d)
        if not i%2:
            bolt(p+d*129-Z*5,Z,7,SILVER)
        hose([p+d*117+Z*17,p+d*101+Z*27,p+d*29+t*10+Z*31],4,BELT,7)
    for r in (54,77,99):
        ring(p+Z*27,Z,r,7,4,GRIP,32)
    drum(p+Z*31,Z,37,12,RUBBER,4,24)
    drum(p+Z*38,Z,30,9,SAFFRON,4,22)
    # Cast three-vane mark.
    for i in range(3):
        a=TAU*i/3
        d=X*cos(a)+Y*sin(a)
        t=Z.cross(d)
        shape('Vane',[p+d*x+t*y+Z*43 for x,y in ((0,0),(9,-9),(25,-2),(15,6))],
              [(0,1,2,3)],DEEP)
    # Twin batteries on slide rails. A pair of release clips lock each pack.
    for s in (-1,1):
        x=s*190
        box((x,948,307),(103,254,39),DEEP,12)
        box((x,949,343),(91,224,79),RUBBER,17,seg=3)
        box((x,947,378),(94,215,23),BELT,10)
        box((x,968,389),(79,156,14),PETROL,6)
        for i in range(6):
            box((x,936+i*17,396),(63,8,6),DEEP,2,seg=1)
        box((x,856,378),(62,45,24),AMBER,6)
        box((x,853,390),(67,33,13),SAFFRON,5)
        for i in (-1,0,1):
            box((x+13*i,853,397),(4,21,3),BRIGHT,1,seg=1)
        box((x,904,397),(57,22,5),NIGHT,2)
        for i in range(4):
            box((x-18+i*12,904,400),(8,13,3),GLOW if i<3 else OCEAN,1,seg=1)
        for side in (-1,1):
            box((x+side*41,1033,356),(12,44,49),METAL,4,seg=1)
            bolt((x+side*38,1033,384),Z,5,SILVER)
    # Small brass toggles indicating the direction of drive.
    for x in (-109,109):
        box((x,808,316),(43,58,44),PETROL,13)
        drum((x,804,338),Z,17,13,SAFFRON,3,14)
        box((x,804,345),(22,5,3),DEEP,1,seg=1)


def mowerFill():
    # The left edge is the pivot so that a local X scale fills the sight glass.
    box((128,34,17),(256,29,6),'#89B743',2)
    for i in range(27):
        x=5+9.3*i
        angle = .55*sin(i*9.34)
        box((x,34+2*cos(i*3),20),(6,14+8*cos(i*6.53),2),
            ('#94C741','#C6E565','#679F38')[i%3],0,Matrix.Rotation(angle,3,'Z'))


def bag_section(y,w,top,bottom):
    corners=[(-w+30,top),(w-30,top),(w,top-29),(w-14,bottom+32),
             (w-49,bottom),(-w+49,bottom),(-w+14,bottom+32),(-w,top-29)]
    return [V((x,y,z)) for x,z in corners]


def catcher():
    # Sheet metal outlet tapers into a rubber collar inside the fabric bag.
    shell([bag_section(726,161,379,165),bag_section(769,162,353,153),
           bag_section(823,120,281,119),bag_section(889,99,245,102)],
          [DEEP,ENAMEL,PETROL])
    # Woven grass box: soft slung base, box pleats, piped seams and two loops
    # hooked into the hinge plates. The panel is closed and sewn at the rear.
    sections=[(294,151,335,162),(315,179,360,132),(364,192,367,121),
              (461,204,379,113),(592,216,394,112),(663,217,402,121),
              (737,219,406,132),(770,206,387,149)]
    loops=[bag_section(*s) for s in sections]
    shell(loops,[(CANVAS,SEAM,CANVAS,BELT,RUBBER,BELT,CANVAS,SEAM)])
    for i in (0,1,3,6):
        hose([p[i] for p in loops],5,THREAD,6)
    for j in (1,3,6):
        hose(loops[j],6,RUBBER,7,loop=True)
    # The rear panel has a bound perimeter and a sewn leaf patch.
    hose(loops[0],5,SEAM,7,loop=True)
    for x in range(-104,105,13):
        box((x,292,249),(2,3,111),SEAM)
    for z in range(194,312,11):
        box((0,291,z),(205,3,2),SEAM)
    box((0,288,256),(139,9,57),BELT,4)
    box((0,283,256),(126,5,46),PETROL,2)
    for s in (-1,1):
        shape('Embroidered leaf', [(s*x,280,z) for x,z in
              ((2,241),(2,260),(9,268),(23,270),(19,255))],[(0,1,2,3,4)],IVORY)
        for i in range(2):
            box((s*(38+10*i),280,256),(5,2,21),SAFFRON,0,Matrix.Rotation(.4,3,'Y'))
        for z in (185,327):
            box((s*84,290,z),(44,8,12),AMBER,3)
    # Top mesh follows the slope of the cloth, bounded by broad webbing.
    for y in range(364,662,11):
        z=367+(y-364)*.116
        w=144+(y-364)*.064
        box((0,y,z+1),(w*2,3,2),SEAM)
    for i in range(-18,19):
        a=V((i*7.8,364,369))
        b=V((i*8.9,663,404))
        box((a+b)*.5,(2.3,2.8,(a-b).length),SEAM,0,Z.rotation_difference(b-a))
    for s in (-1,1):
        hose([(s*144,364,369),(s*166,663,404),(s*161,724,408)],6,RUBBER,7)
        # Reinforced binding, mesh strips down both flanks.
        for y in range(380,648,16):
            w=192+(y-364)*.086
            brace((s*(w-11),y,163),(s*w,y,326),3,SEAM,3)
        for z in range(175,322,18):
            x=184+(z-175)*.074
            brace((s*x,370,z),(s*(x+23),650,z),3,SEAM,3)
        # Spring-loaded clasps and support arms.
        box((s*208,727,344),(40,77,116),DEEP,9)
        brace((s*213,729,366),(s*240,860,251),25,METAL,17)
        drum((s*218,740,366),X,29,37,RUBBER,6,14)
        bolt((s*239,740,366),s*X,14,SILVER)
        box((s*211,719,403),(32,49,29),AMBER,9)
        box((s*210,716,416),(39,42,14),SAFFRON,5)
        # Narrow handle folds flat along the lid during use.
        box((s*83,568,395),(30,59,15),RUBBER,6)
        bolt((s*84,551,403),Z,5,SILVER)
    hose([(-83,569,394),(-83,610,421),(83,610,421),(83,569,394)],12,BELT,9,23)
    drum((0,610,421),X,14,112,RUBBER,4,14)
    box((0,716,407),(391,134,47),PETROL,14,seg=3)
    box((0,739,433),(359,86,18),EDGE,8)
    box((0,742,443),(305,61,16),RUBBER,7)
    box((0,742,451),(270,38,6),NIGHT,2)
    for i in range(-4,5):
        box((i*32,718,452),(3,8,2),IVORY if i<4 else CORAL)
    for s in (-1,1):
        bolt((s*165,741,444),Z,7,SILVER)
    for x in (-100,100):
        box((x,631,399),(52,27,8),SEAM,3)
        for i in range(3):
            box((x-16+i*16,631,403),(7,19,1),SAFFRON,0,Matrix.Rotation(.46,3,'Z'))


def handles():
    for s in (-1,1):
        d=X*s
        c=V((s*255,935,321))
        box((s*245,949,284),(41,93,109),DEEP,19)
        drum(c,d,48,49,METAL,7,18)
        drum(c+d*25,d,38,21,SAFFRON,5,16)
        drum(c+d*37,d,26,12,NIGHT,3,16)
        bolt(c+d*45,d,13,SILVER)
        # A folding strut carries handle loads to the forward edge of the deck.
        a=V((s*257,1062,246))
        b=V((s*294,884,496))
        brace(a,b,31,DEEP,18)
        drum(a,d,28,35,ENAMEL,6,16)
        bolt(a+d*21,d,11,SILVER)
        clip=V((s*272,988,353))
        brace(clip,clip+V((0,-58,83)),11,AMBER,19)
        drum(b,d,27,39,METAL,4,16)
        bolt(b+d*22,d,11,BRASS)
        # Upright 28 mm tubular rails. The control assembly continues the
        # final straight at 45 degrees from (±310,600,930).
        knee=V((s*310,864,666))
        end=V((s*310,600,930))
        path=[c,V((s*276,896,394)),V((s*308,876,562)),knee,end]
        hose(path,14,METAL,14,58)
        rail_sleeve(path[0],path[1],.54,19,69,PETROL)
        rail_sleeve(path[0],path[1],.76,20,12,SAFFRON)
        rail_sleeve(knee,end,.42,16,97,DEEP)
        rail_sleeve(knee,end,.29,17,8,BRASS)
        rail_sleeve(knee,end,.54,17,9,BRASS)
        # Jacketed Bowden cables follow the inside edge of the handle.
        wire_offset=V((-s*18,4,7))
        for j in range(2 if s==1 else 1):
            shift=wire_offset+V((0,7*j,-8*j))
            hose([(s*(196-33*j),813,294),(s*(196-33*j),841,373),
                  path[1]+shift, path[2]+shift,knee+shift,end+shift],
                 4.5 if j==0 else 3.5, RUBBER if j==0 else AMBER,7,34)
            drum((s*(196-33*j),813,305),Z,10,19,BELT,3,10)
        for a,b,t in ((path[1],path[2],.93),(knee,end,.185),(knee,end,.85)):
            p=a.lerp(b,t)
            rail_sleeve(a,b,t,16,13,RUBBER)
            box(p+wire_offset*.84,(19,17,21),BELT,4)
            bolt(p+wire_offset-X*s*9,-d,4,SILVER)


def mower():
    chute()
    transmission()
    motor()
    catcher()
    handles()


def assembled():
    """Convenience scene for the shared handle, deck and head fit check."""
    mower()
    for build,p in [(mowerWheel,x) for x in WHEELS]+[(mowerFan,MOTOR),(mowerFill,WINDOW)]:
        before=set(bpy.context.scene.objects)
        build()
        for obj in set(bpy.context.scene.objects)-before:
            obj.location=p*.001


if __name__=='__main__':
    for build in (mower,mowerWheel,mowerFan,mowerFill):
        pack.begin()
        build()
        pack.capture(build.__name__)
    pack.save('mower')
