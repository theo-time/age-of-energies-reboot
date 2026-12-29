"""Puts sprites on a small map exactly as the game does: ground, fringes, then everything standing, back to front."""
import sys, os, glob, random, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageFont
import ground as G, finish as F
from functools import lru_cache
RAW = os.environ.get('ART_RAW', '/tmp/art/r')
BELOW = {'tree': 26, 'bush': 18, 'house': 44, 'hall': 90, 'granary': 64, 'barracks': 64, 'field_site': 64, 'field_scarecrow': 16, 'windmill': 44, 'villager': 14, 'block_house': 44, 'block_granary': 60, 'block_barracks': 60, 'block_hall': 80}
@lru_cache(None)
def spr(n, style='pixel'):
    if n.startswith('land_'): im = Image.fromarray(G.field(n[5:]), 'RGBA'); return im, 32, G.TALL + 16
    im = F.pixel(f'{RAW}/{n}.png') if style == 'pixel' else F.smooth(f'{RAW}/{n}.png')
    b = next(BELOW[k] for k in sorted(BELOW, key=len, reverse=True) if n.startswith(k)); return im, im.width // 2, im.height - b * (1 if style == 'pixel' else 2)
def draw(gx0, gy0, w, h, terrain, items, style='pixel'):
    """gx0, gy0: grid point at the image centre. terrain(x, y) -> name. items: (name, x, y), footprint centres."""
    k = 1 if style == 'pixel' else 2; im = Image.new('RGBA', (w * k, h * k), (40, 44, 60, 255))
    P = lambda x, y: ((x - gx0 - y + gy0) * 32 * k + w * k // 2, h * k // 2 - (x - gx0 + y - gy0) * 16 * k)
    R = 40; cells = [(int(gx0) + i, int(gy0) + j) for i in range(-R, R) for j in range(-R, R)]
    for x, y in cells:
        px, py = P(x, y)
        if not (-64 * k < px < w * k + 64 * k and -40 * k < py < h * k + 40 * k): continue
        t = terrain(x, y)
        if t is None: continue
        lay = [G.tile(t, (x * 7 + y * 13 + x * y) % 4)]
        for o in G.ORDER[G.ORDER.index(t) + 1:]:
            s = [d for d in G.SIDES if terrain(x + d[0], y + d[1]) == o]
            c = [(a, b) for a in (-1, 1) for b in (-1, 1) if terrain(x + a, y + b) == o and (a, 0) not in s and (0, b) not in s]
            if s or c: lay.append(G.fringe(o, s, c, (x + y) % 4))
        for a in lay:
            t_ = Image.fromarray(a, 'RGBA')
            if k > 1: t_ = t_.resize((64 * k, 32 * k), 0)
            im.alpha_composite(t_, (0, 0)) if False else im.paste(t_, (int(px - 32 * k), int(py - 16 * k)), t_)
    for n, x, y in sorted(items, key=lambda i: (not i[0].startswith('land_'), -(i[1] + i[2]))):
        s, ax, ay = spr(n, style); px, py = P(x, y)
        t = Image.new('RGBA', im.size); t.paste(s, (int(round(px - ax)), int(round(py - ay)))); im = Image.alpha_composite(im, t)
    return im
