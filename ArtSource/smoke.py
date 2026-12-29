"""Chimney smoke: FRAMES pictures that loop. Four puffs rise, grow and fade, each a quarter of the way behind the other."""
import numpy as np
from PIL import Image
W, H, FRAMES, PUFFS = 44, 64, 12, 4                                              # the chimney is in the middle of the bottom edge
SHADE = ((92, 98, 112), (134, 140, 152), (182, 187, 196))
def frame(i):
    a = np.zeros((H, W, 4)); yy, xx = np.mgrid[0:H, 0:W]
    for p in range(PUFFS):
        t = (i / FRAMES + p) / PUFFS; r = 2.6 + 5 * t; x = W / 2 - .5 + 1.4 * np.sin(t * 7) + 9 * t * t; y = H - 3 - t * (H - 14)
        for dx, dy, k in ((0, 0, 1), (-.7, .35, .7), (.75, .25, .65), (.1, -.6, .7)):    # a few balls make a puff
            d = np.hypot(xx - x - dx * r, (yy - y - dy * r) * 1.1); m = d < r * k
            light = np.where((yy - y) + .6 * (xx - x) < -.35 * r, 2, np.where((yy - y) + .6 * (xx - x) > .75 * r, 0, 1))
            a[m, :3] = np.array(SHADE)[light[m]]; a[m, 3] = np.maximum(a[m, 3], (.85, .8, .7, .55, .38, .2)[min(5, int(t * 6))])
    a[..., 3] *= 255; return Image.fromarray(a.round().astype('uint8'), 'RGBA')
