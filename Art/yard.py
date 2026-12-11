"""Working waterfront props. Run with blender -b --factory-startup -P Art/yard.py.

Dimensions in mm. Local Blender +Y faces Unity +Z. Pivots sit at ground
level except for the centred moving bale. The top of the pad is 38 mm high.
All grit, grain, fibres and patina are geometry, using the same packed vertex
colours as the rest of the island. No textures or random state at runtime.
"""
import bpy
import os
import random
import sys
from mathutils import Vector as V

sys.dont_write_bytecode = True
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import pack
from equipment import X,Y,Z,TAU,cos,sin,box,drum,lathe,ring,hose,shape,shell,orb

BLACK, IRON, OXIDE = '#212727','#404846','#7B5137'
STEEL, GALV, ZINC = '#6B7473','#8E9996','#B7BCB0'
ROPE, HEMP, FLAX = '#9C8158','#BBA172','#DBBE88'
TIMBER, SAP, GRAIN, TAR = '#786049','#936F4D','#564231','#40352C'
RUST = '#A96133'
YELLOW, STRAW, CLAY = '#CA9337','#E4B660','#91652C'
CREAM, GLASS, JADE = '#DAD7BF','#92B3A7','#557A71'
CONCRETE = ['#A8A697','#A3A193','#A09E91','#A6A497','#9D9B8F','#A4A295']


def stud(p,axis,r=10,col=GALV):
    drum(p,axis,r*1.44,r*.37,IRON,n=10)
    drum(V(p)+axis*r*.37,axis,r,r*.82,col,n=6)


def beam(start,end,width,height,color,bevel=0):
    start,end=V(start),V(end)
    d=end-start
    box((start+end)*.5,(width,height,d.length),color,bevel,Z.rotation_difference(d),1)


class Flecks:
    """Batch the irregular chips and plant fibres, keeping the scene editable."""
    def __init__(self,seed):
        self.rng=random.Random(seed)
        self.verts,self.faces,self.palette=[],[],[]

    def quad(self,points,color):
        j=len(self.verts)
        self.verts.extend(points)
        self.faces.append((j,j+1,j+2,j+3))
        self.palette.append(color)

    def flake(self,p,r,v,color):
        self.quad((p-r-v*.2,p-r*.51-v,p+r+v*.12,p+r*.26+v),color)

    def stroke(self,p,q,t,color):
        self.quad((p-t,q-t*.71,q+t*.64,p+t),color)

    def finish(self,name):
        shape(name,self.verts,self.faces,self.palette)


def yardPad():
    # Broom-finished concrete in six pours. The front trench is genuinely
    # inset behind the steel frame, with no coincident cover faces.
    fl=Flecks(1)
    rng=fl.rng
    box((0,0,-38),(3366,3567,114),'#615F56',14)
    for side in (-1,1):
        for i,(y0,y1) in enumerate(((-1800,-235),(-225,1299),(1541,1800))):
            x0=852*side
            box((x0,(y0+y1)/2,-9),(1696,y1-y0,94),CONCRETE[2*i+(side>0)],12,seg=1)
            for _ in range(73 if i<2 else 25):
                x=x0+rng.uniform(-791,791)
                y=rng.uniform(y0+43,y1-43)
                c=rng.choice(['#BCB9A5','#929389','#98968A','#B4B1A2'])
                fl.flake(V((x,y,38.7)),V((rng.uniform(3,34),rng.uniform(-9,9),0)),
                         Y*rng.uniform(1,7),c)
        # Exposed shoulders either side of the drain.
        box((side*1554,1420,-9),(292,242,94),CONCRETE[0],12,seg=1)
        # Worn-out paint at the corners. No raised kerb on the walking line.
        for sy in (-1,1):
            x=side*1465
            y=sy*1650
            box((x,y,39),(338,60,3),'#CBA450',1,seg=1)
            box((side*1605,y-sy*184,39),(58,310,3),'#D0AA5B',1,seg=1)
            for _ in range(30):
                if rng.random()<.5:
                    p=V((x+rng.uniform(-155,155),y+rng.uniform(-21,21),41))
                else:
                    p=V((side*1605+rng.uniform(-21,21),y-sy*rng.uniform(39,338),41))
                fl.flake(p,X*rng.uniform(3,13),Y*rng.uniform(2,9),CONCRETE[1])
    # Three removable slotted castings above a continuous trench.
    box((0,1420,15),(2820,233,18),BLACK)
    for y in (1316,1524):
        box((0,y,31),(2810,25,17),IRON,3,seg=1)
        box((0,y,40),(2800,6,2),STEEL)
    for i in (-1,0,1):
        x=i*935
        for j in (-1,1):
            box((x+j*446,1420,32),(33,200,14),IRON,3,seg=1)
            for s in (-1,1):
                drum((x+j*446,1420+66*s,39),Z,9,3,BLACK,n=6)
        box((x,1420,30),(886,18,13),IRON)
        for k in range(17):
            p=x+(k-8)*51
            box((p,1420,31),(27,195,16),('#505754' if k%5 else '#555750'),3,seg=1)
            if k%3==0:
                fl.flake(V((p,1355,40)),X*8,Y*24,OXIDE)
    # Aggregate, rain lines and small fractures propagating from the seams.
    for x,y,a in [(9,834,.47),(-1683,-718,.21),(953,-247,-.93),(-1385,1287,-1.29)]:
        p=V((x,y,39.4))
        for i in range(8):
            b=a+rng.uniform(-.77,.77)
            ray=V((cos(b),sin(b),0))
            q=p+ray*rng.uniform(27,97)
            fl.stroke(p,q,Z.cross(ray)*(4-i*.36),'#716F64')
            if i==4:
                fl.stroke(p,p+ray*31+Z.cross(ray)*68,-ray*2,'#858276')
            p=q
    for _ in range(74):
        x=rng.uniform(-1280,1280)
        p=V((x,rng.uniform(1216,1290),40.4))
        fl.flake(p,V((7,rng.uniform(-13,13),0)),Y*2,rng.choice(['#66683B','#808242','#A29853']))
    fl.finish('Concrete wear')


def bale(x,y,z,seed):
    # Each layer has independent compression bands. Fine horizontal fibres
    # break up the silhouette along the flanks, ends and top.
    fl=Flecks(seed)
    rng=fl.rng
    center=V((x,y,z))
    palette=[
        ('#85823E','#96934A','#AAA451','#747538'),
        ('#737538','#848741','#9D9848','#70703D'),
        ('#918341','#A5964B','#B7A85D','#897A3E'),
    ][seed%3]
    flecks=palette+('#625C33','#BBB66C','#C1AF63')
    loops=[]
    for j in range(14):
        h=402*j/13
        w=460+rng.uniform(-8,6)-(25 if j in (0,13) else 0)
        d=406+rng.uniform(-6,6)-(22 if j in (0,13) else 0)
        cut=31
        loops.append([center+V((u,v,h+(rng.uniform(-6,6) if 0<j<13 else 0)))
                      for u,v in [(-w+cut,-d),(w-cut,-d),(w,-d+cut),(w,d-cut),
                                  (w-cut,d),(-w+cut,d),(-w,d-cut),(-w,-d+cut)]])
    shell(loops,[(palette[i],palette[1],palette[(i+2)%4],palette[3])
                 for i in [1,0,1,3,0,1,0,2,1,0,3,1,2]])
    for side in range(4):
        # Interpolate fibres directly on the four long faces of the bale.
        i,j=2*side,(2*side+1)%8
        for _ in range(99):
            k=rng.randrange(13)
            t=rng.random()
            a=loops[k][i].lerp(loops[k+1][i],t)
            b=loops[k][j].lerp(loops[k+1][j],t)
            d=(b-a).normalized()
            p=a.lerp(b,rng.uniform(.065,.935))+d.cross(Z)*rng.uniform(3,8)
            fl.flake(p,d*rng.uniform(10,52)+Z*rng.uniform(-17,17),Z*rng.uniform(2,6),rng.choice(flecks))
    for _ in range(94):
        p=center+V((rng.uniform(-388,388),rng.uniform(-345,345),rng.uniform(403,408)))
        fl.flake(p,V((rng.uniform(9,39),rng.uniform(-35,35),0)),Y*rng.uniform(2,7),rng.choice(flecks))
    fl.finish('Pressed meadow fibres')
    for tx in (-264,264):
        q=center+X*(tx+rng.uniform(-14,14))
        # Two natural fibre ties lie tight against the compressed grass.
        loop=[q+V((0,v,h)) for v,h in [(-379,-6),(380,-6),(412,25),(412,375),
              (380,407),(-380,407),(-412,375),(-412,25)]]
        hose(loop,8,FLAX,7,loop=True)
        knot=q+V((0,415,236))
        orb(knot,(15,11,12),HEMP,7,4)
        hose([knot,knot+V((-21,12,-23)),knot+V((-31,7,-91))],5,HEMP,5)
        hose([knot,knot+V((17,9,-22)),knot+V((22,8,-58))],5,ROPE,5)


def fuelBale():
    """One moving block with tied faces. The origin is at its bounding centre."""
    before=set(bpy.context.scene.objects)
    bale(0,0,-201,13)
    block=set(bpy.context.scene.objects)-before
    points=[v.co for obj in block for v in obj.data.vertices]
    lo,hi=[V(f(p[k] for p in points) for k in range(3)) for f in (min,max)]
    scale=V(size/length for size,length in zip((.910,.700,.350),hi-lo))
    for obj in block:
        obj.scale=scale
        obj.location=V(-.5*x*k for x,k in zip(lo+hi,scale))


def baleRack():
    fl=Flecks(46)
    rng=fl.rng
    # Hot-dipped uprights and open pallet floor. The lower slots admit forks.
    for x in (-1002,0,1002):
        box((x,0,86),(102,996,98),IRON,7,seg=1)
        for y in (-451,451):
            box((x,y,26),(142,124,52),STEEL,7,seg=1)
            box((x,y,7),(144,126,14),OXIDE,3,seg=1)
    for i in range(9):
        y=(i-4)*110
        box((0,y,149),(2066,99,45),rng.choice((SAP,TIMBER,'#957854')),7,seg=1)
        for s in (-1,1):
            stud((s*987,y,172),Z,7)
        for _ in range(7):
            p=V((rng.uniform(-873,873),y+rng.uniform(-34,34),172.5))
            fl.flake(p,X*rng.uniform(27,150),Y*rng.uniform(2,4),GRAIN)
    for side in (-1,1):
        x=side*1034
        for y in (-466,466):
            box((x,y,904),(75,74,1618),STEEL,6,seg=1)
            box((x,y,1708),(83,82,25),IRON,6,seg=1)
            box((x,y,201),(92,91,164),OXIDE,6,seg=1)
            for k in range(9):
                h=345+k*148
                box((x,y+37, h),(20,3,42),IRON)
            for h in (151,248,771,1547):
                stud((x,y+47,h),Y,11,ZINC)
            for _ in range(15):
                p=V((x+rng.uniform(-22,22),y+38, rng.uniform(296,1683)))
                fl.flake(p,X*rng.uniform(3,9),Z*rng.uniform(4,29),rng.choice((RUST,OXIDE,GALV)))
        for z in (428,793,1365,1574):
            box((x,0,z),(44,901,58),GALV,4,seg=1)
            for s in (-1,1):
                stud((x+side*38,s*466,z),side*X,11)
        beam((x,407,260),(x,-401,1320),24,51,IRON,4)
        # Chipped steel end stops, with a single dull ochre identification band.
        box((x,466,1450),(78,80,117),YELLOW,4,seg=1)
    for z in (435,1107,1574):
        box((0,-465,z),(2040,57,52),STEEL,5,seg=1)
    for s in (-1,1):
        beam((-1030,-492,332 if s==1 else 1490),(1030,-492,1490 if s==1 else 332),45,13,IRON)
        for h in (332,1490):
            stud((1034*s,-504,h),-Y,13)
    for i,(x,y,z) in enumerate([(-478,0,176),(473,5,176),(-479,10,589),(484,-10,589),
                                (-465,11,1002)]):
        bale(x,y,z,10+i)
    # Chaff caught in the lower lip of the rack.
    for j in range(66):
        p=V((rng.uniform(-951,951),rng.uniform(419,479),175))
        fl.flake(p,V((rng.uniform(7,28),rng.uniform(-15,15),0)),Y*4,rng.choice(('#9F963D','#76753F','#B9AF5D')))
    fl.finish('Worn metal and chaff')


def pot(center):
    # Glazed ceramic. Tie coordinates lie in the upper groove.
    d=V(center)
    lathe(d,Z,[(-286,26),(-246,28),(-230,22),(-205,20),(-195,34),
               (-152,46),(-144,90),(-128,94),(-110,74),(-98,51),(-85,49),
               (-76,82),(-63,84),(-43,57),(-37,52),(-26,60),(-13,55),
               (-10,43),(5,42),(13,59),(32,57),(43,42)],
          [IRON,GALV,STEEL,IRON,JADE,JADE,GLASS,CREAM,CREAM,GLASS,JADE,
           GLASS,CREAM,CREAM,GLASS,CREAM,JADE,GLASS,GLASS,CREAM,CREAM],16)
    ring(d,Z,49,10,9,IRON,14)
    drum(d-Z*239,Z,47,11,STEEL,n=12)


def utilityPole():
    # A split, weathered softwood shaft. The grain runs up the taper.
    fl=Flecks(51)
    rng=fl.rng
    n=14
    sizes=[(-85,134),(280,135),(587,128),(1490,122),(2740,113),
           (4280,107),(5140,103),(5658,99),(5694,93)]
    rays=[V((cos(i*TAU/n),sin(i*TAU/n),0))*rng.uniform(.975,1.025) for i in range(n)]
    loops=[[Z*z+r*d for d in rays] for z,r in sizes]
    bark=['#725D48',TIMBER,'#8F7156','#6B5845','#7D664D',TIMBER,SAP,
          '#74583F','#655341','#8C7258','#856A50','#765C43','#695641',TIMBER]
    shell(loops,[TAR,'#544233']+[bark]*5+[GRAIN])
    for i in range(n):
        for _ in range(18):
            m=rng.randrange(2,len(loops)-1)
            edge=(i+1)%n
            u=rng.uniform(.09,.91)
            low=loops[m][i].lerp(loops[m][edge],u)
            high=loops[m+1][i].lerp(loops[m+1][edge],u)
            t=rng.uniform(.03,.93)
            p=low.lerp(high,t)+rays[i]*1.7
            across=Z.cross(rays[i])
            q=low.lerp(high,min(1,t+rng.uniform(.06,.61)))+rays[i]*1.7+across*rng.uniform(-4,4)
            fl.stroke(p,q,across*rng.uniform(1.3,3.1),rng.choice((GRAIN,SAP,'#594633','#947A5A')))
    for h,r in ((192,141),(441,137),(1380,130),(2130,124),(4957,110),(5194,109)):
        ring(Z*h,Z,r,37,12,IRON,16)
        stud((0,r,h),Y,10,GALV)
    # Braced crossarm with metal end caps; three consistent cable anchors.
    box((0,0,5210),(2010,135,134),TIMBER,8,seg=1)
    for side in (-1,1):
        box((side*982,0,5210),(52,148,154),GALV,5,seg=1)
        beam((side*62,87,4405),(side*746,87,5187),57,17,STEEL,4)
        for x,z in ((69,4413),(727,5171)):
            stud((side*x,99,z),Y,19,ZINC)
        for j in range(21):
            p=V((side*rng.uniform(192,909),69,5210+rng.uniform(-52,52)))
            fl.flake(p,X*rng.uniform(16,77),Z*rng.uniform(1.2,4.6),rng.choice((SAP,GRAIN)))
        pot((side*830,0,5520))
        box((side*830,0,5281),(131,127,16),STEEL,3,seg=1)
    drum((0,0,5688),Z,104,52,STEEL,6,16)
    pot((0,0,5920))
    # The exposed service side has a galvanized conduit and lockable meter box.
    hose([(-77,96,4803),(-93,115,4717),(-92,117,2525),(-68,157,2385),
          (-68,170,2047)],20,STEEL,10,55)
    hose([(-77,96,4798),(-111,111,4905),(-135,117,5314),(-578,87,5268),
          (-803,45,5337),(-829,21,5515)],10,BLACK,8,39)
    for z in (2690,3561,4486):
        box((-73,103,z),(111,52,29),IRON,5,seg=1)
        drum((-92,117,z),Z,27,31,ZINC,n=10)
    box((0,154,1769),(345,201,586),STEEL,15)
    box((0,243,1769),(319,59,539),GALV,10)
    box((0,168,2065),(372,249,37),IRON,7)
    box((0,267,1682),(285,22,10),IRON)
    for i in range(4):
        box((0,278,1556+i*29),(171,16,11),STEEL,3,seg=1)
    drum((0,280,1884),Y,102,37,IRON,6,20)
    drum((0,299,1884),Y,89,27,JADE,5,20)
    drum((0,313,1884),Y,77,5,CREAM,n=20)
    box((0,318,1894),(106,8,27),BLACK)
    for j in range(5):
        box(((j-2)*19,323,1894),(10,4,16),GLASS)
    stud((-124,274,1730),Y,12,ZINC)
    for s in (-1,1):
        hose([(s*74,177,1499),(s*74,177,1273),(s*66,124,1147),
              (s*66,122,-29)],17,IRON if s==1 else BLACK,9,64)
        for h in (317,1038):
            drum((s*66,122,h),Z,22,26,GALV,n=10)
    # A small enamel electrical warning sign fixed above the isolation box.
    box((0,131,2475),(141,29,154),IRON,8,seg=1)
    shape('Warning plate',[(-65,147,2416),(0,147,2530),(65,147,2416)],[(0,1,2)],YELLOW)
    shape('Voltage',[(-6,148,2500),(12,148,2500),(-7,148,2468),(11,148,2471),
                     (-14,148,2427),(-4,148,2455),(-20,148,2455)],
          [(0,1,2,3,4,5,6)],BLACK)
    fl.finish('Split wood and rain checks')


def bollard():
    fl=Flecks(118)
    rng=fl.rng
    origin=V((-179,0,0))
    # Marine cast iron, a flared shoulder, and a worn yellow head.
    box(origin+Z*26,(510,517,52),IRON,18)
    box(origin+Z*9,(522,526,18),OXIDE,6)
    lathe(origin,Z,[(42,221),(58,214),(81,188),(100,154),(138,128),
                    (254,118),(327,124),(364,148),(395,185),(409,192),
                    (462,191),(478,169)], [BLACK,IRON,IRON,OXIDE,BLACK,IRON,BLACK,
                    CLAY,OXIDE,YELLOW,STRAW],24)
    ring(origin+Z*60,Z,213,19,33,BLACK,24)
    for j in range(8):
        a=(j+.5)*TAU/8
        x,y=cos(a),sin(a)
        p=origin+V((x,y,0))*(219/max(abs(x),abs(y)))
        stud(p+Z*54,Z,18,STEEL)
        # Radiating gussets transfer the load to the foot.
        side=V((y,-x,0))
        d=V((x,y,0))
        points=[origin+d*r+Z*z+side*t for t in (-12,12)
                for r,z in ((122,72),(216,72),(130,141))]
        shape('Cast web',points,[(0,2,1),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)],IRON)
    # A single continuous rope runs from the neck into a flat spiral coil.
    # Three strands share the cross section and twist along the path.
    turns=[]
    for j in range(65):
        a=TAU*(j/32-.25)
        turns.append(origin+V((143*cos(a),143*sin(a),181+j*1.05)))
    a,b,c,d=turns[-1],V((35,-143,245)),V((89,-227,17)),V((281,-227,17))
    for j in range(1,23):
        t=j/23
        turns.append((1-t)**3*a + 3*t*(1-t)**2*b + 3*t*t*(1-t)*c + t**3*d)
    for j in range(126):
        a=(j/34-.25)*TAU
        r=177-j*.93
        turns.append(V((281+r*cos(a),(r+50)*sin(a),16+1.5*cos(4*a))))
    # Short whipped end lies inside the innermost turn.
    tail=(turns[-1]-turns[-2]).normalized()
    for i in range(6):
        drum(turns[-1]-tail*(i*5+1),tail,16,5,IRON,n=10)
    loops=[]
    for j,p in enumerate(turns):
        d=(turns[min(len(turns)-1,j+1)]-turns[max(0,j-1)]).normalized()
        side=d.cross(Z).normalized()
        top=side.cross(d)
        loops.append([p+(top*cos(k*TAU/12+j*.45)+side*sin(k*TAU/12+j*.45))*
                      (13.4 if k%4==0 else 15) for k in range(12)])
    shell(loops,[(ROPE,HEMP,'#B59868','#A68857')])
    for i in range(92):
        a=rng.random()*TAU
        r=rng.uniform(112,166)
        d=V((cos(a),sin(a),0))
        p=origin+d*r+Z*479.1
        fl.flake(p,Z.cross(d)*rng.uniform(4,16),d*rng.uniform(2,7),
                 rng.choice((CLAY,OXIDE,STRAW)))
    for i in range(24):
        a=(i+.5)*TAU/24
        d=V((cos(a),sin(a),0))
        for j in range(rng.randrange(1,4)):
            p=origin+d*191+Z*rng.uniform(420,453)
            fl.flake(p,Z.cross(d)*rng.uniform(7,19),Z*rng.uniform(2,11),rng.choice((CLAY,OXIDE)))
    fl.finish('Flaking enamel and rope twist')


if __name__ == '__main__':
    for build in (yardPad,baleRack,utilityPole,bollard,fuelBale):
        pack.begin()
        build()
        pack.capture(build.__name__)
    pack.save('yard')
