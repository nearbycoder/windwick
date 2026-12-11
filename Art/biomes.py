"""Regional silhouettes and companion plants for Windwick.

Rebuild from the project root with:
blender -b --factory-startup --python-exit-code 1 -P Art/biomes.py
"""
import os
import sys
from math import pi, sin, cos, tau

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import pack
from flora import (V, up, radial, golden, rand, pick, model, face, band, twig,
                   wing_face, leaf, tuft, blossom, stack, color_at,
                   canopy as sprays, trunk, branchlet, conifer)


def buttress(colors, size, count, height=1):
    """The exposed root flare at ground level."""
    for i in range(count):
        d = radial(i*tau/count + rand(-.1, .1))
        along = up.cross(d)
        twig([up*height + d*size*.22, up*.19 + d*size*.52,
              d*size*rand(.85, 1.28) + along*rand(-.28, .28) - up*.07],
             [size*.18, size*.22, .048], colors, 5)


def plume(p, heading, reach, width, drop, arch, steps, colors, deep_split=False):
    """A bent midrib with separate pairs of feather-shaped leaflets."""
    d = radial(heading)
    cross = up.cross(d)
    twist = rand(-.2, .2)

    def curve(t):
        return p + d*reach*t + up*(4*arch*t*(1-t) - drop*t) + cross*reach*twist*t*t

    prev = p
    spine = cross*(width*.078)
    for j in range(steps):
        t = j/steps
        t1 = (j+1)/steps
        end = curve(t1)
        tip = spine*(1-.68*t1)
        wing_face(colors[-2], prev-spine, prev+spine, end+tip, end-tip)
        for sign in (-1, 1):
            # Long, sweeping palm pinnae and short, deeply cut fern pinnae.
            span = width * (.14 + sin(pi*(.05+.94*t))**.8) * rand(.83, 1.11)
            sweep = (.41 if deep_split else .75)*reach/steps
            overhang = t1 + (.016 if deep_split else .04)
            a = prev + spine*sign*.85
            b = end + tip*sign*.87
            point = curve(overhang) + cross*span*sign + d*sweep
            point -= up*span*(rand(.01, .27) if deep_split else rand(.29, .71))
            value = min(len(colors)-2, int(t*(len(colors)-1)) + pick([0, 0, 1]))
            joint = a.lerp(point, .67) - d*(reach/steps)*.35 + up*span*.226
            wing_face(colors[value], a, joint, b)
            wing_face(colors[value+1], joint, point, b)
            if not deep_split:
                wing_face(colors[value], b, point, point+d*reach/steps*.69 - up*.035)
        prev, spine = end, tip


def palm():
    bark = ['81513d', '9e6643', 'ad744c', 'c98e59', 'dba76c']
    crown = V((1.21, .15, 5.95))

    def axis(t):
        return V((2.84*t*t - 1.63*t, .15*t, 6.06*t-.11))

    # Leaf scars wrap around the leaning trunk in raised split bands.
    directions = [radial(j*tau/10) for j in range(10)]
    rim = [axis(0) + d*.55 for d in directions]
    for j in range(17):
        t = (j+1)/17
        radius = .35-.15*t + .08*(1-t)**7 + .105*t**13
        next_rim = [axis(t) + d*radius + up*rand(-.057, .057) for d in directions]
        flare = [q + d*.04 - up*.07 for q, d in zip(next_rim, directions)]
        band(rim, flare, [pick(bark[1:]) for _ in rim])
        band(flare, next_rim, bark[:2])
        rim = next_rim
    face('987440', *rim)
    buttress(bark, .72, 6, .5)
    for i in range(7):
        d = radial(i*golden)
        p = crown + d*.35 - up*rand(.28, .57)
        tuft(p, (.224, .215, .248), ['754927', 'ae7827', 'd29c2c', 'f1c332'],
             axis=d-up*1.7, rough=.07)
        twig([crown, p], [.055, .028], bark, 4)
    palettes = [
        ['244b34', '295535', '32623e', '44763b', '68a242'],
        ['245935', '366e3b', '468339', '689248', '839d53'],
        ['54843b', '72a047', '9bb857', 'b9c466', 'cadc80']
    ]
    for count, radial_length, end_drop, arch, width, palette in (
            (7, 2.75, 1.76, 1.02, .51, 0),
            (6, 3.0, .34, 1.15, .604, 1),
            (4, 1.68, -1.5, .52, .41, 2)):
        for j in range(count):
            a = j*tau/count + golden*palette + rand(-.27, .27)
            plume(crown, a, radial_length*rand(.92, 1.13), width,
                  end_drop + rand(-.34, .34), arch, 20, palettes[palette])


def fern():
    for j in range(39):
        d = radial(j*golden)
        p = d*rand(.04, .21) - up*.023
        leaf(p, p+d*rand(.18, .34)+up*rand(.25, .61), .081, '0e7653', '37a14f')
    for i in range(11):
        plume(-up*.014, i*golden, rand(.55, .94), .192,
              -rand(.31, .82), rand(.22, .43), 8,
              ['0f7151', '178953', '2ea453', '75c344', 'addd4b'], True)
    # Two bright bird-of-paradise flowers rising from the fronds.
    for i in range(2):
        d = radial(.67+pi*i)
        p = d*.16
        q = d*.36 + up*(1.13-i*.264)
        twig([p, p+up*.57, q+up*.044], [.025, .02, .017], ['31734c', '6e9c36'], 4)
        leaf(q-d*.073, q+d*.34+up*.061, .07, '215a63', '3c8f74')
        for j in range(5):
            edge = radial(.67+pi*i+j*.076)
            leaf(q+edge*.037, q+edge*(.07+j*.05)+up*(.34-.042*j), .059,
                 'ff7622' if j < 3 else '674dde', 'ffd335' if j < 3 else '549bee')


def florets(p, radius, normal, petals, shades, heart):
    """Small open blossoms with inset centers, used on the azalea and cherry."""
    rot = up.rotation_difference(normal.normalized())
    stem = p - rot @ up*.238
    ring = []
    for i in range(petals):
        d = rot @ radial(i*tau/petals)
        left = rot @ radial((i-.5)*tau/petals)
        right = rot @ radial((i+.5)*tau/petals)
        center = p + left*radius*.26
        edge = p + d*radius*.89 + rot @ up*radius*.3
        ring.append(center)
        face(pick(shades), center, p + left*radius*.61,
             edge + d*radius*.19, p + right*radius*.61, p + right*radius*.26)
    face(heart, *ring)
    face('7e9451', ring[0], stem, ring[2])
    face('548b49', ring[2], stem, ring[4])


def cherry():
    timber = ['442737', '562d3d', '693849', '75434b', '965650']
    sakura = ['bf456d', 'e46389', 'f48ba5', 'ffa3b4', 'ffbac9', 'ffd8db', 'ffe7de']
    buttress(timber, 1.19, 7, 1.05)
    trunk([(0, 0, -.14), (.12, .03, .48), (.15, .07, .99), (-.49, .11, 1.94),
          (-.36, .1, 2.49), (.24, .23, 2.83), (.76, .17, 3.58),
          (.52, -.11, 4.1), (.64, -.28, 4.85)],
         [.628, .476, .393, .323, .30, .27, .193, .145, .055], timber, 9)
    # Asymmetrical tiers are left open between boughs, like a pruned garden tree.
    branches = [
        ((-.46, .08, 1.97), (-1.17, -.06, 2.36), (-2.51, -.2, 2.4), (-3.0, -.25, 2.99), .99),
        ((-1.09, -.1, 2.34), (-1.57, .53, 2.64), (-1.41, 1.21, 3), (-1.97, 1.55, 3.34), 1.23),
        ((-.33, .08, 2.51), (-.77, -.44, 3.04), (-1.33, -.99, 3.13), (-1.6, -1.38, 3.45), 1.23),
        ((.08, .21, 2.74), (.93, -.12, 2.93), (2.1, -.44, 2.85), (2.6, -.95, 3.44), 1.31),
        ((1.82, -.33, 2.82), (2.33, .1, 3.05), (2.63, .26, 3.55), (2.75, .68, 3.83), .995),
        ((.31, .2, 2.99), (.32, 1, 3.46), (.47, 1.51, 3.57), (.51, 1.81, 4.1), 1.37),
        ((.68, .19, 3.52), (.13, -.15, 3.83), (-.76, .04, 4.1), (-1.64, -.05, 4.33), 1.45),
        ((.75, .17, 3.48), (1.38, .34, 3.99), (1.49, .1, 4.21), (1.98, .14, 4.46), 1.42),
        ((.57, -.05, 4.02), (.45, -.4, 4.42), (.37, -.75, 4.56), (.52, -.99, 4.83), 1.49),
        ((.6, -.22, 4.59), (.19, .21, 4.73), (.26, .42, 4.88), (.15, .67, 5.25), 1.22)
    ]
    for a, b, c, q, r in branches:
        twig([a, b, c, q], [.165, .128, .088, .041], timber, 6)
        p = V(q)
        shades = sakura[:5] if p.z < 3.7 else sakura[1:6] if p.z < 4.41 else sakura[2:]
        sprays(p, (r*1.23,r*1.08,r*.61), shades, 11, timber)
        for j in range(4):
            d = radial(j*golden)
            shoot = p + d*r*.94 - up*rand(.097,.41)
            branchlet(p,shoot,.021,timber[2])
            florets(shoot,.084,d+up*.52,5,sakura[4:],'d8ac67')


def azalea():
    leaves = ['1c5447', '277249', '428545', '58a643', '8abc44']
    petal = ['bd1d58', 'ea3974', 'ff5382', 'ff7096', 'ff98af']
    for j in range(7):
        d = radial(j*golden)
        p = d*(.439 if j else 0) + up*(rand(.37, .59) if j else .83)
        branchlet(d*.18,p,.023,leaves[0])
        sprays(p,(.561,.514,.446),leaves,4,density=3)
        for k in range(7):
            side = radial(k*golden)
            leaf(p+side*.232, p+side*.618+up*rand(.14, .39), .137,
                 pick(leaves[1:4]), pick(leaves[2:]))
        for k in range(3):
            direction = radial(j*golden+k*tau/3)
            florets(p + direction*.37 + up*rand(.21, .331), .117,
                    direction + up*.862, 5, petal[2:], 'ffcc54')


def cypress():
    shades = ['153f43', '154d45', '11584a', '146857', '238264', '3d9663', '74b75d']
    timber = ['654037', '76493c', '8d563e', '9a684c']
    buttress(timber, .64, 6, .51)
    twig([(0, 0, -.18), (0, 0, 1.49), (.073, 0, 4.53), (.318, .08, 7.56)],
         [.282, .211, .164, .097], timber, 8)
    # Dense, narrow bundles turn toward the light at the tips of the crown.
    for i in range(122):
        t=(i+.5)/122
        spread=(.33+.83*(sin(t*pi)**.57))*(1.18-.67*t)
        d=radial(golden*i)
        p=up*(.87+6.91*t)+V((.289*t*t,0,0))
        q=p+d*spread*rand(.61,1.02)+up*rand(.49,.97)
        branchlet(p,q,.022,timber[1])
        for j in range(16):
            a=radial(j*golden)
            start=p.lerp(q,.31+.043*j)
            v=a*(.214-.007*j)+up*rand(.207,.623)
            color=max(1,int(1.137*t+.147*j+rand(.059,1.876)))
            leaf(start,start+v,.084,shades[color],shades[color+1])
            leaf(start,start+v+up.cross(a)*.14,.091,shades[color],shades[color-1])


def lavender():
    sage = ['285e50', '478269', '649a6d', '78ac74', '9dc582']
    purple = ['533686', '7055bb', '8966e0', 'a58af4', 'c7aeff']
    for i in range(66):
        d = radial(i*golden)
        p = d*rand(.018, .38)-up*.029
        leaf(p, p + d*rand(.14, .377) + up*rand(.29, .7), rand(.052, .083),
             pick(sage[1:3]), pick(sage[2:]))
    for i in range(15):
        d = radial(i*golden)
        spread = .63*(i/15)**.6
        p = d*spread*.37
        q = d*spread + up*(rand(1.18, 1.5)-spread*.48)
        twig([p, q], [.015, .01], sage, 3)
        for j in range(13):
            reach = radial(j*golden)
            bud = q.lerp(p, .019*j)
            leaf(bud, bud + reach*(.047+j*.002) + up*.092, .044,
                 color_at(purple, 1-j/13), pick(purple[1:4]))
        for j in range(3):
            bud = q.lerp(p, .4+j*.116)
            leaf(bud, bud + radial(j*golden)*.15 + up*.123, .047, sage[2], sage[3])


def mangrove():
    timber = ['5d3735', '764335', '884a36', '9f5e3e', 'b67449']
    canopy = ['0d594b', '116955', '15845e', '36a55a', '66b943', 'acce41']
    # High prop roots arch clear of the tide, then divide and submerge.
    for i in range(9):
        d = radial(i*tau/9+rand(-.21, .21))
        side = up.cross(d)
        length, height = rand(1.4, 2.13), rand(1.83, 2.76)
        p = d*.21 + up*height
        q = d*(length*.67) + up*rand(.71, 1.17)
        twig([p, p.lerp(q, .56) + side*.16, q, q+d*.32-up*.64, d*length-up*.22],
             [.21, .15, .126, .093, .136], timber, 6)
        twig([q, q+side*.44-up*.32, d*(length*.87)+side*.67-up*.1],
             [.105, .089, .073], timber, 5)
        if i%2:
            knee = d*length*1.18
            twig([knee-side*.38-up*.08, knee+up*.26, knee+side*.13-up*.11],
                 [.14, .095, .086], timber, 5)
    twig([(.03, -.03, 1.13), (.19, .05, 2.16), (-.064, .12, 3.17), (.17, .2, 4.55)],
         [.213, .366, .251, .102], timber, 8)
    for i in range(10):
        d = radial(i*golden)
        height = 3.61+.186*i
        extent = 2.38-.162*i
        root = up*(2.23+.17*i)
        elbow = root + d*extent*.75 + up*.58
        crown = d*extent + up*height
        twig([root, elbow, crown], [.148, .108, .055], timber, 6)
        sprays(crown,(1.98,1.66,.839),canopy,11,timber)
        if i < 7:
            for j in range(3):
                start = elbow + d*.079*j + up.cross(d)*.107
                tip = d*(extent-.41+.18*j)+up*rand(.573, 1.912)
                twig([start, start.lerp(tip, .46)+d*.089, tip], [.047, .028, .014],
                     timber[:3], 3)


def starfish(p, axis, radius):
    rot = up.rotation_difference(V(axis).normalized())
    center = V(p)+rot @ up*.042
    edge = [V(p)+rot @ radial(i*tau/10)*radius*(.43 if i%2 else 1)
            for i in range(10)]
    for i in range(10):
        face('ff7240' if i%2 else 'ec482f', edge[i-1], edge[i], center)
        if i%2 == 0:
            high = center.lerp(edge[i], .49)
            dot = high + rot @ up*.003
            face('ffcd63', *(dot+rot @ radial(j*tau/3)*.016 for j in range(3)))


def driftwood():
    bone = ['594c3d', '7a6d5a', '948572', 'b2a28a', 'c1b293', 'dbc7a8']
    twig([(-.941, .116, .065), (-.58, .017, .24), (-.112, 0, .25), (.223, .1, .46),
          (.44, .17, .846), (.857, .176, 1.16)],
         [.152, .251, .222, .203, .128, .052], bone, 8)
    twig([(-.22, .008, .256), (-.063, .054, .666), (-.157, .099, .917), (.01, .18, 1.288)],
         [.137, .113, .076, .025], bone, 6)
    twig([(-.129, .093, .844), (-.354, .039, .97), (-.478, .154, .982)],
         [.075, .053, .019], bone, 5)
    twig([(.223, .1, .46), (.558, .003, .458), (.776, -.105, .19), (.984, -.094, .086)],
         [.156, .128, .068, .046], bone, 6)
    twig([(.284, .155, .595), (.573, .402, .712), (.697, .399, .909)],
         [.097, .066, .021], bone, 5)
    # Concentric rings at the broken end of the log.
    center = V((-.94, .116, .065))
    axis = V((-.36, .099, -.175)).normalized()
    rot = up.rotation_difference(axis)
    for j in range(4):
        p = center + axis*(.002+j*.004)
        face(bone[4-j], *(p + rot @ radial(k*tau/8)*(.154-.029*j) for k in range(8)))
    for i in range(6):
        p = radial(i*golden)*rand(.263, .568)
        stack(p-up*.096, (rand(.166, .317), .235, rand(.2, .34)),
              [(0, .975, 0), (.68, 1, 2), (1, .72, 3)],
              ['5c6263', '747375', '807f7a', '9e978c', 'c4b6a3'], 6, -.12, .132)
    for i in range(22):
        p = radial(i*golden)*rand(.34, .59)
        leaf(p, p + radial(i*golden)*.226 + up*rand(.21, .56), .043, '218679', '6dad70')
    # Twisted outer fibres peel away from the bleached trunk.
    for i in range(11):
        d=V((0,cos(tau*i/11),sin(tau*i/11)))
        twig([center+d*.119,V((-.59,.021,.233))+d*.248,
              V((-.116,.004,.25))+d*.217,V((.211,.092,.462))+d*.132],
             [.01,.019,.011,.003],bone[:4],4)
    for j in range(16):
        d=radial(j*golden)
        start=V((.415,.157,.785))
        end=start+(V((.38, .015, .35))+d*.079)*rand(.61,1.13)
        branchlet(start,end,.018,pick(bone[:4]))


def snowpine():
    conifer(snow=True)


def ice():
    # Broken, tilted plates of glacial ice, frosted on their exposed sides.
    blue = ['495866','577481','718f9e','89a6b3','a8c3cd','c0dae3','dce9eb','ecf3f5']
    for i in range(7):
        d = radial(i*golden)
        p = d*(.48 if i else 0)-up*.15
        h = 1.345 if not i else rand(.466,1.086)
        r = .48 if not i else rand(.216,.336)
        stack(p,(r*.91,r,h),[(0,1.14,0),(.27,1.03,2),(.536,1.05,3),
              (.658,.936,4),(.697,.944,6),(.842,.875,5),(1,.726,6)],
              blue,7,-.481,.155)
    for j in range(8):
        p = radial(j*golden)*rand(.54,.726)
        tuft(p,(.35,.254,.217),blue[4:],rough=.114)


def saguaro(points, sizes, left, ribs):
    """Fluted sections continue through the curved elbow of a cactus arm."""
    path = list(map(V, points))
    colors = ['436b4a', '58774b', '7e9a57', '5b824f', '3f694d', '508357']
    for i, (p, radius) in enumerate(zip(path, sizes)):
        axis = (path[min(i+1, len(path)-1)] - path[max(i-1, 0)]).normalized()
        front = axis.cross(left)
        rim = []
        for j in range(2*ribs):
            alpha = pi*j/ribs
            outward = left*cos(alpha) + front*sin(alpha)
            rim.append(p + outward*radius*(.846 if j%2 else 1))
        if i:
            band(last, rim, colors if i < len(path)-2 else ['547347', '78914e', '8e9d5d'])
            # A row of tiny ochre spines follows each raised rib.
            rows = round((path[i-1]-p).length/.24)
            for k in range(rows):
                for j in range(0, 2*ribs, 2):
                    amount = (.5+k)/rows
                    q = last[j].lerp(rim[j], amount)
                    out = (q-path[i-1].lerp(p, amount)).normalized()
                    perp = axis.cross(out)
                    point = q + out*.062 + up*.038
                    face('f6e596', q-axis*.049, q+axis*.04, point)
                    face('ffefb6', q-perp*.033, point, q+perp*.033)
        last = rim
    face('93b848', *rim)
    for j in range(3):
        d = radial(j*golden)
        bud = p + d*radius*.75
        leaf(bud, bud+d*.183+up*.218, .092, 'e84251', 'ff7784')
    blossom(p+up*.116, .164, up+front*.341, 8,
            ('f63769', 'f74e6d', 'ff7c8c'), ('ffc022', 'ffe96a'))


def cactus():
    saguaro([(0, 0, -.11), (0, 0, 1.5), (0, 0, 3.34), (0, 0, 5.87),
             (0, 0, 6.37), (0, 0, 6.755), (0, 0, 6.91)],
            [.495, .581, .647, .631, .584, .413, .163], radial(.15), 12)
    for angle, z, reach, height, width in [(.14, 2.79, 1.76, 2.61, .422),
                                           (1.86, 2.41, 1.42, 1.87, .34),
                                           (3.29, 1.75, 1.55, 2.72, .464),
                                           (4.89, 3.83, 1.23, 1.68, .319)]:
        d = radial(angle)
        p = up*z
        q = p+d*reach
        cap = q+up*height
        saguaro([p+d*.24, q-d*.694, q-d*.239+up*.131, q+up*.586,
                 cap-up*width*1.66, cap-up*width*.66, cap-up*width*.268, cap],
                [width*.82, width*.92, width, width*1.022, width*1.07, width*.933,
                 width*.695, width*.23], up.cross(d), 9)


def agave():
    colors = ['365a4b', '426b58', '55836a', '6b9880', '96ac92', 'afc29e']
    for i in range(27):
        t = i/27
        d = radial(i*golden)
        side = up.cross(d)
        reach = (1-t*.86)*rand(.85, 1.016)
        height = (.324+t*.91)*rand(.896, 1.12)
        width = rand(.151, .204)*(1-t*.472)
        base = d*.026-up*.018
        mid = d*reach*.311 + up*height*.42
        shoulder = d*reach*.739 + up*height*.675
        tip = d*reach + up*height
        tone = int(t*2)+pick([0, 1])
        for sign in (-1, 1):
            ridge = mid + (side*sign+up*.48)*width
            outer = shoulder + (side*sign+up*.31)*width*.71
            first, last = ridge.lerp(mid, .117), outer.lerp(shoulder, .118)
            wing_face(colors[tone], base, first, mid)
            wing_face(colors[tone+1], mid, first, last, shoulder)
            wing_face(colors[tone+2], last, tip, shoulder)
            wing_face('d7d855', base, ridge, outer, tip, last, first)
    twig([(0, 0, 0), (0, 0, 1.4)], [.026, .019], ['88a441', 'bad041'], 5)
    for i in range(15):
        p = up*(1.091+.021*i)
        d = radial(i*golden)
        leaf(p, p+d*(.177-.008*i)+up*.117, .059, 'f4541c', 'ffbd20')


charcoal = ['2b2338', '382b3d', '463644', '51414c', '654d51']
ember = ['652f24', '99462b', 'c16539', 'd2763a', 'eca559']


def fissure(points, sizes, sides, colors, split, crust=False):
    """A broken bark or lava crust seam following a bending column."""
    last = None
    u = V((1, 0, .16))
    tones = [pick(colors) for _ in range(sides)]
    path = list(map(V, points))
    cracks = [rand(.19, .74) for _ in range(sides)]
    for i, (p, radius) in enumerate(zip(path, sizes)):
        direction = (path[min(i+1, len(path)-1)]-path[max(i-1, 0)]).normalized()
        v = direction.cross(u).normalized()
        u = v.cross(direction)
        rim = []
        for k in range(sides):
            theta = k*tau/sides
            rim.append(p + (u*cos(theta)+v*sin(theta))*radius*rand(.937, 1.025))
        if last:
            for j in range(sides):
                a, b, c, d = last[j-1], last[j], rim[j], rim[j-1]
                if j not in split:
                    face(tones[j], a, b, c, d)
                    continue
                loc = rand(.136, .782)
                gap = rand(.079, .229)
                before = a.lerp(b, cracks[j])
                after = d.lerp(c, loc)
                left = a.lerp(b, cracks[j]+.091)
                right = d.lerp(c, loc+gap)
                face(tones[j], a, before, after, d)
                face(pick(ember[1:]), before, left, right, after)
                face(tones[j], left, b, c, right)
                cracks[j] = loc
        last = rim
    if crust:
        plate = [point.lerp(path[-1], .175) + direction*.014 for point in rim]
        band(rim, plate, ember[2:])
        face(pick(charcoal[3:]), *plate)
    else:
        face('ff9a32', *rim)


def ash():
    buttress(charcoal, 1.41, 8, 1.37)
    fissure([(0, 0, -.15), (0, 0, .59), (.14, -.01, 1.35), (.362, -.08, 2.09),
             (.064, .08, 2.98), (-.357, .08, 3.64), (-.42, .261, 4.56),
             (-.13, .62, 5.36), (-.23, .57, 6.19), (.08, .668, 6.97)],
            [.86, .595, .448, .406, .338, .268, .226, .147, .09, .042],
            11, charcoal, {1, 4, 7, 9})
    # Give the surviving foliage the colors of new growth on volcanic soil.
    for i in range(9):
        d = radial(i*golden+.33)
        side = up.cross(d)
        z = 1.94+.465*i
        origin = V((.27 if i < 3 else -.31, .025 if i < 6 else .364, z))
        reach = 3.007-i*.204
        a = origin+d*reach*.39+up*.392
        b = origin+d*reach*.821+up*rand(.438, .892)+side*.224
        c = origin+d*reach*.873+up*1.428
        tip = origin+d*reach+up*rand(1.765, 2.231)
        fissure([origin, a, b, c, tip], [.218, .141, .105, .073, .022],
                7, charcoal, {2, 5})
        for j in (-1, 1):
            elbow = a if j < 0 else b
            q = elbow + side*(.571*j) + up*.568
            end = q + side*(.478*j) + d*.358 + up*.452
            twig([elbow, q, end], [.105, .064, .018], charcoal, 5)
            spur = q + side*(-.137*j) + d*.092 + up*.61
            twig([q, spur], [.065, .011], charcoal, 4)
            if i%3:
                sprays(end,(.861,.811,.589),ember,5,charcoal,5)
            for k in range(3):
                v=radial(k*golden)
                branchlet(spur,spur+v*.12+up*.29,.014,charcoal[1])
        sprays(tip,(.565,.48,.66),ember,5,charcoal,4)


def basalt():
    rock = ['292732','342f37','443940','504443','584944','6d6055','86725b']
    for i in range(9):
        d = radial(i*golden)
        p = d*(.526 if i else 0)-up*.134
        h = (rand(.671,1.39)-.04*i) if i else 1.506
        r = rand(.241,.359) if i else .451
        stack(p,(r,r*.88,h),[(0,1.18,1),(.33,1.089,2),(.427,.941,2),
              (.48,1,3),(.775,.959,2),(.914,.931,3),(1,.79,4)],
              rock,6,.247,-.114)
    for j in range(8):
        p = radial(j*golden)*rand(.644,.777)
        tuft(p,(.184,.164,.127),rock,rough=.174)


def goldoak():
    timber = ['492d2b', '65372d', '7d4834', '96532b', 'ab6834']
    honey = ['9d302b', 'ba3c20', 'd85b1c', 'e98a1e', 'f9a920',
             'fdc02b', 'ffda3a', 'ffdf67', 'fff397']
    buttress(timber, 1.51, 9, 1.43)
    trunk([(0, 0, -.138), (-.14, .06, .707), (.123, -.11, 1.481),
          (.112, .153, 2.376), (-.176, .16, 3.679), (.214, 0, 4.92),
          (.038, -.16, 6.827)], [.86, .68, .58, .462, .376, .265, .083],
         timber, 9)
    # The older, low boughs turn russet first. The top catches the last sun.
    for i in range(11):
        d = radial(i*golden)
        side = up.cross(d)
        base = up*(1.88+i*.325)
        distance = 2.67-.022*i*i
        p = base + d*distance + up*rand(1.594, 2.15)
        joint = base+d*distance*.631 + up*.797
        outer = p - d*.227 - up*.678 + side*.265
        twig([base, joint, outer, p], [.267, .192, .151, .062], timber, 6)
        twig([joint, joint+side*.669+up*.31, p+side*.997],
             [.142, .096, .031], timber, 5)
        tint = int(i/2.7)
        hues = honey[tint:tint+6]
        r = rand(1.381, 1.627)
        sprays(p,(r*1.137,r*1.056,r*1.16),hues,11,timber)


def rosette(p, normal, size):
    rot = up.rotation_difference(normal.normalized())
    # Petals wrap around a raised center, outer lips folding back.
    for count, reach, rise, colors in [
            (6, 1.0, .51, ['a8193b', 'd02042', 'f93246', 'ff5861']),
            (5, .64, .92, ['af1031', 'd62233', 'f83342', 'ff7e79']),
            (3, .29, 1.12, ['a91532', 'bc1c2e', 'e92c3c', 'ff525b'])]:
        for j in range(count):
            angle = j*tau/count+rise*.65
            d = rot @ radial(angle)
            side = rot @ radial(angle+pi*.5)
            axis = rot @ up
            edge = p + d*reach*size + axis*size*rise
            span = size*reach*4.152/count
            root = p + d*reach*.18*size
            middle = edge-axis*.186*size + d*.064*size
            left = edge - side*span - d*.234*size*reach
            right = edge + side*span - d*.234*size*reach
            lip = edge - d*.106*size + axis*.187*size
            face(colors[0], root, left, middle)
            face(colors[1], root, middle, right)
            face(colors[2], middle, left, lip)
            face(colors[3], middle, lip, right)


def rose():
    emerald = ['18483b', '1a5d40', '267542', '428b45', '60a248']
    for i in range(6):
        d = radial(i*golden)
        root = d*.126
        p = d*(.536 if i else .03) + up*(rand(.676, 1.042) if i else 1.252)
        twig([root, p], [.035, .019], emerald, 4)
        sprays(p*.576,(.534,.507,.431),emerald,4,density=3)
        for j in range(13):
            v = radial(j*golden)
            start = p*.677 + v*.277 + up*rand(-.216, .223)
            leaf(start, start+v*.282+up*rand(.106, .305), .123,
                 pick(emerald[1:4]), pick(emerald[2:]))
        rosette(p, d*.918+up, rand(.105, .143))


if __name__ == '__main__':
    for draw in (palm, fern, cherry, azalea, cypress, lavender, mangrove, driftwood,
                 snowpine, ice, cactus, agave, ash, basalt, goldoak, rose):
        model(draw.__name__, draw, saturation=.76)
    pack.save('biomes')
