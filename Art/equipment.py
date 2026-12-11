"""Windwick field kit. Build with blender --background --factory-startup -P Art/equipment.py.

Model in millimeters. Forward is +Y. The four interchangeable heads are centered
on their own bearings, each at (0, 505, 0) in the harvester's coordinate system.
"""
import math
import os
import sys

import bpy
import bmesh
from mathutils import Vector, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack

V = Vector
TAU = math.tau
sin, cos = math.sin, math.cos
X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))
DARK, INK, GRIP = '#132934', '#0c1d25', '#263b42'
OCEAN, TEAL, MINT = '#075560', '#0c9192', '#2ebbb1'
GOLD, SUN, LEMON = '#e98918', '#ffb41c', '#ffdb57'
BRASS, COPPER, PATINA = '#e29c4d', '#ae592d', '#7a4631'
IVORY, PEARL, SKY = '#fff2c2', '#fffce6', '#91ece8'
IRON, STEEL, CHROME = '#56707d', '#a8c6c6', '#e1fcf2'
GLOW, CORAL, RED = '#74fff1', '#ff6646', '#b73524'
mats = {}


def material(col):
    if col not in mats:
        mats[col] = pack.mat('Kit ' + col, col)
    return mats[col]


def shape(label, verts, faces, colors, bevel=0, seg=2):
    data = bpy.data.meshes.new(label)
    data.from_pydata(verts, [], faces)
    if bevel:
        bm = bmesh.new()
        bm.from_mesh(data)
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=seg, profile=.5,
                        affect='EDGES', clamp_overlap=True)
        bm.to_mesh(data)
        bm.free()
    data.transform(Matrix.Scale(.001, 4))
    if isinstance(colors, str):
        data.materials.append(material(colors))
    else:
        keys = list(dict.fromkeys(colors))
        for col in keys:
            data.materials.append(material(col))
        for p, col in zip(data.polygons, colors):
            p.material_index = keys.index(col)
    data.update()
    obj = bpy.data.objects.new(label, data)
    bpy.context.collection.objects.link(obj)
    return obj


def box(center, whd, color, bevel=0, rot=None, seg=2):
    w, h, d = V(whd) / 2
    verts = []
    for z in (-d, d):
        for x, y in ((-w, -h), (w, -h), (w, h), (-w, h)):
            v = V((x, y, z))
            verts.append(V(center) + (rot @ v if rot is not None else v))
    faces = [(3, 2, 1, 0), (4, 5, 6, 7)] + [(i, (i+1)%4, (i+1)%4+4, i+4) for i in range(4)]
    return shape('Casting', verts, faces, color, bevel, seg)


def shell(loops, col, capped=True, closed=False, label='Sleeve'):
    n = len(loops[0])
    faces, colors = [], []
    for k in range(len(loops) - (not closed)):
        off, nxt = k*n, (k+1) % len(loops)*n
        c = col if isinstance(col, str) else col[k % len(col)]
        for i in range(n):
            j = (i + 1) % n
            faces.append((off+i, off+j, nxt+j, nxt+i))
            colors.append(c if isinstance(c, str) else c[i % len(c)])
    if capped and not closed:
        faces += [tuple(reversed(range(n))), tuple(range((len(loops)-1)*n, len(loops)*n))]
        colors += [colors[0], colors[-1]]
    return shape(label, [v for ring in loops for v in ring], faces, colors)


def lathe(center, axis, profile, col, n=24, closed=False, aspect=1, phase=0):
    """Each profile station is (distance along axis, radius)."""
    d = V(axis).normalized()
    u = (X if abs(d.x) < .98 else Y)
    v = d.cross(u).normalized()
    u = v.cross(d)
    rays = [u*cos(TAU*i/n + phase) + v*(sin(TAU*i/n+phase)*aspect) for i in range(n)]
    rings = [[V(center) + d*a + r*radial for radial in rays] for a, r in profile]
    return shell(rings, col, closed=closed)


def drum(center, axis, radius, thickness, col, lip=0, n=20, aspect=1):
    lo, hi = -thickness*.5, thickness*.5
    profile = [(lo, radius), (hi, radius)]
    if lip:
        profile = [(lo, radius-lip), (lo+lip, radius), (hi-lip, radius), (hi, radius-lip)]
    return lathe(center, axis, profile, col, n, aspect=aspect)


def ring(center, axis, radius, thickness, width, col, n=24):
    a, r = thickness/2, radius
    return lathe(center, axis, [(-a,r), (a,r), (a,r-width), (-a,r-width)], col, n, True)


def orb(center, dims, col, n=16, steps=8, axis=Y):
    dx, dy, dz = dims
    profile = [(dy*cos(t*math.pi/steps), dx*max(.01,sin(t*math.pi/steps))) for t in range(steps, -1, -1)]
    lathe(center, axis, profile, col, n, aspect=dz/dx)


def hose(points, radius, col, n=8, curve=0, loop=False):
    pts = list(map(V, points))
    if curve:
        smooth = [pts[0]]
        for a,b,c in zip(pts, pts[1:], pts[2:]):
            first = b + (a-b).normalized()*min(curve, (a-b).length*.46)
            last = b + (c-b).normalized()*min(curve, (c-b).length*.46)
            for t in (0, .33, .66, 1):
                smooth.append(first.lerp(b,t).lerp(b.lerp(last,t),t))
        pts = smooth + [pts[-1]]
    loops = []
    for i,p in enumerate(pts):
        d = V()
        if i or loop:
            d += (p - pts[i-1]).normalized()
        if i+1 < len(pts) or loop:
            d += (pts[(i+1)%len(pts)]-p).normalized()
        d.normalize()
        if not i:
            u = d.orthogonal().normalized()
        v = d.cross(u).normalized()
        u = v.cross(d)
        loops.append([p + radius*(cos(TAU*k/n)*u + sin(TAU*k/n)*v) for k in range(n)])
    shell(loops, col, closed=loop, label='Pipe')


def bolt(center, d, r=4, col=BRASS):
    drum(center, d, r, .83*r, col, n=6)
    drum(V(center)+V(d)*.45*r, d, .47*r, .18*r, DARK, n=6)


def dial():
    d = V((-.18,-1,.31)).normalized()
    u = Z.cross(d).normalized()
    v = d.cross(u)
    c = V((-9,-131,17))
    lathe(c,d,[(-63,76),(-12,76),(-5,74),(0,72),(4,68)],
          [DARK, OCEAN, TEAL, OCEAN], 36)
    lathe(c,d,[(0,71),(5,71),(10,68),(11,65),(10,62),(7,60),(1,60)],
          [COPPER,BRASS,IVORY,BRASS,PATINA,DARK,INK], 40, True)
    drum(c+d*4,d,60,6,IVORY,n=40)
    ring(c+d*7.5,d,57,1,1.4,COPPER,40)
    # Enamel scale runs from empty through sea green to the red sector.
    def angle(t):
        return math.radians(220-t*260)
    def ray(t):
        a = angle(t)
        return cos(a)*u + sin(a)*v
    for i in range(25):
        local = c+d*8.3
        r, s = ray(i/25), ray((i+.9)/25)
        width = 14 if i%3 == 0 else 10
        shape('Graduation', [local+r*(53-width), local+s*(53-width),local+s*53,local+r*53],
              [(0,1,2,3)], [RED if i>20 else (GOLD if i<4 else OCEAN)])
    drum(c+d*10,d,10,6,DARK,1.6,16)
    drum(c+d*13,d,6,3,BRASS,1,14)
    # Tiny sprout mark printed at six o'clock.
    p = c+d*8-v*36
    for side in (-1,1):
        arc = [p, p+u*side*2+v*7, p+u*side*14+v*12, p+u*side*10+v*2]
        shape('Sprout',arc,[(0,1,2,3) if side<0 else (3,2,1,0)],OCEAN)


def rigNeedle():
    """Parent on the dial axle. Positive Unity rotation sweeps to full."""
    d = V((-.18,-1,.31)).normalized()
    u = Z.cross(d).normalized()
    v = d.cross(u)
    r = u*cos(math.radians(220)) + v*sin(math.radians(220))
    t = d.cross(r)
    outline = [-r*18-t*4, r*13-t*4, r*48, r*13+t*4, -r*18+t*4]
    shell([[p+d*h for p in outline] for h in (-.4,.65)],RED)


def bellows(points, r, ribs):
    # Bezier centreline with parallel-transported cross sections.
    a,b,c,d = map(V,points)
    loops, colors = [], []
    normal = X
    for j in range(ribs*3+1):
        t = j/(ribs*3)
        ab,bc,cd = a.lerp(b,t),b.lerp(c,t),c.lerp(d,t)
        p,q = ab.lerp(bc,t),bc.lerp(cd,t)
        mid = p.lerp(q,t)
        tangent = (q-p).normalized()
        side = tangent.cross(normal).normalized()
        normal = side.cross(tangent)
        width = r*(.84 if j%3==0 else 1)
        loops.append([mid + width*(normal*cos(k*TAU/12)+side*sin(k*TAU/12)) for k in range(12)])
        colors.append([INK,IRON,GRIP][j%3])
    shell(loops,colors)
    for p,direction in ((a,b-a),(d,c-d)):
        d = direction.normalized()
        drum(p+d*8,d,r+5,33,TEAL,5,16)
        drum(p+d*22,d,r+7,9,BRASS,2,16)


def rig():
    # Deep drawn motor casing, broad end bell and ribbed rubber grip.
    lathe(V(), Y,[(-110,64),(-104,81),(-88,97),(-66,106),(-48,108),(72,108),
                  (98,103),(118,93),(137,77),(143,64)],
          [DARK,OCEAN,TEAL,TEAL,TEAL,TEAL,OCEAN,OCEAN,DARK],36)
    lathe(V(),Y,[(-86,100),(-81,104),(-75,106),(-65,109),(-63,108)],
          [COPPER,BRASS,IVORY,BRASS],36)
    for y,width,col in [(-46,5,OCEAN),(52,6,IVORY),(69,14,IVORY),(81,6,COPPER)]:
        drum((0,y,0),Y,109,width,col,1.5,36)
    dial()
    box((0,-27,-143),(91,89,119),DARK,23,Matrix.Rotation(-.14,3,'X'),3)
    box((0,-35,-202),(96,98,32),TEAL,11)
    box((0,16,-139),(60,23,50),CORAL,7)
    for i in range(4):
        box((0,-21-i*3,-124-i*16),(93,86,8),GRIP,3)
    # Side vent with copper grille and socket hardware.
    for s in (-1,1):
        plate = V((s*101,-7,-11))
        box(plate, (24,102,92), OCEAN,11)
        box(plate+s*X*11, (13,91,80), DARK,6)
        for i in range(5):
            box(plate+s*X*18+Y*(-30+i*15), (9,7,59), BRASS,3,Matrix.Rotation(-.18,3,'X'),1)
        for y in (-54,40):
            bolt((109*s,y,24),s*X)
        # Curved copper fluid returns under the side rails.
        hose([(s*92,-9,-53),(s*124,-9,-53),(s*124,94,-53),(s*68,163,-53),
              (s*38,163,-53)],9,COPPER,10,18)
        drum((s*111,-9,-53),X,15,20,BRASS,2,10)
        drum((s*124,78,-53),Y,13,12,BRASS,2,10)
    # Distinctive yellow protective arch over the upper compressor housing.
    for y in (-37,76):
        box((0,y,102),(74,41,23),DARK,8)
        for s in (-1,1):
            bolt((s*27,y,114),Z)
    hose([(0,-37,88),(0,-37,138),(0,76,138),(0,76,88)],16,SUN,12,23)
    drum((0,19,138),Y,19,61,GOLD,3,14)
    for y in range(-4,49,11):
        drum((0,y,138),Y,20,4,SUN,1,14)
    # Running indicator on the viewer's side of the housing.
    d = V((-.66,0,.75)).normalized()
    rot = Z.rotation_difference(d)
    box(d*105-Y*2,(36,91,15),OCEAN,6,rot)
    box(d*113-Y*2,(30,85,10),DARK,4,rot)
    for i in range(4):
        box(d*119+Y*(i*18-29),(19,12,5),GLOW if i<3 else MINT,2,rot,1)
    # Telescopic barrel. Cage rods bridge the mint collar and the brass union.
    lathe(V(),Y,[(130,64),(136,79),(145,79),(155,74),(195,74),(205,63),(219,53),
                 (356,53),(380,61),(412,61),(429,49)],
          [DARK,BRASS,COPPER,SUN,GOLD,IRON,TEAL,IRON,DARK,DARK],28)
    for y,r,w,col in [(160,77,6,GOLD),(191,76,7,IVORY),(215,64,13,DARK),
                      (228,61,10,BRASS),(248,55,12,SKY),(334,56,16,MINT),
                      (353,61,11,BRASS),(378,67,20,TEAL),(410,65,15,SUN)]:
        drum((0,y,0),Y,r,w,col,2,24)
    for i in range(6):
        a = TAU*(i+.5)/6
        d = X*cos(a) + Z*sin(a)
        drum(Y*290+d*55,Y,6,123,IVORY,0,8)
        bolt(Y*378+d*67,d,4.6)
    drum((0,436,0),Y,42,48,IRON,3)
    for s in (-1,1):
        hose([(s*51,382,-20),(s*70,404,-20),(s*70,434,-20),(s*29,464,-20)],
             8,BRASS,10,13)

    # The quick release on the head feeds a ribbed return into the blower.
    # A second flexible line drops below the grip to the collector pack.
    bellows([(-35,384,-38),(-163,341,-62),(-151,198,-142),(-51,135,-68)],29,25)
    box((-42,127,-78),(82,98,94),OCEAN,24)
    bellows([(-38,118,-112),(-33,97,-316),(-108,-142,-364),(-30,-265,-518)],36,26)


def coupling():
    # Bayonet receiver fits over the 84 mm spigot on the end of the barrel.
    lathe(V(),Y,[(-66,46),(-61,52),(-46,52),(-40,57),(-10,57),(8,45)],
          [IRON,BRASS,COPPER,TEAL,OCEAN],24)
    for side in (-1,1):
        box((side*53,-31,0),(17,48,27),SUN,6)
        bolt((side*62,-36,0),side*X,7,STEEL)


def tooth(x,lower):
    # Flat contact faces meet across a 0.25 mm running clearance. The lower
    # fingers are longer, with radiused ends to lift and guide stalks.
    h = 9 if lower else 6
    tip = 220 if lower else 175
    rings = []
    for y,width in ((43,15),(83,14),(tip-12,6),(tip,3)):
        contact = 9 - .045*(y-43)
        base = contact-h if lower else contact+.25
        corner = min(h*.42,width*.44)
        section = [(-width,0),(-width,h-corner),(-width+corner,h),
                   (width-corner,h),(width,h-corner),(width,0)]
        rings.append([V((x+dx,y,base+dz)) for dx,dz in section])
    shell(rings,[(IRON,STEEL,STEEL,STEEL,IRON,DARK)] if lower
          else [(CHROME,PEARL,BRASS,CHROME,STEEL,IRON)])


def comb(assembled=True):
    coupling()
    box((0,2,-23),(420,89,44),OCEAN,15)
    box((0,5,-9),(418,77,26),SUN,9)
    box((0,41,2),(406,36,12),IRON,4)
    for i in range(12):
        tooth((i-5.5)*34,True)
    # Low outboard skids protect both ends of the shear bar.
    for side in (-1,1):
        x = 223*side
        box((x,45,-7),(22,163,44),TEAL,10)
        box((x,130,-14),(20,142,20),STEEL,8)
        box((x,10,12),(23,59,17),IVORY,6)
        bolt((x,11,20),Z,6)
        for dx in (85,172):
            x = side*dx
            box((x,26,23),(21,65,14),TEAL,6)
            box((x,2,7),(21,15,31),TEAL,6)
            bolt((x,10,31),Z,6)
        box((side*133,-25,-16),(127,36,40),GOLD,10)
        for k in range(4):
            box((side*(86+30*k),-43,-15),(15,8,20),DARK,3)
    drum((0,2,37),Z,42,20,OCEAN,7)
    drum((0,2,50),Z,34,8,BRASS,3)
    bolt((0,2,55),Z,11)

    if assembled:
        add_motion(combMotion, comb.__name__)


def combMotion():
    box((0,39,12.4),(392,32,6),GOLD,2)
    box((0,32,20),(40,28,10),BRASS,4)
    # One tooth in each interval. One full stroke traverses a 34 mm pitch.
    for i in range(11):
        tooth((i-5)*34,False)


def reel(assembled=True):
    """Drive frame, flared rear catcher, fixed bed edge and end bearings."""
    coupling()
    # Open collector throat faces the reel. Floor rises toward the suction pipe.
    sections = []
    for y,width,top,bottom in [(-25,41,29,-29),(22,175,19,-57),(61,209,4,-113)]:
        sections.append([V((x,y,z)) for x,z in
                         ((-width,top),(width,top),(width,bottom),(-width,bottom))])
    shell(sections,[OCEAN,TEAL],capped=False)
    box((0,58,-54),(406,5,102),INK)
    box((0,62,6),(410,20,13),IVORY,4)
    box((0,99,-136),(414,93,18),OCEAN,5,Matrix.Rotation(-.25,3,'X'))
    box((0,151,-150),(413,49,14),STEEL,3)
    for side in (-1,1):
        d = X*side
        box((side*216,97,-63),(31,216,117),OCEAN,14)
        box((side*218,100,-17),(37,211,38),SUN,16)
        c = V((side*213,172,-40))
        drum(c,d,112,26,TEAL,7,28)
        drum(c+d*15,d,92,15,OCEAN,5,24)
        ring(c+d*23,d,83,5,7,IVORY,24)
        drum(c+d*24,d,50,21,BRASS,6,20)
        drum(c+d*34,d,36,7,DARK,2,20)
        for k in range(6):
            angle=TAU*k/6
            bolt(c+d*23+65*(cos(angle)*Y+sin(angle)*Z),d,7,STEEL)
        # Side pod encloses the belt from the rear bevel drive to the roller.
        box((side*230,88,-54),(27,156,63),TEAL,12)
        drum((side*230,21,-54),d,32,26,TEAL,8,16)
        bolt((side*244,21,-54),d,14)
        hose([(side*21,-19,18),(side*199,13,1),(side*210,102,2)],10,BRASS,8,37)
    for x in (-145,-106,106,145):
        bolt((x,61,12),Z,5)

    if assembled:
        add_motion(reelMotion, reel.__name__)


def reelMotion():
    """A through-axle spans two stationary cheek bearings."""
    drum(V(),X,22,398,IRON,4,18)
    for s in (-1,1):
        bolt((s*257,0,0),s*X,15)
    for x in (-188,-68,68,188):
        drum((x,0,0),X,91,10,OCEAN,3,24)
        drum((x,0,0),X,37,18,BRASS,3,18)
    for i in range(6):
        loops = []
        for t in range(19):
            x = t*21.5-193.5
            a = TAU*i/6 + t*.075
            radial = Y*cos(a) + Z*sin(a)
            tangent = X.cross(radial)
            loops.append([x*X + r*radial + u*tangent for r,u in
                          ((65,-15),(96,0),(101,5),(101,11),(93,7),(65,-6))])
        shell(loops,[(GOLD,IVORY,CHROME,STEEL,SUN,BRASS)])


def turbine(assembled=True):
    """Annular fan guard with open rear slots and a flared pickup shoe."""
    coupling()
    drum((0,22,0),Y,46,56,DARK,6)
    drum((0,49,0),Y,36,10,BRASS,4)
    # The open ribs behind the impeller protect the rotating blades.
    for y,r,w,c in [(28,106,9,TEAL),(44,137,14,SUN),(62,149,19,TEAL)]:
        ring((0,y,0),Y,r,w,9,c,32)
    for i in range(8):
        a = TAU*(i+.5)/8
        d = X*cos(a)+Z*sin(a)
        hose([d*42-Y*9,d*105+Y*28,d*136+Y*45,d*144+Y*64],
             6,IVORY if i%2 else TEAL,8)
        bolt(d*136+Y*42,-Y,6)
    lathe(V(),Y,[(54,143),(62,152),(110,152),(119,145),(119,133),(54,133)],
          [GOLD,TEAL,SUN,IVORY,DARK,BRASS],36,True)
    ring((0,84,0),Y,154,11,5,GLOW,36)
    # Smooth round-to-oval intake with its lip pitched toward the turf.
    rings = []
    for y,w,h,drop in [(117,144,144,0),(174,156,129,17),(225,186,95,56),(239,187,96,62),
                       (239,171,80,62),(225,170,79,56),(174,141,115,17),(117,132,132,0)]:
        rings.append([V((w*cos(a),y-.27*h*sin(a),-h*sin(a)-drop))
                      if y>120 else V((w*cos(a),y,-h*sin(a)))
                      for a in (j*TAU/32 for j in range(32))])
    shell(rings,[OCEAN,TEAL,GOLD,SUN,BRASS,DARK,GRIP,IRON],closed=True)
    for x in (-94,-47,0,47,94):
        z = math.sqrt(134*134-x*x)
        hose([(x,137,-z),(x,137,z)],4,STEEL,7)

    if assembled:
        add_motion(turbineMotion, turbine.__name__)


def turbineMotion():
    """High-pitch impeller on the longitudinal spindle."""
    for i in range(9):
        loops = []
        for j in range(8):
            a = TAU*i/9 + j*.088
            r = X*cos(a)+Z*sin(a)
            t = Y.cross(r)
            loops.append([r*(26+j*14)+t*u+Y*y for u,y in
                          ((-18,-17),(-14,-21),(22,13),(20,19),(15,18))])
        shell(loops,[(IVORY,SUN,STEEL,CHROME,BRASS)])
    lathe(V(),Y,[(-32,24),(-26,36),(13,36),(24,31),(29,17)],
          [IRON,TEAL,SUN,LEMON],24)
    bolt((0,29,0),Y,12)


def crown(assembled=True):
    """Low rotary deck, rear pickup duct, spindle tower and trailing wheels."""
    coupling()
    c = V((0,166,-92))
    # Bell-shaped enclosure above the moving skirt.
    lathe(c,Z,[(-14,205),(22,205),(37,194),(52,150),(58,108),(66,77),
               (100,66),(113,50),(113,27),(-7,27),(-7,199)],
          [TEAL,GOLD,SUN,IVORY,TEAL,OCEAN,BRASS,DARK,IRON,GRIP,DARK],40,True)
    ring(c+Z*1,Z,208,15,10,IVORY,40)
    # The pickup channel runs from the trailing edge to the barrel.
    box((0,5,-45),(151,94,112),OCEAN,27)
    box((0,42,8),(124,108,47),TEAL,17)
    for side in (-1,1):
        x = side*157
        box((x,25,-67),(52,149,49),OCEAN,14)
        drum((x,-45,-115),X,48,44,DARK,9,18)
        drum((x,-45,-115),X,32,53,BRASS,5,18)
        bolt((x+side*28,-45,-115),X*side,14)
        hose([(side*49,2,-22),(side*73,66,7),(side*64,149,0)],12,BRASS,9,36)
    # An open stationary fan cage exposes a shaft-driven cooling impeller.
    ring(c+Z*133,Z,93,42,9,TEAL,28)
    ring(c+Z*154,Z,95,12,12,BRASS,28)
    for i in range(8):
        a = i*TAU/8
        r = X*cos(a)+Y*sin(a)
        hose([c+r*142+Z*48,c+r*90+Z*115,c+r*89+Z*160,c+Z*166],6,
             IVORY if i%2 else OCEAN,8)
        bolt(c+r*156+Z*53,Z,7)
    drum(c+Z*166,Z,22,19,SUN,5,16)
    bolt(c+Z*176,Z,10)

    if assembled:
        add_motion(crownMotion, crown.__name__)


def crownMotion():
    """A single shaft couples the spiral pickup spool and the cooling impeller."""
    drum(Z*55,Z,19,183,IRON,4,18)
    drum(-Z*26,Z,179,20,OCEAN,6,32)
    drum(-Z*49,Z,149,42,DARK,6,28)
    ring(-Z*52,Z,173,13,34,BRASS,32)
    for i in range(12):
        loops = []
        for j in range(9):
            a = i*TAU/12+j*.049
            r = X*cos(a)+Y*sin(a)
            t = Z.cross(r)
            p = r*(122+j*9)
            loops.append([p+t*u+Z*z for u,z in ((-10,-64),(8,-64),(8,-34),(-10,-34))])
        shell(loops,[(STEEL,BRASS,SUN,IVORY)])
    for i in range(7):
        a = TAU*i/7
        d = X*cos(a) + Y*sin(a)
        box(d*44+Z*136,(71,20,12),SUN,4,Matrix.Rotation(a,3,'Z')@Matrix.Rotation(.54,3,'X'))
    drum(Z*135,Z,24,35,BRASS,6,16)


MOTION_ORIGINS = {
    'comb': V(), 'reel': V((0,172,-40)), 'turbine': V((0,87,0)), 'crown': V((0,166,-92))
}


def add_motion(motion, name):
    """Generate the full head for Blender studio renders of the equipment."""
    objects = set(bpy.context.scene.objects)
    motion()
    for obj in set(bpy.context.scene.objects)-objects:
        obj.location = MOTION_ORIGINS[name]*.001


def wing(side, small):
    # Stained enamel panels, inset ribs and a continuous brass leading edge.
    anchor = V((111*side,92 if small else 18,115))
    span = V((side*.83,.58,.29) if small else (side*.87,-.06,.66)).normalized()
    chord = V((0,.87,.42))
    n = (side*span).cross(chord).normalized()
    chord = n.cross(span)*side
    def point(x,y,z=0):
        return anchor + (.71 if small else 1)*(x*span+y*chord+n*z)
    boundary = [(0,0),(71,-32),(190,-66),(262,-69),(304,-58),
                (331,-32),(335,3),(322,33),(289,55),(243,63),(176,58),(72,32)]
    loops = [[point(x,y,z) for x,y in boundary[::int(side)]] for z in (-5,5)]
    shell(loops, SKY, label='Flight cell')
    hose([point(x,y,0) for x,y in boundary],9,BRASS,7,loop=True)
    for z in (-6,6):
        hose([point(20,0,z),point(203,-10,z),point(263,-63,z)],4,IVORY,6,18)
        hose([point(180,-9,z),point(211,58,z)],4,IVORY,6)
        hose([point(82,-4,z),point(135,-51,z)],4,IVORY,6)
    drum(anchor,n,37,36,DARK,6,16)
    drum(anchor+n*20,n,23,13,BRASS,4,12)
    bolt(anchor+n*27,n,11)


def bee():
    # Spun brass abdomen and bumper strips.
    lathe(V(),Y,[(-27,150),(-4,181),(35,179),(64,180),(74,178),(113,174),(122,168),
                 (154,161),(165,155),(191,144),(203,137),(226,119),(242,103),(263,77),
                 (268,68),(278,37)],
          [OCEAN,DARK,SUN,GOLD,DARK,COPPER,SUN,GOLD,DARK,PATINA,SUN,GOLD,DARK,
           COPPER,BRASS],32,aspect=.88)
    lathe(V(),Y,[(263,53),(276,49),(292,41),(295,35),(294,29),(279,26)],
          [DARK,TEAL,BRASS,MINT,GLOW],24)
    drum((0,286,0),Y,22,13,GLOW,4,18)
    # Pilot's helmet, pearl trim and bent glass.
    lathe(V(),Y,[(-232,146),(-215,171),(-194,185),(-163,197),(-116,206),
                 (-58,202),(-24,194),(-16,192),(-10,190),(0,184)],
          [GOLD,SUN,LEMON,SUN,SUN,SUN,GOLD,IVORY,GOLD],36,aspect=.91)
    lathe(V(),Y,[(-253,124),(-246,148),(-239,161),(-226,172),(-211,170),(-192,163)],
          [DARK,BRASS,IVORY,GOLD,COPPER],36,aspect=.8)
    lathe(V(),Y,[(-268,70),(-263,111),(-252,142),(-238,150),(-222,147)],
          [INK,INK,DARK,DARK],36,aspect=.78)
    for s in (-1,1):
        # Rounded luminous eyes, reflection, and warm cheeks.
        orb((s*68,-266,16),(23,12,39),GLOW,18)
        orb((s*65-5,-277,30),(10,4,13),PEARL,10,6)
        orb((s*101,-261,-28),(22,6,8),CORAL,16,6)
        # Copper ear caps with honeycomb fasteners.
        d = X*s
        c = d*189 - Y*109
        drum(c,d,70,36,DARK,6,24)
        drum(c+d*19,d,61,16,BRASS,4,24)
        drum(c+d*26,d,49,16,TEAL,4,24)
        drum(c+d*35,d,36,8,OCEAN,3,18)
        for i in range(6):
            a = TAU*i/6
            drum(c+d*38+24*(cos(a)*Y+sin(a)*Z),d,8,6,GLOW,n=6)
        bolt(c+d*40,d,11)
        # Springy antenna stalks and fender lights.
        p = V((s*129,-159,268))
        hose([(s*64,-106,152),(s*76,-119,210),(s*111,-141,263),p],9,DARK,10,24)
        drum((s*66,-108,174),Z,21,23,COPPER,4,14)
        drum((s*66,-108,184),Z,17,11,BRASS,2,14)
        orb(p,(29,29,29),GOLD,14)
        orb(p-Y*13+Z*7,(21,21,21),LEMON,12)
        for i in range(2):
            y = -106 + 181*i
            z = -173 + i*24
            hose([(s*94,y,-112),(s*122,y-8,z),(s*91,y-31,z-34)],13,DARK,8)
            orb((s*122,y-8,z),(19,19,19),BRASS,10,6)
            orb((s*90,y-31,z-34),(23,30,21),TEAL,12,6)
        wing(s,True)
        wing(s,False)
    hose([(-24,-269,-26),(-17,-270,-35),(0,-270,-40),(17,-270,-35),(24,-269,-26)],
         5,SKY,8,5)
    # A little amber warning beacon behind the wing joint.
    drum((0,42,158),Z,46,21,DARK,6,18)
    lathe((0,42,166),Z,[(0,37),(22,37),(34,30),(39,18)], [CORAL,GOLD,LEMON],16)


def impeller():
    # The leading edge of each fan blade sits above the trailing edge.
    drum(V(),Z,24,22,IRON,3,16)
    for j in range(5):
        r=Matrix.Rotation(j*TAU/5,3,'Z')
        box(r@V((71,0,0)),(111,23,5),GRIP,2,r@Matrix.Rotation(.27,3,'X'),1)
        box(r@V((118,0,0)),(11,23,6),SUN,1,r@Matrix.Rotation(.27,3,'X'),1)
    bolt(Z*11,Z,10,STEEL)


def courier():
    # Gold stripes retain the workshop badge's colours. The cargo basket
    # connects to the underside of the blower at z = -143 mm.
    box((0,0,-18),(343,465,251),DARK,76,seg=5)
    box((0,0,36),(348,477,189),SUN,65,seg=5)
    box((0,16,107),(283,353,75),GOLD,36,seg=4)
    for y in (-53,39,126):
        box((0,y,136),(245,37,24),GRIP,10,seg=2)
    for s in (-1,1):
        box((s*164,23,-35),(30,276,116),OCEAN,13,seg=2)
        for j in range(8):
            box((s*180,112-24*j,-37),(8,12,64),INK,3,seg=1)
        for t in (-1,1):
            hub=V((354*s,214*t,117))
            start=V((112*s,106*t,28))
            hose([start,start.lerp(hub,.46),hub-Z*29],19,IRON,9)
            hose([start-Z*24,start.lerp(hub,.4)-Z*19,hub-Z*31],8,DARK,7)
            ring(hub,Z,151,56,13,DARK,28)
            ring(hub+Z*23,Z,153,12,16,SUN,28)
            ring(hub-Z*23,Z,152,6,14,TEAL,28)
            drum(hub-Z*21,Z,27,26,TEAL,3,16)
            for j in range(3):
                u=V((sin(j*TAU/3),cos(j*TAU/3),0))
                drum(hub-Z*21+u*80,u,5,126,STEEL,n=6)
            box(hub+X*s*150,(12,52,25),CORAL if s<0 else GLOW,4,seg=1)
        hose([(110*s,131,-92),(161*s,135,-200),(161*s,101,-222),
              (161*s,-118,-222),(135*s,-154,-99)],10,STEEL,8,19)
        drum((161*s,10,-222),Y,14,177,GRIP,2,10)
    # Survey camera, running lights and lifting shackle.
    drum((0,-238,11),Y,66,32,DARK,5)
    drum((0,-255,11),Y,50,14,STEEL,3)
    drum((0,-265,11),Y,41,11,OCEAN,4)
    drum((0,-271,11),Y,26,6,INK,2)
    drum((-13,-275,22),Y,7,3,SKY,n=10)
    for s in (-1,1):
        box((102*s,-236,34),(43,14,21),IVORY,6)
    ring((0,16,-146),Z,132,24,17,IRON)
    ring((0,12,161),Y,38,11,9,STEEL,16)


if __name__ == '__main__':
    pack.begin()
    courier()
    pack.capture('bee')
    pack.begin()
    impeller()
    pack.capture('beeRotor')
    pack.save('equipment')
