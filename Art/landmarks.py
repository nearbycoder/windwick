"""Generate the eight district skyline pieces for Windwick.

    blender -b --factory-startup --python-exit-code 1 -P Art/landmarks.py

The buildings look down Blender -Y. Units are metres, with Z=0 at the plinth.
Each district uses one material pass and one mesh in the player.
"""
import os
import sys
from math import sin, cos, pi
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import pack
from island import (
    at, make_mesh, poly, lathe, loft, rect, box, cyl, link, radial, panel, ring,
    pennant, chalk, cream, ochre, red, scarlet, brick, oxblood, deep, iron,
    blue, teal, lagoon, mint, glass, shine, gold, sun, brass, oak,
    wood, pine, walnut, rope, leaf, lime, stone,
)

sides = (-1, 1)
pearl = "FFFAE5"
slate = "3D4864"
marine = "224475"
indigo = "3155A1"
cornflower = "508ADB"
jade = "1B9983"
copper = "CD6835"
patina = "3DBD98"
pink = "FD6892"
rose = "CE3655"
coal = "32303F"
steel = "686478"
apricot = "FF9849"


def arch(p, radius, height, depth, c, n=10):
    """A round-headed portal, based at p."""
    r = radius
    shape = [(-r,0), (r,0)] + [
        (r*cos(pi*i/n),height-r+r*sin(pi*i/n)) for i in range(n+1)]
    with at(p,(pi/2,0,0)):
        loft([[(x,y,z) for x,y in shape] for z in (-depth/2,depth/2)], c)


def fanlight(p, r, h, trim, pane, frame=iron):
    with at(p):
        arch((0,0,0),r,h,.101,trim)
        arch((0,-.066,.1*r),.803*r,h-.285*r,.096,frame)
        arch((0,-.118,.18*r),.66*r,h-.496*r,.038,pane)
        box((0,-.155,(h-r)/2),(.093*r,.06,h-r),frame)
        box((0,-.154,h-r),(r*1.43,.087,.128*r),frame)
        box((0,-.078,.034*r),(2.16*r,.216,.17*r),trim)


def diamond(p, w, h, depth, c):
    with at(p,(pi/2,0,0)):
        loft([[(0,-h/2,z),(w/2,0,z),(0,h/2,z),(-w/2,0,z)] for z in (-depth/2,depth/2)],c)


def stairs(p, count, width, rise=.18, tread=.26, a=slate, b=stone):
    """p is the centre of the forward edge of the lowest step."""
    with at(p):
        for i in range(count):
            h = rise*(i+1)
            box((0,tread*(i+.5),h/2),(width,tread,h),a)
            box((0,tread*(i+.46),h-.019),(width+.034,tread*1.06,.06),b)


def chain(points, r, color, n=6):
    for p,q in zip(points,points[1:]):
        link(p,q,r,color,n=n)


def spire(p, size=1, color=gold):
    with at(p,scale=size):
        lathe([(0,.15),(.081,.168),(.23,.086),(.357,.151),
               (.464,.095),(.548,.072),(1,.014)], [brass,color,brass,color,sun,color],8)


def planter(p, size, paint=red, flowers=pink):
    with at(p,scale=size):
        lathe([(0,.277),(.518,.386),(.535,.425),(.624,.425)],
              [paint,brass,paint],8)
        for i,az in enumerate(radial(7)):
            with at(rot=az):
                h = .354+.404*(.5+.5*sin(i*2.4))
                loft([rect(.041,.04,.56),
                      [(x,y-.23,z) for x,y,z in rect(.159,.091,.56+h*.519)],
                      [(x,y-.485,z) for x,y,z in rect(.016,.012,.56+h)]],
                     [leaf,lime if i%2 else "62AF5D"])
        for i in range(3):
            x,y,z = .22*cos(i*2.1),.22*sin(i*2.1),1.245-.095*i
            link((0,0,.574),(x,y,z),.041,leaf,n=5)
            with at((x,y,z)):
                lathe([(-.126,.077),(.022,.189),(.152,.099)],flowers,6)
                cyl((0,0,.153),.082,.075,sun,6)


def glasshouse():
    """The tidal conservatory. Oxidised roof panes and a copper-ribbed lantern."""
    box((0,0,.356),(9.223,4.32,.712),teal,.095)
    box((0,0,2.141),(9.066,4.09,3.058),"1B928D")
    box((0,0,.748),(9.313,4.36,.146),cream,.041)
    for side in sides:
        with at((side*3.344,0,0)):
            # Side aisles have their own clerestory roofs.
            loft([rect(1.37,2.241,3.476),rect(1.37,2.241,3.681),
                  rect(1.17,2.01,3.866),rect(.227,1.22,5.24)],
                 [teal,brass,"3AC5AD"])
            for x in sides:
                for y in sides:
                    link((1.36*x,2.234*y,3.637),(.221*x,1.23*y,5.247),.065,brass)
            for y in (-1.117,0,1.117):
                link((side*1.338,y,3.67),(side*.186,y*.57,5.25),.044,copper,n=5)
            for end in sides:
                with at((0,end*2.049,0),(0,0,pi if end>0 else 0)):
                    for x in (-.553,.553):
                        fanlight((x,0,.918),.54,2.476,cream,lagoon,teal)
                    box((0,-.185,3.517),(2.71,.212,.129),chalk)
                spire((0,end*1.186,5.231),.819)
            box((0,0,5.246),(.557,2.634,.182),brass,.049)
            with at((side*1.192,0,0),(0,0,side*pi/2)):
                for j in range(4):
                    fanlight((j-.5*3,0,.91),.475,2.469,cream,lagoon,teal)
            for x in sides:
                for y in sides:
                    cyl((x*1.124,y*2.031,2.162),.13,2.967,teal,8)
                    cyl((x*1.124,y*2.031,3.358),.177,.161,gold,8)
            planter((side*.397,-2.624,0),1.43,copper,pink)
    cyl((0,0,.392),2.755,.773,teal,16)
    cyl((0,0,2.62),2.68,3.87,"229E99",16)
    cyl((0,0,5.544),2.585,2.148,lagoon,16)
    for z,r,h,c in ((.693,2.789,.206,cream),(3.542,2.79,.156,teal),
                    (3.685,2.8,.157,brass),(4.979,2.725,.077,cream),
                    (6.326,2.739,.277,teal),(6.52,2.739,.167,brass)):
        cyl((0,0,z),r,h,c,16)
    # Dome lights climb in value toward the cupola.
    profile = [(6.56,2.681),(7.27,2.56),(7.98,2.26),(8.56,1.786),
               (9.036,1.185),(9.273,.756)]
    lathe(profile,["27AAA2","30C5AE","4ED7BD","7DE5C7","B0F3D2"],16)
    for z,r in profile[1:-1]:
        ring((0,0,z),r,.034,cream,16,4)
    for az in radial(16):
        with at(rot=az):
            cyl((0,-2.65,3.584),.079,5.806,teal,6)
            cyl((0,-2.65,6.185),.112,.263,gold,6)
            chain([(0,-r,z) for z,r in profile],.064,copper,6)
            with at(rot=(0,0,pi/16)):
                box((0,-2.558,5.602),(.065,.084,1.252),cream)
                diamond((0,-2.659,4.308),.624,1.163,.092,gold)
                diamond((0,-2.721,4.308),.437,.808,.057,"65DAB3")
    lathe([(9.207,.795),(9.408,.882),(9.52,.68),(10.216,.68),
           (10.32,.827),(10.68,.46),(10.824,.159)],
          [brass,gold,"9DEAC8",brass,teal,patina],12)
    for az in radial(8):
        with at(rot=az):
            cyl((0,-.65,9.87),.054,.746,brass,6)
    spire((0,0,10.81),1.292)
    with at((0,-2.681,.42)):
        arch((0,0,0),1.478,3.945,.412,teal)
        arch((0,-.188,0),1.319,3.818,.26,gold)
        arch((0,-.329,0),1.18,3.669,.095,iron)
        arch((0,-.391,0),1.071,3.565,.072,"56D9BF")
        for i in range(7):
            a=pi*i/6
            link((0,-.462,2.493),(1.09*cos(a),-.462,2.493+1.09*sin(a)),.036,teal,n=5)
        for x in sides:
            box((.541*x,-.455,1.26),(1.068,.074,2.39),teal)
            box((.54*x,-.502,1.49),(.872,.065,1.628),glass)
            box((.54*x,-.547,1.49),(.066,.036,1.628),cream)
            box((.54*x,-.549,1.334),(.879,.044,.061),cream)
            diamond((.54*x,-.519,.373),.594,.399,.064,brass)
            panel((.185*x,-.597,1.027),.069,.128,gold,8)
        panel((0,-.498,2.495),.247,.111,sun,10)
    stairs((0,-3.456,0),3,2.96,.148,.189,teal,cream)


def pagoda_roof(w,d,h):
    """Four swept eaves. Nested perimeter loops rise fastest at the corners."""
    def edge(x,y,z,lift,side,i):
        t = i/8
        if side==0: u,v = 2*t-1,-1
        if side==1: u,v = 1,2*t-1
        if side==2: u,v = 1-2*t,1
        if side==3: u,v = -1,1-2*t
        return (x*u,y*v,z+lift*(u*v)**4)
    rows = [(w*.71,d*.71,-.222,.03),(w,d,-.067,.55),
            (w,d,.113,.55),(w*.952,d*.952,.21,.451),
            (w*.722,d*.722,h*.41,.256),(w*.521,d*.521,h*.722,.094),
            (w*.366,d*.366,h,.032)]
    loops = [[edge(*row,s,i) for s in range(4) for i in range(8)] for row in rows]
    loft(loops,[oxblood,gold,deep,iron,"295466",teal])
    for corner in range(0,32,8):
        chain([row[corner] for row in loops[2:]],.078,iron)
        with at(loops[2][corner]):
            spire((0,0,0),.577)
            cyl((0,0,-.435),.025,.583,brass,6)
            lathe([(-.754,.143),(-.689,.15),(-.535,.062)],gold,6)
        for i in (2,4,6):
            chain([row[corner+i] for row in loops[2:]],.036,blue,5)


def lantern(p,s=1):
    with at(p,scale=s):
        lathe([(-.469,.13),(-.367,.205),(-.22,.31),(.235,.31),
               (.361,.209),(.441,.157),(.491,.161)],
              [iron,brick,scarlet,red,brick,iron],10)
        for z in (-.229,.215):
            cyl((0,0,z),.324,.051,sun,10)
        link((0,0,-.445),(0,0,-.751),.046,gold,n=6)


def pagoda():
    box((0,.331,.304),(6.69,4.461,.608),stone,.1)
    box((0,.331,.671),(6.971,4.69,.198),iron,.048)
    stairs((0,-3.294,0),4,3.085,.19,.343,slate,stone)
    for tier in range(3):
        z = .766+3.034*tier
        x = 2.827-.557*tier
        y = 1.803-.325*tier
        with at((0,.291,z)):
            box((0,0,1.297),(x*2,y*2,2.56),oxblood)
            for end in sides:
                with at((0,end*y,0),(0,0,pi if end>0 else 0)):
                    for j in range(4):
                        px = x*(j-1.5)*.5
                        box((px,-.024,1.22),(x*.431,.075,1.79),cream)
                        box((px,-.074,1.22),(.068,.066,1.79),oak)
                    for dz in (.421,1.118,1.736,2.136):
                        box((0,-.087,dz),(2*x,.077,.084),walnut)
                    for j in range(5):
                        px=x*(j-2)*.5
                        cyl((px,-.121,1.273),.124,2.55,red,8)
                        box((px,-.209,2.291),(.307,.396,.194),scarlet)
                        box((px,-.212,2.423),(.485,.526,.132),brass)
                with at((end*x,0,0),(0,0,end*pi/2)):
                    box((0,-.064,1.221),(y*1.558,.075,1.7),cream)
                    for px in (-y*.531,0,y*.531):
                        box((px,-.133,1.19),(.087,.091,1.815),oak)
                    for dz in (.575,1.415,2.053):
                        box((0,-.145,dz),(1.68*y,.098,.083),walnut)
            box((0,0,2.491),(2*x+.858,2*y+.91,.187),red)
            box((0,0,.09),(2*x+1.154,2*y+1.084,.21),brick)
            if tier:
                box((0,0,.442),(2*x+1.19,2*y+1.147,.113),oxblood)
                for end in sides:
                    box((0,end*(y+.461),.731),(2*x+1.136,.133,.123),scarlet)
                    box((end*(x+.489),0,.73),(.153,2*y+.922,.121),scarlet)
                    for i in range(7):
                        box(((x+.484)*(i-3)/3,end*(y+.468),.415),(.084,.085,.648),red)
            with at((0,0,2.559)):
                pagoda_roof(x+1.539,y+1.24,1.438 if tier<2 else 1.962)
            for side in sides:
                lantern((side*x*.763,-y-.489,1.977),.835)
    # Temple crown and bronze rings above the uppermost course.
    with at((0,.291,11.18)):
        lathe([(0,1.185),(.092,1.185),(.868,.384),(1.143,.208),
               (1.472,.149),(3.126,.064)], [gold,iron,teal,brass,iron],8)
        for j in range(6):
            cyl((0,0,1.526+j*.254),.541-.046*j,.096,gold,10)
        spire((0,0,3.094),1.17)
    # Freestanding entrance gate and shimenawa.
    with at((0,-.41,-.222)):
        gate()


def gate():
    for side in sides:
        cyl((side*1.671,-2.745,1.969),.159,3.393,red,10)
        cyl((side*1.671,-2.745,.51),.205,.575,iron,10)
        cyl((side*1.671,-2.745,3.343),.202,.135,gold,10)
    box((0,-2.745,2.873),(4.406,.192,.175),brick)
    box((0,-2.745,3.533),(4.685,.324,.267),scarlet)
    box((0,-2.745,3.742),(4.819,.409,.176),iron)
    for side in sides:
        link((2.36*side,-2.745,3.744),(2.917*side,-2.745,3.969),.189,iron,.38)
    box((0,-2.851,3.219),(.501,.211,.692),gold)
    box((0,-2.975,3.219),(.373,.06,.552),iron)
    diamond((0,-3.019,3.219),.246,.387,.047,cream)
    def rope_at(t):
        return (1.629*t,-2.75,2.476+.341*t*t)
    chain([rope_at(i/5) for i in range(-5,6)],.045,rope)
    for i in (-3,-1,1,3):
        with at(rope_at(i/4),(0,.232,0)):
            box((0,0,-.132),(.119,.035,.31),pearl)
            box((.081,0,-.323),(.119,.035,.198),pearl)


def star(p,r,n=8,paint=gold):
    """A faceted star medal in the XZ plane."""
    with at(p,(pi/2,0,0)):
        rim = []
        for i in range(n*2):
            a = pi*i/n
            k = .421 if i%2 else (1 if i%4==0 else .77)
            rim.append((r*k*cos(a),r*k*sin(a)))
        vertices = [(x,y,.014) for x,y in rim]+[(0,0,.25*r)]
        poly(vertices,[(i,(i+1)%(n*2),n*2) for i in range(n*2)],
             [paint if i%2 else sun for i in range(n*2)])


def observation_dome():
    """Two spherical shutters slide away from a central telescope slot."""
    r=3.19
    # The strips follow a circle across the shell and an arc around the slot.
    def vertex(u,t):
        a,b = u*pi/16,t*pi/16
        return r*sin(a), -r*cos(a)*cos(b), r*cos(a)*sin(b)
    for u,v in [(-7.989,-2),(2,7.989),(-2,2)]:
        length = round(v-u)
        strip = [[vertex(u+i*(v-u)/length,t) for i in range(length+1)]
                 for t in range(0 if u!=-2 else 10,17)]
        loft(strip,[chalk if i%3 else pearl for i in range(len(strip)-1)],False)
    for side in sides:
        for j in range(2,8):
            points=[vertex(side*j,t) for t in range(17)]
            chain(points,.071 if j==2 else .027,brass if j==2 else ochre,4)
        for j in (0,10):
            chain([vertex(i,j) for i in range(-2,3)],.065,brass,6)
        rib = [vertex(2*side,t) for t in range(11)]
        inner = [(x,.91*y,.91*z) for x,y,z in rib]
        for i in range(10):
            poly((rib[i],rib[i+1],inner[i+1],inner[i]),
                 [(0,1,2,3),(3,2,1,0)],iron)
    # Inset dark counterweight cradle casts a deep reveal around the tube.
    rings=[]
    for j in range(11):
        rings.append([(1.209*side, -2.676*cos(pi*j/16),2.676*sin(pi*j/16)) for side in sides])
    for first,second in zip(rings,rings[1:]):
        poly(first+second,[(0,1,3,2)],deep)

    with at(rot=(.917,0,0)):
        lathe([(1.754,1.108),(3.115,1.108),(3.318,.934),(4.819,.968),
               (5.031,.978),(5.189,1.077),(5.963,1.077),(6.091,1.014)],
              [iron,brass,marine,gold,brass,marine,gold],20)
        for z,r,h,col in ((3.215,1.142,.167,gold),(3.609,.993,.118,brass),
                          (4.726,1.018,.109,brass),(5.246,1.132,.109,sun),
                          (5.93,1.131,.201,brass),(6.107,1.086,.107,gold),
                          (6.168,.952,.053,deep),(6.215,.809,.125,indigo),
                          (6.279,.666,.043,glass)):
            cyl((0,0,z),r,h,col,20)
        for az in radial(10):
            with at(rot=az):
                cyl((0,-.954,4.159),.022,1.077,gold,5)
                cyl((0,-1.093,5.593),.032,.526,blue,5)
        cyl((-.279,.254,6.328),.185,.08,shine,10)
        cyl((.19,.307,6.332),.091,.084,mint,8)
        box((0,1.013,4.589),(.191,.409,1.446),brass)
        cyl((0,1.292,4.671),.174,1.997,iron)
        for z in (3.849,5.54):
            cyl((0,1.292,z),.213,.188,gold)


def observatory():
    # The lower octagon supports a brass equatorial gallery.
    with at((0,.228,0),(0,0,pi/8)):
        lathe([(0,3.287),(.58,3.287),(.773,3.109),(1.121,3.073),
               (1.266,2.986),(4.844,2.875),(5.211,3.206),(5.456,3.251)],
              [slate,stone,blue,brass,cream,marine,brass],8)
    with at((0,.228,0)):
        for i,az in enumerate(radial(8)):
            with at(rot=az):
                if i:
                    fanlight((0,-2.769,1.723),.612,2.557,pearl,glass,marine)
                    star((0,-2.883,4.537),.282)
                else:
                    arch((0,-2.825,.422),1.123,3.49,.226,marine)
                    arch((0,-2.949,.42),.947,3.305,.115,gold)
                    arch((0,-3.034,.417),.83,3.163,.117,deep)
                    star((0,-3.132,2.792),.581)
                    for side in sides:
                        box((side*.377,-3.117,1.356),(.683,.079,1.755),marine)
                        diamond((side*.379,-3.161,1.39),.416,1.111,.056,brass)
                    star((0,-2.876,4.389),.43)
                box((1.073,-2.754,3.031),(.181,.228,3.789),chalk)
                box((1.076,-2.762,4.771),(.273,.329,.217),brass)
        lathe([(5.419,3.26),(5.674,3.26),(5.729,2.888),
               (6.692,2.889),(6.862,3.192),(7.121,3.236)],
              [marine,gold,indigo,gold,marine],24)
        for az in radial(20):
            with at(rot=az):
                cyl((0,-3.169,6.017),.036,.699,brass,6)
                diamond((0,-2.894,6.242),.292,.604,.065,sun)
        ring((0,0,6.373),3.182,.05,gold,20,5)
        with at((0,0,7.099),(0,0,-.99)):
            observation_dome()
    stairs((0,-3.441,0),3,2.362,.152,.208,slate,cream)
    with at((3.399,-1.922,0)):
        lathe([(0,1.367),(.45,1.369),(.57,1.214),(3.246,1.214),
               (3.547,1.451),(3.677,1.413),(3.917,.444),(4.361,.263)],
              [slate,brass,chalk,indigo,gold,marine,brass],12)
        for az in radial(6):
            with at(rot=az):
                fanlight((0,-1.184,.98),.32,1.72,cream,glass,slate)
        with at((0,0,5.247),(.243,-.42,-.152),.79):
            for t in (0,pi*.5):
                with at(rot=(pi*.5,t,0)):
                    ring((0,0,0),1.155,.065,gold,20,6)
            ring((0,0,0),1.166,.108,brass,20)
            cyl((0,0,0),.059,2.684,gold)
            lathe([(-.462,.094),(-.338,.318),(-.131,.453),(.194,.432),
                   (.36,.279),(.461,.076)],"6DCED0",12)
            spire((0,0,1.301),.577)


def cargo(p,s=1,paint=teal):
    with at(p,scale=s):
        box((0,0,0),(2.067,1.612,1.588),paint,.087)
        for sign in sides:
            for j in range(5):
                box((.392*(j-2),sign*.808,0),(.106,.049,1.434),blue)
            for j in range(4):
                box((sign*1.038,.36*(j-1.5),0),(.055,.137,1.433),blue)
            box((0,0,.756*sign),(2.156,1.716,.119),iron)
            for y in sides:
                box((.994*sign,.773*y,0),(.144,.158,1.479),cream)
                box((.994*sign,.773*y,.794),(.194,.204,.192),gold)
        box((0,-.873,0),(.85,.072,.652),iron)
        for x in (-.187,.187):
            box((x,-.919,0),(.061,.068,.391),cream)
            with at((x,-.977,.137),(pi/2,0,0)):
                loft([[(-.128,0,z),(.132,0,z),(0,.137,z)] for z in (-.017,.017)],cream)


def derrick():
    """A twin-web dockyard crane with a tethered sling and deckhouse."""
    box((0,0,.213),(9.561,5.212,.426),stone,.105)
    box((0,0,.406),(9.682,5.303,.183),slate,.051)
    for x in range(-4,5):
        box((x,-2.69,.372),(.572,.085,.211),cream if x%2 else brick)
    for side in sides:
        box((0,side*1.857,.549),(9.551,.21,.121),iron)
    with at((-1.597,.068,0)):
        # Flared trestle and cross ties.
        for x in sides:
            for y in sides:
                a,b = (1.892*x,1.767*y,.873),(.984*x,1.016*y,4.501)
                box((a[0],a[1],.733),(.902,.849,.418),iron,.071)
                box((a[0],a[1],1.005),(.705,.731,.168),gold)
                for k in range(6):
                    link(Vector(a).lerp(Vector(b),k/6),Vector(a).lerp(Vector(b),(k+1)/6),
                         .443,red if k%2 else iron,.416)
                link(a,(-b[0],b[1],b[2]),.136,brick,.134)
                link(a,(b[0],-b[1],b[2]),.142,red,.154)
        box((0,0,4.483),(2.913,2.773,.544),red,.061)
        cyl((0,0,4.813),1.487,.297,iron,16)
        cyl((0,0,5.058),1.422,.221,brass,16)
        box((-.045,0,5.383),(5.402,3.611,.492),iron,.086)
        box((-.053,0,5.675),(5.506,3.713,.141),scarlet)
        # Counterweights and the glazed driver's cab.
        for i in range(4):
            box((-2.074,.027,5.923+.435*i),(1.964,2.41,.407),iron if i%2 else steel,.053)
        for y in sides:
            box((-2.49,y*1.237,6.549),(.269,.093,1.785),gold)
        with at((1.292,-.931,5.679)):
            box((0,0,.49),(2.266,1.863,.978),red,.104)
            box((0,.049,1.549),(2.173,1.736,1.237),deep)
            for i in (-1,0,1):
                box((i*.672,-.829,1.562),(.571,.092,.981),glass)
                box((i*.672,-.896,1.819),(.499,.043,.092),shine)
                box((i*.672,-.917,.439),(.516,.05,.073),brick)
            for x in sides:
                for y in sides:
                    box((1.096*x,y*.415+.036,1.571),(.078,.711,.979),glass)
                    box((1.081*x,y*.818+.018,1.539),(.137,.136,1.253),scarlet)
            box((0,0,2.22),(2.485,2.091,.258),red,.059)
            cyl((.683,0,2.412),.169,.144,iron,8)
            cyl((.683,0,2.557),.125,.264,sun,8,.042)
        # Ladder rungs down one trestle.
        for i in range(10):
            t = i/9
            box((-1.906+.902*t,-2.057+.75*t,1.027+3.351*t),(.604,.093,.073),cream)
        for sign in sides:
            link((-1.895+sign*.243,-2.049,1.033),(-.982+sign*.243,-1.322,4.531),
                 .056,gold)
    # The tower and boom are independent trusses, with stay cables above.
    for y in (-.35,1.153):
        for x in (-3.442,-.79):
            link((x,y,5.678),(-2.098,y,11.074),.272,red,.261)
        link((-2.946,y,7.673),(-1.288,y,7.673),.142,brick,.148)
        link((-2.593,y,9.166),(-1.685,y,9.166),.143,brick,.142)
        link((-4.294,y,7.21),(-2.098,y,11.124),.049,iron)
        link((-2.098,y,11.124),(4.04,y,9.44),.058,deep)
        link((-2.098,y,11.124),(1.147,y,8.215),.051,iron)
        for j in range(6):
            a = Vector((-.776+.802*j,y,6.384+.412*j))
            b = a+Vector((.802,0,.412))
            c = Vector((0,0,.991-.089*j))
            d = c-Vector((0,0,.089))
            col = red if j%3!=1 else chalk
            link(a,b,.165,col,.21)
            link(a+c,b+d,.167,col,.201)
            link(a,b+d,.094,brick,.106)
            link(a,a+c,.111,scarlet,.126)
            if y<0:
                link(a,(a.x,1.153,a.z),.089,iron,.113)
    box((-2.098,.402,11.046),(.776,2.046,.416),red,.086)
    for x,z,r in ((-2.098,11.046,.315),(4.032,9.244,.444)):
        panel((x,.402,z),r,1.752,iron)
        for y in (-.501,1.306):
            panel((x,y,z),r*.706,.139,gold,12)
            panel((x,y-.043,z),r*.369,.165,red,10)
    cyl((-2.098,.408,11.912),.055,1.647,iron,8)
    with at((-2.052,.408,12.354)):
        pennant(1.271,.613,red)
    for side in sides:
        link((4.032+.272*side,.02,9.231),(3.397+.216*side,.02,6.104),.04,deep)
        link((3.397,.02,5.786),(3.397+1.056*side,-.79,4.853),.036,iron)
        link((3.397,.02,5.786),(3.397+1.056*side,.818,4.853),.036,iron)
    panel((3.397,.02,6.077),.332,.58,iron)
    panel((3.397,-.297,6.077),.265,.123,gold)
    panel((3.397,-.376,6.077),.138,.064,brick)
    cargo((3.397,.02,3.998),1.035,lagoon)
    cargo((3.294,-1.31,1.219),.87,brick)
    cargo((2.96,1.147,1.231),.876,teal)
    for i in range(3):
        x = -2.585+.947*i
        panel((x,-.829,.984),.482,2.597,brass)
        panel((x,-2.139,.984),.387,.047,deep)


def dial(p,r=1):
    with at(p,scale=r):
        panel((0,0,0),1.217,.18,walnut,24)
        panel((0,-.088,0),1.112,.162,gold,24)
        panel((0,-.151,0),1.028,.124,marine,24)
        panel((0,-.218,0),.921,.062,chalk,24)
        with at((0,-.255,0),(pi/2,0,0)):
            for i in range(12):
                with at(rot=(0,0,i*pi/6)):
                    box((0,.773,0),(.071,.235 if i%3==0 else .149,.065),iron)
            for length,angle in ((.563,.927),(.743,-.827)):
                with at(rot=(0,0,angle)):
                    box((0,length*.434,.075),(.091,length,.097),deep)
        panel((0,-.385,0),.125,.106,brass,10)


def chalet_window(p,s=1):
    with at(p,scale=s):
        box((0,0,0),(1.053,.126,1.33),walnut)
        box((0,-.077,0),(.776,.081,1.151),sun)
        for dim in ((.069,.097,1.17),(.82,.097,.074)):
            box((0,-.141,0),dim,oak)
        for side in sides:
            box((side*.686,-.066,0),(.307,.161,1.317),teal)
            box((side*.686,-.158,0),(.198,.039,.995),jade)
            for z in (-.463,.463):
                box((side*.7,-.177,z),(.292,.043,.085),cream)
        box((0,-.075,-.695),(1.354,.324,.117),pine)


def bellhouse():
    """Clockmaker's refuge, with a timber lodge and open bell chamber."""
    with at((-1.493,.096,0)):
        box((0,0,2.375),(5.345,4.677,4.749),chalk,.034)
        box((0,0,.401),(5.42,4.734,.802),stone)
        box((0,0,.833),(5.496,4.802,.152),cream)
        with at((0,0,4.711),(pi/2,0,0)):
            loft([[(-2.681,0,z),(2.681,0,z),(0,2.71,z)]
                  for z in (-2.337,2.337)],cream)
        for i,z in enumerate((2.639,2.831,4.746)):
            box((0,0,z),(5.672,4.836,.157),wood if i==0 else walnut)
        for side in sides:
            for y in sides:
                box((side*2.567,2.289*y,2.426),(.286,.248,4.774),walnut)
            with at((2.688*side,0,1.708),(0,0,side*pi/2)):
                for x in (-1.056,1.056):
                    for z in (0,1.981):
                        chalet_window((x,0,z))
            with at((0,0,7.444),(0,side*.789,0)):
                box((side*2.171,0,.013),(4.564,5.759,.262),walnut)
                box((side*2.171,0,.187),(4.558,5.748,.172),slate)
                for j in range(7):
                    x=side*(.326+.64*j)
                    box((x,0,.294),(.634,5.72,.115),pearl if j<3 else marine)
                for y in sides:
                    box((side*2.167,2.873*y,.051),(4.596,.183,.216),oak)
                    box((side*2.184,2.939*y,.178),(4.671,.074,.145),cream)
        link((0,-2.979,7.598),(0,2.979,7.598),.22,pearl)
        with at((0,-2.346,0)):
            for x in (-1.62,1.62):
                chalet_window((x,0,1.744),.926)
                chalet_window((x,0,3.795),.942)
            for x in (-.879,.879):
                box((x,-.055,2.876),(.165,.231,4.062),walnut)
                link((x,-.049,4.754),(2.679*x,-.049,5.043),.135,wood,.146)
            arch((0,0,.129),.724,2.434,.199,oak)
            arch((0,-.092,.177),.573,2.24,.132,teal)
            diamond((0,-.201,1.782),.616,.889,.074,sun)
            panel((.392,-.231,1.095),.086,.093,brass,8)
            chalet_window((0,-.031,3.764),.833)
            panel((0,-.015,5.731),.514,.213,walnut)
            panel((0,-.162,5.731),.394,.189,glass)
            box((0,-.237,5.731),(.091,.103,.83),cream)
            box((0,-.237,5.731),(.809,.103,.103),cream)
            for side in sides:
                link((.366*side,-.108,5.041),(1.391*side,-.108,6.017),.137,oak,.152)
            box((0,-.421,2.888),(5.398,.839,.197),wood)
            box((0,-.802,3.594),(5.455,.226,.117),red)
            for j in range(15):
                x=(j-7)*.367
                box((x,-.791,3.202),(.142,.135,.656),pine)
                diamond((x,-.814,3.244),.279,.281,.142,oak)
            for side in sides:
                box((2.57*side,-.368,3.584),(.166,.741,.149),brick)
                link((side*2.271,-.092,2.012),(side*2.27,-.782,2.895),.19,walnut,.213)
                box((side*1.506,-.947,3.472),(1.499,.219,.332),brick)
                for j in range(7):
                    x=side*(.901+.201*j)
                    panel((x,-1.069,3.71+.059*sin(j*2)),.15,.156,leaf,6)
                    panel((x,-1.144,3.748+.104*sin(j*2)),.103,.069,(red,pink,pearl)[j%3],6)
        stairs((0,-2.875,0),2,1.518,.109,.287,stone,cream)
    with at((2.583,.241,0)):
        box((0,0,4.622),(3.215,3.628,9.244),cream,.069)
        box((0,0,.531),(3.331,3.745,1.049),stone)
        for z in (1.037,5.509,8.713):
            box((0,0,z),(3.485,3.928,.233),walnut)
        for x in sides:
            for y in sides:
                box((x*1.529,y*1.737,4.864),(.229,.272,7.712),oak)
                for i in range(6):
                    box((x*1.506,y*1.714,1.536+i*.68),(.35,.38,.241),chalk)
        for y in sides:
            with at((0,y*1.842,0),(0,0,pi if y>0 else 0)):
                dial((0,0,7.188),1.094)
                fanlight((0,0,1.822),.587,2.969,pearl,gold,walnut)
        for x in sides:
            with at((x*1.623,0,0),(0,0,x*pi/2)):
                dial((0,0,7.19),1.074)
                for y in (-.579,.579):
                    fanlight((y,0,1.797),.457,2.97,pearl,gold,walnut)
        box((0,0,9.122),(3.902,4.288,.394),teal,.065)
        box((0,0,9.338),(3.987,4.346,.118),chalk)
        for side in sides:
            for y in sides:
                box((1.197*side,1.36*y,10.281),(.296,.313,1.926),oak)
                link((side*1.19,y*1.37,10.184),(side*.414,y*1.37,11.176),.138,walnut,.141)
                link((side*1.19,y*1.37,10.184),(side*1.19,y*.476,11.173),.138,walnut,.141)
        box((0,0,11.086),(.184,2.94,.313),walnut)
        lathe([(9.639,.088),(9.74,.162),(9.994,.148),(10.011,.917),
               (10.149,.842),(10.429,.565),(10.893,.406),(11.021,.208)],
              [gold,brass,brass,sun,gold,gold,brass],16)
        loft([rect(1.834,1.923,11.114),rect(1.866,1.973,11.337),
              rect(1.63,1.711,11.557),rect(.987,1.024,12.057),
              rect(.329,.354,13.619),rect(.123,.123,14.337)],
             [teal,patina,teal,jade,lagoon])
        for side in sides:
            for y in sides:
                chain([(1.824*side,1.967*y,11.339),(1.643*side,1.727*y,11.571),
                       (.977*side,1.025*y,12.074),(.329*side,.358*y,13.619),
                       (.104*side,.123*y,14.359)],.043,cream,5)
        spire((0,0,14.237),1.411)
        link((-.682,0,15.216),(.644,0,15.216),.053,brass,n=6)
        diamond((-.559,0,15.214),.519,.386,.126,gold)


def sun_gate():
    """A sun dial built out of overlapping feather plaques."""
    with at((0,0,2.237),(pi/2,0,0)):
        for j,az in enumerate(radial(16)):
            with at(rot=az):
                length = 2.164 if j%2==0 else 1.762
                shape=[(-.169,1.061),(-.201,1.446),(0,length),
                       (.201,1.446),(.169,1.061)]
                loft([[(x,y,z) for x,y in reversed(shape)] for z in (-.131,.121)],
                     gold if j%2==0 else brass)
                if j%2==0:
                    loft([[(-.078,1.241,z),(.078,1.241,z),(0,1.858,z)]
                          for z in (.1,.166)],sun)
        cyl((0,0,0),1.323,.412,teal,24)
        ring((0,0,.226),1.247,.081,gold,24)
        cyl((0,0,.237),.924,.22,sun,20,.085)
        ring((0,0,.329),.851,.072,brass,20,6)
        for az in radial(16):
            with at(rot=az):
                cyl((0,1.03,.222),.076,.116,mint,6)
    star((0,-.389,2.237),.728,8,brass)


def pyramid():
    """Floodplain temple. A long stair runs through four stone terraces."""
    sand = "DFA462"
    dust = "BE7745"
    sandstone = "F6CB84"
    course = (dust,sand,"D89957","DDA567",sandstone)
    for j in range(5):
        w=4.766-.54*j
        d=3.219-.476*j
        z=j*1.041
        with at((0,.209,z)):
            loft([rect(w,d,0,.154),rect(w-.188,d-.166,.777,.159),
                  rect(w-.139,d-.128,.942,.168),rect(w-.109,d-.099,1.054,.178)],
                 [course[j],teal,sandstone])
            for side in sides:
                for f in sides:
                    x=(w-.43)*side
                    y=(d-.353)*f
                    box((x,y,.467),(.627,.478,.897),dust,.036)
                    box((x,y,.884),(.681,.519,.187),sandstone,.03)
                    diamond((x,y+f*.259,.469),.489,.591,.085,teal)
                    diamond((x,y+f*.309,.472),.235,.281,.055,sun)
                # Small blocks interrupt the stepped outlines of the worn courses.
                for k in range(3):
                    x=side*(1.596+(w-2.021)*(k+.5)/3)
                    box((x,-d+.093,.437),(.453,.107,.376),course[(k+j+1)%5])
                for k in range(3):
                    y=(d-.821)*(k-1)
                    box((side*(w-.099),y,.421),(.153,.471,.391),course[(j+2*k)%5])
    stairs((0,-3.442,0),22,2.129,.237,.109,dust,sandstone)
    box((0,-.751,5.169),(2.135,.659,.094),sandstone)
    for side in sides:
        with at((side*1.195,-3.452,.074)):
            loft([[(-.194,0,0),(.194,0,0),(.194,2.47,0),(-.194,2.47,0)],
                  [(-.194,0,.37),(.194,0,.37),(.194,2.47,5.563),(-.194,2.47,5.563)]],
                 dust)
            link((0,.041,.374),(0,2.463,5.545),.374,teal,.165)
            link((0,.087,.685),(0,2.345,5.506),.113,gold,.081)
        with at((side*2.254,-2.989,0)):
            box((0,0,.408),(.891,.81,.816),sand,.067)
            box((0,0,1.116),(.782,.766,.632),teal,.049)
            box((0,0,1.439),(.904,.876,.139),gold)
            diamond((0,-.426,1.124),.523,.464,.085,sun)
    # Split side pylons frame the sanctuary and its sun disk.
    with at((0,.303,5.223)):
        box((0,0,1.028),(3.861,1.887,2.051),dust)
        box((0,-.956,.961),(1.548,.084,1.922),deep)
        box((0,-1.04,.929),(1.312,.115,1.857),teal)
        diamond((0,-1.119,1.027),.947,1.262,.091,gold)
        diamond((0,-1.172,1.026),.588,.752,.053,lagoon)
        for side in sides:
            with at((side*1.441,-.612,0)):
                box((0,0,1),(.786,1.124,2),sandstone)
                box((0,-.596,1),(.54,.103,1.776),dust)
                for j in range(3):
                    diamond((0,-.698,.462+.516*j),.46,.436,.137,teal)
                for h in (.151,1.825):
                    box((0,0,h),(.941,1.322,.237),gold)
            with at((side*2.328,.478,0)):
                box((0,0,.367),(.475,.717,.726),dust)
                box((0,0,.824),(.582,.776,.21),teal)
                spire((0,0,.9),.983)
        box((0,0,2.052),(4.265,2.467,.367),teal)
        box((0,0,2.191),(4.452,2.577,.157),gold)
        for i in range(11):
            diamond(((i-5)*.367,-1.267,1.99),.286,.216,.067,sun)
        loft([rect(1.258,.56,2.243),rect(.886,.357,2.639),rect(.716,.291,3.219)],
             [dust,teal])
        box((0,0,2.673),(1.992,.774,.164),gold)
        with at((0,0,2.123)):
            sun_gate()


def chimney(p,h,r):
    # Tapered, riveted stack with collar hoops and an open spark arrester.
    with at(p):
        lathe([(0,r*1.16),(.079*h,r*1.22),(.13*h,r),
               (.646*h,r*.841),(.694*h,r*.854),
               (.76*h,r*.812),(.88*h,r*.839),(.941*h,r),
               (.956*h,r),(h,.91*r),(h,.644*r),(.862*h,.581*r)],
              [coal,steel,copper,brick,coal,copper,steel,coal,brass,coal,oxblood],12,False)
        cyl((0,0,h*.871),r*.61,.088,scarlet,12)
        for i in range(6):
            t=.145+.143*i
            radius=r*(1.12-.229*t)
            cyl((0,0,h*t),radius,.131 if i<4 else .244,coal,12)
            if i in (1,4):
                cyl((0,0,h*t+.127),radius+.017,.088,brass,12)
        for az in radial(8,pi/8):
            with at(rot=az):
                box((0,-.807*r,h*.82),(.14,.098,.087*h),gold)
                cyl((0,-r*.897,h*.492),.068,.277*h,brass,5)
                box((0,-.975*r,h*.937),(.111,.128,.243),steel)


def pipe(points,r):
    chain(points,r,copper,10)
    for i,(p,q) in enumerate(zip(points,points[1:])):
        a,b=Vector(p),Vector(q)
        if (a-b).length>r*2.5:
            for t in (.13,.87):
                link(a.lerp(b,t-.044),a.lerp(b,t+.044),1.223*r,brass,n=10)
        if i:
            with at(p):
                lathe([(-r,.564*r),(-.388*r,1.039*r),(.427*r,1.029*r),(.991*r,.592*r)],copper,8)


def gear(p,size=1):
    with at(p,(pi/2,0,0),size):
        cyl((0,0,0),1,.327,iron,20)
        for az in radial(12):
            with at(rot=az):
                box((0,1.023,.014),(.251,.257,.237),brass)
                cyl((0,.844,.169),.066,.103,gold,6)
        cyl((0,0,.186),.746,.228,copper,20)
        cyl((0,0,.314),.579,.082,coal,20)
        for az in radial(6):
            with at(rot=az):
                box((0,.356,.381),(.109,.632,.093),brass)
        cyl((0,0,.393),.283,.224,gold,8)
        cyl((0,0,.513),.171,.134,iron,6)


def furnace():
    """A waterfront ironworks with a copper body, open gates and two hot stacks."""
    magma = "FF4C16"
    box((0,0,.499),(9.452,5.257,.998),coal,.121)
    box((0,0,1.054),(9.592,5.289,.196),steel,.066)
    for x in (-3.538,3.538):
        for i in range(4):
            box((x+(i-1.5)*.562,-2.637,.531),(.342,.103,.481),brick)
            box((x+(i-1.5)*.562,-2.714,.531),(.172,.069,.413),apricot)
    # Stacks sit behind the dome and project above its side shoulders.
    chimney((-3.291,1.178,1.094),13.205,1.18)
    chimney((3.335,.87,1.069),9.968,1.194)
    with at((0,.049,0)):
        lathe([(.956,2.478),(1.325,2.625),(3.235,2.58),(3.656,2.369),
               (5.262,2.269),(5.591,2.466),(5.865,2.427),
               (6.619,1.994),(7.326,1.229),(7.518,.882)],
              [steel,coal,steel,copper,brass,coal,copper,"E97B3F",brass],20)
        for az in radial(16):
            with at(rot=az):
                chain([(0,-2.396,5.824),(0,-2.011,6.686),(0,-1.194,7.377)],.074,brass,6)
                panel((0,-2.451,5.658),.089,.133,gold,6)
                box((0,-2.33,4.549),(.131,.109,1.721),brass)
        lathe([(7.393,.866),(7.569,1.026),(7.816,1.036),
               (7.939,.837),(8.848,.837),(8.998,1.047),
               (9.18,1.066),(9.573,.581),(9.706,.184)],
              [steel,coal,copper,apricot,copper,coal,steel,brass],12)
        for az in radial(10):
            with at(rot=az):
                cyl((0,-.84,8.345),.094,1.094,coal,6)
        spire((0,0,9.616),.815)
    # Glowing arch in the brick flue, with an iron grate.
    with at((0,-2.589,.285)):
        arch((0,0,0),1.532,3.103,.291,brick)
        arch((0,-.167,0),1.329,2.928,.191,copper)
        arch((0,-.307,0),1.11,2.685,.163,coal)
        arch((0,-.395,0),.946,2.451,.086,magma)
        arch((0,-.466,0),.751,2.176,.076,apricot)
        arch((0,-.529,0),.556,1.64,.066,sun)
        for i in range(5):
            x=.365*(i-2)
            box((x,-.597,1.251-.036*abs(i-2)),(.104,.106,2.491-.178*abs(i-2)),coal)
        for i in (0,1):
            box((0,-.655,.619+.915*i),(2.093,.108,.121),steel)
        for az in range(9):
            with at((0,-.181,1.45),(0,(az-4)*.367,0)):
                box((0,0,1.544),(.444,.225,.36),steel if az!=4 else brass)
    for side in sides:
        pipe([(side*3.283,.654,8.926),(side*3.275,-.899,8.92),
              (side*2.953,-1.225,8.593),(side*2.953,-1.225,5.683),
              (side*2.622,-1.225,5.323),(side*1.808,-1.225,5.323)],.222)
        with at((side*3.351,-1.264,1.166)):
            lathe([(0,1.097),(.245,1.175),(.463,1.009),(3.059,.978),
                   (3.229,1.099),(3.475,.992),(3.749,.787),
                   (3.985,.462),(4.061,.229)],
                  [coal,brass,iron,copper,steel,coal,steel,brass],12)
            for j in range(4):
                box((0,-1.011,.89+j*.418),(1.042,.145,.287),coal)
                box((0,-1.106,.89+j*.418),(.875,.083,.139),apricot if j<3 else magma)
            panel((0,-1.061,2.806),.439,.246,brass)
            panel((0,-1.201,2.806),.341,.144,cream)
            panel((0,-1.284,2.806),.083,.101,brick,6)
            link((0,-1.342,2.806),(.173,-1.342,3.019),.027,oxblood,n=5)
        pipe([(side*4.037,-1.448,4.429),(side*4.512,-1.448,4.399),
              (side*4.69,-1.448,4.16),(side*4.69,-1.448,2.188),
              (side*4.411,-1.448,1.88),(side*4.025,-1.448,1.855)],.151)
        pipe([(side*2.914,-1.256,2.878),(side*2.279,-2.127,2.878),
              (side*1.77,-2.106,2.878),(side*1.631,-1.852,2.878)],.128)
    gear((0,-2.386,4.731),1.031)
    for side in sides:
        gear((side*1.561,-1.841,4.321),.492)


def royal_flag(p,length=1):
    with at(p,scale=length):
        cyl((0,0,.67),.045,1.34,brass,8)
        spire((0,0,1.219),.546)
        with at((.044,0,.875)):
            pennant(1.582,.783,rose,.133)


def castle_roof(r,h,flag=False):
    """Flared slate roofs with gilt bands and finials."""
    lathe([(0,r),(.137,r*1.054),(.269,r*1.074),(.542,r*.906),
           (.442*h,r*.627),(.734*h,r*.281),(.937*h,r*.121),(h,r*.081)],
          [brass,marine,indigo,cornflower,indigo,marine,gold],12)
    for az in radial(6):
        with at(rot=az):
            chain([(0,-r*1.04,.241),(0,-r*.904,.544),(0,-r*.633,.441*h),
                   (0,-r*.287,.736*h),(0,-r*.127,.932*h)],.031,gold,5)
    if flag:
        royal_flag((0,0,h-.067))
    else:
        spire((0,0,h-.051),.926)


def castle_tower(p,r,h,roof=True):
    with at(p):
        lathe([(0,r*1.083),(.685,r*1.088),(.994,r*.99),
               (h*.591,r*.948),(h*.612,r*.991),
               (h-.847,r*.966),(h-.482,r*1.096),(h,r*1.089)],
              [stone,cream,chalk,brass,pearl,ochre,cream],12)
        for z in (.762,h*.609,h-.401):
            cyl((0,0,z),r*1.103,.114,brass,12)
        for az in radial(6):
            with at(rot=az):
                fanlight((0,-r*.949,h*.647),r*.249,h*.201,cream,glass,marine)
                diamond((0,-r*.973,h*.415),r*.373,.884,.061,brass)
                diamond((0,-r*1.02,h*.415),r*.197,.571,.061,cornflower)
        if roof:
            with at((0,0,h-.07)):
                castle_roof(1.294*r,3.754)
        else:
            for az in radial(10):
                with at(rot=az):
                    box((0,-r*.94,h+.275),(.45*r,.393,.639),chalk)
                    box((0,-r*.94,h+.57),(.488*r,.427,.132),cream)
            royal_flag((0,-.039,h+.127),.861)


def palace():
    """Court of the Last Tide. Tall paired turrets behind a crenellated gate."""
    box((0,.249,.462),(9.204,4.494,.924),stone,.097)
    box((0,.55,2.952),(8.321,4.297,5.058),cream)
    box((0,.85,4.183),(5.129,4.219,8.366),chalk)
    for z in (3.537,5.266,8.097):
        box((0,.85,z),(5.334,4.378,.279),ochre)
    # A tall king's lantern rises between the two blue spires.
    with at((0,1.149,7.861)):
        lathe([(0,1.851),(.405,2.084),(.657,2.083),(.896,1.634),
               (2.721,1.591),(2.999,1.746)],
              [cream,brass,ochre,pearl,cream],12)
        for az in radial(8):
            with at(rot=az):
                fanlight((0,-1.576,1.036),.361,1.542,brass,glass,marine)
        with at((0,0,2.946)):
            castle_roof(1.861,3.319,True)
    for side in sides:
        castle_tower((side*2.841,1.331,0),1.331,8.637)
        castle_tower((side*3.458,-1.632,0),1.239,5.616,False)
    with at((0,-1.991,0)):
        box((0,.184,3.701),(4.207,1.424,7.379),pearl)
        box((0,.13,7.308),(4.442,1.668,.335),ochre)
        box((0,.127,7.584),(4.639,1.8,.237),chalk)
        with at((0,0,7.653),(pi/2,0,0)):
            loft([[(-2.18,0,z),(2.184,0,z),(0,1.497,z)] for z in (-.91,.748)],cream)
        for x in sides:
            link((x*2.303,-.739,7.641),(0,-.739,9.211),.171,marine,.241)
            link((x*2.257,-.803,7.727),(0,-.803,9.289),.087,gold)
            spire((x*1.981,-.43,7.77),1.098)
            box((x*1.714,-.582,3.998),(.351,.292,6.488),cream)
            box((x*1.714,-.583,6.989),(.477,.354,.318),gold)
            # Ceremonial standards with forked tails.
            with at((x*1.744,-.823,6.921),(pi/2,0,0)):
                ribbon=[(-.303,-2.959),(0,-2.711),(.303,-2.959),(.303,0),(-.303,0)]
                loft([[(u,v,z) for u,v in ribbon] for z in (-.049,.046)],rose)
            diamond((x*1.744,-.911,5.812),.391,.769,.043,sun)
            box((x*1.744,-.901,6.908),(.783,.125,.102),brass)
        # Stained glass rose and gilded petal spokes.
        panel((0,-.577,5.984),1.331,.278,brass,24)
        panel((0,-.759,5.984),1.183,.112,marine,24)
        with at((0,-.852,5.984),(pi/2,0,0)):
            for i,az in enumerate(radial(12)):
                with at(rot=az):
                    loft([[(0,.32,z),(.143,.792,z),(0,1.114,z),(-.146,.792,z)]
                          for z in (-.055,.018)],glass if i%2 else cornflower)
                    cyl((0,1.052,.033),.059,.073,gold,6)
        star((0,-.957,5.984),.619,8,gold)
        panel((0,-.967,5.984),.168,.258,sun,10)
        star((0,-.817,8.269),.48)
        arch((0,-.606,.347),1.494,4.229,.22,ochre)
        arch((0,-.756,.357),1.303,3.971,.195,brass)
        arch((0,-.887,.366),1.123,3.776,.154,marine)
        for j in range(7):
            x=.29*(j-3)
            h=3.54-.536*x*x
            box((x,-.981,.347+h/2),(.271,.086,h),indigo if j%2 else marine)
        for z in (1.111,2.461):
            box((0,-1.043,z),(1.991,.075,.149),brass)
            for i in range(7):
                panel((.289*(i-3),-1.097,z),.057,.061,sun,6)
        for x in sides:
            with at((x*.263,-1.143,1.811),(pi/2,0,0)):
                ring((0,0,0),.153,.042,gold,12,5)
            planter((x*1.826,-.963,0),1.053,marine,rose)
        star((0,-1.121,3.362),.409)
    stairs((0,-3.476,0),3,3.018,.129,.219,stone,cream)


models = [glasshouse, pagoda, observatory, derrick, bellhouse, pyramid, furnace, palace]
if __name__ == "__main__":
    for build in models:
        pack.begin()
        make_mesh(build.__name__, build)
        pack.capture(build.__name__)
    pack.save("landmarks")
