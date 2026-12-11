"""Navigation aids and the island packet ferry. Blender metres, +Y ahead."""
import os
import sys
from math import sin,cos,pi,tau
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from island import (at, make_mesh, loft, lathe, cyl, ring, link, box, panel, pennant,
                    deep, iron, chalk, cream, glass, brass, red, wood, steel, darksteel)
from launch import tube, cleat, coil
import pack

slate='253844'
sea='147378'
orange='DE5624'
zinc='91ABB2'
varnish='965535'
deck='B38E62'

def marker(paint,starboard):
    lathe([(-.64,.15),(-.32,.17),(-.12,.466),(.18,.48),(.215,.51),(.27,.51),
           (.31,.47),(.401,.443),(.424,.34),(.438,.24)],
          [slate,iron,paint,deep,slate,deep,paint,paint,steel],20)
    ring((0,0,.188),.489,.024,iron,20)
    cyl((0,0,.48),.187,.104,iron,16)
    for k in range(4):
        with at(rot=(0,0,k*pi/2)):
            link((.268,0,.39),(.128,0,1.236),.027,paint)
            link((.268,0,.39),(0,.128,1.236),.012,zinc)
            cyl((.338,0,.423),.023,.026,steel,6)
    lathe([(1.18,.19),(1.244,.20),(1.263,.185),(1.404,.163),(1.433,.183),
           (1.592,.163),(1.635,.197),(1.709,.199)], [iron,steel,paint,paint,cream,paint,iron])
    cyl((0,0,1.817),.102,.212,'FFE694',16)
    for j in range(4):
        a=j*pi/2
        cyl((.113*sin(a),.113*cos(a),1.816),.01,.228,steel,6)
    cyl((0,0,1.933),.126,.04,iron,16)
    cyl((0,0,2.004),.021,.126,zinc,8)
    if starboard:
        lathe([(2.048,.151),(2.354,.018)],paint,12)
    else:
        cyl((0,0,2.177),.129,.257,paint,12,.014)

def beam():
    # Fragment intensity is evaluated from distance along the optical axis.
    with at(rot=(-pi/2,0,0)):
        lathe([(1.17,.47),(42,4.7)],chalk,36,False)

def ferry():
    # Welded hull at the waterline, raised sheer and a transom at the stern.
    side=[(0,9.28,.86),(-1.21,8.29,.64),(-2.154,6.56,.34),(-2.695,4.68,.12),
          (-2.874,2.664,0),(-2.912,-3.70,0),(-2.827,-6.54,.04),(-2.543,-7.83,.14),
          (-1.894,-8.355,.18)]
    edge=side+[(-x,y,h) for x,y,h in reversed(side[1:])]
    levels=[(.722,-1.31),(.88,-.48),(.921,.069),(.932,.168),(.974,1.165),
            (.986,1.291),(1,1.55),(1.015,1.63),(1,1.72),(.994,1.831),(.946,1.831)]
    loft([[(x*f,y*(.73+.27*f),z+h*f) for x,y,h in edge] for f,z in levels],
         [iron,red,chalk,slate,brass,sea,iron,deep,cream,deck])
    # Passenger salon and covered upper promenade.
    for z,w,l,h,c in [(1.875,4.77,13.44,.22,slate),(2.95,4.71,13.34,2.09,cream),
                        (2.215,4.754,13.38,.183,red),(4,5.56,14,.215,sea),(4.126,5.41,13.91,.112,wood)]:
        box((0,-.59,z),(w,l,h),c,.058)
    for s in (-1,1):
        for i in range(11):
            y=i*1.161-6.48
            box((s*2.372,y,3.177),(.069,.969,1.012),slate,.033)
            box((s*2.416,y,3.177),(.031,.812,.855),glass,.011)
            box((s*2.436,y,3.45),(.017,.80,.042),zinc)
            cyl((s*2.59,y,2.952),.043,2.14,chalk,8)
            cyl((s*2.59,y,4.63),.034,.924,steel,8)
        for z in (4.52,4.78,5.08):
            link((s*2.59,-6.52,z),(s*2.59,5.19,z),.042 if z>5 else .02,varnish if z>5 else steel)
        for i in range(7):
            y=2.4-1.36*i
            with at((s*(2.85 if i<6 else 2.71),y,.762),(0,pi/2,0)):
                ring((0,0,0),.195,.035,brass,14)
                cyl((0,0,0),.178,.052,glass,16)
        for y in (-5.84,-2.64,1.36,3.01):
            with at((s*2.748,y,4.55),(0,pi/2,0)):
                ring((0,0,0),.295,.072,orange,22)
                for j in range(4):
                    with at(rot=(0,0,j*pi/2)):
                        box((0,.288,0),(.109,.149,.137),cream,.021)
        for y in (-5.38,-4.24,-3.1):
            box((s*1.535,y,4.448),(1.38,.495,.512),varnish,.093)
            box((s*1.535,y-.235,4.837),(1.38,.093,.49),wood,.045)
        # Rescue skiffs suspended on davits.
        for y in (-1.8,.32):
            link((s*2.04,y,4.176),(s*2.39,y,5.843),.075,cream)
            link((s*2.39,y,5.843),(s*2.989,y,5.843),.078,cream)
            link((s*2.947,y,5.843),(s*2.947,y,5.16),.016,iron)
        with at((s*2.95,-.74,4.77)):
            loft([[(rx*cos(a*pi/10),ry*sin(a*pi/10),z) for a in range(20)]
                  for rx,ry,z in [(.228,1.24,0),(.547,1.83,.341),(.58,1.85,.457),(.52,1.77,.52)]],
                 [orange,cream,orange])
        tube([(s*2.37,5.49,3.09),(s*1.97,6.641,3.244),(s*.971,7.99,3.48),(0,8.675,3.563)],.046,slate)
        for x,y,z in [(2.37,5.49,3.09),(1.97,6.641,3.244),(.971,7.99,3.48)]:
            cyl((s*x,y,z-.47),.033,.982,zinc,8)
        cleat((s*1.4,6.9,2.337),0,1.86)
    # Wheelhouse and chart room.
    box((0,3.677,5.36),(4.266,4.01,2.408),chalk,.168)
    box((0,3.677,6.573),(4.91,4.61,.194),sea,.074)
    for i in range(5):
        x=(i-2)*.801
        for y,z in [(5.699,5.713),(6.097,3.21)]:
            box((x,y,z),(.687,.095,1.006),slate,.046)
            box((x,y+.05,z),(.593,.035,.836),glass,.017)
    for s in (-1,1):
        for i in range(4):
            box((s*2.152,2.34+i*.869,5.729),(.064,.723,.937),glass,.028)
        cyl((s*2.29,5.45,6.79),.11,.23,red if s<0 else '41AE72',10)
    cyl((0,4.2,7.548),.06,2.03,zinc,10)
    box((0,4.2,8.13),(2.547,.128,.096),steel,.018)
    box((0,4.2,8.562),(1.52,.26,.192),cream,.061)
    for s in (-1,1):
        link((s*1.64,3,6.677),(0,4.2,8.184),.015,slate)
    with at((0,-.62,4.188),(.102,0,0)):
        lathe([(0,.96),(.4,.897),(2.14,.758),(2.267,.746),(2.845,.713),(3,.764),
               (3.249,.764),(3.293,.64),(3.056,.614)],[slate,red,cream,orange,slate,iron,deep,iron],20)
    coil((0,7.16,2.414),.43)
    cyl((0,-7.26,5.128),.047,2.26,varnish,10)
    with at((0,-7.26,6.14),(0,0,-pi/2)):
        pennant(1.63,.831,red,.113)

for name,fn in [('portBuoy',lambda:marker('CC3623',False)),
                ('starboardBuoy',lambda:marker('13805F',True)),('lampBeam',beam),('packet',ferry)]:
    pack.begin()
    make_mesh(name,fn)
    pack.capture(name)
pack.save('channel')
