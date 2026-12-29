"""Flat 64x32 ground tiles, several per terrain, plus the fringes that blend one terrain into the next."""
import numpy as np
from PIL import Image
W, H = 64, 32
def hx(*c): return np.array([[int(h[i:i+2], 16) for i in (0, 2, 4)] for h in c], float)
TERRAIN = {'water': hx('2f6f96', '3a7ea6', '4a92b8', '7fbcd4'), 'sand': hx('c9a565', 'd6b577', 'dfc288', 'ead3a2'), 'rock': hx('656d72', '757d81', '848c8f', '9aa2a4'),
           'path': hx('8a7049', 'a48a5c', 'b59b6b', 'c8b183'), 'grass': hx('6f9440', '7ba04a', '86ab52', 'a0c063'), 'paved': hx('94785a', 'b8996f', 'c9ad84', 'dcc49c'), 'snow': hx('d3deea', 'e2eaf3', 'ecf2f8', 'ffffff')}
ORDER = ['water', 'sand', 'rock', 'path', 'paved', 'grass', 'snow']            # the later one spreads over the earlier one
SEED = {'water': 0, 'sand': 1, 'rock': 2, 'paved': 3, 'grass': 4, 'snow': 5, 'path': 6}   # keeps the pictures the same when a terrain is added
yy, xx = np.mgrid[0:H, 0:W]; cx, cy = (xx + .5 - W / 2) / (W / 2), (H / 2 - yy - .5) / (H / 2)
GX, GY = (cx + cy) / 2 + .5, (cy - cx) / 2 + .5              # position inside the tile, 0 to 1, same axes as the game grid
MASK = np.abs(cx) + np.abs(cy) <= 1.0001
def put(a, x, y, c):
    if 0 <= x < W and 0 <= y < H and MASK[y, x]: a[y, x] = c
def tile(t, v):
    r = np.random.default_rng(v * 97 + SEED[t]); c = TERRAIN[t]; a = np.tile(c[1], (H, W, 1))
    pts = lambda n: zip(r.integers(4, W - 4, n), r.integers(3, H - 3, n))
    if t == 'grass':
        for x, y in pts(16): put(a, x, y, c[2]); put(a, x + 1, y, c[2])
        for x, y in pts(9): put(a, x, y, c[0]); put(a, x + 1, y, c[0])
        for x, y in pts((2, 4, 3, 5)[v % 4]):                 # tufts
            for dx, h in ((-2, 2), (0, 3), (2, 2)):
                for k in range(h): put(a, x + dx, y - k, c[0] if k < h - 1 else c[3])
        if v % 4 == 3:
            for x, y in pts(3): put(a, x, y, (240, 232, 190)); put(a, x + 1, y, (240, 232, 190)); put(a, x, y - 1, (228, 190, 80))
    elif t == 'sand':
        for x, y in pts(7):
            for k in range(r.integers(5, 12)): put(a, x + k, y + int(1.3 * np.sin(k * .55)), c[2]); put(a, x + k, y + 1 + int(1.3 * np.sin(k * .55)), c[0])
        for x, y in pts(4): put(a, x, y, c[3])
    elif t == 'path':                                        # trodden earth, some grass left
        for x, y in pts(12): [put(a, x + k, y, c[2]) for k in range(r.integers(2, 5))]
        for x, y in pts(9): [put(a, x + k, y, c[0]) for k in range(r.integers(1, 4))]
        for x, y in pts(4): put(a, x, y, c[3]); put(a, x, y + 1, c[0])
        for x, y in pts(5): [put(a, x + d, y - (d == 0), TERRAIN['grass'][1 - (d == 0)]) for d in (-1, 0, 1)]
    elif t == 'rock':
        s = np.column_stack([r.random(9), r.random(9)]); d = np.hypot(GX[..., None] - s[:, 0], GY[..., None] - s[:, 1]); o = np.sort(d, -1); near = d.argmin(-1)
        a = c[1 + near % 2]; a = np.where((o[..., 1] - o[..., 0] < .035)[..., None], c[0], a)
        edge = np.minimum(np.minimum(GX, 1 - GX), np.minimum(GY, 1 - GY)) < .06; a = np.where(edge[..., None], c[1], a)
        for x, y in pts(6): put(a, x, y, c[3]); put(a, x + 1, y, c[3])
    elif t == 'paved':                                       # cobbles in staggered rows along the tile
        n = 5; row = np.floor(GX * n); q = GY * n + .5 * (row % 2); fx, fy = GX * n - row, q - np.floor(q); k = (row * 7 + np.floor(q) % n * 3 + v * 5) % 4
        a = np.where((k == 0)[..., None], c[2], np.where((k == 1)[..., None], c[1] * .96, c[1])); a = np.where(((fx < .2) | (fy < .16))[..., None], c[0], a)
        a = np.where(((fx > .72) & (fy > .4) & (k < 2))[..., None], c[3], a)
    elif t == 'water':
        for x, y in pts(6):
            n = r.integers(4, 10)
            for k in range(n): put(a, x + k, y, c[2])
            if r.random() < .4: [put(a, x + 1 + k, y - 1, c[3]) for k in range(n - 3)]
        for x, y in pts(4): [put(a, x + k, y, c[0]) for k in range(6)]
    else:
        for x, y in pts(7): [put(a, x + k, y, c[2]) for k in range(5)]
        for x, y in pts(5): [put(a, x + k, y, c[0]) for k in range(3)]
        for x, y in pts(3): put(a, x, y, c[3])
    return np.dstack([a, MASK * 255.]).astype('uint8')
def wob(u, s): return .17 + .055 * np.sin(2 * np.pi * (2 * u + s * .37)) + .04 * np.sin(2 * np.pi * (5 * u + s * .61)) - .055 * np.sin(2*np.pi*s*.37) - .04 * np.sin(2*np.pi*s*.61)
SIDES = {(1, 0): (1 - GX, GY), (-1, 0): (GX, GY), (0, 1): (1 - GY, GX), (0, -1): (GY, GX)}
def fringe(t, sides, corners, v=0):
    """Terrain t spilling into a tile from neighbours. sides, corners: grid directions where t is."""
    a = tile(t, v).copy(); m = np.zeros((H, W), bool)
    for i, (k, (d, u)) in enumerate(SIDES.items()):
        if k in sides: m |= d < wob(u, i)
    for sx, sy in corners: m |= np.hypot((1 - GX) if sx > 0 else GX, (1 - GY) if sy > 0 else GY) < .17
    inner = m.copy(); rim = m & ~(np.roll(m, 1, 0) & np.roll(m, -1, 0) & np.roll(m, 1, 1) & np.roll(m, -1, 1)) & MASK
    a[rim, :3] = TERRAIN[t][0]; a[..., 3] = np.where(m & MASK, 255, 0); return a

# ---- the set used by the game
BITS = [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)]   # same order as GroundEdges.cs
SPREADING = ['sand', 'rock', 'grass', 'snow']                                    # paved ground and water never spread
SKIRT = 4                                                                        # rows under the diamond, hidden by the tile in front
def is_valid(mask):
    """A corner only counts when none of its two sides is there."""
    return mask > 0 and all(not (mask >> b & 1 and (mask >> (b - 4) & 1 or mask >> ((b - 3) % 4) & 1)) for b in range(4, 8))
MASKS = [m for m in range(1, 256) if is_valid(m)]
def edge(t, mask):
    d = [BITS[b] for b in range(8) if mask >> b & 1]; return fringe(t, [x for x in d if 0 in x], [x for x in d if 0 not in x], mask % 4)
def tile_with_skirt(t, v):
    a = np.zeros((H + SKIRT, W, 4), 'uint8'); a[:H] = tile(t, v)
    for x in range(W):
        ys = np.nonzero(a[:H, x, 3])[0]
        if len(ys): a[ys[-1] + 1:ys[-1] + 1 + SKIRT, x] = a[ys[-1], x]
    return a

# ---- fields: worked land with crops, 4 rows per tile along the grid x axis
TALL = 14                                                                        # rows above the diamond, for the crops
SOIL = hx('5a3f2a', '6f4f35', '85613f', '9b744e')
CROPS = {'sprouts': (3, hx('4f8a32', '6fae43', '92cc58')), 'grown': (8, hx('3f7a30', '5f9a3c', '86b84c')), 'ripe': (11, hx('a8792c', 'd9a63c', 'f4cf6a'))}
def field(look):
    """look: soil, soil_snowy or a crop."""
    r = np.random.default_rng(7); a = np.zeros((TALL + H + SKIRT, W, 4), 'uint8'); f = GY * 4 % 1
    k = np.where(f < .22, 0, np.where(f < .55, 1, np.where(f < .85, 2, 1))); g = SOIL[k]; n = r.random((H, W)); g = np.where((n < .07)[..., None], SOIL[3], np.where((n > .93)[..., None], SOIL[0], g))
    if look == 'soil_snowy': g = np.where(((f > .30) & (n > .12) | (n > .8))[..., None], np.where((f > .8)[..., None], TERRAIN['snow'][0], TERRAIN['snow'][1]), g)
    a[TALL:TALL + H] = np.dstack([g, MASK * 255.])
    for x in range(W):
        ys = np.nonzero(a[:TALL + H, x, 3])[0]
        if len(ys): a[ys[-1] + 1:ys[-1] + 1 + SKIRT, x] = a[ys[-1], x]
    if look in CROPS:
        h, c = CROPS[look]; step = {'sprouts': 8, 'grown': 13, 'ripe': 15}[look]
        for gx, gy in sorted((((i + .5) / step, (j + .55) / 4) for i in range(step) for j in range(4)), key=lambda p: -(p[0] + p[1])):
            gx += r.uniform(-.02, .02); x = int((gx - gy) * W / 2 + W / 2); y = int(H - (gx + gy) * H / 2) + TALL; t = h + r.integers(-1, 2)
            def dot(dx, dy, q):
                if 0 <= x + dx < W and 0 <= y - dy: a[y - dy, x + dx] = (*c[q], 255)
            if look == 'sprouts': dot(0, 0, 0); dot(0, 1, 1); dot(-1, 2, 2); dot(1, 2, 1)
            else:
                for q in range(t): dot(0, q, 0 if q < t * .45 else 1); dot(1, q, 0)
                if look == 'grown': dot(-1, t - 2, 2); dot(0, t, 2); dot(2, t - 3, 1); dot(-1, t - 5, 1)
                else:
                    for q in range(4): dot(0, t - q, 2 if q < 3 else 1); dot(-1, t - 1 - q, 2 if q % 2 else 1); dot(1, t - q, 1)
    return a
FIELDS = ['soil', 'soil_snowy', *CROPS]
