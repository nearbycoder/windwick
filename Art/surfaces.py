"""Bake periodic material fields for Unity's terrain, clouds and sea in Blender."""
from pathlib import Path
import bpy
import numpy as np

# Four linear channels in one mip chain. Each octave tiles independently so
# the same field can scroll continuously off the horizon at two wind speeds.
size = 512
rand = np.random.default_rng(1751)
y, x = np.mgrid[:size, :size] / size

def layer(u, v):
    phi = rand.uniform(-np.pi, np.pi, (v, u))
    dx, dy = np.cos(phi), np.sin(phi)
    cx, cy = np.floor(x*u).astype(int), np.floor(y*v).astype(int)
    fx, fy = x*u-cx, y*v-cy
    def dot(i, j):
        index = (cy+j) % v, (cx+i) % u
        return (fx-i)*dx[index]+(fy-j)*dy[index]
    def mix(a, b, t):
        return a+(b-a)*t*t*t*(t*(6*t-15)+10)
    return mix(mix(dot(0,0),dot(1,0),fx),mix(dot(0,1),dot(1,1),fx),fy)

def field(u, v, count, decay, spread):
    total = sum(layer(u<<k, v<<k)*decay**k for k in range(count))
    return np.clip(.5+spread*total/np.std(total),0,1)

channels = np.stack([field(6,6,6,.58,.188), field(22,22,4,.67,.17),
                     field(10,35,4,.55,.175),field(82,82,3,.75,.16)], axis=-1)
out = Path(__file__).resolve().parents[1]/'Game/Assets/Resources/Light/SurfaceFields.bytes'
out.write_bytes((channels*255+.5).astype('uint8').tobytes())
print(bpy.app.version_string, out.name, out.stat().st_size)
