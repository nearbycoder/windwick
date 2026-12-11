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


def sash(p,w,h,paint='C7BFA9'):
    """Recessed masonry reveal, painted timber sash and divided lights."""
    with at(p):
        box((0,0,0),(w+.19,.238,h+.246),'8B8373',.014)
        box((0,-.121,0),(w+.091,.093,h+.138),paint,.011)
        box((0,-.174,0),(w,.039,h),'243D47')
        for side in (-1,1):
            for top in (-1,1):
                x=side*.247*w
                z=top*.249*h
                box((x,-.196,z),(.431*w,.019,.428*h),
                    '62848A' if top>0 else '355761')
                if top>0:
                    box((x,-.21,z+.132*h),(.403*w,.009,.031*h),'9DAFA7')
        box((0,-.218,0),(.049,.056,h+.019),paint)
        box((0,-.221,0),(w+.041,.062,.053),paint)
        box((0,-.133,-h*.5-.095),(w+.249,.338,.107),'ACAB98',.009)
        box((0,-.068,h*.5+.101),(w+.311,.276,.127),'CBC3AD',.009)


def wall_courses(w,d):
    from random import Random
    rng=Random(27)
    for sign in (-1,1):
        for width,depth,angle in ((w,d,pi if sign>0 else 0),
                                  (d,w,sign*pi/2)):
            with at(rot=(0,0,angle)):
                for j in range(2):
                    count=int(width/.489)
                    dx=width/count
                    for k in range(count):
                        col=rng.choice(('73777A','707979','646C70','626C6D','898279'))
                        box(((k+.5)*dx-width/2,-depth*.5-.057,.096+j*.194),
                            (dx-.011,.03,.176),col)
                for j in range(12):
                    x=rng.uniform(-.47,.47)*width
                    wear((x,-depth*.5-.003,rng.uniform(.52,2.639)),(.213,.079),
                         rng.choice(('C6BDA8','D0C6B3','BFB9AB')),j)


def lantern_window(p,angle,rise):
    with at((0,0,0),(0,0,angle)):
        with at(p,(-rise,0,0)):
            sash((0,-.034,0),.537,.918,'C9C5B8')


def ladder(z0,z1,bottom,top,width=.44):
    def hanging(z):
        return -bottom-(top-bottom)*(z-z0)/(z1-z0)
    for side in (-1,1):
        x=side*width/2
        link((x,-bottom,z0),(x,-top,z1),.027,steel,n=7)
        for i in range(6):
            z=z0+.277+i*(z1-z0-.433)/5
            link((x,hanging(z),z),(x,hanging(z)+.292,z),.024,darksteel,n=6)
            panel((x,hanging(z)+.193,z),.068,.046,zinc,8)
    count=int((z1-z0)/.331)
    for i in range(count):
        z=z0+.194+i*.334
        link((-width/2,hanging(z),z),(width/2,hanging(z),z),.02,zinc,n=6)


def tower_stucco():
    """Expose scattered patches of undercoat on the salted windward face."""
    from random import Random
    rng=Random(61)
    for lo,hi,r0,r1,paints in (
        (.644,2.739,2.433,2.137,('BFB7A4','ADA89A')),
        (2.897,4.972,2.121,1.954,('9B3B32','BC4A34')),
        (5.194,7.498,1.941,1.753,('BCB6A7','C8C0B0')),
        (7.719,9.65,1.737,1.589,('953F36','AB4437'))):
        for j in range(27):
            height=rng.uniform(lo,hi)
            r=r0+(r1-r0)*(height-lo)/(hi-lo)
            az=rng.randrange(32)*tau/32+pi/32
            with at((0,0,height),(0,0,az)):
                with at((0,-r*cos(pi/32)-.009,0),(-.092,0,0)):
                    wear((rng.uniform(-.097,.097),0,0),
                         (rng.uniform(.134,.307),rng.uniform(.031,.132)),
                         rng.choice(paints),100*j+9)


def coast_finish(name):
    # The painted equipment keeps its own palette. Weathered building surfaces
    # are deliberately quieter, with deeper shadow in windows and exposed timber.
    if name not in ('lighthouse','cottage','mill','sails','flag','boat'):
        return
    mapping={chalk:'DFD8C7',cream:'D2C8B1',ochre:'B79C75',red:'A4392E',
             brick:'773029',scarlet:'B84B34',oxblood:'502D2C',oak:'694832',
             wood:'876749',pine:'967456',walnut:'4C342B',teal:'285957',
             lagoon:'39746D',blue:'485966',iron:'283641',gold:'B88E4D',
             mint:'93B1AD',glass:'5F8088',shine:'A4BAB4',rope:'AC906C',
             stone:'555D60',brass:'966944','17757F':'295D57',
             'D63C2C':'953F2B','EB5032':'88402C','FA5933':'B04A3A'}
    if name=='mill':
        mapping.update({red:'3C4851',brick:'303B44',scarlet:'505D60',
                        oxblood:'273039','D43224':'454F52',teal:'3B5856'})
    for j,c in enumerate(colors):
        colors[j]=mapping.get(c,c)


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
        with at((0,-.118,1.421),scale=.618):
            sash((0,0,0),.811,.804)
        for side in (-1,1):
            for z in (.341,1.77):
                box((side*.411,-.19,z),(.222,.034,.063),darksteel)
                stud((side*.442,-.211,z),.014)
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
    wall_courses(w,d)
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
            # Standing-seam red oxide roof with folded joints, galvanized
            # drip edge and half-round gutters below the eaves.
            for i in range(12):
                y=((i+.5)/12-.5)*(d+.767)
                box((mid,y,.207),(length+.374,(d+.766)/12,.051),
                    ('954834','93432F','8D402F','9A4934')[i%4])
            for j in range(13):
                y=(j/12-.5)*(d+.764)
                box((mid,y,.236),(length+.385,.035,.065),'74392B')
                for k in (1,2):
                    box((k*.473*mid,y,.263),(.089,.058,.023),'95604C')
            for end in (-1,1):
                box((mid,end*(d/2+.412),.038), (length+.424,.147,.236), chalk)
    link((0,-d/2-.488,h+peak+.25),(0,d/2+.488,h+peak+.25), .134, brick, n=10)
    for end in (-1,1):
        panel((0,end*(d/2+.501),h+peak+.036),.134,.048,brick,10)
    with at((0,-d/2,0)):
        box((0,-.09,h-.039), (w,.147,.185), oak)
        with at((0,-.053,h+.522),scale=.542):
            sash((0,0,0),1.13,.951)
        door((-.82,0,0))
        window((.94,0,1.501), True, True)
        with at((-.845,-.24,2.396), (.27,0,0)):
            box((0,0,0), (1.88,.799,.123), brick)
            for i in range(8):
                box((-.818+.233*i,0,.071), (.228,.802,.062), red if i%2 else brick)
        for x in (-1.468,-.187):
            link((x,-.079,1.852),(x,-.556,2.278),.073,oak,.065)
    for side in (-1,1):
        if side==1 or not keeper:
            eave=side*(s+.358)
            link((eave,-d/2-.407,2.625),(eave,d/2+.418,2.625),.068,steel,n=10)
            tubing([(eave,-d/2+.174,2.608),(eave,-d/2+.174,2.457),
                    (side*(s+.115),-d/2+.174,2.194),
                    (side*(s+.115),-d/2+.174,.245),(side*(s+.274),-d/2+.174,.071)],
                   .052,zinc,9)
            for z in (1.964,.568):
                box((side*(s+.129),-d/2+.174,z),(.168,.157,.058),darksteel)
            for k in range(7):
                y=(k-3)*d/6
                link((side*(s-.064),y,2.728),(eave,y,2.589),.077,oak,.111)
            with at((side*s,0,1.52), (0,0,side*pi/2)):
                window((0,0,0), True, side==1)
    with at((0,d/2,1.49), (0,0,pi)):
        window((0,0,0))
    box((1.24,d*.235,h+1.118), (.668,.735,2.497), brick, .047)
    for i in range(4):
        box((1.24,d*.235,h+1.454+i*.231), (.68,.753,.046), red)
    box((1.24,d*.235,h+2.301), (.81,.86,.221), cream, .054)
    box((1.24,d*.235,h+2.411), (.51,.655,.043), walnut)
    for x in (1.087,1.397):
        with at((x,d*.235,h+2.411)):
            lathe([(0,.127),(.204,.12),(.31,.112),(.364,.146),
                   (.401,.141),(.402,.094),(.313,.093)],
                  ['964E37','884134','A46244','B46647','92432E',cavity],10)
    for j in range(5):
        box((1.011+.129*(j%3),d*.235-.383,h+1.549+j*.165),
            (.024,.011,.128),'956049')


def railing(r, z, count, height=.78):
    for az in radial(count):
        with at((0,0,z), az):
            cyl((0,-r,height/2), .028, height, iron, 7)
            cyl((0,-r,.041), .059, .093, steel, 7)
            for h in (.3*height,.605*height, height-.026):
                link((0,-r,h), (r*sin(tau/count),-r*cos(tau/count),h),
                     .023 if h>.79 else .015,iron,n=5)


def lighthouse():
    with at((2.236,-.634,0)):
        cottage(True)
    with at((-1.65,.48,0)):
        # The slight flare at each end helps the silhouette read through sea mist.
        lathe([(0,2.59),(.38,2.575),(.54,2.445),(.61,2.434),(2.816,2.128),
               (5.065,1.948),(7.591,1.745),(9.743,1.582),(10.042,1.608)],
              [stone,blue,cream,cream,red,chalk,red,brick], 32)
        tower_stucco()
        with at(rot=(0,0,-.897)):
            ladder(.32,10.861,2.597,1.946)
        with at(rot=(0,0,1.923)):
            link((0,-2.477,.311),(0,-1.622,10.174),.05,steel)
            for j in range(8):
                cyl((0,-2.435+.105*j,.846+j*1.2),.069,.097,zinc,8)
        for z, radius, paint in ((.633,2.445,cream),(2.76,2.143,chalk),
                                 (5.07,1.95,brick),(7.61,1.75,cream)):
            cyl((0,0,z), radius+.026, .078, paint, 32)
        for z, y, angle in ((1.54,2.326,0), (3.84,2.05,-.452),
                            (6.36,1.859,.133), (8.684,1.667,-.341)):
            for a in (angle,angle+pi):
                lantern_window((0,-y,z),a,.081)
        with at(rot=(0,0,-1.38)):
            door((0,-2.416,0))
        for az in radial(16,pi/16):
            with at(rot=az):
                link((0,-1.511,9.202), (0,-2.202,10.243), .113, brick, .18)
                box((0,-1.854,10.02), (.157,.761,.194), brick)
        lathe([(9.806,1.599),(10.115,1.894),(10.263,2.25),(10.355,2.424),
               (10.519,2.424),(10.593,2.368)], [brick,cream,iron,iron,blue], 32)
        railing(2.294,10.59,22,1.076)
        lathe([(10.572,1.456),(11.094,1.448),(11.183,1.575),(11.318,1.575),
               (11.431,1.391)], [chalk,blue,iron,brass], 24)
        # Five concentric lens belts catch alternating highlights.
        cyl((0,0,12.15), 1.087, 1.588, "FFBF40", 24)
        for i in range(11):
            with at((0,0,11.44+i*.132)):
                lathe([(0,1.093),(.051,1.18),(.081,1.19),(.131,1.096)],
                      ['EFAA3C',light,'FFDB83'],24,False)
        for z in (11.503,12.148,12.789):
            ring((0,0,z),1.344,.019,darksteel,24,5)
        for az in radial(12,pi/12):
            with at(rot=az):
                cyl((0,-1.343,12.15), .043, 1.611, iron, 8)
                cyl((0,-1.344,11.495), .077, .213, steel, 8)
                link((0,-1.343,11.451),(.664,-1.146,12.855),.014,darksteel,n=5)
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
            with at((0,-1.798,4.112),(-.09,0,0)):
                sash((0,0,0),.608,.937)
    for side in (-1,1):
        with at((side*1.998,0,1.59), (0,0,side*pi/2), .78):
            window((0,0,0))
    # A lapped slate cap and shingled, limewashed timber infill.
    for i in range(13):
        with at((0,0,7.128+i*.156)):
            r=2.207-.149*i
            lathe([(0,r),(.034,r),(.216,r-.211)],
                  [oxblood,(red,brick,red,'D43224',scarlet)[i%5]],24)
    for az in radial(8):
        with at(rot=az):
            for j in range(17):
                z=3.171+.223*j
                radius=1.81-.095*(z-3.07)
                box((0,-radius,z),(radius*.795,.026,.032),
                    ('C7BAA0','B5AE9C','A89A88')[j%3])
            for h in (3.055,5.143,7.104):
                for s in (-1,1):
                    stud((s*(.705-.038*(h-3)),-(1.925-.093*(h-3)),h),.037)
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
            link((.28,0,1.439), (1.084,0,5.034), .053, wood, .068)
            link((-.201,-.021,1.392),(-.501,-.021,5.023),.047,oak,.057)
            link((.104,.047,.799),(.991,.047,5.021),.022,steel,n=5)
            for j in range(14):
                t=j/13
                box((.037+.257*t,-.021,1.418+t*3.59),(.556+1.169*t,.069,.049),wood)
            # Bowed canvas with a narrow crimson tip and exposed timber spars.
            for j in range(9):
                f = j/9
                z = 1.43 + 3.555*f
                w = .281+.81*f
                with at((0,-.107,z)):
                    def strip(k):
                        v=k*3.555/9
                        x=w+k*.81/9
                        return [(0,0,v), (.5*x,-.106,v), (x,0,v)]
                    a,b=strip(0),strip(1)
                    col=('D1C5A8','C7B993','CCBE9F')[j%3]
                    poly(a+b, [(0,1,4,3),(1,2,5,4),(3,4,1,0),(4,5,2,1)], col)
                    link(a[0],a[1],.009,'8F8369',n=4)
                    link(a[1],a[2],.009,'8F8369',n=4)
            box((.411,-.134,5.013), (1.331,.103,.097), pine)
            for h in (.566,.843,1.377,2.431,3.812,4.897):
                box((0,0,h), (.195,.214,.071), darksteel)
            link((0,.06,.75),(0,.06,3.702), .035, brass, n=5)
    panel((0,0,0), .514, .446, iron, 16,.061)
    panel((0,-.245,0), .36, .164, steel, 16,.046)
    panel((0,-.349,0), .173, .156, darksteel, 8,.026)
    for a in radial(8):
        with at(rot=(0,a[2],0)):
            stud((0,-.332,.236),.024)


def fence():
    """Salt-grey split rail with a scarf joint, cut post caps and nail plates."""
    for x in (-1.431,1.431):
        with at((x,0,0),(0,.014 if x<0 else -.009,0)):
            loft([rect(.068,.078,-.039),rect(.067,.073,.893),
                  rect(.068,.076,1.036),rect(.052,.069,1.061)],
                 ['786349','84745B','AA9273'])
            box((0,0,.097),(.143,.162,.191),'5E5643')
            box((0,0,1.056),(.143,.159,.024),'645945')
            for face in (-1,1):
                with at(rot=(0,0,pi if face>0 else 0)):
                    for z in (.387,.784):
                        box((0,-.079,z),(.101,.011,.133),'59584D')
                        panel((0,-.095,z),.016,.024,'989183',6)
                    wear((0,-.078,.556),(.115,.14),'635545',int(x*89))
    for j,z in enumerate((.387,.784)):
        with at((0,.089,z),(0,.006-j*.011,0)):
            box((0,0,0),(2.991,.067,.143),('8D795C','9B8568')[j],.008)
            for side in (-1,1):
                with at(rot=(0,0,pi if side>0 else 0)):
                    for i in range(5):
                        x=(i-2)*.537+.088*sin(21*i+5*j)
                        width=.116+.149*cos(i*8)**2
                        h=-.036+.015*i
                        poly([(x-width,-.035,h),(x+.063,-.035,h-.006),
                              (x+width,-.035,h+.002),(x+.13,-.035,h+.007)],
                             [(0,1,2,3)],'645441')
                    for x in (-1.415,1.415):
                        panel((x,-.036,0),.015,.016,'555547',6)
            for side in (-1,1):
                panel((.893*side,-.035,.015),.031,.008,'6B563F',8)
                panel((.893*side,-.041,.015),.018,.009,'493E33',6)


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
    # Steel navigation lantern with a bolted cast foot, gasketed access panel,
    # prismatic glass belts, cast protective cage and a ventilated storm cap.
    box((0,0,.067),(.937,.937,.134),'777B77',.027)
    box((0,0,.148),(.82,.82,.058),darksteel,.011)
    for side in (-1,1):
        for end in (-1,1):
            cyl((side*.339,end*.339,.181),.052,.021,steel,12)
            cyl((side*.339,end*.339,.208),.031,.044,alloy,6)
    lathe([(.171,.396),(.207,.411),(.275,.344),(.302,.327),
           (.554,.313),(.802,.292),(1.021,.277),(1.096,.322),
           (1.161,.411),(1.219,.426),(1.244,.404)],
          [darksteel,steel,petrol,oxide,'D9D6C6',oxide,darksteel,steel,rubber,zinc],24)
    for az in radial(8):
        with at(rot=az):
            link((0,-.363,.214),(0,-.307,.401),.03,darksteel,.057)
            cyl((0,-.382,1.238),.017,.023,alloy,6)
    box((0,-.307,.635),(.331,.106,.492),under,.023)
    box((0,-.368,.634),(.291,.049,.438),darksteel,.011)
    for side in (-1,1):
        for z in (.468,.795):
            stud((side*.108,-.399,z),.011)
    for j in range(5):
        box((0,-.396,.544+j*.041),(.161,.018,.021),cavity)
        box((0,-.413,.552+j*.041),(.17,.023,.009),steel)
    tubing([(.151,-.331,.548),(.246,-.339,.431),(.278,-.344,.254),
            (.279,-.351,.132)],.021,rubber)
    # Optical centre remains at 1.68 m for the lens flare and quest marker.
    cyl((0,0,1.679),.264,.919,'FFAA35',32)
    for i in range(9):
        with at((0,0,1.25+.093*i)):
            lathe([(0,.279),(.032,.316),(.063,.309),(.092,.278)],
                  ['DD8731',light,'FCBF56'],28)
    for az in radial(8,pi/8):
        with at(rot=az):
            cyl((0,-.379,1.674),.021,.894,darksteel,8)
            for z in (1.272,2.069):
                cyl((0,-.379,z),.033,.073,zinc,8)
    for z in (1.377,1.696,2.004):
        ring((0,0,z),.38,.013,darksteel,24,5)
    lathe([(2.096,.394),(2.132,.422),(2.179,.446),(2.241,.419),
           (2.331,.295),(2.364,.211),(2.467,.196),(2.491,.251),
           (2.568,.144),(2.586,.088)],
          [steel,darksteel,oxide,signal,oxide,darksteel,steel,oxide,rust],24)
    for i in range(12):
        with at(rot=(0,0,i*pi/6)):
            box((0,-.203,2.413),(.061,.016,.065),cavity)
    cyl((0,0,2.594),.062,.036,steel,12)
    cyl((0,0,2.634),.028,.067,alloy,6)


# The press, signal lantern and motor housings share the mower's enamel palette.
petrol = '085258'
machine = '117B79'
raised = '229894'
under = '073C42'
safety = 'F7AC22'
warning = 'D66517'
rubber = '182128'
tread = '263137'
zinc = '819096'
alloy = 'B0BDBA'
steel = '586871'
darksteel = '33434D'
cavity = '0C161B'
rust = '9E5135'
oxide = 'B32D23'
signal = 'D7442C'


def stud(p,r=.015,c=alloy):
    """Front-facing plated hex with a dark sealing washer."""
    with at(p,(pi/2,0,0)):
        cyl((0,0,.003),r*1.4,.008,darksteel,8)
        cyl((0,0,.011),r,.013,c,6)


def tubing(points,r,c,n=7):
    rings=[]
    pts=[Vector(p) for p in points]
    for i,p in enumerate(pts):
        d=Vector()
        if i:
            d+=(p-pts[i-1]).normalized()
        if i<len(pts)-1:
            d+=(pts[i+1]-p).normalized()
        d.normalize()
        if i==0:
            u=d.orthogonal()
        v=d.cross(u).normalized()
        u=v.cross(d).normalized()
        rings.append([tuple(p+r*(cos(tau*j/n)*u+sin(tau*j/n)*v)) for j in range(n)])
    loft(rings,c)


def wear(p,size,c,seed=1):
    """Small loss of paint on a forward-facing edge, never a tiled decal."""
    from random import Random
    rng=Random(seed)
    l,h=size
    for i in range(6):
        x,y,z=p
        x+=rng.uniform(-.43,.43)*l
        z+=rng.uniform(-.21,.21)*h
        w=l*rng.uniform(.009,.118)
        d=h*rng.uniform(.041,.332)
        poly([(x-w,y,z),(x-.2*w,y,z-.63*d),(x+w,y,z-.18*d),
              (x+.24*w,y,z+.38*d),(x-.46*w,y,z+d)],
             [(0,1,2,3,4)],c)


def hazard(p,w,h,n=6):
    with at(p):
        box((0,0,0),(w,.013,h),rubber)
        dx=w/(n+.54)
        for i in range(n):
            x=-w*.5+(i+.12)*dx
            poly([(x,-.008,-.44*h),(x+.52*dx,-.008,-.44*h),
                  (x+.97*dx,-.008,.44*h),(x+.45*dx,-.008,.44*h)],
                 [(0,1,2,3)],safety)


def press_wheel():
    # The running gear has the same flanged hub and block pattern as the mower.
    with at(rot=(pi/2,0,0)):
        lathe([(-.098,.195),(-.103,.227),(-.092,.274),(-.069,.298),
               (.066,.298),(.09,.276),(.104,.233),(.101,.186)],
              [rubber,rubber,tread,rubber,tread,rubber,rubber],32)
        for i in range(26):
            for s in (-1,1):
                a=tau*(i+.18*s)/26
                with at((.296*sin(a),-.296*cos(a),s*.041),(0,s*.338,a)):
                    box((0,0,0),(.044,.03,.077),tread)
        lathe([(.069,.186),(.099,.189),(.113,.181),(.112,.156),(.093,.139),
               (.091,.076),(.123,.068),(.137,.054)],
              [under,steel,alloy,zinc,steel,petrol,raised],24)
        ring((0,0,.102),.215,.004,darksteel,26,4)
        for az in radial(6):
            with at(rot=az):
                cyl((0,.128,.094),.021,.014,cavity,10)
                cyl((0,.083,.106),.014,.024,alloy,6)
        cyl((0,0,.146),.047,.028,safety,12,.005)


def press_trailer():
    # Welded chassis, fixed through axle, folded fenders and adjustable feet.
    link((-1.093,.327,.311),(1.093,.327,.311),.059,darksteel,n=12)
    for s in (-1,1):
        x=s*.779
        box((x,-.003,.362),(.137,1.543,.142),rubber,.009)
        box((x,-.753,.363),(.154,.092,.158),darksteel,.007)
        with at((s*1.02,.327,.311),(0,0,s*pi/2)):
            press_wheel()
            # Brake-formed mudguard tracks the upper half of the wheel.
            profile=[(-.411,.128),(-.373,.221),(-.222,.372),(.228,.372),
                     (.359,.262),(.409,.126)]
            for i,(a,b) in enumerate(zip(profile,profile[1:])):
                link((a[0],0,a[1]),(b[0],0,b[1]),.014,petrol,n=6)
                # Top plate closes the transverse span of the folded metal.
                poly([(a[0],-.149,a[1]),(b[0],-.149,b[1]),
                      (b[0],.13,b[1]),(a[0],.13,a[1])],[(0,1,2,3)],machine)
                link((a[0],-.142,a[1]),(b[0],-.142,b[1]),.019,under,.034)
            box((0,-.142,.355),(.438,.029,.057),petrol)
            hazard((0,-.164,.356),.396,.037,7)
            for sign in (-1,1):
                link((sign*.161,.046,.086),(sign*.247,.047,.351),.037,steel,.054)
        with at((s*.935,-.558,0)):
            box((0,0,.025),(.248,.245,.05),rubber,.014)
            box((0,0,.066),(.201,.19,.041),zinc,.008)
            cyl((0,0,.155),.048,.181,alloy,12)
            cyl((0,0,.264),.071,.167,darksteel,12)
            cyl((0,0,.216),.074,.041,safety,12)
            box((0,0,.355),(.187,.163,.112),steel,.012)
            stud((0,-.085,.338),.022)
            box((-.089*s,.002,.345),(.234,.109,.093),darksteel)
        for y in (.319,-.617):
            box((x,y,.433),(.186,.195,.063),zinc,.007)
        link((s*.799,-.689,.263),(s*.69,-1.186,.535),.039,steel,.056)
        link((s*.767,-.741,.328),(s*.775,-.887,.551),.048,darksteel,.037)
    for y in (-.669,.214,.698):
        box((0,y,.316),(1.658,.133,.152),darksteel,.009)
    box((0,-.778,.399),(1.627,.046,.079),petrol)


def feed_box(assembled):
    # The two separately powered rollers span the 1.44 m throat. This
    # subassembly is only used for Blender fit checks. The player loads the
    # rotating mesh from implements.bytes with both bearing pivots unchanged.
    if assembled:
        for z in (.677,1.107):
            link((-.752,-.832,z),(.752,-.832,z),.084,rubber,n=20)
            for j in range(-6,7):
                x=.108*j
                link((x-.039,-.832,z),(x+.039,-.832,z),.093,'AE592D',n=16)
            for az in range(8):
                with at((0,-.832,z),(az*pi/4,0,0)):
                    box((0,0,.092),(1.37,.034,.014),safety if az%2 else brass)
    box((0,-.658,.895),(1.497,.018,.739),cavity)
    for i in range(18):
        x=(i-8.5)*.077
        box((x,-.681,.876),(.022,.037,.609),'14272A')
    # A continuous black intake apron, folded ribs and replaceable scuff plate.
    with at((0,-1.017,.557),(-.071,0,0)):
        box((0,0,-.038),(1.655,.532,.096),under,.012)
        box((0,-.021,.01),(1.489,.488,.031),steel,.012)
        box((0,-.029,.031),(1.422,.426,.021),rubber,.009)
        for j in range(7):
            box((0,-.221+j*.062,.046),(1.387,.026,.014),darksteel,.005)
        box((0,-.281,-.016),(1.711,.079,.098),safety,.014)
        box((0,-.307,.024),(1.618,.055,.024),alloy,.005)
        hazard((0,-.325,-.019),1.366,.052,19)
        for s in (-1,1):
            stud((s*.771,-.322,-.021),.018)
            wear((s*.745,-.323,.005),(.141,.024),steel,s)
    # Folded side sheets, angled lower supports and bolted pillow blocks.
    for s in (-1,1):
        with at((s*.728,0,0),(0,0,s*pi/2)):
            side=[(-1.29,.538),(-.612,.454),(-.602,1.283),(-.962,1.243),
                  (-1.286,.823)]
            with at(rot=(pi/2,0,0)):
                if s<0:
                    side=[(-x,z) for x,z in side[::-1]]
                loft([[(u,z,d) for u,z in side] for d in (0,.062)],machine)
            link((-1.288*s,-.037,.821),(-.962*s,-.037,1.244),.041,safety,.058)
            for z in (.677,1.107):
                panel((-.832*s,-.079,z),.129,.057,darksteel,16)
                panel((-.832*s,-.118,z),.097,.063,zinc,16)
                panel((-.832*s,-.159,z),.066,.071,rubber,14)
                panel((-.832*s,-.196,z),.041,.025,alloy,6)
                for a in radial(4,pi/4):
                    with at((-.832*s,-.113,z),(0,a[2],0)):
                        stud((0,0,.108),.012)
        box((s*.768,-1.273,.668),(.091,.051,.301),safety,.014)
        for z in (.603,.765):
            stud((s*.768,-1.302,z),.013)
        box((s*.917,-.674,.866),(.204,.223,.823),petrol,.033)
        for z in (.517,1.199):
            stud((s*.917,-.791,z),.019)
        # Recessed red latches at both sides of the removable guard.
        box((s*.969,-.784,.853),(.089,.061,.298),darksteel,.012)
        box((s*.968,-.817,.885),(.067,.057,.198),signal,.017)
        panel((s*.968,-.852,.812),.019,.021,alloy,8)
    # Removable shroud, anti-kickback fingers and folds across the intake.
    box((0,-.708,1.301),(1.68,.551,.178),under,.032)
    with at((0,-.672,1.438),(.192,0,0)):
        box((0,0,0),(1.721,.714,.135),machine,.028)
        for x in (-.697,-.521,-.345,.345,.521,.697):
            box((x,0,.061),(.048,.538,.042),raised,.016)
    box((0,-.995,1.298),(1.749,.077,.168),petrol,.018)
    box((0,-1.041,1.288),(1.708,.047,.081),safety,.008)
    for s in (-1,1):
        hazard((s*.548,-1.069,1.287),.513,.061,8)
        stud((s*.824,-1.041,1.339),.014)
        wear((s*.519,-1.037,1.354),(.483,.031),zinc,1+s)
    box((0,-1.053,1.315),(.443,.035,.13),rubber,.01)
    for x in (-.132,0,.132):
        with at((x,-1.081,1.316),(pi/2,0,0)):
            loft([[(-.051,0,z),(0,-.039,z),(.051,0,z),(.051,.034,z),
                   (0,-.005,z),(-.051,.034,z)] for z in (-.003,.004)],safety)
    # Red shutdown bar runs just above the lip.
    tubing([(-.806,-1.144,.686),(-.867,-1.144,.686),(-.867,-1.312,.545),
            (-.831,-1.352,.505),(.831,-1.352,.505),(.867,-1.312,.545),
            (.867,-1.144,.686),(.806,-1.144,.686)],.022,signal,10)


def extractor():
    # Centrifugal blower and guard repeat the motor's finned casting and grille.
    lathe([(0,.302),(.048,.336),(.083,.336),(.097,.307),
           (.261,.306),(.286,.353),(.324,.348),(.346,.317),
           (.343,.284),(.313,.278)], [darksteel,under,zinc,steel,
           petrol,warning,safety,'FFCD53',rubber],32)
    cyl((0,0,.318),.294,.017,cavity,28)
    for i in range(4):
        cyl((0,0,.109+.036*i),.331,.018,alloy,28,.004)
    for angle in radial(12):
        with at(rot=angle):
            link((0,.056,.337),(-.108,.227,.337),.045,warning,.022)
            tubing([(0,.303,.347),(0,.259,.386),(.036,.067,.409)],.009,rubber,6)
            cyl((0,.329,.351),.012,.023,zinc,6)
    for j in range(4):
        ring((0,0,.403-j*.008),.104+j*.051,.007,darksteel,26,5)
    cyl((0,0,.404),.081,.028,rubber,16)
    cyl((0,0,.424),.053,.031,safety,14)
    cyl((0,0,.444),.027,.011,zinc,6)


def press(assembled=True):
    """Roadside fibre press on a towable, jacked-up steel chassis."""
    press_trailer()
    box((0,.069,.49),(1.784,1.401,.136),petrol,.026)
    box((0,.043,.922),(1.787,1.36,.819),under,.036)
    box((0,.048,1.353),(1.855,1.376,.106),machine,.025)
    feed_box(assembled)
    for s in (-1,1):
        # Inspection doors with pressed-in louvers, handle, lift-off hinges
        # and separate hydraulic lines routed to the roller bearings.
        with at((s*.889,.048,.948),(0,0,s*pi/2)):
            box((0,-.007,0),(1.134,.054,.639),cavity,.024)
            box((0,-.042,0),(1.082,.064,.598),machine,.021)
            box((0,-.079,.056),(.799,.022,.368),petrol,.008)
            for j in range(8):
                z=-.089+j*.041
                box((0,-.093,z),(.757,.024,.024),cavity)
                with at((0,-.108,z+.012),(.34,0,0)):
                    box((0,0,0),(.744,.043,.011),raised)
            for u in (-.477,.477):
                for z in (-.22,.223):
                    stud((u,-.089,z),.016)
                box((u,-.086,.025),(.079,.062,.192),zinc,.009)
                cyl((u,-.128,.021),.019,.193,steel,8)
            tubing([(-.167,-.082,-.21),(-.167,-.15,-.21),(-.141,-.164,-.21),
                    (.141,-.164,-.21),(.167,-.15,-.21),(.167,-.082,-.21)],.016,rubber)
            for z in (.283,-.285):
                wear((0,-.076,z),(.981,.022),steel,round(100*z))
        for j in range(2):
            z=1.102-.411*j
            tubing([(s*.919,-.812,z),(s*1.021,-.812,z),
                    (s*1.081,-.773,z+.053),(s*1.082,-.654,z+.137),
                    (s*1.063,-.46,1.194+j*.067),(s*.941,-.457,1.265)],.022,rubber,8)
            link((s*1.026,-.814,z),(s*.961,-.814,z),.029,zinc,n=8)
    # Power lid, blower, oil filter and fuel cap.
    box((0,.131,1.463),(1.604,1.034,.227),rubber,.039)
    box((0,.123,1.572),(1.651,1.062,.141),petrol,.034)
    with at((-.261,.031,1.609)):
        extractor()
    for y in (-.284,.527):
        box((.467,y,1.649),(.556,.051,.041),steel,.007)
        for x in (.243,.699):
            cyl((x,y,1.683),.016,.027,alloy,6)
    box((.474,.129,1.709),(.518,.718,.204),machine,.047)
    box((.457,.068,1.809),(.39,.414,.028),rubber,.009)
    for j in range(8):
        box((.46,-.102+j*.048,1.838),(.339,.021,.028),zinc,.005)
    cyl((.481,.38,1.828),.078,.055,safety,16,.012)
    box((.483,.376,1.847),(.041,.158,.037),warning,.013)
    # Amber stack light and emergency stop pod are visible from the field.
    with at((-.793,-.418,1.466)):
        lathe([(0,.086),(.07,.086),(.103,.037),(.431,.036),
               (.462,.086),(.513,.084),(.652,.08),(.673,.067)],
              [rubber,steel,zinc,darksteel,rubber,'FF8418','FFCB3F'],14)
        for i in range(4):
            cyl((0,0,.535+i*.032),.083,.008,safety,14)
    with at((.941,-.505,1.457),(.179,0,.089)):
        box((0,0,0),(.317,.309,.426),rubber,.026)
        box((0,-.156,.028),(.277,.027,.315),steel,.009)
        panel((0,-.185,.045),.086,.035,safety,16)
        panel((0,-.22,.045),.041,.071,rubber,12)
        panel((0,-.258,.045),.064,.04,signal,16,.007)
        for i in range(3):
            box((-.057+.057*i,-.184,-.077),(.039,.021,.021),
                ('58E1C6',safety,rubber)[i])
    # Compression outlet. A short chute projects beyond the rear casing,
    # leaving a clear, dark rectangular opening in the back.
    box((0,.751,.909),(1.46,.126,.694),petrol,.019)
    box((0,.829,.901),(1.149,.043,.486),cavity)
    for j in range(12):
        x=(j-5.5)*.089
        box((x,.851,1.074),(.086,.032,.138+.019*cos(j)),rubber)
    for s in (-1,1):
        with at((s*.597,.989,.769),(-.176,0,s*-.021)):
            box((0,0,0),(.046,.471,.299),zinc,.012)
        for z in (.622,1.181):
            with at((s*.649,.829,z),(0,0,pi)):
                stud((0,0,0),.021)
        link((s*.472,.653,.351),(s*.505,1.174,.583),.028,darksteel,.039)
    with at((0,.994,.616),(-.182,0,0)):
        box((0,0,0),(1.219,.504,.065),steel,.011)
        for j in range(10):
            box(((j-4.5)*.115,0,.04),(.019,.462,.018),alloy)
    box((0,.832,1.201),(1.219,.141,.103),machine,.012)
    with at((0,.917,1.193),(0,0,pi)):
        hazard((0,0,0),1.068,.064,14)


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
    coast_finish(name)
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
        make_mesh(build.__name__, (lambda: press(False)) if build==press else build)
        pack.capture(build.__name__)
    pack.save("island")
