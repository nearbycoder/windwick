"""Windwick field equipment and quay furniture. Blender metres, +Y forward."""
import os, sys
from math import pi, tau, sin, cos
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import pack
from island import (at, make_mesh, poly, box, rect, loft, lathe, cyl, ring, link, panel,
                    chalk, cream, iron, deep, gold, red, brass, teal, wood, walnut)
from launch import tube

tire='202B32'
zinc='9AA9AA'
blue='116471'
hazard='F3A829'
green='7CAF68'
pine='BD8A5A'
coral='EB5325'
straw='DBC186'

def skirt():
    # Two hinge pins and an angled rubber comb return loose clippings to the deck.
    box((.018,0,.02),(.104,.202,.163),blue,.017)
    for y in (-.067,.067):
        cyl((.032,y,.022),.019,.196,zinc,10,.004)
        cyl((.032,y,.124),.023,.014,brass,6)
    with at((.041,0,0),(0,0,.39)):
        box((.286,0,-.027),(.592,.154,.114),teal,.034)
        box((.287,0,.033),(.586,.151,.023),deep,.011)
        box((.322,0,.046),(.399,.142,.005),hazard)
        for j in range(5):
            with at((.16+j*.08,0,.051),(0,0,-.38)):
                box((0,0,0),(.039,.139,.009),tire)
        for j in range(17):
            box((.02+j*.034,.04,-.103),(.031,.057,.092),tire,.005)
        tube([(0,-.032,.079),(.107,-.055,.096),(.472,-.055,.094),(.543,0,.049)],.013,zinc)
        cyl((.569,0,.003),.052,.097,coral,12,.012)

def baler():
    # Small towable roller press. Folding pickup ramp, enclosed chain case and jack.
    box((0,.016,.254),(.824,.852,.181),iron,.032)
    for s in (-1,1):
        with at((s*.417,.124,.224),(0,pi/2,0)):
            cyl((0,0,0),.222,.139,tire,20,.029)
            for j in range(18):
                with at(rot=(0,0,tau*j/18)):
                    box((.216,0,0),(.021,.045,.127),'364449',.005)
            cyl((0,0,.063*s),.122,.037,zinc,16,.008)
            cyl((0,0,.092*s),.06,.047,blue,12,.009)
            for j in range(6):
                cyl((.087*sin(tau*j/6),.087*cos(tau*j/6),.093*s),.012,.023,deep,6)
        box((s*.377,-.102,.576),(.08,.586,.502),teal,.031)
        box((s*.423,-.106,.698),(.021,.483,.053),chalk)
        for z in (.407,.624):
            with at((s*.43,-.262,z),(0,pi/2,0)):
                cyl((0,0,0),.069,.045,zinc,12,.008)
                cyl((0,0,s*.031),.034,.03,deep,6)
        for y in (-.227,.298):
            cyl((s*.317,y,.959),.012,.318,zinc,8)
        tube([(s*.32,-.31,.38),(s*.32,-.551,.23),(s*.32,-.552,.097)],.025,iron)
        box((s*.32,-.55,.066),(.14,.146,.054),tire,.014)
    box((0,.218,.686),(.779,.442,.716),blue,.066)
    box((0,.231,1.029),(.778,.444,.098),teal,.034)
    for i in range(8):
        box((.071*(i-3.5),.228,1.082),(.036,.256,.013),deep,.005)
    box((0,-.093,.801),(.842,.554,.113),teal,.021)
    box((0,-.373,.773),(.836,.063,.068),hazard,.018)
    box((0,-.087,1.132),(.69,.53,.043),iron,.018)
    box((0,-.07,1.17),(.61,.47,.034),'234251',.01)
    for i in range(5):
        box(((i-2)*.11,-.074,1.192),(.095,.42,.007),'47667A')
    panel((0,-.385,.81),.054,.032,cream)
    panel((0,-.403,.81),.038,.02,'79DA8D')
    for i in range(8):
        with at(((i-3.5)*.1,-.388,.766),(0,.39,0)):
            box((0,0,0),(.036,.039,.064),tire)
    with at((0,-.564,.265),(.35,0,0)):
        box((0,0,0),(.7,.483,.052),zinc,.014)
        for j in range(11):
            box(((j-5)*.059,0,.034),(.012,.436,.024),deep,.005)
        for s in (-1,1):
            box((s*.345,0,.07),(.046,.464,.143),teal,.011)
    tube([(-.32,.342,.895),(-.32,.571,1.032),(.32,.571,1.032),(.32,.342,.895)],.023,deep)
    cyl((.315,.312,1.282),.017,.476,zinc,8)
    cyl((.315,.312,1.518),.068,.131,coral,12,.018)
    cyl((.315,.312,1.598),.07,.029,deep)

def drum():
    with at(rot=(0,pi/2,0)):
        cyl((0,0,0),.09,.692,'4B5D62',16)
        for i in range(12):
            with at(rot=(0,0,i*tau/12)):
                box((.091,0,0),(.019,.028,.675),zinc if i%3 else hazard,.006)

def orders():
    for s in (-1,1):
        box((s*.878,0,1.07),(.115,.16,2.14),walnut,.011)
        box((s*.878,0,.161),(.201,.235,.32),iron,.017)
        for z in (.226,.743,1.88):
            panel((s*.878,-.094,z),.028,.035,brass,8)
        link((s*.86,.044,1.58),(s*.86,-.39,2.053),.065,wood,.065)
    box((0,0,1.312),(1.69,.104,1.26),pine,.011)
    box((0,-.063,1.31),(1.646,.044,1.19),'264C52',.018)
    for i in range(14):
        with at(((i-6.5)*.158,0,2.151),(.142,0,0)):
            box((0,0,0),(.16,.89,.061),blue,.011)
            box((0,-.009,.047),(.018,.892,.036),teal,.005)
    for y in (-.412,.42): box((0,y,2.115+y*.14),(2.26,.071,.123),iron,.013)
    box((0,-.16,.683),(1.997,.347,.079),wood,.011)
    for j in range(3):
        with at(((j-1)*.524,-.104,1.326),(0,(j-1)*.052,0)):
            box((0,0,0),(.453,.018,.811),cream if j==1 else chalk,.004)
            box((0,-.013,.273),(.377,.012,.127),[teal,coral,blue][j])
            for i in range(6):
                w=.326-.039*((i*5+j)%3)
                box((-.17+w*.5,-.017,.132-i*.053),(w,.011,.012),iron)
            panel((.105,-.022,-.272),.071,.012,coral,12)
            panel((0,-.031,.375),.021,.036,red,10)
    for s in (-1,1):
        cyl((s*.711,-.187,1.917),.064,.126,iron)
        cyl((s*.711,-.187,1.834),.041,.073,'FFEFAE')

def load():
    # Six removable produce boxes on a slatted pallet beside the public board.
    for x in (-.378,0,.378): box((x,0,.056),(.087,.892,.112),walnut)
    for i in range(5): box((0,(i-2)*.163,.129),(1,.15,.054),pine)
    for k in range(3):
        for s in (-1,1):
            with at((s*.229,0,.164+.277*k)):
                box((0,0,.014),(.449,.719,.029),wood)
                for j in range(3):
                    for a in (-1,1):
                        box((a*.217,0,.06+j*.086),(.02,.719,.075),pine)
                        box((0,a*.35,.06+j*.086),(.436,.027,.075),wood)
                for a in (-1,1):
                    box((a*.175,-.366,.141),(.037,.019,.261),iron)
                box((0,-.373,.141),(.167,.019,.096),chalk)
                box((0,-.387,.145),(.127,.01,.045),teal)
                if k==2:
                    for i in range(5):
                        cyl((.065*sin(i*2),.115*(i-2),.212),.097,.123,green if i%2 else straw,8,.026)

def screw(n):
    panel((0,0,0),.081,.148,brass,16,.014)
    for j in range(n):
        with at(rot=(0,j*tau/n,0)):
            with at((.017,0,.155),(0,0,.526)):
                loft([rect(.037,.012,-.122),rect(.079,.014,.021,.011),rect(.056,.009,.097,.016)],'EFC07C' if n==4 else zinc)
    panel((0,-.075,0),.046,.044,deep,10)

def yardarm():
    # Port and starboard shrouds sit clear of the radar light.
    for s in (-1,1):
        link((s*.715,-.755,2.103),(s*1.006,-.868,2.89),.023,zinc)
        link((s*.846,-.229,2.131),(s*1.006,-.868,2.89),.016,iron)
        cyl((s*1.006,-.868,2.921),.034,.073,brass,10)
    link((-1.024,-.868,2.89),(1.024,-.868,2.89),.022,iron)

def signal(i):
    c=[coral,teal,'D75386','244397','9F4233','40BFC5',hazard,'7C397D','BC8618'][i]
    for j in range(5):
        row=-.064*j
        h=.099-j*.0135
        v=-j*.029+.016*sin(j*1.76)
        a=[(-h,v,row),(h,v,row),(h-.012,-(j+1)*.029+.016*sin((j+1)*1.76),row-.065),(-h+.012,-(j+1)*.029+.016*sin((j+1)*1.76),row-.065)]
        poly(a,[(0,1,2,3)],chalk if j==1+i%3 or i%2==0 and j==3 else c)
    for s in (-1,1):
        with at((.068*s,0,0),(0,pi/2,0)):
            ring((0,0,0),.027,.006,brass,8,4)

for i in range(9):
    name='signal'+str(i)
    pack.begin()
    make_mesh(name,lambda:signal(i))
    pack.capture(name)

for name,fn in [('yardarm',yardarm),('pickupSkirt',skirt),('fieldBaler',baler),('fieldDrum',drum),
                ('jobBoard',orders),('consignment',load),('prop3',lambda:screw(3)),('prop4',lambda:screw(4))]:
    pack.begin()
    make_mesh(name,fn)
    pack.capture(name)
pack.save('fieldwork')
