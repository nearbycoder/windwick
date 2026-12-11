"""Windwick groundskeeper for the raised mower camera.

    blender -b --factory-startup --python-exit-code 1 -P Art/groundskeeper.py

Millimetres, Blender +Y forward. The wrist and lower sleeves belong to
controls.hands. The hips, knees and ankles have separate local origins.
"""
import os
import sys
from math import cos, sin, pi, tau, radians
import bpy
from mathutils import Matrix, Vector as V

sys.dont_write_bytecode=True
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import pack
from equipment import (
    X,Y,Z,shell,box,hose,drum,orb,BRASS,IRON,DARK,INK,IVORY,GOLD,RED,
)
from glove import soft, sweep, CANVAS, FOLD, LIGHT

DENIM='#284960'
INDIGO='#173449'
EDGE='#527485'
HIDE='#99502A'
TAN='#CD7942'
SOLE='#283238'
CHOC='#5C3229'
HAIR='#502D28'
SKIN='#C47B54'
SUN='#FFC450'
STRAW='#DF8D31'
HONEY='#ED9F3C'
LEMON='#FFDC72'
SCARF='#D7482B'
STITCH='#FFCA80'
PALE='#B1E8D8'

HIP_Y=-243
HIP_Z=911
KNEE=-422
ANKLE=-389


def form(name,profile,color,n=16,rounding=True):
    """Anatomical stations in ascending (z, centre y, half width, depth)."""
    loops=[[(w*cos(tau*i/n),y+d*sin(tau*i/n),z) for i in range(n)]
           for z,y,w,d in profile]
    obj=shell(loops,color,label=name)
    if rounding:
        soft(obj)
    return obj


def pad(p,dimensions,c,n=14):
    orb(p,dimensions,c,n,8)
    soft(bpy.context.collection.objects[-1])


def web(points,width,tint):
    loops=[]
    for j,p in enumerate(points):
        p=V(p)
        d=(V(points[min(j+1,len(points)-1)])-V(points[max(j-1,0)])).normalized()
        normal=X.cross(d).normalized()
        cross=d.cross(normal).normalized()
        loops.append([p+cross*x*width/2+normal*y*5
                      for x,y in ((-1,-1),(1,-1),(1,1),(-1,1))])
    shell(loops,tint,label='Suspender')
    for i in (2,3):
        hose([q[i] for q in loops],1.7,TAN,5)


def head():
    # Neck, cropped hair and an angled sun hat protect the operator's face.
    form('Neck',[(1410,-101,68,69),(1507,-79,69,74),
                 (1572,-62,77,78)],SKIN)
    form('Face',[(1504,-32,37,57),(1527,-39,69,87),(1576,-49,92,103),
                 (1636,-57,98,107),(1689,-61,91,98),(1713,-61,56,68)],SKIN,20)
    pad((0,-99,1624),(101,88,97),HAIR,18)
    for s in (-1,1):
        pad((s*94,-48,1589),(22,21,36),SKIN)
        pad((s*79,-75,1574),(25,47,36),HAIR,10)
        pad((s*85,-17,1642),(19,34,48),HAIR,10)
        pad((s*29,38,1552),(33,21,13),CHOC,10)
        # Protective blue lenses, frames and temples.
        box((s*42,43,1611),(76,24,49),INK,11,Matrix.Rotation(-s*.173,3,'Z'))
        box((s*42,56,1611),(66,11,37),IRON,5,Matrix.Rotation(-s*.173,3,'Z'))
        box((s*43,63,1619),(39,6,5),PALE,1,Matrix.Rotation(-s*.173,3,'Z'))
        hose([(s*72,38,1611),(s*94,0,1614),(s*99,-49,1625)],5,INK,6)
    pad((0,52,1584),(16,22,22),SKIN)
    box((0,53,1610),(30,12,8),INK,2)
    pad((0,25,1531),(48,30,21),CHOC)
    for i in range(7):
        a=(i-3)*.278
        pad((78*sin(a),-105-43*cos(a),1568+7*cos(4*a)),(24,27,31),HAIR,9)
    # Broad woven crown and brim, curled up slightly at each side.
    base=V((0,-58,1654))
    tilt=Matrix.Rotation(radians(-7),3,'X')
    def brim(r,z):
        result=[]
        for i in range(36):
            a=tau*i/36
            k=max(0,(r-99)/105)
            lift=k*(19*cos(a)**2-19*sin(a)**2-8*sin(a))
            result.append(base+tilt@V((r*cos(a),1.112*r*sin(a),z+lift)))
        return result
    rows=[(84,-4),(169,-8),(198,-12),(208,-7),(207,-1),(198,2),
          (175,2),(138,5),(112,10),(109,23),(108,43),(105,86),
          (96,109),(82,121),(66,124),(52,117),(20,111)]
    shell([brim(r,z) for r,z in rows],
          [STRAW,HONEY,HIDE,TAN,STRAW,LEMON,HONEY,SUN,HONEY,STRAW,HONEY,
           HONEY,SUN,LEMON,SUN,STRAW],label='Harvest hat')
    for z,r,c in ((11,114,FOLD),(14,115,CANVAS),(38,112,FOLD),
                  (41,111,CANVAS),(46,109,STRAW),(83,107,SUN)):
        shell([brim(r,z),brim(r-.68,z+(24 if z==14 else 4))],c,False)
    for r,z in ((130,6),(155,4),(177,2),(193,2)):
        hose(brim(r,z),1.701,STRAW,5,loop=True)
    # Worn brass buckle over the seam at the back of the hat.
    p=base+tilt@V((0,-126,26))
    box(p,(46,9,28),BRASS,3,tilt)
    box(p-tilt@Y*5,(32,6,16),FOLD,2,tilt)
    box(p-tilt@Y*9,(6,4,19),SUN,1,tilt)


def shirt():
    form('Shirt',[(959,-231,155,123),(1004,-218,169,136),
                  (1062,-206,173,138),(1149,-187,173,138),
                  (1271,-157,196,142),(1341,-139,218,143),
                  (1402,-117,218,124),(1449,-109,160,104),
                  (1472,-85,91,93)],CANVAS,20)
    # Bib, back panel, belt and side seams transition into the articulated legs.
    form('Dungarees',[(824,-247,122,101),(850,-246,167,127),
                      (897,-243,192,145),(965,-237,192,148),
                      (1004,-227,182,147),(1067,-210,176,143),
                      (1093,-206,170,141)],DENIM,20)
    form('Belt',[(992,-231,186,151),(999,-229,188,153),
                 (1046,-218,183,153),(1052,-217,181,151)],
         [TAN,CHOC,HIDE],20)
    box((0,-69,1016),(77,21,51),BRASS,5)
    box((0,-55,1016),(51,12,32),HIDE,3)
    box((0,-55,1163),(266,43,256),INDIGO,12,Matrix.Rotation(-.251,3,'X'))
    box((0,-11,1217),(154,24,96),DENIM,8,Matrix.Rotation(-.251,3,'X'))
    box((0,4,1258),(152,12,11),EDGE,4,Matrix.Rotation(-.251,3,'X'))
    for s in (-1,1):
        drum((s*61,10,1251),Y,5,6,BRASS,n=8)
    # Offset rear pockets have rolled top seams and dull brass rivets.
    for s in (-1,1):
        a=Matrix.Rotation(.344*s,3,'Z')
        p=V((85*s,-365,926))
        box(p,(118,31,107),INDIGO,12,a)
        box(p-a@Y*13,(101,12,92),DENIM,5,a)
        box(p-a@Y*19+Z*37,(106,8,13),EDGE,3,a)
        drum(p-a@Y*24+Z*34,-(a@Y),5,6,BRASS,n=8)
        # Suspender from the lumbar yoke over each shoulder to a brass buckle.
        path=[(s*38,-349,1069),(s*42,-341,1123),(s*78,-306,1217),
              (s*112,-269,1336),(s*131,-220,1412),(s*134,-161,1455),
              (s*133,-103,1462),(s*122,-46,1444),(s*115,-5,1405),
              (s*109,8,1358),(s*105,-8,1268)]
        web(path,47,DENIM)
        box((s*106,-2,1283),(58,27,43),BRASS,5)
        box((s*106,13,1284),(44,8,24),HIDE,2)
        box((s*106,17,1283),(9,7,29),BRASS,2)
    box((0,-346,1101),(126,38,108),INDIGO,13,Matrix.Rotation(-.17,3,'X'))
    box((0,-367,1102),(97,12,75),HIDE,5,Matrix.Rotation(-.17,3,'X'))
    for i in range(3):
        a=(i-1)*.66
        hose([(0,-376,1085),(22*sin(a),-376,1085+36*cos(a))],4.7,STITCH,6)
        pad((23*sin(a),-377,1085+36*cos(a)),(6,3,10),SUN,8)
    for x in (-36,36):
        drum((x,-374,1126),-Y,4,4,BRASS,n=6)
    # A small field notebook, pencil and a leather tape pouch at the hip.
    box((-183,-257,983),(71,123,113),CHOC,11)
    box((-211,-261,994),(35,108,79),HIDE,8)
    box((-193,-259,1053),(38,92,57),SUN,5)
    box((-193,-260,1075),(31,82,11),IVORY,3)
    hose([(-211,-297,1003),(-220,-319,1129)],5.31,RED,6)
    box((181,-252,978),(64,117,117),HIDE,12)
    drum((211,-254,981),X,54,43,DARK,8,12)
    drum((234,-254,981),X,42,17,GOLD,5,12)
    drum((246,-254,981),X,24,11,HIDE,2,10)
    # Short red cotton neckerchief tied at the nape.
    form('Scarf',[(1417,-107,97,101),(1446,-97,128,123),
                  (1475,-89,113,108),(1491,-88,92,92)],
         [RED,SCARF,'#FF6D42'])
    pad((0,-205,1455),(36,26,31),RED)
    for s in (-1,1):
        web([(s*9,-213,1451),(s*24,-246,1421),
             (s*49,-264,1387),(s*61,-283,1341+18*s)],35,SCARF)


def arms():
    for s in (-1,1):
        # The terminal station of the existing sleeve is (427,-108,1018).
        # Deep overlap and a rounded dart close the elbow even from above.
        path=[(159,-116,1381,65,64),(198,-113,1368,81,84),
              (226,-111,1344,86,87),(249,-105,1308,77,82),
              (281,-103,1251,74,78),(305,-108,1216,77,82),
              (318,-113,1183,75,79),(345,-115,1136,78,82),
              (367,-122,1099,84,87),(393,-123,1054,94,93),
              (402,-109,1031,95,97),(399,-83,1026,88,86),
              (389,-64,1026,81,81)]
        sections=sweep('Work shirt arm',[(s*x,y,z,w,d) for x,y,z,w,d in path],
              [CANVAS,CANVAS,CANVAS,CANVAS,LIGHT,FOLD,CANVAS,CANVAS,
               CANVAS,CANVAS,CANVAS,CANVAS],Y,18)
        hose([min(row,key=lambda p:p.y) for row in sections[2:9]],2.73,FOLD,6)
        pad((s*407,-111,1031),(97,99,99),CANVAS)
        p=V((s*383,-207,1079))
        box(p,(103,29,136),FOLD,12,Matrix.Rotation(-.431*s,3,'Y'))
        hose([p+V((s*25,-14,43)),p+V((-s*22,-14,-43))],2.57,CANVAS,5)


def keeper():
    shirt()
    arms()
    head()


def thigh(side):
    form('Thigh',[(-472,0,44,54),(-456,0,72,76),(-411,1,82,85),
                  (-372,3,82,91),(-324,6,85,94),(-224,6,94,111),
                  (-142,0,102,124),(-44,1,101,131),(15,0,95,117),
                  (60,-2,58,83)],DENIM,16)
    # Double stitched cargo flap on each outside seam.
    hose([(side*96,-24,-78),(side*92,-27,-191),(side*86,-16,-298),
          (side*79,-8,-388)],2.78,EDGE,6)
    p=V((side*91,8,-218))
    box(p,(39,146,148),INDIGO,16)
    box(p+X*side*14,(27,129,126),DENIM,9)
    box(p+X*side*19+Z*46,(33,146,49),EDGE,9)
    for y in (-33,33):
        drum(p+X*side*37+Y*y+Z*46,X*side,5,4,BRASS,n=8)
    pad((0,68,-407),(72,30,72),INDIGO)
    box((0,96,-414),(73,13,39),DARK,6)


def shin(side):
    form('Trouser leg',[(-349,0,58,53),(-316,0,71,68),(-290,0,75,70),
                        (-236,-4,72,77),(-157,-10,79,85),
                        (-119,-9,82,83),(-84,-7,72,78),(-39,-4,76,79),
                        (4,1,77,79),(50,0,52,52)],DENIM,16)
    hose([(side*72,-12,-43),(side*79,-23,-127),
          (side*72,-21,-233),(side*69,-13,-273)],2.413,EDGE,6)
    form('Wellington shaft',[(-409,0,65,62),(-362,0,71,74),
                             (-302,0,74,79),(-255,0,81,86),(-243,0,82,85),
                             (-219,0,82,87),(-213,0,79,84)],
         [SOLE,CHOC,HIDE,CHOC,TAN,CHOC],16)
    box((0,-82,-238),(33,12,58),CHOC,4)
    drum((0,-89,-251),-Y,5,3,BRASS,n=8)


def boot(side):
    profiles=[(-100,43,82,142),(-88,43,84,148),(-68,43,85,148),
              (-55,43,87,149),(-46,43,83,146),(-16,38,82,135),
              (-2,22,78,111),(20,7,73,88),(56,0,67,73)]
    form('Safety boot',profiles,[SOLE,DARK,TAN,CHOC,HIDE,HIDE,HIDE,CHOC],16)
    for j in range(5):
        box((0,-56+j*42,-91),(116 if j<4 else 124,25,17),SOLE,4)
    box((0,-92,-33),(92,29,83),CHOC,10)
    pad((0,139,-41),(73,53,37),CHOC)
    for i in range(3):
        hose([(-46,79+i*19,28-17*i),(0,107+i*19,26-17*i),
              (46,79+i*19,28-17*i)],4.9,TAN,6)


def pieces():
    yield 'keeper',keeper,(0,0,0)
    for sign,suffix in ((-1,'L'),(1,'R')):
        z=HIP_Z
        for name,fn,dz in (('thigh',thigh,0),('shin',shin,KNEE),('boot',boot,ANKLE)):
            z+=dz
            yield name+suffix,lambda fn=fn,sign=sign: fn(sign),(sign*107,HIP_Y,z)


def assembled():
    for name,build,pos in pieces():
        before=set(bpy.context.scene.objects)
        build()
        for obj in set(bpy.context.scene.objects)-before:
            obj.location=V(pos)*.001


if __name__=='__main__':
    for name,build,pos in pieces():
        pack.begin()
        build()
        pack.capture(name)
    pack.save('groundskeeper')
