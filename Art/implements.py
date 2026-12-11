"""Harvest accessories. +Y forward, millimetres. Each part has a local pivot."""
import os, sys
from math import pi
from mathutils import Vector as V, Matrix
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from equipment import (box,bolt,hose,drum,lathe,ring,shape,shell,X,Y,Z,GRIP,IRON,
                       INK,STEEL,IVORY,BRASS,SUN,CHROME,DARK,TEAL,COPPER,OCEAN)
import pack

def manifold(sides):
    # Shared flanged collector behind a pair or trio of powered cutting units.
    # The whole assembly expands sideways with the telescopic carrier.
    spread=600 if sides==2 else 1200
    box((0,1098,165),(spread*2+386,154,148),OCEAN,26,seg=3)
    box((0,1098,212),(spread*2+412,162,54),TEAL,18)
    for s in (-1,1):
        hose([(s*243,907,192),(s*412,992,214),(s*spread,1041,217)],
             23,IRON,12,48)
        x=s*spread
        box((x,1137,167),(508,121,182),OCEAN,18)
        box((x,1191,167),(533,21,201),GRIP,9)
        box((x,1198,167),(521,8,193),SUN,3)
        box((x,1201,167),(484,6,156),INK,3)
        box((x,1120,268),(363,83,34),IRON,13)
        for h in (-1,1):
            box((x+h*129,1137,294),(61,106,29),SUN,10)
            bolt((x+h*129,1111,315),Z,13,CHROME)
        for n in range(1,3 if sides==2 else 6):
            xx=s*(200+n*126)
            box((xx,1098,210),(19,171,70),GRIP,5)
            bolt((xx,1085,248),Z,10,STEEL)
        # Flexible wiring to the breakaway connector.
        hose([(s*245,1046,268),(s*310,1036,289),(x,1045,290),(x,1133,274)],
             12,INK,9,34)
        drum((x,1138,285),Z,19,29,BRASS,4,10)


def feedRoll():
    drum((0,0,0),X,84,1436,GRIP,6,24)
    for i in range(-6,7):
        drum((i*108,0,0),X,93,79,COPPER,4,16)
    for j in range(8):
        r=Matrix.Rotation(j*pi/4,3,'X')
        box(r@(Z*92),(1370,34,14),SUN if j%2 else BRASS,5,r,1)
    for s in (-1,1):
        drum(X*(s*724),X,52,70,STEEL,n=12)


def pickupPod():
    # Courier's filter basket, hood and suction port.
    box((0,0,-189),(228,228,93),IRON,28)
    for i in range(5):
        w=113-i*5
        box((0,0,-221-i*16),(2*w,2*w,18),OCEAN if i%2 else GRIP,5)
    lathe((0,0,-330),Z,[(0,143),(11,143),(33,102),(53,94),(61,101)],
          [BRASS,SUN,TEAL,DARK],20)
    drum((0,0,-329),Z,118,8,INK,n=18)
    for x in range(-80,81,40):
        box((x,0,-334),(10,153,8),STEEL,3)


def serviceBay():
    # Low turntable with a powder coated base and a rubber work surface.
    lathe(V(),Z,[(-155,1060),(-142,1130),(-88,1145),(-62,1144),(-53,1153),(-29,1153),
         (-13,1136),(-5,1111),(-5,1072),(-1,1060)],
         [DARK,INK,BRASS,INK,OCEAN,TEAL,STEEL,DARK,'#364a50'],96)
    drum((0,0,-7),Z,1053,11,'#455e63',n=96)
    for n in (953,980,1007): ring((0,0,-1),Z,n,2,3,'#2f494f',96)
    for i in range(48):
        r=Matrix.Rotation(pi*i/24,3,'Z')
        if i%6==0:
            bolt(r@(Y*1029-Z*4),Z,10,STEEL)
        else:
            box(r@(Y*1029),(5,17,3),BRASS if i%3==0 else IRON,rot=r)


if __name__=='__main__':
    for name,fn in [('dualCarrier',lambda:manifold(2)),('tripleCarrier',lambda:manifold(3)),
                    ('pressRoll',feedRoll),('beePod',pickupPod),('serviceBay',serviceBay)]:
        pack.begin()
        fn()
        pack.capture(name)
    pack.save('implements')
