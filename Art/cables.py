"""Export one metre of a sagging insulated line. Unity spans it between timber poles."""
import os
import sys
from math import cos,sin,tau
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from island import loft
import pack
import island

def line():
    rings=[]
    for j in range(21):
        t=j/20
        drop=4*t*(t-1)
        rings.append([(.017*cos(a*tau/6),t,drop+.017*sin(a*tau/6)) for a in range(6)])
    loft(rings,"292D30")

pack.begin()
island.make_mesh("powerLine",line)
pack.capture("powerLine")
pack.save("cables")
