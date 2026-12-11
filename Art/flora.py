"""The trees, tide stacks, wildflowers and fauna of Windwick.
Rebuild with blender -b --factory-startup --python-exit-code 1 -P Art/flora.py.
Coordinates are metres, with Z up. The little flying models look down +Y.
"""
import os
import sys
import random
from math import cos, sin, tau, radians
import bpy
import bmesh
from mathutils import Vector as V

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack

rng = random.Random()
rand, pick = rng.uniform, rng.choice
up = V((0, 0, 1))
golden = 2.3999632297


def radial(a):
    return V((cos(a), sin(a), 0))


def ico(level):
    mesh = bmesh.new()
    bmesh.ops.create_icosphere(mesh, subdivisions=level, radius=1)
    mesh.verts.index_update()
    data = ([v.co.copy() for v in mesh.verts],
            [[v.index for v in face.verts] for face in mesh.faces])
    mesh.free()
    return data


balls = {n: ico(n) for n in (1, 2)}
materials = {}


def face(color, *points):
    start = len(vertices)
    vertices.extend(points)
    polygons.append(tuple(range(start, start + len(points))))
    indices.append(palette.setdefault(color, len(palette)))


def model(name, draw):
    global polygons, vertices, palette, indices
    pack.begin()
    polygons, vertices, palette, indices = [], [], {}, []
    rng.seed('windwick-shore-' + name)
    draw()
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], polygons)
    for code in palette:
        if code not in materials:
            materials[code] = pack.mat('Coast ' + code, code)
        mesh.materials.append(materials[code])
    mesh.polygons.foreach_set("material_index", indices)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    pack.capture(name)


def color_at(colors, t):
    return colors[max(0, min(len(colors) - 1, int(t * len(colors))))]


def tuft(center, scale, colors, level=1, rough=.1, axis=up, floor=-1.5):
    """An irregular volume with a painted gradient in local Z."""
    center = V(center)
    rot = up.rotation_difference(V(axis).normalized())
    points, faces = balls[level]
    made = []
    for v in points:
        x, y, z = v * rand(1 - rough, 1 + rough)
        made.append(center + rot @ V((scale[0]*x, scale[1]*y, scale[2]*max(floor, z))))
    for f in faces:
        t = .5 + sum(points[j].z for j in f)/6 + rand(-.09, .09)
        face(color_at(colors, t), *(made[i] for i in f))


def band(bottom, top, colors):
    for i in range(len(top)):
        face(colors[i % len(colors)], bottom[i-1], bottom[i], top[i], top[i-1])


def twig(points, radii, colors, sides=5):
    """Bend a tapered branch, keeping painted strips of bark aligned."""
    path = list(map(V, points))
    tones = [pick(colors) for _ in range(sides)]
    u = V((1, .13, 0))
    for i, (center, radius) in enumerate(zip(path, radii)):
        tangent = (path[min(i+1, len(path)-1)] - path[max(i-1, 0)]).normalized()
        v = tangent.cross(u).normalized()
        u = v.cross(tangent)
        ring = [center + radius * (u*cos(j*tau/sides) + v*sin(j*tau/sides)) for j in range(sides)]
        if i:
            band(prev, ring, tones)
        prev = ring
    face(colors[-1], *ring)


def leaf(start, tip, width, color, light=None):
    """Two facets share a midrib. Vegetation uses the two-sided game material."""
    start, tip = V(start), V(tip)
    lateral = (tip-start).cross(up).normalized() * width
    mid = start.lerp(tip, .44) + up*width*.65
    face(color, start, mid + lateral, tip)
    face(light or color, start, tip, mid - lateral)


bark = ['593c39', '69443a', '80513b', '956043', 'a46843']
needles = ['175354', '176057', '1a725f', '298966', '43a46c', '6fba6b']
oak_leaf = ['206250', '287a51', '458f46', '65a743', '85bb44', 'accc51', 'cddb67']
stem = ['34704b', '408a4c', '75ab49']
grass = ['267550', '388d50', '5bad52', '82be4d', 'b1d951']


def roots(radius, count):
    for i in range(count):
        d = radial(golden*i)
        twig([d*.12 + up*radius*1.65, d*radius*.85 + up*.1, d*radius*rand(1.8, 2.55) - up*.07],
             [radius*.46, radius*.55, .045], bark, 5)


def pine():
    roots(.29, 6)
    twig([(0, 0, -.2), (0, 0, .48), (-.12, .07, 1.65), (-.05, .07, 2.75),
          (.22, -.02, 4.3), (.38, 0, 5.85), (.42, .05, 6.55)],
         [.38, .23, .194, .16, .115, .075, .023], bark[:4], 8)
    # Swept, overlapping fans with lowered outer corners and golden new growth.
    for k, (x, height, extent, count) in enumerate([
            (-.1, 1.88, 1.83, 8), (-.03, 2.73, 1.68, 8), (.14, 3.55, 1.48, 7),
            (.26, 4.33, 1.23, 6), (.32, 5.0, .96, 6), (.37, 5.6, .74, 5)]):
        for i in range(count):
            a = i*tau/count + golden*k + rand(-.12, .12)
            d, side = radial(a), radial(a+tau/4)
            length = extent*rand(.84, 1.14)
            base = V((x, .04, height + rand(-.21, .21)))
            if k < 2:
                twig([base + up*.22, base + d*length*.43 - up*.1, base + d*length*.84],
                     [.078, .046, .018], bark[:3], 4)
            # A fan has a high inner peak, swept lower edge and kicked-up tip.
            peak = base + d*length*.29 + up*(.47+.28*length)
            bottom = base + d*length*.54 - up*.15
            u = length*(.55 if count > 6 else .67)
            rim = [base + d*length*f + side*u*w + up*rise*length
                   for f, w, rise in [(-.08, 0, .15), (.30, -.87, .02), (.65, -.94, -.04),
                                      (.88, -.61, -.08), (.82, -.3, -.02), (1, 0, .025),
                                      (.83, .28, -.03), (.93, .57, -.05), (.68, .95, -.02),
                                      (.32, .89, .05)]]
            hi = min(5, 2 + k//2 + pick([0, 0, 1]))
            for j in range(len(rim)):
                face(needles[hi - (j % 3 == 1)], rim[j-1], rim[j], peak)
                face(needles[max(0, hi-2)], rim[j], rim[j-1], bottom)
            for j in (3, 5, 7):
                q = peak.lerp(rim[j], .6)
                leaf(q, rim[j] + d*.15 + up*.09, .077, needles[min(5, hi+1)], needles[hi])
    for i in range(3):
        p = V((.41, .045, 5.68 + i*.4))
        edge = [p + radial(j*tau/10)*(.58-.15*i)*rand(.68, 1) + up*rand(-.18, .12) for j in range(10)]
        for j in range(10):
            face(needles[pick([3, 4, 5])], edge[j-1], edge[j], p + up*(.95-.14*i))
        face(needles[2], *reversed(edge))


def oak():
    roots(.48, 8)
    twig([(0, 0, -.21), (0, 0, .34), (-.2, .01, 1.18), (-.17, .07, 1.69),
          (.22, .14, 2.45), (.57, .04, 3.00), (.66, .04, 3.65), (1.28, 0, 4.74)],
         [.59, .44, .334, .31, .27, .21, .15, .08], bark, 9)
    # Prevailing wind is from the left. The upper limbs reach further downwind.
    limbs = [
        ((-.12, .05, 1.69), (-.81, .16, 2.14), (-1.38, .04, 2.93), (-1.87, .15, 3.3), 1.16),
        ((-.72, .12, 2.08), (-.82, .44, 2.97), (-.57, .89, 3.91), (-.89, .92, 4.39), 1.25),
        ((.00, .01, 2.0), (.60, -.59, 2.50), (1.52, -.98, 2.85), (2.22, -.99, 3.63), 1.48),
        ((.19, .10, 2.36), (.86, .87, 2.61), (1.52, 1.51, 3.48), (2.28, 1.65, 3.96), 1.35),
        ((.42, .14, 2.74), (1.56, .02, 3.31), (2.48, .37, 3.56), (3.1, .42, 4.12), 1.09),
        ((.58, .04, 2.98), (.1, -.56, 3.26), (-.44, -1.03, 3.94), (-.48, -1.25, 4.23), 1.41),
        ((.59, .04, 3.36), (.7, 1.13, 3.82), (.55, 1.58, 4.23), (.62, 1.81, 4.53), 1.38),
        ((.62, .05, 3.61), (1.12, -.39, 4.01), (1.27, -.51, 4.49), (1.17, -.59, 4.91), 1.57),
        ((.76, 0, 3.86), (1.54, .28, 4.05), (1.91, .66, 4.50), (2.19, .65, 4.79), 1.37),
        ((.84, 0, 3.86), (.61, .14, 4.31), (.18, .24, 4.64), (.41, .14, 5.11), 1.45)
    ]
    for a, b, c, tip, size in limbs:
        twig([a, b, c, tip], [.173, .115, .079, .037], bark, 6)
        crown = V(tip)
        for j in range(2):
            d = radial(rand(0, tau))
            twig([c, V(c)+d*.52+up*.03, crown+d*.95], [.065, .045, .019], bark[:4], 4)
        colors = oak_leaf[:5] if crown.z < 4 else oak_leaf[1:]
        tuft(crown, (size, size*.81, size*.68), colors, 2, .105)
        for j in range(6):
            d = radial(j*tau/6 + rand(-.31, .31))
            center = crown + d*.76*size + up*rand(-.22, .37)
            tuft(center, (size*.58, size*.47, size*.38), colors, rough=.17)
            for _ in range(3):
                origin = center + (d*.38 + up*rand(.0, .24))*size
                leaf(origin, origin + d*rand(.22, .46) + up*rand(.04, .26), .10,
                     pick(colors[-3:]), colors[-2])


def bush():
    for i in range(7):
        center = radial(i*golden)*(.0 if not i else .52) + up*(.81 if not i else rand(.37, .63))
        s = rand(.51, .65)
        tuft(center, (s, s*.85, s*.86), oak_leaf[:5], 2 if not i else 1, .12)
        for j in range(13):
            d = radial(j*golden)
            start = center + d*rand(.20, .42) + up*rand(-.22, .32)
            leaf(start, start + d*rand(.17, .41) + up*rand(.13, .35), rand(.095, .164),
                 pick(oak_leaf[2:5]), pick(oak_leaf[3:6]))
        if i % 2:
            for j in range(4):
                v = center + radial(i*golden+j*.16)*.45 + up*rand(.16, .31)
                tuft(v, (.062, .062, .067), ['b43836', 'ed5839', 'ff9035'], rough=.03)


shale = ['655d61', '776e6c', '887971', '9d9080', 'b4a48d', 'c9b698', 'dfcca8']
slate = ['475867', '536271', '64737a', '798489', '939996', 'b6b6aa', 'd5d1b9']
lichen = ['5f874a', '80a549', 'a9bf52']


def stack(base, scale, layers, colors, sides=7, lean=0, slope=.0):
    """Exposed beds share seams but split vertically along different faults."""
    origin = V(base)
    rx, ry, height = scale
    angle = rand(0, tau)
    sides_xy = [radial(angle + (i+rand(-.17, .17))*tau/sides)*rand(.86, 1.08) for i in range(sides)]
    aspect = [pick([0, 0, 0, 1, -1]) for _ in range(sides)]
    for i, (h, reach, tint) in enumerate(layers):
        contour = []
        for x, y, _ in sides_xy:
            s = reach*rand(.964, 1.036)
            contour.append(origin + V((rx*(x*s + lean*h), ry*y*s,
                                       height*(h + x*slope + abs(slope)*rand(-.29, .29)))))
        if i:
            tones = [colors[min(len(colors)-1, max(tint + v, 0))] for v in aspect]
            band(prev, contour, tones)
        prev = contour
    face(colors[min(tint+1, len(colors)-1)], *contour)
    return contour


def stone():
    stack((0, 0, -.073), (.64, .506, .65),
          [(0, .96, 0), (.26, 1.08, 2), (.55, .96, 3), (.60, .965, 5),
           (.82, .84, 4), (1, .51, 5)], shale, 8, .165, -.096)
    for j in range(3):
        a = -.8 + j*2.72
        p = radial(a)*rand(.38, .54)
        stack(p - up*.05, (.214, .163, rand(.12, .29)),
              [(0, 1, 1), (.68, .97, 3), (1, .63, 4)], shale, 5, .19, -.09)
    for j in range(7):
        p = V((rand(-.12, .28), rand(-.16, .11), .571))
        p.z += (.106 - p.x)*.115
        s = rand(.045, .091)
        tuft(p, (s, s*.815, .0165), lichen, rough=.25)


def sod(rim, top, colors):
    edge = [V((p.x, p.y, top)) for p in rim]
    center = sum(edge, V())/len(edge)
    inside = [v.lerp(center, .055) + up*.16 for v in edge]
    band(rim, edge, colors[:2])
    band(edge, inside, colors[1:])
    face(colors[-1], *inside)


def cliff():
    # Broad flat summit and eroded columns, with a recessed band at water level.
    rim = stack((0, 0, -.45), (7.04, 6.68, 8.07),
                [(0, 1, 0), (.22, .92, 1), (.76, .995, 3), (.88, .976, 4), (1, 1.03, 5)],
                shale, 15, -.048)
    sod(rim, 7.84, ['4a7440', '6e953e', '96ba4c'])
    for i in range(17):
        d = radial(tau*i/17)
        p = V((d.x*6.42, d.y*5.98, -.38))
        h = rand(4.45, 7.85)
        stack(p, (rand(1.03, 1.8), rand(1.09, 1.71), h),
              [(0, 1.16, 0), (.24, .92, 1), (.61, 1, 2), (.65, .97, 4),
               (.92, .92, 3), (1, .79, 4)],
              slate if i % 4 == 0 else shale, 6, .17, -.035)
        if i%3:
            stack(p+d*1.42, (1.15, 1, rand(1, 3.62)),
                  [(0, 1, 0), (.77, .92, 1), (1, .53, 3)], slate, 5, -.23, .07)
        if i%2 == 0:
            tuft(p + up*(h-.08), (1.05, 1, .42), lichen)
    for i, a in enumerate(rim):
        b = rim[i-1]
        for j in range(3):
            p = a.lerp(b, .35*j)
            outward = p.xy.to_3d().normalized()
            leaf(p-outward*.14+up*.215, p + outward*.34 - up*rand(.1, .94), .33,
                 pick(lichen[:2]), lichen[0])


def miniature(p, size):
    twig([p-up*.14, p+up*size*.56], [size*.061, .03], bark, 3)
    for i in range(2):
        base = p + up*(size*(.22+i*.27))
        edge = [base + radial(j*tau/6)*size*(.285-i*.092) + up*rand(-.23, .12) for j in range(6)]
        for j in range(6):
            face(needles[pick([1, 2, 3])+i], edge[j-1], edge[j], base + up*size*(.65-i*.14))


def islet():
    for x, y, h, width, count in [(-9, -.2, 6.46, 6.09, 6), (-2, 2, 11.46, 7.86, 9),
                                  (5.75, .25, 7.75, 6.5, 5), (14, -.14, 5.4, 2.45, 1)]:
        p = V((x, y, -.5))
        rim = stack(p, (width, width*.89, h),
                    [(0, 1.18, 0), (.38, 1, 1), (.87, .93, 2), (1, .86, 4)],
                    slate, 8, .08, .086)
        sod(rim, h+.6, ['50845a', '6ea651', '91b34f'])
        for i in range(count):
            s = rand(1.62, 3.9)
            miniature(V((x, y, h+.72)) + radial(i*golden)*rand(.25, .65)*width, s)
        for i in range(6):
            d = radial(i*tau/6)
            stack(p+d*width*.95, (width*.34, width*.31, h*rand(.37, .96)),
                  [(0, 1.13, 0), (.8, .87, 2), (1, .7, 3)], slate, 5, .15, .08)
    for x, y, h in [(-15.8, -1, 4.2), (-13, -6, 3.2), (9, -6, 3.4), (16.1, 1, 2.4)]:
        stack((x, y, -.3), (1.9, 1.7, h), [(0, 1, 0), (.89, .61, 2), (1, .36, 4)],
              slate, 5, -.3, -.05)


def cloud():
    # High lit lobes rise from a cool flattened base at the condensation level.
    colors = ['bed9e9', 'd9eafa', 'eef7fc', 'fffdf5', 'fffef5']
    for x, y, z, rx, ry, rz in [
            (0, 0, -.14, 6.9, 2.65, 1.06), (-4.54, .01, .24, 2.74, 2.0, 1.64),
            (-2.09, .76, 1.08, 2.59, 2.48, 2.09), (.32, .07, 1.39, 3.05, 2.27, 2.92),
            (3.08, .2, .63, 2.56, 1.85, 1.92), (5.63, .25, -.08, 2.23, 1.56, 1.06),
            (1.75, -1.36, .54, 1.95, 1.53, 1.61), (-1.67, -1.43, .47, 2.15, 1.41, 1.65)]:
        tuft((x, y, z), (rx, ry, rz), colors, 2, .038, floor=(-.83-z)/rz)
    for j in range(10):
        x = rand(-6.3, 6.5)
        tuft((x, rand(-1.85, 1.85), -.18), (rand(1.02, 2.1), 1.25, .81), colors, rough=.09)


def wing_face(color, a, b, c, *rest):
    """Keep both halves of mirrored wings lit from above."""
    if (V(b)-V(a)).cross(V(c)-V(a)).z < 0:
        face(color, *reversed((a, b, c, *rest)))
    else:
        face(color, a, b, c, *rest)


def gull():
    plumage = ['c7dce7', 'f1f2ed', 'fffdef']
    tuft((0, 0, 0), (.103, .107, .309), plumage, axis=(0, 1, .06), rough=.025)
    tuft((0, .238, .062), (.088, .117, .09), plumage, rough=.012)
    twig([(0, .316, .046), (0, .405, .042), (0, .447, .02)], [.044, .023, .005],
         ['f89e31', 'ffb637'], 4)
    for sign in (-1, 1):
        tuft((.075*sign, .269, .076), (.012, .014, .014), ['2f3944'])
        wing_face('ecf5f5', (0, -.415, .044), (.138*sign, -.42, .024), (.06*sign, -.167, 0),
                  (0, -.167, 0))
        # Convex leading edge, forked trailing edge, and dark flight feathers.
        stations = [(.055, .13, -.147, .041), (.307, .163, -.089, .18),
                    (.53, .15, -.102, .13), (.71, .047, -.138, .05), (.94, -.19, -.20, -.04)]
        for j, (x, lead, trailing, z) in enumerate(stations):
            a = V((x*sign, lead, z))
            b = V((x*sign, trailing, z-.038))
            mid = a.lerp(b, .32) + up*.026
            if j:
                wing_face('e9f4f7' if j < 4 else '455163', last_a, last_mid, mid, a)
                wing_face('b4c9db' if j < 4 else '354555', last_mid, last_b, b, mid)
                for k in range(4):
                    f = last_b.lerp(b, k*.25)
                    g = last_b.lerp(b, (k+1)*.25)
                    length = .056 if j < 4 else .042-.009*k
                    sweep = V((.039*sign, -length, -.008))
                    wing_face('f2f4ed' if j < 3 else '2b394a', f, g, g + sweep,
                              f.lerp(g, .19) + sweep)
            last_a, last_b, last_mid = a, b, mid


def butterfly():
    dark = '393345'
    twig([(0, -.062, -.005), (0, -.009, 0), (0, .043, .003)], [.004, .011, .008], [dark], 4)
    for sign in (-1, 1):
        def wing(x, y):
            return V((x*sign, y, x*.52 + y*.15))
        for rim, tint in [
                ([(0, .021), (.047, .068), (.115, .088), (.128, .072), (.115, .024),
                  (.067, -.018), (.014, -.022)], 'ffdd43'),
                ([(.002, .004), (.068, -.004), (.094, -.047), (.078, -.063), (.073, -.087),
                  (.056, -.066), (.034, -.072), (.012, -.046)], 'ffb525')]:
            line = [wing(x, y) for x, y in rim]
            center = sum(line, V()) / len(line)
            for j in range(len(line)):
                a, b = line[j-1], line[j]
                p, q = a.lerp(center, .15), b.lerp(center, .15)
                if j in (2, 3, 4):
                    # A pale scale inset into the dark rim, with no decal overdraw.
                    outer = a.lerp(b, .5)
                    inner = p.lerp(q, .5)
                    m, n = a.lerp(p, .5), b.lerp(q, .5)
                    e, f = m.lerp(n, .32), m.lerp(n, .68)
                    wing_face('fff5ad', outer, f, inner, e)
                    wing_face(dark, a, outer, e, m)
                    wing_face(dark, m, e, inner, p)
                    wing_face(dark, outer, b, n, f)
                    wing_face(dark, f, n, q, inner)
                else:
                    wing_face(dark, a, b, q, p)
                wing_face(tint if j % 3 else 'ffe573', center, p, q)
        face(dark, (0, .038, .01), (.004*sign, .038, .01), (.032*sign, .078, .026))


def blossom(p, radius, facing, petals, colors, heart):
    rot = up.rotation_difference(V(facing).normalized())
    ring = []
    for i in range(petals):
        a = tau*i/petals
        d, side = rot @ radial(a), rot @ radial(a+tau/4)
        width = radius*2.02/petals
        center = p + d*radius*.23
        ring.append(center)
        tip = p + d*radius*rand(.92, 1.11) + rot @ up*radius*rand(.24, .46)
        left = center + side*width*.62
        edge = center.lerp(tip, .82)
        face(pick(colors), left, center-side*width*.62, edge-side*width, tip, edge+side*width)
    for j in range(petals):
        face(heart[j % len(heart)], p + rot @ up*radius*.27, ring[j-1], ring[j])


def daisy(base, height, size, count=10, colors=('fffbdc', 'fffef5'), heart=('ffb524', 'ffd43a')):
    d = radial(rand(0, tau))
    bend = base + up*height*.54 - d*height*.11
    head = base + up*height + d*height*.19
    twig([base, bend, head], [size*.086, size*.065, size*.053], stem, 3)
    for j in range(4):
        p = base.lerp(bend, .22+j*.26)
        leaf(p, p + radial(j*golden)*height*.233 + up*height*.16, height*.063, grass[1], grass[3])
    blossom(head, size, up + d*rand(.25, .93), count, colors, heart)


def bouquet():
    for i in range(78):
        d = radial(i*golden)
        p = d*rand(.008, .328) - up*.013
        tip = p + up*rand(.18, .47) + d*rand(.073, .186)
        hue = pick([0, 0, 1, 2])
        leaf(p, tip, rand(.028, .064), grass[hue], grass[hue+1])
    for i in range(3):
        daisy(radial(i*golden)*.234, rand(.42, .58), rand(.074, .103), 9)
    for i in range(3):
        daisy(radial(i*golden+1.31)*.26, rand(.37, .66), .106, 5,
              ('fe6b4c', 'ff4c34', 'ef3746'), ('492d45', '67323b'))
    for i in range(3):
        d = radial(i*golden+2.04)
        p = d*.128
        q = p + up*rand(.54, .76) + d*.138
        twig([p, q], [.008, .004], stem, 3)
        for j in range(13):
            bud = q - up*(.017*j)
            tip = bud + radial(j*golden)*(.035+j*.004) + up*.047
            leaf(bud, tip, .033, pick(['716acf', '9b7aed', 'ab8cec']), 'b69bff')


if __name__ == '__main__':
    for draw in (pine, oak, bush, stone, cliff, islet, cloud, gull, bouquet, butterfly):
        model(draw.__name__, draw)
    model('sprig', lambda: daisy(V(), .65, .112))
    pack.save('flora')
