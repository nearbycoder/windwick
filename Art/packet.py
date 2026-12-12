"""Freight and coastal wildlife. Metres, +Y toward the bow."""
import os
import sys
from math import sin, cos, tau, pi

sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import pack
from island import at, make_mesh, poly, box, cyl, link, loft, panel, ring, iron, gold, deep, cream, brass, chalk, teal
from launch import tube

canvas='C57F32'
copper='AF572B'
rubber='253842'
zinc='B6C5BE'
purple='963AC9'

def mailcase():
    # Weatherproof canvas trunk lashed to the spare half of the stern bench.
    box((0,0,.164),(.741,.398,.324),canvas,.035)
    box((0,0,.31),(.757,.414,.028),copper,.012)
    box((0,0,.362),(.76,.417,.08),'EDAA46',.022)
    for side in (-1,1):
        for y in (-.21,.21):
            for z in (.048,.365):
                box((.331*side,y,z),(.086,.025,.069),brass,.01)
                panel((.33*side,y*1.06,z),.009,.01,iron,6)
            box((.205*side,y,.202),(.051,.018,.397),rubber,.008)
        box((.205*side,0,.404),(.051,.422,.015),rubber,.006)
        box((.205*side,-.224,.254),(.079,.023,.105),zinc,.01)
        box((.205*side,-.237,.262),(.053,.022,.05),iron,.006)
        box((.205*side,-.251,.248),(.044,.018,.052),brass,.01)
        # Carry handles fold down against the end panels.
        tube([(.374*side,-.08,.235),(.41*side,-.08,.21),(.41*side,-.073,.157),
              (.41*side,.073,.157),(.41*side,.08,.21),(.374*side,.08,.235)],.01,rubber)
    for s in (-1,1):
        with at((0,s*.205,.19),(0,0,pi if s>0 else 0)):
            box((0,0,0),(.26,.019,.154),cream,.009)
            for x in (-.112,.112):
                link((x,-.012,.059),(0,-.012,-.011),.006,teal)
            panel((0,-.019,-.019),.026,.013,'CA4130')
    tube([(-.09,0,.403),(-.08,0,.442),(.08,0,.442),(.09,0,.403)],.013,rubber)

def oldTicket():
    # Punched and perforated two-sided ferry chit in a rolled brass frame.
    box((0,0,0),(.63,.058,.332),brass,.023)
    for side in (0,pi):
        with at((0,0,0),(0,0,side)):
            box((0,-.031,0),(.596,.019,.303),purple,.009)
            for z in (-.119,.119):
                box((0,-.044,z),(.542,.01,.012),cream)
            for j in range(5):
                box((.125,-.044,(j-2)*.047),(.012,.012,.024),cream)
            panel((.211,-.045,0),.047,.011,deep,12)
            panel((.211,-.051,0),.026,.012,gold,12)
            poly([(-.239,-.05,-.009),(-.18,-.05,-.078),(.012,-.05,-.078),(.072,-.05,-.009)],[(0,1,2,3)],chalk)
            box((-.086,-.049,.026),(.151,.012,.041),cream)
            box((-.106,-.049,.063),(.032,.012,.052),cream)

def porpoise():
    # Flukes, a narrow peduncle, rounded melon and short bottlenose.
    slate='45697A'
    grey='789398'
    white='C5D1C4'
    # (distance along spine, height of centre, breadth, depth)
    stations=[(-1.4,-.138,.024,.021),(-1.19,-.111,.059,.081),(-.96,-.058,.078,.121),
              (-.725,0,.126,.159),(-.441,.058,.188,.211),(-.16,.074,.223,.249),
              (.114,.094,.242,.268),(.453,.083,.23,.255),(.698,.064,.201,.214),
              (.899,.052,.149,.172),(1.026,.037,.103,.092),(1.073,.018,.098,.06),
              (1.251,.008,.062,.04),(1.294,.009,.026,.017)]
    coords=[]
    for y,z,w,h in stations:
        for k in range(16):
            a=k*tau/16
            coords.append((w*cos(a),y,z-h*sin(a)))
    for j in range(len(stations)-1):
        for k in range(16):
            a=16*j+k
            b=16*j+(k+1)%16
            shade=white if 2<=k<6 else grey if k<8 else slate
            poly([coords[i] for i in (a,b,b+16,a+16)],[(0,1,2,3)],shade)
    def fin(points,col):
        # Lens-shaped cross sections, tapered at the outer ends.
        bands=[[(x+w,y,z),(x,y+d,z),(x-w,y,z),(x,y-d,z)] for x,y,z,w,d in points]
        loft(bands,col)
    fin([(-.003,-.191,.233,.069,.265),(0,-.203,.347,.045,.139),
         (0,-.239,.461,.021,.063),(0,-.31,.544,.009,.026),(0,-.377,.572,.003,.007)],slate)
    for s in (-1,1):
        fin([(s*.564,.012,-.221,.006,.008),(s*.527,.067,-.214,.028,.086),
             (s*.396,.217,-.179,.046,.144),(s*.168,.394,-.047,.069,.124)],slate)
        fin([(s*.452,-1.485,-.174,.005,.006),(s*.385,-1.414,-.155,.051,.075),
             (s*.221,-1.32,-.139,.119,.135),(s*.047,-1.289,-.105,.085,.122)],slate)
        with at((s*.198,.721,.088),(0,pi/2,0)):
            cyl((0,0,0),.019,.012,deep,10)
    with at((0,.646,.284),(.22,0,0)):
        box((0,0,0),(.054,.027,.008),rubber,.004)

def foamRing():
    for k in range(21):
        a=k*tau/21
        with at((.72*cos(a),.72*sin(a),.01),(0,0,a)):
            r=.11+.056*sin(k*5.91)
            cyl((0,0,0),r,.025,'D3FFF7' if k%3 else '89DED9',7)
            if k%2:
                link((0,0,0),(.153,0,.142+.11*sin(1.55*k)),.021,chalk,n=5)

for fn in (mailcase,oldTicket,porpoise,foamRing):
    pack.begin()
    make_mesh(fn.__name__,fn)
    pack.capture(fn.__name__)
pack.save('packet')
