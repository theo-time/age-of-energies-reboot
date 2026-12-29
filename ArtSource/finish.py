"""Turns raw 4x renders into game sprites. style 'pixel': 64 px per tile, shared palette, dark edge. style 'smooth': 128 px per tile, soft edges."""
import numpy as np, os, json
from PIL import Image, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); PAL = HERE + '/palette.json'
SHADOW = (24, 28, 52)
def split(path):
    a = np.asarray(Image.open(path).convert('RGBA')).astype(float) / 255
    rgb, al = a[..., :3], a[..., 3]
    sh = (rgb.max(-1) < .035) & (al < .97) & (al > 0)
    return rgb, np.where(sh, 0, al), np.where(sh, al, 0)
def box(x, k):
    h, w = x.shape[:2]; return x.reshape(h // k, k, w // k, k, *x.shape[2:]).mean((1, 3))
def grade(c, sat=.98, con=1.06):
    g = c.mean(-1, keepdims=True); c = g + (c - g) * sat; return np.clip((c - .5) * con + .52, 0, 1)
def reduce(path, k):
    rgb, ob, sh = split(path); o = box(ob, k); c = box(rgb * ob[..., None], k) / np.maximum(o, 1e-6)[..., None]
    return grade(c), o, box(sh, k)
def build_palette(paths, n=96):
    """Give one or two frames per kind of thing, or the colours of what has most frames win."""
    px = []
    for p in paths:
        c, o, _ = reduce(p, 4); q = c[o > .5]; rng = np.random.default_rng(0); px.append(q[rng.integers(0, len(q), 700)])
    x = np.concatenate(px); im = Image.fromarray((x[None] * 255).astype('uint8')).quantize(n, method=0, kmeans=3)
    pal = np.array(im.getpalette()[:n * 3]).reshape(-1, 3); pal = pal[np.argsort(pal.sum(1))]; json.dump(pal.tolist(), open(PAL, 'w')); return pal
def pixel(path, edge=.55):
    pal = np.array(json.load(open(PAL))) / 255; c, o, s = reduce(path, 4); m = o >= .5
    pad = np.pad(m, 1); inner = pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:]
    e = m & ~inner; c = np.where(e[..., None], c * edge, c)
    W = np.array([.30, .59, .11]) ** .5; d = (((c[:, :, None] - pal[None, None]) * W) ** 2).sum(-1); q = pal[d.argmin(-1)]
    out = np.zeros(m.shape + (4,)); out[..., :3] = np.where(m[..., None], q, np.array(SHADOW) / 255); out[..., 3] = np.where(m, 1, np.where(s + o > .22, .32, 0))
    return Image.fromarray((out * 255).round().astype('uint8'), 'RGBA')
def smooth(path):
    c, o, s = reduce(path, 2); a = o + s * .75 * (1 - o); col = (c * o[..., None] + np.array(SHADOW) / 255 * (s * .75 * (1 - o))[..., None]) / np.maximum(a, 1e-6)[..., None]
    return Image.fromarray((np.dstack([col, a]) * 255).round().clip(0, 255).astype('uint8'), 'RGBA')
