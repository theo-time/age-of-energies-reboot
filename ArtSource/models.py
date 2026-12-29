"""The things of the game. Each function builds one model standing on z=0, centred on its footprint."""
import math, random
from mathutils import Vector
from kit import *

LEAF = {'oak': {'summer': ('#2f5d2b', '#4c8a35', '#7db548'), 'autumn': ('#8a3b1c', '#c8641f', '#e8a23a')},
        'birch': {'summer': ('#4d7a2c', '#7aa83a', '#aecb58'), 'autumn': ('#b0781a', '#e0ae2f', '#f4d765')},
        'pine': {'summer': ('#28492f', '#3b683f', '#64904f'), 'autumn': ('#28492f', '#3b683f', '#5f8a4c')}}

def tree(kind, seed=1, season='summer', height=2.4):
    rng = random.Random(seed); snow = season == 'winter'; SNOW['on'] = snow
    bark = mat('birchbark', ('#6b6a66', '#d9d6cc', '#f1efe8'), 9, (1, 1, 3)) if kind == 'birch' else mat('bark', ('#3b2a1e', '#5d4330', '#7d5d41'), 8, (3, 3, .6))
    if kind == 'pine':
        m = mat('pine', LEAF['pine']['autumn' if snow else season], 5, snow=False); white = mat('snowload', ('#cfdcec', '#e9f0f8', '#ffffff'), 4, snow=False)
        cyl((0, 0, 0), (0, 0, height * .5), .075, .05, bark)
        v, f = [], []; sv, sf = [], []; n = 7
        for k in range(n):                                   # drooping skirts of needles
            t = k / (n - 1); z = height * (.2 + .68 * t); r = height * (.27 * (1 - t) + .05) * rng.uniform(.92, 1.08)
            for j in range(150 - 14 * k):
                a = rng.uniform(0, 6.283); rr = r * rng.uniform(.45, 1.05); top = Vector((0, 0, z + height * .13))
                p = Vector((math.cos(a) * rr, math.sin(a) * rr, z - rr * .22 + rng.uniform(-.03, .03)))
                q = top.lerp(p, .35); s = Vector((-math.sin(a), math.cos(a), 0)) * rng.uniform(.035, .06); i = len(v)
                v += [q - s * .5, p - s, p + s, q + s * .5]; f.append((i, i + 1, i + 2, i + 3))
                if snow and rng.random() < .42:              # snow lies on some boughs, at every height, and leaves their tips green
                    e = q.lerp(p, rng.uniform(.55, .85)); lift = Vector((p.x, p.y, 0)).normalized() * .012 + Vector((0, 0, .016)); i = len(sv)
                    sv += [q - s * .55 + lift, e - s * 1.05 + lift, e + s * 1.05 + lift, q + s * .55 + lift]; sf.append((i, i + 1, i + 2, i + 3))
        mesh('needles', v, f, m)
        if snow: mesh('snow', sv, sf, white); cyl((0, 0, height * .975), (0, 0, height * 1.02), .045, .008, white, 7)
        return
    trunk_h = height * (.42 if kind == 'oak' else .5); lean = Vector((rng.uniform(-.1, .1), rng.uniform(-.1, .1), 0))
    top = Vector((0, 0, trunk_h)) + lean; r = .085 if kind == 'oak' else .05
    cyl((0, 0, 0), top, r * 1.25, r * .8, bark)
    blobs = []
    if kind == 'oak':
        R = height * .235
        for i in range(6):
            a = i * 1.047 + rng.uniform(-.3, .3); d = height * .165 * rng.uniform(.8, 1.25)
            blobs.append((top + Vector((math.cos(a) * d, math.sin(a) * d, height * rng.uniform(.03, .17))), R * rng.uniform(.62, .86), .8))
        blobs.append((top + Vector((0, 0, height * .30)), R * .9, .82))
    else:
        for i in range(6):
            t = i / 5; a = rng.uniform(0, 6.28); d = height * .07
            blobs.append((top + Vector((math.cos(a) * d, math.sin(a) * d, height * (-.12 + .52 * t))), height * (.145 - .055 * abs(t - .35) * 2), 1.05))
    for c, br, _ in blobs: cyl(top - Vector((0, 0, trunk_h * .3)), c, r * .5, r * .2, bark, 6)
    if snow:                                                  # bare branches, snow on top
        for c, br, _ in blobs:
            for _ in range(9 if kind == 'oak' else 6):
                d = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(.7, .8))).normalized() * br * rng.uniform(.8, 1.25)
                cyl(c, c + d, r * .24, r * .1, bark, 5)
        return
    pal = LEAF[kind][season]
    for c, br, sq in blobs: ball(c, br * .86, mat(kind + 'in' + season, (pal[0], pal[0], pal[1]), 4), 2, sq)
    leaves(blobs, .062 if kind == 'oak' else .05, 1500 if kind == 'oak' else 1100, mat(kind + season, pal, 2.2, per_object=False), rng)

def bush(state='ripe', season='summer', seed=3):
    rng = random.Random(seed); SNOW['on'] = season == 'winter'
    m = mat('bush', ('#2a5a35', '#3f7d3f', '#6ba74e'), 3, per_object=False, snow_min=.42)
    blobs = [((-.17, .1, .15), .2, .85), ((.17, -.08, .15), .21, .85), ((.02, .17, .19), .21, .9), ((-.06, -.17, .12), .18, .85), ((0, 0, .27), .21, .8)]
    if seed != 3: blobs = [((-.13, -.12, .14), .2, .85), ((.13, .12, .17), .22, .9), ((.17, -.14, .11), .16, .85), ((-.14, .16, .12), .17, .85), ((.0, -.02, .22), .2, .8)]
    for c, r, s in blobs: ball(c, r * .88, mat('bushin', ('#1d4229', '#2a5a35', '#2a5a35'), 4, snow_min=.42), 2, s)
    leaves(blobs, .05, 620, m, rng)
    if state == 'ripe':
        b = mat('berry', ('#c4163a', '#e83350', '#ff7a80'), 1, snow=False)
        for c, r, s in blobs:
            for _ in range(9):
                d = Vector((rng.gauss(-.45, .7), rng.gauss(-.45, .7), rng.gauss(.45, .6))).normalized()
                ball(Vector(c) + Vector((d.x, d.y, d.z * s)) * r * 1.1, .042, b, 1)

def thatch_roof(x0, y0, x1, y1, z, rise, over=.12, axis='y', rng=random):
    """Gable roof in layered straw. axis: direction of the ridge."""
    m = mat('thatch', ('#96703a', '#bf9650', '#dcbb74'), 16, (3, 3, .5), per_object=True, snow_min=.38)
    if axis == 'x': pts = lambda u, w, h: (u, w, h)
    else: pts = lambda u, w, h: (w, u, h)
    a0, a1, b0, b1 = (x0, x1, y0, y1) if axis == 'x' else (y0, y1, x0, x1)
    a0 -= over; a1 += over; mid = (b0 + b1) / 2; half = (b1 - b0) / 2 + over; low = z - rise * over / ((b1 - b0) / 2)
    rows = 6; th = .075
    for side in (-1, 1):
        for i in range(rows):                                # each course overlaps the one below
            t0, t1 = i / rows, min(1.0, (i + 1.35) / rows)
            n = max(4, int((a1 - a0) / .13))
            for j in range(n):
                u0 = a0 + (a1 - a0) * j / n; u1 = a0 + (a1 - a0) * (j + 1) / n; dz = rng.uniform(-.012, .02); dt = rng.uniform(-.025, .02)
                w0, w1 = mid + side * half * (1 - t0 - dt), mid + side * half * (1 - t1)
                h0, h1 = low + (z + rise - low) * (t0 + dt), low + (z + rise - low) * t1
                v = [pts(u0, w0, h0 + th + dz), pts(u1, w0, h0 + th + dz), pts(u1, w1, h1 + th * .5), pts(u0, w1, h1 + th * .5),
                     pts(u0, w0, h0 - .01), pts(u1, w0, h0 - .01), pts(u1, w1, h1 - .03), pts(u0, w1, h1 - .03)]
                o = mesh('straw', v, [(0, 1, 2, 3), (0, 4, 5, 1), (4, 7, 6, 5), (0, 3, 7, 4), (1, 5, 6, 2)], m)
                o.data.validate()
    r = mat('ridge', ('#7d5a2c', '#a07a3e', '#c09a58'), 6, snow_min=.3)
    n = int((a1 - a0) / .16)
    for j in range(n):
        u0 = a0 + (a1 - a0) * j / n; u1 = a0 + (a1 - a0) * (j + .92) / n
        cyl(pts(u0, mid, z + rise + .05), pts(u1, mid, z + rise + .05), .07, .07, r, 8)

def timber_wall(p, q, z0, z1, posts, wood, braces=True):
    """Beams on a wall from p to q (2D points)."""
    p, q = Vector(p), Vector(q); w = .055
    at = lambda t, z: (*(p.lerp(q, t)), z)
    for t in posts: beam(at(t, z0), at(t, z1), w, wood)
    beam(at(0, z1), at(1, z1), w, wood); beam(at(0, z0), at(1, z0), w, wood)
    if braces:
        beam(at(posts[0], z0 + .02), at(posts[1], z1 - .02), w * .8, wood)

def house(season='summer', seed=5):
    """2x2 tiles. Door on the front-left face; the front-left row of tiles keeps a doorstep, which is the entrance tile."""
    rng = random.Random(seed); SNOW['on'] = season == 'winter'
    plaster = mat('plaster', ('#c9b58c', '#e6d6b0', '#f3e8cb'), 4, snow=False); wood = mat('wood', ('#3d2817', '#5c3d22', '#7a5533'), 9, (1, 1, .4), snow_min=.6)
    stone = mat('stone', ('#6d6a66', '#918d86', '#b3aea4'), 9); dark = mat('dark', ('#1c1310', '#241914', '#2c1f18'), 3, snow=False)
    door = mat('door', ('#5a3418', '#7d4b22', '#94602f'), 14, (1, 6, 1), snow=False)
    x0, x1, y0, y1 = -.62, .82, -.72, .72; zf, zw = .14, .98; rise = .92
    box(x0 - .05, y0 - .05, 0, x1 + .05, y1 + .05, zf, stone)
    box(x0, y0, zf, x1, y1, zw, plaster)
    mid = (x0 + x1) / 2                                      # ridge along y, so the front-right face is a gable
    mesh('gable', [(x0, y0, zw), (x1, y0, zw), (mid, y0, zw + rise), (x0, y1, zw), (x1, y1, zw), (mid, y1, zw + rise)], [(0, 1, 2), (4, 3, 5)], plaster)
    e = .012
    timber_wall((x0 - e, y1), (x0 - e, y0), zf, zw, (0, .3, .62, 1), wood)
    timber_wall((x0, y0 - e), (x1, y0 - e), zf, zw, (0, .34, .68, 1), wood)
    beam((mid, y0 - e, zw), (mid, y0 - e, zw + rise * .9), .055, wood)
    beam((x0 + .3, y0 - e, zw + rise * .40), (x1 - .3, y0 - e, zw + rise * .40), .05, wood)
    # door 0.95 tile high for a 0.88 villager would not fit under the eaves: 0.8, a head bows
    dy = -.38
    box(x0 - .035, dy - .17, 0, x0 + .02, dy + .17, .78, door); 
    for s in (-1, 1): beam((x0 - .03, dy + s * .19, 0), (x0 - .03, dy + s * .19, .82), .06, wood)
    beam((x0 - .03, dy - .22, .81), (x0 - .03, dy + .22, .81), .07, wood)
    box(x0 - .24, dy - .24, 0, x0 - .03, dy + .24, .06, stone)
    def window(axis, c, z, s=.13):
        if axis == 'x': box(x0 - .03, c - s, z - s, x0 + .01, c + s, z + s, dark); [beam((x0 - .035, c - s, z + k * s), (x0 - .035, c + s, z + k * s), .04, wood) for k in (-1, 1)]; [beam((x0 - .035, c + k * s, z - s), (x0 - .035, c + k * s, z + s), .04, wood) for k in (-1, 0, 1)]
        else: box(c - s, y0 - .03, z - s, c + s, y0 + .01, z + s, dark); [beam((c - s, y0 - .035, z + k * s), (c + s, y0 - .035, z + k * s), .04, wood) for k in (-1, 1)]; [beam((c + k * s, y0 - .035, z - s), (c + k * s, y0 - .035, z + s), .04, wood) for k in (-1, 0, 1)]
    window('x', .3, .62); window('y', mid + .0, .6, .14)
    thatch_roof(x0, y0, x1, y1, zw, rise, .13, 'y', rng)
    cx, cy = mid + .28, .38                                   # chimney
    for k in range(7):
        w = .15; z = 1.25 + k * .125
        for sx in (-1, 1):
            for sy in (-1, 1): box(cx + sx * w / 2 - .07 + rng.uniform(-.01, .01), cy + sy * w / 2 - .07, z, cx + sx * w / 2 + .07, cy + sy * w / 2 + .07 + rng.uniform(-.01, .01), z + .115, stone)
    box(cx - .19, cy - .19, 2.12, cx + .19, cy + .19, 2.19, stone); box(cx - .08, cy - .08, 2.15, cx + .08, cy + .08, 2.2, dark)
    if season != 'winter':                                    # woodpile and barrel, the lived-in details
        pass
    log = mat('log', ('#5d4127', '#8a6440', '#c99f68'), 5)
    for r_ in range(3):
        for c_ in range(4 - r_): cyl((.0 + c_ * .13 + r_ * .065, y0 - .24, .065 + r_ * .11), (.0 + c_ * .13 + r_ * .065, y0 - .06, .065 + r_ * .11), .062, .062, log, 8)
    cyl((x0 - .17, .5, 0), (x0 - .17, .5, .3), .11, .11, mat('barrel', ('#4a2f18', '#7a5230', '#9a6d42'), 8, (1, 1, .3)), 10)

def windmill(angle=0, season='summer', seed=2):
    """2x2 tiles. angle: turn of the sails, in degrees."""
    rng = random.Random(seed); SNOW['on'] = season == 'winter'
    stone = mat('stone', ('#6d6a66', '#918d86', '#b3aea4'), 9); plaster = mat('plaster', ('#c9b58c', '#e6d6b0', '#f3e8cb'), 4, snow=False)
    wood = mat('wood', ('#3d2817', '#5c3d22', '#7a5533'), 9, (1, 1, .4), snow_min=.6); door = mat('door', ('#5a3418', '#7d4b22', '#94602f'), 14, (1, 6, 1), snow=False)
    dark = mat('dark', ('#1c1310', '#241914', '#2c1f18'), 3, snow=False); shingle = mat('shingle', ('#6b2f22', '#96442c', '#b8623d'), 6)
    cloth = mat('cloth', ('#cfc3a4', '#ebe2c8', '#f8f2e0'), 4, snow=False)
    X = .12
    cyl((X, X, 0), (X, X, .5), .78, .74, stone, 16); cyl((X, X, .5), (X, X, 2.0), .7, .5, plaster, 16); cyl((X, X, 1.98), (X, X, 2.08), .56, .56, wood, 16)
    for i in range(8):
        a = i * math.pi / 4 + .39; beam((X + math.cos(a) * .7, X + math.sin(a) * .7, .5), (X + math.cos(a) * .5, X + math.sin(a) * .5, 2), .05, wood)
    for k in range(7):                                        # conical cap in shingle rows
        r0 = .64 * (1 - k / 7.6); cyl((X, X, 2.06 + k * .1), (X, X, 2.06 + k * .1 + .13), r0, r0 - .1 if r0 > .11 else .01, shingle, 16)
    d = Vector((-1, 0, 0))                                    # door and sails on the front-left side
    box(X - .82, X - .17, 0, X - .66, X + .17, .74, door)
    for s in (-1, 1): beam((X - .82, X + s * .2, 0), (X - .82, X + s * .2, .8), .06, wood)
    beam((X - .82, X - .23, .79), (X - .82, X + .23, .79), .07, wood)
    box(X - .64, X - .1, 1.2, X - .55, X + .1, 1.42, dark)
    hub = Vector((X - .78, X, 2.0)); cyl((X - .3, X, 2.05), hub + d * .06, .06, .06, wood, 8)
    for k in range(4):
        a = math.radians(angle + 90 * k); u = Vector((0, math.cos(a), math.sin(a))); v = Vector((0, -math.sin(a), math.cos(a))); L = 1.18
        beam(hub, hub + u * L, .05, wood)
        o = mesh('sail', [hub + u * .25 + v * .02, hub + u * L + v * .02, hub + u * L + v * .3, hub + u * .25 + v * .3], [(0, 1, 2, 3)], cloth)
        for t in (.25, .48, .71, .94, 1.17): beam(hub + u * t + d * .015, hub + u * t + v * .31 + d * .015, .028, wood)
        beam(hub + u * .25 + v * .3 + d * .015, hub + u * L + v * .3 + d * .015, .028, wood)

def villager(phase=0, heading=0, shirt=('#8c2f2a', '#b5443a', '#d0604f'), walking=True, season='summer'):
    """0.88 tile high (1.75 m), head a little large so that it reads at 34 px. heading: degrees, 0 = towards +x."""
    SNOW['on'] = False
    skin = mat('skin', ('#d89a6c', '#eeb98a', '#f8cfa4'), 2, snow=False, per_object=False); sh = mat('shirt' + shirt[0], shirt, 3, snow=False, per_object=False)
    pant = mat('pant', ('#4a3a2a', '#66513a', '#7d664a'), 3, snow=False, per_object=False); boot = mat('boot', ('#2c1c12', '#3d2819', '#4a3222'), 2, snow=False, per_object=False)
    hair = mat('hair', ('#5a3015', '#7d451f', '#9c5b2b'), 5, snow=False, per_object=False); belt = mat('belt', ('#33200f', '#33200f', '#4a3018'), 2, snow=False, per_object=False)
    h = math.radians(heading); f = Vector((math.cos(h), math.sin(h), 0)); s = Vector((-math.sin(h), math.cos(h), 0)); up = Vector((0, 0, 1))
    a = math.sin(phase * 2 * math.pi) if walking else 0; bob = .022 * abs(math.cos(phase * 2 * math.pi)) if walking else 0
    hip = up * (.34 + bob)
    for side in (1, -1):
        sw = a * side; p = hip + s * .062 * side; lift = max(0, math.cos(phase * 2 * math.pi) * side) * .07 if walking else 0
        foot = s * .062 * side + f * sw * .17 + up * (.045 + lift); knee = (p + foot) / 2 + f * (.035 + lift * .6)
        cyl(p, knee, .062, .052, pant, 8); cyl(knee, foot, .052, .042, pant, 8); ball(foot + f * .03, (.055, .055, .042), boot, 2)
        shd = hip + up * .27 + s * .125 * side; hand = shd - up * .22 - f * sw * .13 + s * .03 * side; el = (shd + hand) / 2 - f * .025
        cyl(shd, el, .047, .042, sh, 8); cyl(el, hand, .042, .034, sh, 8); ball(hand, .04, skin, 2); ball(shd, .052, sh, 2)
    cyl(hip - up * .07, hip + up * .06, .135, .105, sh, 12); cyl(hip + up * .05, hip + up * .09, .11, .11, belt, 12)
    cyl(hip + up * .08, hip + up * .3, .108, .128, sh, 12); ball(hip + up * .29, (.125, .125, .06), sh, 2)
    head = hip + up * .425 + f * .012; ball(head, .118, skin, 3)
    ball(head + up * .045 - f * .05, .122, hair, 3); 
    ball(head + f * .112 - up * .005, .02, skin, 1)

def block(n, h, roof, col=('#a9a39a', '#b9b3a9', '#c9c3b9'), tower=None, season='summer'):
    """Placeholder volume for a building of n x n tiles: walls of height h, gable of height roof. Entrance marked in orange."""
    SNOW['on'] = False; m = mat('blk', col, 2, snow=False, per_object=False); r = mat('blkroof', ('#7f7a74', '#8d8881', '#99938c'), 2, snow=False, per_object=False)
    q = n / 2 - .3; x0 = -q + .1; mid = (x0 + q) / 2
    box(x0, -q, 0, q, q, h, m)
    mesh('g', [(x0, -q, h), (q, -q, h), (mid, -q, h + roof), (x0, q, h), (q, q, h), (mid, q, h + roof)], [(0, 1, 2), (4, 3, 5)], m)
    o = .12
    for sx, e in ((-1, x0), (1, q)):
        lo = h - roof * o / (q - mid); w = e + sx * o
        mesh('rf', [(w, -q - o, lo + .05), (w, q + o, lo + .05), (mid, q + o, h + roof + .05), (mid, -q - o, h + roof + .05), (w, -q - o, lo - .05), (w, q + o, lo - .05), (mid, q + o, h + roof - .05), (mid, -q - o, h + roof - .05)], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 3, 7, 4), (0, 4, 5, 1), (1, 5, 6, 2)], r)
    if tower:
        t, th = tower; box(mid - t, -q - .15, 0, mid + t, -q - .15 + 2 * t, th, m)
        mesh('tp', [(mid - t - .1, -q - .25, th), (mid + t + .1, -q - .25, th), (mid + t + .1, -q - .05 + 2 * t, th), (mid - t - .1, -q - .05 + 2 * t, th), (mid, -q - .15 + t, th + 1.3)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], r)
    d = mat('ent', ('#c8641f', '#e07b2c', '#ee9445'), 2, snow=False, per_object=False); e = .5 if n % 2 == 0 else 0
    box(x0 - .03, -e - .2, 0, x0 + .02, -e + .2, .85, d)
