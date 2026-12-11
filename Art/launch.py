"""Windwick harbor tender, boarding jetty and wake. Blender metres, +Y ahead.

    blender -b --factory-startup --python-exit-code 1 -P Art/launch.py

The launch's origin is its waterline amidships, the pier's is the centre of
the walking surface. The wake uses the launch's origin and stays horizontal.
"""
import os
import sys
from math import sin, cos, pi, tau
from mathutils import Vector as V

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack
from island import (
    at, make_mesh, poly, lathe, loft, rect, box, cyl, ring, link, panel,
    port, pennant, deep, iron, blue, chalk, cream, teal, glass, mint,
    shine, gold, sun, brass, pine, oak, wood, walnut, rope, red,
)

enamel = 'FB7731'
peach = 'FF9C41'
rust = 'CA4925'
ivory = 'FFF5CB'
azure = '168D99'
hull_green = '075A67'
jade = '0BA29A'
plank = 'C27C47'
honey = 'E69950'
mahogany = '8C472D'
line = 'F1C785'
shadow = '102430'
bronze = 'CF8B41'
steel = '80A3A6'
foam = 'C9FFF1'
wave = '62E6D8'


def tube(points, radius, c, n=6):
    """Follow a polyline with a continuous, softly bending rope or rail."""
    vectors = list(map(V,points))
    rings = []
    for i,v in enumerate(vectors):
        d=V()
        if i:
            d += (v-vectors[i-1]).normalized()
        if i<len(vectors)-1:
            d += (vectors[i+1]-v).normalized()
        d.normalize()
        if i==0:
            u=d.orthogonal().normalized()
        normal=d.cross(u).normalized()
        u=normal.cross(d).normalized()
        rings.append([tuple(v+radius*(cos(tau*j/n)*u+sin(tau*j/n)*normal)) for j in range(n)])
    loft(rings,c)


def cleat(p, rot=0, size=1):
    with at(p,(0,0,rot),size):
        box((0,0,.016),(.212,.087,.034),iron,.009)
        for side in (-1,1):
            link((side*.052,0,.018),(side*.079,0,.106),.025,brass)
        tube([(-.182,0,.139),(-.122,0,.108),(.122,0,.108),(.182,0,.139)],.023,gold,8)


def coil(p,r=.208):
    with at(p):
        # A continuous spiral of hawser with the tail tucked across it.
        def point(i):
            a=tau*i/18
            return (.42+.58*i/54)*r*cos(a), (.42+.58*i/54)*r*sin(a), .11*r
        tube([point(i) for i in range(55)]+[(r*.99,r*.361,r*.181),
             (r*.71,r*.542,r*.347),(-r*.612,r*.521,r*.347),(-r*1.229,r*.221,r*.087)],
             .1*r,line,6)


def hull():
    # Half-breadths along the sheer. Each station stores X, Y and an extra
    # rise at the bow to keep the deck high while the keel stays submerged.
    half=[(0,2.86,.283),(-.136,2.808,.271),(-.431,2.642,.228),
          (-.781,2.282,.158),(-.986,1.828,.098),(-1.137,1.084,.052),
          (-1.174,.374,.019),(-1.176,-.412,.008),(-1.149,-1.418,0),
          (-1.102,-2.057,0),(-1.047,-2.367,.013),(-.949,-2.531,.028),
          (-.802,-2.607,.031)]
    path=half+[(-x,y,h) for x,y,h in reversed(half[1:])]
    def layer(f,h,fore=1,curve=1):
        return [(x*f,fore*y,h+rise*curve) for x,y,rise in path]
    rings=[layer(.236,-.529,.758,.75),layer(.761,-.278,.873,.645),
           layer(.949,-.061,.935,.654),layer(.971,.077,.957,.714),
           layer(.989,.116,.969,.741),layer(1,.461,.99,.94),
           layer(1,.511,.999),layer(1.014,.573),layer(1.017,.615),
           layer(1.011,.647),layer(.899,.647,.955),layer(.882,.603,.948),
           layer(.877,.381,.937)]
    loft(rings,[deep,hull_green,teal,chalk,enamel,ivory,iron,deep,mahogany,pine,oak,cream],False)
    # Explicit transverse seams keep the bow deck from folding through itself.
    n=len(path)
    cap=[(0,1,n-1)]+[(j,j+1,n-j-1,n-j) for j in range(1,len(half)-1)]
    poly(rings[0],[f[::-1] for f in cap],iron)
    poly(rings[-1],cap,[honey,wood,honey,plank,wood,pine,plank,honey,plank,pine,honey,plank])
    for i in range(3,len(half)-1):
        a,b=rings[-1][i],rings[-1][-i]
        link(a,b,.009,mahogany,n=5)
    for side in (-1,1):
        for x,y,h in half[2:-1]:
            cyl((abs(x)*.96*side,y*.974,.654+h),.015,.018,brass,6)
        # Wraparound bow pulpit with stainless posts.
        rail=[(side*1.033,.968,1.077),(side*.96,1.601,1.127),
              (side*.756,2.162,1.236),(side*.45,2.507,1.316),
              (side*.145,2.681,1.367),(0,2.722,1.38)]
        tube(rail,.023,ivory,8)
        for i in (0,2,4):
            x,y,z=rail[i]
            low=(x,y,z-.496)
            tube([low,(x,y,z)],.022,steel)
            cyl((x,y,z-.424),.048,.073,brass,8)
        # A slack mooring line between deck fittings.
        rope_points=[]
        for j in range(3):
            for k in range(5):
                t=k*.2
                y=-2.089+1.015*(j+t)
                x=1.194-.079*((y+.282)/2.157)**2
                rope_points.append((side*x,y,.695+.021*j-.167*sin(pi*t)))
        rope_points.append((side*1.134,.957,.762))
        tube(rope_points,.017,line)
        for j in range(4):
            y=-2.089+1.015*j
            x=1.109-.063*((y+.282)/2.157)**2
            cleat((side*x,y,.642+max(0,y)*.058),pi/2,.637)
        # Padded canvas fenders with coloured collars and tied top eyes.
        for k,y in enumerate((-1.534,-.473,.567)):
            with at((side*(1.251-.036*abs(y)),y,.368),(.147*(-1)**k,side*-.064,0)):
                lathe([(-.261,.038),(-.228,.084),(-.179,.107),
                       (-.119,.11),(.113,.11),(.176,.107),(.219,.079),(.25,.039)],
                      [cream,ivory,jade,ivory,jade,chalk,cream],10)
                tube([(0,0,.238),(0,0,.294),(-side*.107,0,.346),
                      (-side*.164,0,.272)],.016,line)
    with at((0,1.752,.484),(.108,0,0)):
        box((0,0,.044),(1.253,.778,.112),teal,.047)
        box((0,0,.112),(1.141,.674,.08),ivory,.039)
        box((0,0,.169),(.982,.548,.042),blue,.019)
        for x in (-.299,0,.299):
            box((x,0,.197),(.045,.573,.047),gold,.012)
    cleat((0,2.404,.612),0,1.082)


def lifering(p):
    with at(p,(pi/2,0,0)):
        # Stripe by arc length. A full torus reads cleanly from the chase camera.
        sections=[]
        for i in range(33):
            a=tau*i/32
            sections.append([((.264+.073*cos(b))*cos(a),(.264+.073*cos(b))*sin(a),
                              -.073*sin(b)) for b in [tau*j/8 for j in range(8)]])
        loft(sections,[ivory if (i+1)%8<2 else red for i in range(32)],False)
        tube([(.362*cos(tau*i/32),.362*sin(tau*i/32),0) for i in range(33)],.013,line,5)


def deckhouse():
    # Sloped cheeks and an overhanging enamel roof.
    with at((0,.136,0)):
        loft([rect(.793,.943,.371,.093),rect(.874,.95,.701,.124),
              rect(.867,.917,1.177,.119),rect(.913,.965,1.242,.098),
              rect(.846,.943,1.301,.098),rect(.781,.868,1.998,.101)],
             [hull_green,jade,oak,cream,iron])
        for end in (-1,1):
            with at((0,.905*end,1.625),(end*.1,0,0)):
                for side in (-1,1):
                    width=.672 if end>0 else .417
                    with at((side*(.351 if end>0 else .535),0,0)):
                        box((0,0,0),(width,.088,.604),ivory,.031)
                        box((0,end*.048,0),(width-.072,.056,.514),glass,.024)
                        box((0,end*.078,.133),(width-.133,.02,.047),shine)
            # Windshield divider and cream-painted corner posts.
            for x in (-.746,0,.746):
                link((x,.941*end,1.254),(x*.941,.868*end,2.01),.076,ivory,.092)
        for side in (-1,1):
            for y in (-.379,.379):
                with at((side*.808,y,1.627),(0,-.082*side,side*pi/2)):
                    box((0,-.021,0),(.682,.065,.586),chalk,.026)
                    box((0,-.083,0),(.588,.073,.496),glass,.028)
                    box((0,-.129,.129),(.483,.026,.049),shine)
                    box((0,-.127,-.149),(.533,.018,.058),azure)
            with at((side*.873,.132,.917),(0,0,side*pi/2)):
                for i in (-1,1):
                    port((i*.348,0,0),.171,ivory,blue)
            # Curved companionway handrail on the exterior.
            tube([(side*.937,-.791,1.096),(side*.942,-.836,1.174),
                  (side*.937,-.839,1.681),(side*.9,-.751,1.773)],.028,gold)
        with at((0,.932,0)):
            box((0,0,.947),(1.228,.095,.271),hull_green,.04)
            for i in range(7):
                box((.156*(i-3),.069,.947),(.072,.052,.177),gold)
        # Rear door and sunburst brass latch, facing the player.
        box((0,-.966,1.173),(.778,.118,1.519),ivory,.054)
        box((0,-1.018,1.157),(.662,.086,1.417),teal,.033)
        for i in range(5):
            box(((i-2)*.122,-1.075,.857),(.113,.04,.657),
                (wood,pine)[i%2],.009)
        port((0,-1.084,1.522),.265,gold,blue)
        box((.192,-1.124,1.206),(.146,.087,.059),gold,.022)
        box((0,-1.074,.451),(.854,.319,.104),mahogany,.021)
        for z in (.703,1.228):
            box((-.586,-1.062,z),(.122,.364,.088),mahogany,.016)
        lifering((-.586,-1.253,.964))
        box((.608,-1.043,.889),(.333,.199,.533),rust,.047)
        box((.608,-1.136,.889),(.322,.073,.442),enamel,.029)
        box((.608,-1.173,.889),(.229,.041,.075),ivory)
        box((.608,-1.176,.889),(.074,.041,.229),ivory)
        # Cream lip and curved coach roof. Gold strips break up the large top.
        loft([rect(.972,1.016,1.946,.141),rect(.994,1.056,2.022,.161),
              rect(.978,1.048,2.074,.169),rect(.919,.967,2.139,.157),
              rect(.811,.872,2.169,.133)], [hull_green,ivory,teal,jade])
        for sign in (-1,1):
            box((sign*.669,0,2.175),(.044,1.647,.022),mint,.009)
            with at((sign*.832,-.208,2.127)):
                cyl((0,0,.071),.092,.128,iron,10)
                cyl((0,0,.134),.078,.124,red if sign<0 else mint,10,.016)
                cyl((0,0,.214),.084,.042,brass,10)
        with at((0,-.374,2.162)):
            box((0,0,.023),(.911,.581,.075),teal,.033)
            box((0,0,.084),(.821,.499,.065),cream,.025)
            for i in range(6):
                box(((i-2.5)*.119,0,.124),(.061,.372,.036),brass,.014)
        # Mast, amber rotating light and signal cloth.
        with at((-.174,.342,2.157)):
            cyl((0,0,.063),.14,.129,iron,12)
            lathe([(.117,.113),(.218,.081),(.918,.051),(.991,.043)], [gold,ivory,gold],10)
            for sign in (-1,1):
                link((0,0,.612),(sign*.559,.014,.031),.018,brass,n=6)
            cyl((0,0,1.02),.086,.111,iron,10)
            cyl((0,0,1.131),.073,.154,sun,10,.027)
            with at((-.033,-.024,.789),(0,0,-2.632)):
                pennant(.705,.278,enamel,.041)
        with at((.407,.472,2.193)):
            box((0,0,.056),(.171,.202,.1),iron,.029)
            with at((0,0,.163),(-pi/2,0,0)):
                lathe([(-.253,.059),(-.155,.074),(.124,.039),(.316,.112),
                       (.375,.158),(.403,.158),(.405,.123),(.346,.092)],
                      [bronze,gold,brass,gold,sun,brass,deep],12)


def outboard():
    with at((0,-2.749,0)):
        box((0,.161,.379),(.606,.349,.366),deep,.073)
        box((0,.043,.131),(.423,.393,.803),iron,.063)
        box((0,.053,-.152),(.62,.446,.081),steel,.032)
        panel((0,-.217,-.293),.144,.331,deep,12)
        for j in range(3):
            with at((0,-.359,-.293),(0,j*tau/3,0)):
                box((0,0,.154),(.126,.042,.239),brass,.021)
        # Tapered mushroom cowling, vintage contrast panel and air slots.
        loft([rect(.304,.239,.413,.088),rect(.366,.296,.519,.113),
              rect(.383,.309,.657,.134),rect(.395,.327,.711,.132),
              rect(.411,.347,.962,.139),rect(.415,.352,1.007,.144),
              rect(.394,.339,1.098,.143),rect(.311,.248,1.164,.118)],
             [deep,hull_green,ivory,enamel,ivory,iron,teal])
        box((0,-.352,.839),(.457,.031,.15),rust,.014)
        for j in range(6):
            box((.065*(j-2.5),-.376,.838),(.03,.018,.112),shadow)
        box((0,-.071,1.172),(.439,.24,.039),hull_green,.012)
        for j in (-1,0,1):
            box((0,-.073+.063*j,1.193),(.374,.032,.025),iron,.009)
        for side in (-1,1):
            with at((side*.398,0,.844),(0,0,side*pi/2)):
                panel((0,-.01,0),.108,.043,ivory,10)
                panel((0,-.041,0),.076,.036,teal,10)
        tube([(.29,.169,.468),(.427,.33,.739),(.689,.555,.779),
              (.766,.767,.754),(.776,.919,.643)],.034,shadow,8)


def launch():
    hull()
    deckhouse()
    outboard()
    # A varnished bench and coiled dock line on the aft deck.
    box((0,-1.877,.507),(1.649,.503,.266),mahogany,.047)
    for i in range(3):
        box((0,-1.877+(i-1)*.158,.65),(1.695,.148,.081),pine,.019)
    coil((.426,-1.91,.69),.203)
    for side in (-1,1):
        tube([(side*1.021,-2.143,.613),(side*1.016,-2.138,.819),
              (side*.962,-2.237,.913),(side*.778,-2.377,.919),
              (side*.691,-2.412,.841),(side*.702,-2.422,.63)],.027,ivory)


def pier():
    # Seven metres of planking. The boarding lanes at midspan and both ends
    # stay open. The inboard line of nails signals the edge from a low camera.
    grain = ('BC7746','D08A50','C1814D','CE8954','BD7843','D28D54')
    for i in range(28):
        y=-3.375+.25*i
        w=2.57+.022*cos(i*3.61)
        with at((0,y,0)):
            loft([rect(w/2,.122,-.142),rect(w/2,.122,-.016),
                  rect(w/2-.016,.106,0)],grain[i%len(grain)])
        for sx in (-1,1):
            cyl((sx*.917,y,.002),.021,.009,walnut,6)
            if i%3==1:
                box((sx*.842,y+.061,.002),(.514,.011,.004),mahogany)
        if i%6==3:
            with at((.499*cos(i*1.73),y,.005)):
                poly([(-.186,-.024,0),(.198,0,0),(.042,.022,0),(-.053,.027,0)],[(0,1,2,3)],mahogany)
        if i in (0,27):
            for j in range(7):
                box(((j-3)*.312,y,.009),(.169,.094,.017),cream)
    for sx in (-1,1):
        x=sx*1.113
        box((sx*.883,0,-.262),(.246,6.967,.312),walnut,.027)
        box((sx*1.16,0,-.178),(.158,6.928,.267),oak,.034)
        for y in (-3.249,-1.358,1.358,3.249):
            with at((x,y,0)):
                # Integrate rope ridges and painted collars into one turned post.
                lathe([(-2,.157),(-.411,.171),(-.342,.175),(-.22,.178),
                       (.204,.169),(.267,.172),(.298,.196),(.327,.169),
                       (.354,.196),(.38,.169),(.407,.196),(.431,.173),
                       (.466,.173),(.558,.173),(.593,.147),(.598,.127)],
                      [walnut,iron,oak,wood,iron,rope,line,rope,line,rope,line,
                       teal,ivory,cream,honey],10)
                cyl((0,0,.607),.067,.019,brass,8)
        for sy in (-1,1):
            # Sling ropes tie the pilings together yet leave room to board.
            tube([(x,sy*(1.358+1.891*t),.369-.234*sin(pi*t))
                  for t in (0,.134,.285,.501,.715,.866,1)],.029,line,7)
            link((x,sy*1.342,-1.134),(x,sy*3.207,-.338),.153,wood,.175)
            cleat((sx*1.024,sy*.85,0),pi/2,1.346)
            with at((sx*1.31,sy*.868,-.342),(0,sx*pi/2,0)):
                ring((0,0,0),.221,.076,iron,14,6)
            link((sx*1.28,sy*.868,-.196),(sx*1.134,sy*.871,.019),.025,line)
    for y in (-3.243,-1.371,1.371,3.243):
        box((0,y,-.467),(2.323,.232,.275),mahogany,.032)
    coil((-.791,2.591,.002),.221)


def wake():
    # Broken brush-like arcs radiate from the waterline. Each section has
    # a low soft turquoise edge and a separate foam crest. No alpha required.
    def crest(path,c):
        for i,(a,b) in enumerate(zip(path,path[1:])):
            x,y,z,w=a
            s,t,u,r=b
            poly([(x-w,y,z),(s-r,t,u),(s+r,t,u),(x+w,y,z)],[(0,1,2,3)],c)
    for side in (-1,1):
        def bow(t):
            return side*(.234+1.322*(1-(1-t)**3)+1.371*t*t),2.668-8.561*t
        broad=[]
        white=[]
        for j in range(25):
            t=j/24
            x,y=bow(t)
            w=(.454-.213*t+.031*cos(j*1.98))*sin(pi*t)**.74+.003
            broad.append((x,y,.032+.012*sin(pi*t),w))
            white.append((x+side*(w*.241),y,.053+.053*sin(pi*t),w*.387))
        crest(broad,wave)
        crest(white,foam)
        for i in range(7):
            start=.083+.119*i
            streak=[]
            for j in range(6):
                t=start+j*.019
                x,y=bow(t)
                streak.append((x+side*(.303+.159*sin(pi*t)+.036*sin(3*i)),
                               y,.049,.053*sin(pi*j/5)+.005))
            crest(streak,foam)
        for j in range(10):
            t=.2+j*.061
            x,y=bow(t)
            with at((x+side*(.622+.104*sin(j*4.172)),y,.043),(0,0,.285*side)):
                cyl((0,0,0),.036+.011*sin(1.341*j),.036,foam,6)
        # Prop wash tapers behind the engine.
        for k in range(3):
            path=[]
            for i in range(10):
                t=i/9
                x=side*(.138+.158*k+.617*t+.104*sin(i*1.934+k*3.14))
                y=-2.216-(5.387-.794*k)*t
                w=(.186 if k==0 else .118)*(1-t*.852)
                path.append((x,y,.044+.012*k,w))
            crest(path,foam if k!=1 else wave)


if __name__=='__main__':
    for build in (launch,pier,wake):
        pack.begin()
        make_mesh(build.__name__,build)
        pack.capture(build.__name__)
    pack.save('launch')
