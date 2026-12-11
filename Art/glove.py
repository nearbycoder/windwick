"""Windwick work glove, in the local coordinate system of the field kit.

    blender -b --factory-startup --python-exit-code 1 -P Art/glove.py

All dimensions in millimetres. Local +Y follows the tool towards its head.
"""
import os
import sys
from math import sin, cos, tau
from mathutils import Vector as V
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack
from equipment import Z, shell, hose, drum

# Waxed grain leather, suede reinforcement and cotton duck.
HIDE, TAN, PALM = '#C17A3F', '#D4924E', '#AC602D'
SEAM, SADDLE, THREAD = '#79422C', '#96512C', '#F3C47D'
CUFF, EDGE, ECRU = '#154357', '#092F41', '#FFE9AC'
CANVAS, FOLD, LIGHT = '#148785', '#09616A', '#21A29B'
COPPER, GOLD = '#A96633', '#EDAD54'


def soft(obj):
    for f in obj.data.polygons:
        f.use_smooth = True
    obj.data.update()
    return obj


def sweep(name, points, shade, up=Z, sides=14, smooth=True):
    """Parallel-transported elliptical sections follow each finger around the grip.

    The first radius runs across the palm, the second along the local up vector.
    Keeping that frame consistent also gives a stable path for the piping.
    """
    centers = [V(p[:3]) for p in points]
    curves = []
    for i, (center, data) in enumerate(zip(centers,points)):
        along = V()
        if i:
            along += (center-centers[i-1]).normalized()
        if i+1 < len(points):
            along += (centers[i+1]-center).normalized()
        along.normalize()
        across = up.cross(along).normalized()
        up = along.cross(across).normalized()
        curves.append([center+data[3]*across*cos(tau*k/sides)+data[4]*up*sin(tau*k/sides)
                       for k in range(sides)])
    obj = shell(curves,shade,label=name)
    if smooth:
        soft(obj)
    return curves


def stitches(path, width=1.03):
    for a,b in zip(path,path[1:]):
        a,b = V(a),V(b)
        n = max(1,round((a-b).length/6))
        for i in range(n):
            hose([a.lerp(b,(i+.13)/n),a.lerp(b,(i+.74)/n)],width,THREAD,5)


def blend_palm():
    """Weld the padding into the sculpt, keeping the finger seams separate."""
    bpy.ops.object.select_all(action='DESELECT')
    palm = bpy.data.objects['Palm']
    for name in ('Palm','Heel welt','Thenar pad','Thumb'):
        bpy.data.objects[name].select_set(True)
    bpy.context.view_layer.objects.active = palm
    bpy.ops.object.join()
    palm.data.remesh_voxel_size = .00235
    palm.data.use_remesh_preserve_volume = True
    bpy.ops.object.voxel_remesh()
    # Fine voxel sampling keeps the web of the thumb intact. Simplify the
    # broad pads only after smoothing the join away.
    smooth = palm.modifiers.new('Knead leather','SMOOTH')
    smooth.factor = .69
    smooth.iterations = 4
    simplify = palm.modifiers.new('Simplify broad pads','DECIMATE')
    simplify.ratio = min(1,1700/len(palm.data.polygons))
    for mod in list(palm.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)
    for f in palm.data.polygons:
        f.material_index = 0
    soft(palm)


def glove():
    # Hand heel follows the palm side of the grip before turning up the right flank.
    # The narrower end of the palm is tucked inside the cuff.
    sweep('Palm',[
        (49,-139,-176,29,30),(43,-129,-172,39,37),
        (36,-111,-166,47,43),(31,-98,-159,53,49),
        (29,-85,-155,54,52),(36,-67,-152,45,52),
        (47,-48,-152,37,51),(53,-31,-153,29,48),
        (57,-13,-154,22,46),(54,1,-155,16,42),
        (49,9,-157,10,36)],HIDE, sides=20)
    # Reinforcement under the thumb and the fleshy thumb base.
    sweep('Thenar pad',[
        (40,-124,-156,25,27),(28,-113,-146,32,30),
        (10,-102,-142,31,32),(-10,-91,-140,26,34),
        (-26,-78,-140,20,30),(-31,-71,-138,15,25)],HIDE)
    sweep('Heel welt',[
        (37,-114,-183,26,17),(18,-102,-180,26,21),
        (7,-93,-176,24,24),(-14,-83,-170,19,22),
        (-31,-76,-164,13,17),(-39,-66,-153,7,11)],HIDE)

    # The index crosses the raised coral lever. Each lower digit sits a little
    # farther back, against the incline of the rubber grip. Staggered lengths
    # and individually curled tips keep the grasp relaxed.
    for i,(size,z,y,reach) in enumerate(((1,-119,38,-45),(1.018,-143,31,-56),
                                         (.974,-166,26,-54),(.915,-187,23,-51))):
        r=13.7*size
        h=12.8*size
        palm_x=56-2*i
        path=[
            (palm_x,-27,z+1,r*1.29,h*1.12),
            (palm_x+4,-8,z+1,r*1.19,h*1.055),
            (palm_x+2,y-19,z,r*1.17,h*1.021),
            (palm_x-7,y-7,z+.4,r*1.19,h*.996),
            (palm_x-19,y-1,z+.6,r*1.01,h*.98),
            (17,y,z+.45,r*.94,h*.964),
            (6,y+.39,z,r,h),
            (-3,y+.56,z-.5,r*.967,h*.968),
            (-18,y,z-1,r*.92,h*.959),
            (reach+15,y-3,z-1,r*.968,h*.947),
            (reach+6,y-10,z-1.5,r*.95,h*.958),
            (reach,y-19,z-2,r*.94,h*.946),
            (reach-1,y-29,z-3,r*.852,h*.864),
            (reach,y-35,z-3,r*.672,h*.657),
            (reach+1,y-38,z-2,r*.279,h*.347)]
        colors=[HIDE,HIDE,HIDE,TAN,HIDE,HIDE,TAN,HIDE,HIDE,HIDE,TAN,TAN,TAN,HIDE]
        loops=sweep(('Index','Middle','Ring','Little')[i],path,colors,sides=12)
        # Each gusset edge follows the inside curve, clear of the padding.
        hose([q[5] for q in loops[2:-1]],.868,SADDLE,5)
        hose([q[8] for q in loops[4:-1]],.81,PALM,5)
    # A continuous thumb crosses diagonally from the heel of the hand onto the
    # left cheek of the grip. The tip ends below the compressor's rolled lip.
    loops=sweep('Thumb',[
        (24,-108,-142,31,28),(9,-101,-139,32,31),
        (-7,-98,-135,29,31),(-23,-88,-127,24,26),
        (-39,-77,-120,21,23),(-51,-66,-116,19,21),
        (-57,-54,-113,18,19),(-61,-46,-110,17,18),
        (-63,-35,-109,17,18),(-62,-24,-111,17,17),
        (-59,-14,-115,15,15),(-56,-8,-119,12,12),
        (-54,-5,-121,6,6)],
        [HIDE,HIDE,HIDE,HIDE,HIDE,HIDE,PALM,HIDE,TAN,TAN,TAN,HIDE],sides=20)
    hose([q[18] for q in loops[2:]],1.36,SEAM,6)
    stitches([q[19] for q in loops[2:-1]],.823)
    # Dark split leather on the knuckle and short lengths of exposed stitching.
    hose([q[7] for q in loops[3:]],1.21,SADDLE,6)
    stitches([q[6] for q in loops[4:-2]],.785)
    blend_palm()

    # The forearm recedes towards the viewer's right elbow. A slightly
    # asymmetric bellow at the join lets the sleeve bunch against the gauntlet.
    origin=V((44,-126,-169))
    direction=V((.471,-.857,-.252)).normalized()
    outer=V((-.93,-.344,.291))
    outer=(outer-direction*outer.dot(direction)).normalized()
    side=direction.cross(outer)
    def wrist(h):
        return origin+h*direction
    def tube(name,sections,colors,n=20,fold=0):
        loops=[]
        for z,r,s in sections:
            loop=[]
            for j in range(n):
                a=tau*j/n
                f=fold*(.53*sin(5*a+z*.015)+.47*cos(8*a-z*.013))
                loop.append(wrist(z)+(r+f)*outer*cos(a)+(s+f)*side*sin(a))
            loops.append(loop)
        return soft(shell(loops,colors,label=name))

    tube('Leather gauntlet',[(-19,41,39),(-4,45,44),(3,48,45),
                               (19,48,48),(32,46,48)], [PALM,HIDE,HIDE,SADDLE])
    tube('Binding',[(-3,45.8,44.7),(-.4,48.8,46),(3.9,48.9,46.2),
                    (5,48.6,46)],[SADDLE,TAN,PALM])
    tube('Cotton cuff',[(11,47,45),(14,50,49),(18,51,50),
                        (24,52,50),(28,52,51),(53,56,54),(58,57,55),
                        (64,57,55),(67,54,51)], [EDGE,CUFF,ECRU,CUFF,CUFF,ECRU,CUFF,EDGE])
    # Adjustable cuff tab with brass snap facing the player.
    tab_n=14
    for dist,radius,width,col in ((37,54.81,25,SEAM),(37,56,21,TAN)):
        top=[]
        for i in range(tab_n):
            a=-.542+1.563*i/(tab_n-1)
            d=outer*cos(a)+side*sin(a)
            p=wrist(dist)+radius*d
            w=width*(.276 if i in (0,tab_n-1) else (.44 if i in (1,tab_n-2) else .5))
            top.append([p-direction*w-2*d,p+direction*w-2*d,
                        p+direction*w+2*d,p-direction*w+2*d])
        soft(shell(top,col,label='Cuff strap'))
    n=(outer*cos(.206)-side*sin(.206))
    loc=wrist(37)+n*57.86
    drum(loc,n,8.15,4.4,COPPER,1.3,12)
    drum(loc+n*2.46,n,6.31,2.95,GOLD,1.1,14)
    drum(loc+n*4.18,n,2.51,1.17,SEAM,.34,8)
    tube('Sleeve',[(42,42,42),(57,53,50),(72,57,56),
                   (84,64,63),(92,64,62),(111,58,56),
                   (132,62,63),(157,69,69),(176,68,69),
                   (196,63,67),(222,69,71),(313,75,81),
                   (386,83,85),(483,86,86)],
         [FOLD,FOLD,CANVAS,LIGHT,CANVAS,FOLD,CANVAS,CANVAS,
          CANVAS,CANVAS,CANVAS,CANVAS,CANVAS],24,3.25)
    # Soft rolled edge and narrow cream piping on the teal jacket.
    tube('Rolled welt',[(66,52,52),(69,59,59),(74,61,61),
                         (81,61,61),(84,59,58)],[FOLD,CANVAS,LIGHT,FOLD],24,1.31)


if __name__=='__main__':
    pack.begin()
    glove()
    pack.capture('glove')
    pack.save('glove')
