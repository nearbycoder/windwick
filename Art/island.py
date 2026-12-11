"""Build the coastal landmarks for Windwick.

Run from the repository root with blender -b --factory-startup -P Art/island.py.
Units are metres. The front of a building looks down Blender -Y.
"""
import math
import os
import sys
from contextlib import contextmanager
from math import cos, sin, pi, tau

import bpy
from mathutils import Matrix, Vector, Euler

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

# Painted enamel, brass and chalk. Adjacent swatches also tint structural shadows.
chalk = "FFF0CA"
cream = "F7DDA7"
ochre = "E7B16B"
red = "E74832"
scarlet = "FF6740"
brick = "B72E2A"
oxblood = "832B35"
deep = "132D3B"
iron = "204154"
blue = "316177"
teal = "137A81"
lagoon = "20B4AD"
mint = "75DFCD"
glass = "63C2CF"
shine = "D0F6DF"
gold = "F4AD3F"
sun = "FFDA66"
light = "FFF5A3"
brass = "BD7230"
oak = "A85932"
wood = "C37B43"
pine = "E29B52"
walnut = "693934"
rope = "E8B265"
leaf = "387945"
lime = "9FCB4F"
stone = "656D77"

# A local transform stack lets repeated components stay in their own coordinates.
I = Matrix.Identity(4)
M = I
vertices = []
faces = []
colors = []


@contextmanager
def at(p=(0, 0, 0), rot=(0, 0, 0), scale=1):
    global M
    old = M
    R = Euler(rot).to_matrix() if isinstance(rot, tuple) else rot
    M = M @ Matrix.Translation(p) @ R.to_4x4() @ Matrix.Scale(scale, 4)
    try:
        yield
    finally:
        M = old


def poly(points, polygons, c):
    o = len(vertices)
    vertices.extend(M @ Vector(v) for v in points)
    faces.extend(tuple(i+o for i in f) for f in polygons)
    colors.extend([c] * len(polygons) if isinstance(c, str) else c)


def loft(rings, c, caps=True):
    """Join matching counterclockwise rings, lowest first."""
    n = len(rings[0])
    fs = []
    cs = []
    for j in range(len(rings)-1):
        for i in range(n):
            a = j*n + i
            b = j*n + (i+1) % n
            fs.append((a, b, b+n, a+n))
            cs.append(c if isinstance(c, str) else c[j])
    if caps:
        fs.extend([tuple(reversed(range(n))), tuple(range((len(rings)-1)*n, len(rings)*n))])
        cs.extend([cs[0], cs[-1]])
    poly([p for ring in rings for p in ring], fs, cs)


def lathe(profile, c, n=16, caps=True):
    loft([[(r*cos(tau*i/n), r*sin(tau*i/n), z) for i in range(n)]
          for z, r in profile], c, caps)


def cyl(p, r, h, c, n=12, bevel=0):
    with at(p):
        w = h/2
        if bevel:
            b = min(bevel, 0.9*w, 0.95*r)
            lathe([(-w, r-b), (b-w, r), (w-b, r), (w, r-b)], c, n)
        else:
            lathe([(-w, r), (w, r)], c, n)


def ring(p, radius, tube, c, n=16, sides=6):
    with at(p):
        lathe([(tube*sin(tau*i/sides), radius+tube*cos(tau*i/sides))
               for i in range(sides+1)], c, n, False)


def rect(x, y, z, b=0):
    if not b:
        return [(-x,-y,z), (x,-y,z), (x,y,z), (-x,y,z)]
    return [(-x+b,-y,z), (x-b,-y,z), (x,-y+b,z), (x,y-b,z),
            (x-b,y,z), (-x+b,y,z), (-x,y-b,z), (-x,-y+b,z)]


def box(p, size, c, b=0):
    x, y, z = (s/2 for s in size)
    with at(p):
        if b:
            b = min(0.94*x, 0.94*y, 0.94*z, b)
            loft([rect(x-b, y-b,-z, b*.14), rect(x, y, b-z, b), rect(x, y, z-b, b),
                  rect(x-b, y-b, z, b*.14)], c)
        else:
            loft([rect(x, y, -z), rect(x, y, z)], c)


def link(a, b, width, c, depth=None, n=8):
    """A square timber if depth is given, a rod otherwise."""
    a, b = Vector(a), Vector(b)
    d = b-a
    with at((a+b)*.5, d.to_track_quat('Z', 'Y').to_matrix()):
        if depth:
            box((0,0,0), (width, depth, d.length), c)
        else:
            cyl((0,0,0), width, d.length, c, n)


def panel(p, r, d, c, n=16, b=0):
    """A circular face pointing out of a front wall."""
    with at(p, (pi/2,0,0)):
        cyl((0,0,0), r, d, c, n, b)


def radial(n, phase=0):
    for i in range(n):
        yield (0, 0, phase+tau*i/n)


def port(p, r, rim=gold, pane=glass):
    with at(p):
        panel((0,0,0), r, .09, iron)
        panel((0,-.05,0), .87*r, .06, rim)
        panel((0,-.08,0), .67*r, .05, pane)
        box((0,-.11,.16*r), (.9*r,.015,.12*r), shine)
        box((0,-.11,-.2*r), (.5*r,.014,.08*r), mint)


def window(p, shutters=True, garden=False):
    with at(p):
        box((0,0,0), (1.19,.08,1.44), oak)
        box((0,-.04,0), (1.1,.12,1.34), chalk)
        box((0,-.111,0), (.92,.03,1.18), iron)
        for side in (-1,1):
            for i in (-1,1):
                box((side*.225,-.134,i*.295), (.391,.02,.525), glass if i>0 else blue)
                box((side*.225,-.151,i*.295+.16), (.31,.02,.046), shine if i>0 else glass)
            if shutters:
                x = side*.797
                box((x,-.065,0), (.448,.14,1.37), teal)
                for i in range(7):
                    box((x,-.144,-.52+i*.17), (.36,.06,.12), lagoon)
                for z in (-.502,.502):
                    box((side*.674,-.184,z), (.18,.056,.058), iron)
        box((0,-.141,0), (.06,.04,1.2), chalk)
        box((0,-.144,0), (.95,.04,.064), chalk)
        box((0,-.112,.72), (1.31,.32,.13), cream)
        box((0,-.112,-.72), (1.32,.32,.14), cream)
        if garden:
            box((0,-.277,-.688), (1.19,.34,.28), brick, .035)
            box((0,-.28,-.576), (1.24,.38,.096), scarlet)
            for i in range(8):
                x = -.49+.14*i
                top = -.403+.072*sin(i*3.8)
                link((x,-.25,-.58), (x-.065,-.29,top), .085, leaf if i%2 else lime, n=5)
                panel((x,-.345,top), .086, .155, (sun,red,chalk)[i%3], 6)


def door(p):
    with at(p):
        box((0,0,1.075), (1.35,.12,2.15), oak)
        box((0,-.07,1.034), (1.15,.09,2.07), deep)
        for i in range(6):
            box((-.457+.183*i,-.129,.989), (.174,.042,1.964), teal if i%2 else "17757F")
        for z in (.18,1.843):
            box((0,-.164,z), (1.06,.06,.108), lagoon)
        port((0,-.154,1.363), .313)
        panel((.349,-.191,.78), .057, .13, gold, 8)
        box((0,-.086,2.14), (1.52,.32,.17), cream)
        box((0,-.21,.061), (1.55,.61,.128), stone, .035)
        box((0,-.29,.132), (1.43,.46,.08), cream)
        box((-.78,-.12,1.85), (.09,.24,.344), iron)
        cyl((-.78,-.26,1.689), .105, .31, sun, 8)
        cyl((-.78,-.26,1.51), .119, .055, iron, 8)
        with at((-.78,-.26,1.85)):
            lathe([(-.03,.162), (.096,.061)], iron, 8)


def cottage(keeper=False):
    w, d = (4.18,3.54) if keeper else (4.8,4.41)
    h = 2.81
    peak = 1.58
    s = w/2
    box((0,0,h*.5), (w,d,h), chalk, .055)
    box((0,0,.193), (w+.1,d+.1,.39), stone)
    box((0,0,.41), (w+.12,d+.12,.076), cream)
    # Symmetrical gables and a seam roof, with a darker drip edge.
    with at((0,0,h), (pi/2,0,0)):
        loft([[(-s, -.1, y), (s, -.1, y), (0, peak, y)] for y in (-d/2,d/2)], cream)
    slope = math.atan(peak/s)
    length = math.hypot(peak,s)
    for side in (-1,1):
        for end in (-1,1):
            box((side*(s-.087),end*(d/2-.072),h/2), (.19,.19,h), cream)
        with at((0,0,h+peak+.015), (0,side*slope,0)):
            mid = side*(length/2+.141)
            box((mid,0,0), (length+.39,d+.76,.205), walnut)
            box((mid,0,.118), (length+.384,d+.75,.142), brick)
            for i in range(7):
                x = side*(length+.324)/7*(i+.52)
                box((x,0,.24-i*.009), ((length+.316)/7+.018,d+.8,.095),
                    (red,"D63C2C",scarlet,red)[i%4])
            for j in range(12):
                y = ((j/11)-.5)*(d+.739)
                box((mid,y,.244), (length+.381,.055,.104), "EB5032")
            for end in (-1,1):
                box((mid,end*(d/2+.412),.038), (length+.424,.147,.236), chalk)
    link((0,-d/2-.488,h+peak+.25),(0,d/2+.488,h+peak+.25), .134, brick, n=10)
    for end in (-1,1):
        panel((0,end*(d/2+.501),h+peak+.036),.134,.048,brick,10)
    with at((0,-d/2,0)):
        box((0,-.09,h-.039), (w,.147,.185), oak)
        port((0,-.044,h+.531), .293, teal)
        door((-.82,0,0))
        window((.94,0,1.501), True, True)
        with at((-.845,-.24,2.396), (.27,0,0)):
            box((0,0,0), (1.88,.799,.123), brick)
            for i in range(8):
                box((-.818+.233*i,0,.071), (.22,.802,.065), red if i%2 else scarlet)
    for side in (-1,1):
        if side==1 or not keeper:
            with at((side*s,0,1.52), (0,0,side*pi/2)):
                window((0,0,0), True, side==1)
    with at((0,d/2,1.49), (0,0,pi)):
        window((0,0,0))
    box((1.24,d*.235,h+1.118), (.668,.735,2.497), brick, .047)
    for i in range(4):
        box((1.24,d*.235,h+1.454+i*.231), (.68,.753,.046), red)
    box((1.24,d*.235,h+2.301), (.81,.86,.221), cream, .054)
    box((1.24,d*.235,h+2.411), (.51,.655,.043), walnut)


def railing(r, z, count, height=.78):
    for az in radial(count):
        with at((0,0,z), az):
            cyl((0,-r,height/2), .045, height, iron, 7)
            cyl((0,-r,height), .065, .094, gold, 7)
            for h in (.34*height, height-.059):
                link((0,-r,h), (r*sin(tau/count),-r*cos(tau/count),h), .032, iron, n=5)


def lighthouse():
    with at((2.236,-.634,0)):
        cottage(True)
    with at((-1.65,.48,0)):
        # The slight flare at each end helps the silhouette read through sea mist.
        lathe([(0,2.59),(.38,2.575),(.54,2.445),(.61,2.434),(2.816,2.128),
               (5.065,1.948),(7.591,1.745),(9.743,1.582),(10.042,1.608)],
              [stone,blue,cream,cream,red,chalk,red,brick], 32)
        for z, radius, paint in ((.633,2.445,cream),(2.76,2.143,chalk),
                                 (5.07,1.95,brick),(7.61,1.75,cream)):
            cyl((0,0,z), radius+.026, .078, paint, 32)
        for z, y, angle in ((1.54,2.326,0), (3.84,2.05,-.452),
                            (6.36,1.859,.133), (8.684,1.667,-.341)):
            with at(rot=(0,0,angle)):
                port((0,-y,z), .388, cream)
            with at(rot=(0,0,angle+pi)):
                port((0,-y,z), .306, cream)
        with at(rot=(0,0,-1.38)):
            door((0,-2.416,0))
        for az in radial(16,pi/16):
            with at(rot=az):
                link((0,-1.511,9.202), (0,-2.202,10.243), .113, brick, .18)
                box((0,-1.854,10.02), (.157,.761,.194), brick)
        lathe([(9.806,1.599),(10.115,1.894),(10.263,2.25),(10.355,2.424),
               (10.519,2.424),(10.593,2.368)], [brick,cream,iron,iron,blue], 32)
        railing(2.294,10.59,22,.857)
        lathe([(10.572,1.456),(11.094,1.448),(11.183,1.575),(11.318,1.575),
               (11.431,1.391)], [chalk,blue,iron,brass], 24)
        # Five concentric lens belts catch alternating highlights.
        cyl((0,0,12.15), 1.087, 1.588, "FFBF40", 24)
        for i in range(5):
            with at((0,0,11.44+i*.29)):
                lathe([(0,1.093),(.11,1.192),(.191,1.196),(.293,1.096)],
                      [gold,light,sun], 24)
        for az in radial(12,pi/12):
            with at(rot=az):
                cyl((0,-1.343,12.15), .064, 1.611, iron, 6)
                cyl((0,-1.344,11.495), .096, .213, brass, 6)
        lathe([(12.87,1.466),(12.988,1.705),(13.14,1.773),(13.256,1.735),
               (13.334,1.449),(13.64,1.209),(13.981,.727),(14.132,.23)],
              [iron,oxblood,red,scarlet,brick,red,scarlet], 24)
        for az in radial(12):
            with at(rot=az):
                link((0,-1.573,13.277), (0,-1.213,13.661), .037, "FA5933", n=5)
                link((0,-1.213,13.661), (0,-.25,14.154), .036, "FA5933", n=5)
        lathe([(14.065,.256),(14.28,.262),(14.33,.118),(14.47,.19),
               (14.62,.095),(15.28,.021)], [brick,gold,brass,gold,iron], 12)
        link((-.65,0,14.918), (.627,0,14.918), .037, gold)
        with at((0,0,14.918), (pi/2,0,0)):
            loft([[(-.818,0,y),(-.467,-.175,y),(-.467,.175,y)] for y in (-.04,.04)], gold)
            loft([[(.304,-.175,y),(.665,-.212,y),(.548,0,y),(.663,.212,y),(.304,.175,y)]
                  for y in (-.035,.035)], gold)


def mill():
    with at(rot=(0,0,pi/8)):
        lathe([(0,2.379),(.61,2.349),(.723,2.197),(2.836,2.022),
               (3.095,1.949),(6.865,1.562),(7.244,1.639)],
              [stone,cream,chalk,oak,cream,walnut], 8)
    with at((0,-2.053,0)):
        door((0,0,0))
    for z, r in ((.744,2.242),(2.878,2.128),(3.036,2.042),(5.172,1.811),(7.06,1.697)):
        with at(rot=(0,0,pi/8)):
            cyl((0,0,z), r, .155, oak, 8)
    for az in radial(8, pi/8):
        with at(rot=az):
            link((0,-2.201,.715),(0,-1.612,7.177), .144, wood, .13)
            for z,r,dz in ((3.048,2.011,2.09),(5.136,1.794,1.94)):
                link((0,-r,z), (.707*(r-.212),-.707*(r-.212),z+dz), .074, oak, .111)
                link((0,-(r-.212),z+dz), (.707*r,-.707*r,z), .074, oak, .111)
    for az in radial(4):
        with at(rot=az):
            port((0,-1.802,4.112), .451, chalk)
    for side in (-1,1):
        with at((side*1.998,0,1.59), (0,0,side*pi/2), .78):
            window((0,0,0))
    for i in range(5):
        with at((0,0,7.128+i*.383)):
            r = 2.26-.382*i
            lathe([(0,r),(.09,r),(.457,r-.516)],
                  [oxblood, (red,brick,red,"D43224",scarlet)[i]], 20)
    lathe([(8.971,.644),(9.371,.215),(9.518,.136),(9.633,.212),
           (9.774,.14),(10.193,.027)], [red,brick,brass,sun,iron], 12)
    panel((0,-1.68,6.75), .565, .472, walnut, 12)
    panel((0,-1.961,6.75), .312, .359, iron, 12)


def sails():
    # The axle is long enough to keep the blade tips clear of the door canopy.
    panel((0,-.245,0),.263,.891,iron,12)
    with at((0,-.684,0)):
        rotor()


def rotor():
    for i in range(4):
        with at(rot=(0,i*pi/2,0)):
            box((0,0,2.47), (.168,.184,5.121), oak, .029)
            link((0,0,1.439), (.992,0,5.034), .078, wood, .094)
            # Bowed canvas with a narrow crimson tip and exposed timber spars.
            for j in range(9):
                f = j/9
                z = 1.43 + 3.555*f
                w = .15+.821*f
                if j%2==0:
                    box((w*.43,-.045,z), (w+.281,.104,.085), wood)
                with at((0,-.107,z)):
                    def strip(k):
                        v=k*3.555/9
                        x=w+k*.821/9
                        return [(0,0,v), (.5*x,-.106,v), (x,0,v)]
                    a,b=strip(0),strip(1)
                    col=red if j==7 else (chalk if j%2 else cream)
                    poly(a+b, [(0,1,4,3),(1,2,5,4),(3,4,1,0),(4,5,2,1)], col)
            box((.411,-.134,5.013), (1.331,.103,.097), pine)
            box((0,0,.888), (.205,.215,.154), gold)
            link((0,.06,.75),(0,.06,3.702), .035, brass, n=5)
    panel((0,0,0), .514, .446, iron, 16,.061)
    panel((0,-.245,0), .36, .164, red, 16,.046)
    panel((0,-.349,0), .219, .163, gold, 8,.036)


def fence():
    for x in (-1.424,1.424):
        with at((x,0,0), (0,.017 if x<0 else -.016,0)):
            box((0,0,.529), (.169,.195,1.11), wood,.021)
            box((0,0,1.091), (.177,.199,.122), cream,.019)
            box((0,0,.122), (.187,.211,.264), iron)
            for z in (.944,.991):
                cyl((0,0,z),.134,.037,rope,8)
    for i,z in enumerate((.413,.792)):
        with at((0,.105,z),(0,.011-i*.022,0)):
            box((0,0,0), (2.983,.096,.198), (pine,cream)[i],.015)
            for side in (-1,1):
                panel((side*1.319,-.05,0), .03, .032, iron, 6)
    for side in (-1,1):
        link((1.365*side,.142,.202),(.672*side,.142,.832), .086, oak,.075)


def pennant(length, height, c, wave=.087):
    points = []
    panels = []
    stripes = []
    for i in range(13):
        t = i/12
        x = t*length
        y = wave*sin(tau*t*1.1)
        z = .069*sin(t*5.16)
        h = .5*height*(1-.45*t)
        for j in range(4):
            points.append((x,y+.03*j*t,z+(j/1.5-1)*h))
        if i:
            for j in range(3):
                a = (i-1)*4+j
                panel_face=(a,a+4,a+5,a+1)
                panels.extend((panel_face, panel_face[::-1]))
                stripes.extend([chalk if i in (3,4) or j==1 else c]*2)
    poly(points,panels,stripes)


def flag():
    cyl((0,0,1.092), .041, 2.182, wood, 10)
    for z in (.11, .29, 1.609, 2.113):
        cyl((0,0,z), .061,.091, iron, 8)
    cyl((0,0,2.197), .081,.143,gold,10,.043)
    cyl((0,0,.149),.116,.295,blue,8)
    with at((.04,0,1.864)):
        pennant(.862,.493,red)
    link((.045,0,2.024),(.087,0,.796), .013, rope, n=5)
    box((.043,0,.767),(.174,.075,.056),iron)


def relay():
    lathe([(0,.581),(.127,.58),(.194,.487),(.249,.468),(.338,.422),
           (.837,.302),(.983,.376),(1.064,.538),(1.136,.554),(1.199,.495)],
          [iron,blue,brass,gold,teal,lagoon,brass,iron,gold],16)
    for angle in radial(8):
        with at(rot=angle):
            link((0,-.461,.249),(0,-.316,.906),.048,iron,n=6)
    # Four vanes and a suspended prismatic core.
    lathe([(1.184,.182),(1.353,.303),(1.671,.345),(1.974,.304),
           (2.112,.186)], [gold,sun,light,sun],10)
    for angle in radial(4,pi/4):
        with at(rot=angle):
            cyl((0,-.446,1.677),.041,.996,brass,8)
            for z in (1.238,2.066):
                cyl((0,-.446,z),.064,.134,gold,8)
            link((0,-.536,1.056),(0,-.683,1.633), .064, teal, .082)
            link((0,-.528,2.181),(0,-.683,1.633), .064, teal, .082)
            cyl((0,-.68,1.669),.058,.136,gold,6)
    for z in (1.344,1.966):
        ring((0,0,z),.428,.016,gold,16,5)
    lathe([(2.086,.471),(2.131,.562),(2.225,.573),(2.284,.475),(2.43,.286),
           (2.487,.14),(2.572,.12),(2.701,.04)], [gold,brass,lagoon,teal,blue,gold,sun],16)
    port((0,-.369,.561),.146,gold,mint)


def press():
    box((0,0,.202), (2.179,1.476,.298),iron,.076)
    box((0,.045,.708),(2.127,1.37,1.012),teal,.127)
    box((0,.113,1.169),(2.259,1.267,.251),lagoon,.059)
    box((0,.242,1.482),(1.815,.915,.549),cream,.135)
    box((0,.274,1.715),(1.905,1.001,.203),red,.071)
    for i in range(7):
        box((-.456+.152*i,.341,1.812), (.071,.536,.037),brick)
    # Intake hood, recessed drums, lip and high contrast direction marks.
    box((0,-.634,.88), (1.575,.205,.864),iron,.067)
    box((0,-.746,.891), (1.39,.048,.656),deep)
    for i in range(10):
        box((-.607+.135*i,-.774,.879), (.047,.052,.549),blue)
    for z in (.677,1.107):
        link((-.721,-.832,z),(.721,-.832,z), .087,brass,n=10)
        for i in range(11):
            x = -.627+i*.124
            link((x,-.832,z),(x+.06,-.832,z), .104, gold,n=8)
    with at((0,-.985,.521),(.189,0,0)):
        box((0,0,0), (1.632,.579,.142),brass,.045)
        box((0,-.282,.012), (1.622,.091,.136),gold,.031)
        box((0,-.017,.068),(1.414,.39,.028),oak)
    for side in (-1,1):
        with at((side*.774,-.944,.821),(.188,0,side*.073)):
            box((0,0,0), (.163,.482,.657), gold,.039)
            box((0,-.223,.008), (.189,.117,.708),sun,.041)
        for z in (.212,1.083):
            panel((side*.926,-.679,z),.048,.053,cream,8)
        box((side*.976,-.554,.737),(.205,.338,.909),lagoon,.061)
        for z in (.549,.695,.84):
            box((side*.965,-.731,z),(.134,.057,.065), iron)
        box((side*.846,-.407,.134),(.377,.727,.246),deep,.062)
        # Radiator fluting on both end cheeks.
        with at((side*1.069,0,.709),(0,0,side*pi/2)):
            box((0,0,0), (.815,.048,.692),iron,.021)
            for i in range(6):
                box((-.305+.122*i,-.045,0),(.064,.061,.549),lagoon)
    box((0,-.303,1.479), (1.379,.281,.492),teal,.072)
    box((0,-.451,1.484),(1.234,.079,.336),iron,.034)
    for j in (-1,0,1):
        with at((.385*j,-.492,1.485),(pi/2,0,0)):
            loft([[(-.158,.036,z), (0,-.104,z), (.158,.036,z),
                   (.158,.121,z), (0,-.019,z), (-.158,.121,z)]
                  for z in (-.007,.015)], sun)
    # Service side: a brass handwheel on a blue axle.
    with at((1.152,-.092,.898), (0,0,pi/2)):
        panel((0,-.041,0),.207,.265,iron,12)
        panel((0,-.156,0),.136,.147,gold,10)
        with at((0,-.17,0),(pi/2,0,0)):
            ring((0,0,0),.426,.063,gold,24,6)
            for r in radial(6):
                with at(rot=r):
                    box((0,.232,0),(.076,.342,.087),brass)
        panel((0,-.248,0),.085,.055,cream,6)
        panel((0,-.317,.425),.058,.309,oak,8)
    with at((-.763,.277,1.829)):
        cyl((0,0,.047),.135,.095,iron)
        cyl((0,0,.151),.098,.231,sun,12,.049)
    with at((.811,.419,1.821)):
        cyl((0,0,.184),.107,.555,iron)
        cyl((0,0,.374),.123,.057,gold)
        cyl((0,0,.456),.144,.085,blue)
        cyl((0,0,.504),.086,.024,deep)
    # Curved elbow pipe at the opposite edge.
    points=[(-1.05,-.289,.467),(-1.218,-.289,.467),(-1.268,-.289,.531),
            (-1.268,-.289,1.214),(-1.197,-.289,1.32),(-.82,-.289,1.334)]
    for a,b in zip(points, points[1:]):
        link(a,b,.079,brass)
    for z in (.594,1.179):
        cyl((-1.262,-.289,z),.099,.101,gold,8)
    box((0,.74,.713),(1.708,.068,.683),lagoon,.031)
    for i in range(5):
        box((0,.802,.496+i*.11), (1.379,.085,.058),blue)


def boat():
    # Paired sheer curves give the hull a deep bow and a low working stern.
    half = [(0,3.213),(-.618,2.523),(-.964,1.517),(-1.071,.498),
            (-1.058,-1.715),(-.91,-2.658),(-.656,-2.837)]
    path = half+[(-x,y) for x,y in reversed(half[1:])]
    def hull(s, h):
        return [(s*x,s*y,h+max(0,y-.535)**2*.069) for x,y in path]
    loft([hull(.62,-.675),hull(.935,-.117),hull(1,.36),hull(1,.49),
          hull(1.047,.574),hull(1.047,.663),hull(.976,.677)],
         [brick,teal,chalk,wood,oak,oak],caps=False)
    # Cross-boat strips follow the rise at the bow without cutting through the cabin.
    n = len(path)
    deck = [(0,1,n-1)]+[(j,j+1,n-j-1,n-j) for j in range(1,len(half)-1)]
    poly(hull(.976,.677),deck,pine)
    poly(hull(.62,-.675),[f[::-1] for f in deck],brick)
    with at((0,1.493,.75),(.164,0,0)):
        box((0,0,0),(.852,.784,.161),oak,.046)
        box((0,0,.095),(.764,.694,.082),cream,.031)
    cyl((0,2.41,1.015),.079,.287,iron,8)
    cyl((0,2.41,1.142),.143,.068,blue,8)
    link((0,3.207,1.064),(0,3.207,1.513),.033,iron)
    for side in (-1,1):
        for y in (-1.731,-.477,.766):
            with at((side*1.09,y,.488),(0,0,side*pi/2)):
                cyl((0,0,-.057),.115,.516,cream,8,.087)
                cyl((0,0,.071),.121,.058,blue,8)
                cyl((0,0,.228),.033,.24,rope,6)
        link((side*.957,.823,.693),(side*.889,1.557,1.075), .029,iron)
        link((side*.889,1.557,1.075),(0,3.207,1.513), .033,iron)
        link((side*.889,1.557,.726),(side*.889,1.557,1.075), .029,iron)
    box((0,-.12,1.032),(1.666,1.822,.824),cream,.093)
    box((0,-.072,1.691),(1.595,1.751,.777),blue,.061)
    for i in (-1,1):
        for j in (-1,1):
            box((i*.749,j*.828-.072,1.671),(.146,.146,.833),chalk)
            box((i*.34,j*.882-.072,1.701),(.571,.042,.515),glass)
            box((i*.34,j*.904-.072,1.849),(.449,.017,.045),shine)
            box((i*.799,j*.377-.072,1.7),(.037,.636,.504),glass)
            box((i*.83,j*.377-.072,1.85),(.042,.461,.052),shine)
        box((i*.82,-.076,1.326),(.11,1.898,.125),chalk)
    box((0,-.072,2.069),(1.867,2.063,.19),red,.064)
    box((0,-.072,2.177),(1.729,1.958,.094),scarlet)
    with at((0,-1.139,1.315), (pi/2,0,0)):
        ring((0,0,0),.314,.089,red,24)
        for angle in radial(4):
            with at(rot=angle):
                link((-.072,.315,0),(.072,.315,0), .095, chalk)
    cyl((.415,-.581,2.507),.171,.703,iron)
    cyl((.415,-.581,2.779),.181,.082,red)
    cyl((0,.262,3.135),.052,2.146,wood)
    cyl((0,.262,4.224),.088,.179,sun)
    link((-.738,.262,3.632),(.738,.262,3.632),.039,chalk)
    for i in (-1,1):
        link((i*.719,.262,3.632),(i*.83,-.95,2.186), .022,rope,n=5)
    with at((0,.262,3.937),(0,0,-pi/2)):
        pennant(.705,.327,red)
    for x,y in ((.328,-1.784),(-.329,-2.08)):
        box((x,y,.926),(.571,.576,.514),wood,.049)
        for z in (.784,1.105):
            box((x,y,z),(.584,.59,.09),rope)


def make_mesh(name, build):
    import pack
    vertices.clear()
    faces.clear()
    colors.clear()
    build()
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    palette = {c: i for i,c in enumerate(dict.fromkeys(colors))}
    for c in palette:
        mesh.materials.append(bpy.data.materials.get(c) or pack.mat(c, c))
    for face,c in zip(mesh.polygons, colors):
        face.material_index = palette[c]
    assert len(mesh.polygons) == len(colors)
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    return obj


models = [lighthouse, mill, sails, press, relay, fence, flag, boat, cottage]
if __name__ == '__main__':
    import pack
    for build in models:
        pack.begin()
        make_mesh(build.__name__, build)
        pack.capture(build.__name__)
    pack.save("island")
