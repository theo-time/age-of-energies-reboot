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

def window(face, at, c, z, s, wood, dark, bars=(-1, 0, 1)):
    """face 'x': on a front-left wall at x = at, 'y': on a front-right wall at y = at. c: centre along the wall, s: half its side."""
    p = (lambda d, u, h: (at - d, u, h)) if face == 'x' else (lambda d, u, h: (u, at - d, h))
    if face == 'x': box(at - .03, c - s, z - s, at + .01, c + s, z + s, dark)
    else: box(c - s, at - .03, z - s, c + s, at + .01, z + s, dark)
    for k in (-1, 1): beam(p(.035, c - s, z + k * s), p(.035, c + s, z + k * s), .04, wood)
    for k in bars: beam(p(.035, c + k * s, z - s), p(.035, c + k * s, z + s), .04, wood)

def common():
    """Materials shared by the buildings."""
    return dict(plaster=mat('plaster', ('#c9b58c', '#e6d6b0', '#f3e8cb'), 4, snow=False), wood=mat('wood', ('#3d2817', '#5c3d22', '#7a5533'), 9, (1, 1, .4), snow_min=.6),
                stone=mat('stone', ('#6d6a66', '#918d86', '#b3aea4'), 9), dark=mat('dark', ('#1c1310', '#241914', '#2c1f18'), 3, snow=False),
                door=mat('door', ('#5a3418', '#7d4b22', '#94602f'), 14, (1, 6, 1), snow=False), log=mat('log', ('#5d4127', '#8a6440', '#c99f68'), 5),
                raw=mat('raw', ('#8a6440', '#b98a55', '#dcb27a'), 9, (1, 1, .4), snow_min=.6), earth=mat('earth', ('#6b4a30', '#85603f', '#9c7450'), 7, snow_min=.3))

def logs(x, y, m, n=4, rows=3, length=.18, r=.062):
    for k in range(rows):
        for c in range(n - k): cyl((x + c * 2.1 * r + k * r, y, r + k * 1.75 * r), (x + c * 2.1 * r + k * r, y + length, r + k * 1.75 * r), r, r, m, 8)

def plot(x0, y0, x1, y1, c, rng):
    """A building site: bare earth, stakes with a rope, stones and wood."""
    box(x0 - .1, y0 - .1, 0, x1 + .1, y1 + .1, .03, c['earth'])
    for x, y in ((x0 - .1, y0 - .1), (x1 + .1, y0 - .1), (x1 + .1, y1 + .1), (x0 - .1, y1 + .1)): cyl((x, y, 0), (x, y, .26), .03, .022, c['raw'], 6)

def house(season='summer', seed=5, stage=None):
    """2x2 tiles, entrance at the front corner. stage: 0 foundations, 1 frame, 2 walls and rafters, None finished."""
    rng = random.Random(seed); SNOW['on'] = season == 'winter'
    c = common(); plaster, wood, stone, dark, door = c['plaster'], c['wood'], c['stone'], c['dark'], c['door']
    x0, x1, y0, y1 = -.62, .82, -.72, .72; zf, zw = .14, 1.24; rise = .92; mid = (x0 + x1) / 2; e = .012; dy = -.4
    if stage is not None:
        plot(x0, y0, x1, y1, c, rng); logs(-.02, y0 - .3, c['log'], 5, 3, .2)
        for k in range(9): ball((x0 - .2 + rng.uniform(-.09, .09), .42 + rng.uniform(-.2, .2), .06 + .05 * (k > 5)), .075, stone, 1)
        wood = c['raw']
    if stage == 0:                                            # a low ring of stones, open where the door will be
        for x, y, X, Y in ((x0, y0, x1, y0 + .14), (x0, y1 - .14, x1, y1), (x1 - .14, y0, x1, y1), (x0, dy + .24, x0 + .14, y1), (x0, y0, x0 + .14, dy - .22)):
            n = max(1, round(max(X - x, Y - y) / .2))
            for j in range(n):
                f = lambda a, b, t: a + (b - a) * t; along = X - x > Y - y; h = zf * rng.uniform(.8, 1.35)
                box(f(x, X, j / n) if along else x, y if along else f(y, Y, j / n), 0, f(x, X, (j + .9) / n) if along else X, Y if along else f(y, Y, (j + .9) / n), h, stone)
        for j in range(4): beam((.05 + j * .11, -.3, .05), (.12 + j * .11, .45, .05), .06, c['raw'])
        return
    box(x0 - .05, y0 - .05, 0, x1 + .05, y1 + .05, zf, stone)
    if stage != 1:
        box(x0, y0, zf, x1, y1, zw, plaster)
        if stage is None: mesh('gable', [(x0, y0, zw), (x1, y0, zw), (mid, y0, zw + rise), (x0, y1, zw), (x1, y1, zw), (mid, y1, zw + rise)], [(0, 1, 2), (4, 3, 5)], plaster)
    timber_wall((x0 - e, y1), (x0 - e, y0), zf, zw, (0, .3, .62, 1), wood)
    timber_wall((x0, y0 - e), (x1, y0 - e), zf, zw, (0, .34, .68, 1), wood)
    if stage == 1:
        timber_wall((x1, y1), (x1, y0), zf, zw, (0, .5, 1), wood, False); timber_wall((x0, y1), (x1, y1), zf, zw, (0, .5, 1), wood, False)
        cyl((x0 - .16, .18, 0), (x0 - .02, .18, 1.31), .02, .02, wood, 6); cyl((x0 - .16, .0, 0), (x0 - .02, .0, 1.31), .02, .02, wood, 6)
        for k in range(6): beam((x0 - .15 + k * .024, -.0, .12 + k * .2), (x0 - .15 + k * .024, .18, .12 + k * .2), .03, wood)
        return
    if stage == 2:
        n = 6
        for j in range(n + 1):
            y = y0 + (y1 - y0) * j / n
            for s in (x0 - .1, x1 + .1): beam((s, y, zw - .1), (mid, y, zw + rise), .05, wood)
        beam((mid, y0 - .08, zw + rise + .02), (mid, y1 + .08, zw + rise + .02), .06, wood)
        for t in (.3, .62): [beam((mid + s * (.82 * (1 - t)), y0, zw + rise * t), (mid + s * (.82 * (1 - t)), y1, zw + rise * t), .035, wood) for s in (-1, 1)]
        box(x0 - .035, dy - .17, zf, x0 + .02, dy + .17, 1.04, dark)
    else:
        beam((mid, y0 - e, zw), (mid, y0 - e, zw + rise * .9), .055, wood)
        beam((x0 + .3, y0 - e, zw + rise * .40), (x1 - .3, y0 - e, zw + rise * .40), .05, wood)
        box(x0 - .035, dy - .17, 0, x0 + .02, dy + .17, 1.04, door)
    for s in (-1, 1): beam((x0 - .03, dy + s * .19, 0), (x0 - .03, dy + s * .19, 1.08), .06, wood)
    beam((x0 - .03, dy - .22, 1.07), (x0 - .03, dy + .22, 1.07), .07, wood)
    box(x0 - .24, dy - .24, 0, x0 - .03, dy + .24, .06, stone)
    window('x', x0, .3, .76, .14, wood, dark); window('y', y0, mid, .74, .15, wood, dark)
    if stage == 2: return
    thatch_roof(x0, y0, x1, y1, zw + .06, rise, .13, 'y', rng)
    cx, cy = mid + .28, .38                                   # chimney
    for k in range(7):
        w = .15; z = 1.51 + k * .125
        for sx in (-1, 1):
            for sy in (-1, 1): box(cx + sx * w / 2 - .07 + rng.uniform(-.01, .01), cy + sy * w / 2 - .07, z, cx + sx * w / 2 + .07, cy + sy * w / 2 + .07 + rng.uniform(-.01, .01), z + .115, stone)
    box(cx - .19, cy - .19, 2.38, cx + .19, cy + .19, 2.45, stone); box(cx - .08, cy - .08, 2.41, cx + .08, cy + .08, 2.46, dark)
    logs(0, y0 - .24, c['log'])
    cyl((x0 - .17, .5, 0), (x0 - .17, .5, .3), .11, .11, mat('barrel', ('#4a2f18', '#7a5230', '#9a6d42'), 8, (1, 1, .3)), 10)

def shingle_roof(x0, y0, x1, y1, z, rise, m, over=.12, rows=11, rng=random):
    """Gable roof of flat tiles, ridge along y."""
    mid = (x0 + x1) / 2; half = (x1 - x0) / 2 + over; low = z - rise * over / ((x1 - x0) / 2); a0, a1 = y0 - over, y1 + over; top = z + rise
    for side in (-1, 1):
        for i in range(rows):
            t0, t1 = i / rows, min(1, (i + 1.25) / rows); n = int((a1 - a0) / .155); shift = .5 * (i % 2)
            for j in range(-1, n + 1):
                u0, u1 = (max(a0, min(a1, a0 + (a1 - a0) * (j + shift + k) / n)) for k in (0, .94))
                if u1 - u0 < .02: continue
                d = rng.uniform(-.008, .012); w0, w1 = mid + side * half * (1 - t0), mid + side * half * (1 - t1); h0, h1 = low + (top - low) * t0, low + (top - low) * t1
                mesh('tile', [(w0, u0, h0 + .06 + d), (w0, u1, h0 + .06 + d), (w1, u1, h1 + .025), (w1, u0, h1 + .025), (w0, u0, h0), (w0, u1, h0), (w1, u1, h1 - .03), (w1, u0, h1 - .03)],
                     [(0, 1, 2, 3), (0, 4, 5, 1), (0, 3, 7, 4), (1, 5, 6, 2), (7, 6, 5, 4)], m).data.validate()
    n = int((a1 - a0) / .2)
    for j in range(n): cyl((mid, a0 + (a1 - a0) * j / n, top + .04), (mid, a0 + (a1 - a0) * (j + .93) / n, top + .04), .06, .06, m, 8)

def ashlar(x0, y0, x1, y1, z0, z1, m, rng, course=.17, length=.34):
    """Block of cut stones, drawn on the two walls that show."""
    box(x0 + .02, y0 + .02, z0, x1, y1, z1, mat('mortar', ('#5c5955', '#6d6a66', '#6d6a66'), 6, snow=False)); rows = round((z1 - z0) / course); h = (z1 - z0) / rows
    for r in range(rows):
        for a, b, f in ((x0, x1, 0), (y0, y1, 1)):
            u = a - (r % 2) * length / 2
            while u < b - .01:
                e = u + length * rng.uniform(.85, 1.15); s, t = max(a, u), min(b, e) - .018; u = e
                if t - s < .03: continue
                k = rng.uniform(-.008, .012)
                if f: box(x0 - k, s, z0 + r * h, x0 + .03, t, z0 + r * h + h - .018, m)
                else: box(s, y0 - k, z0 + r * h, t, y0 + .03, z0 + r * h + h - .018, m)

def hall(season='summer', seed=9):
    """City hall, 4x4 tiles. Its belfry stands over the entrance tile's side; the front-left row is a court with the old well."""
    rng = random.Random(seed); SNOW['on'] = season == 'winter'
    c = common(); plaster, wood, stone, dark, door = c['plaster'], c['wood'], c['stone'], c['dark'], c['door']
    cut = mat('cut', ('#8b8579', '#aaa395', '#c4bdab'), 5, snow_min=.55); red = mat('shinglehall', ('#6b2f22', '#8c4433', '#a8563f'), 5, snow_min=.38)
    gold = mat('gold', ('#c98f24', '#f0b838', '#ffe08a'), 2, snow=False); cloth = mat('banner', ('#22557c', '#2f6f9e', '#5c9ac0'), 3, snow=False)
    x0, x1, y0, y1 = -.8, 1.72, -1.68, 1.68; z1, z2 = 1.2, 2.15; rise = 1.55; mid = (x0 + x1) / 2; e = .012; o = .1
    box(x0 - .1, y0 - .1, 0, x1 + .1, y1 + .1, .1, stone); ashlar(x0, y0, x1, y1, .1, z1, cut, rng)
    box(x0 - o, y0 - o, z1, x1 + o, y1 + o, z2, plaster)      # upper floor, a little wider
    X0, X1, Y0, Y1 = x0 - o, x1 + o, y0 - o, y1 + o
    for j in range(11): beam((x0 - o - .05, y0 + (y1 - y0) * j / 10, z1 - .03), (x0 + .1, y0 + (y1 - y0) * j / 10, z1 - .03), .07, wood)
    for j in range(9): beam((x0 + (x1 - x0) * j / 8, y0 - o - .05, z1 - .03), (x0 + (x1 - x0) * j / 8, y0 + .1, z1 - .03), .07, wood)
    timber_wall((X0 - e, Y1), (X0 - e, Y0), z1 + .03, z2, (0, .14, .28, .42, .62, .8, 1), wood)
    timber_wall((X0, Y0 - e), (X1, Y0 - e), z1 + .03, z2, (0, .17, .39, .61, .83, 1), wood)
    beam((X1 - .02, Y0 - e, z1 + .05), (X0 + (X1 - X0) * .83, Y0 - e, z2 - .02), .044, wood)
    mesh('gable', [(X0, Y0, z2), (X1, Y0, z2), (mid, Y0, z2 + rise), (X0, Y1, z2), (X1, Y1, z2), (mid, Y1, z2 + rise)], [(0, 1, 2), (4, 3, 5)], plaster)
    beam((mid, Y0 - e, z2), (mid, Y0 - e, z2 + rise * .95), .06, wood)
    for t in (.36, .68): beam((mid - (1 - t) * 1.32, Y0 - e, z2 + rise * t), (mid + (1 - t) * 1.32, Y0 - e, z2 + rise * t), .055, wood)
    for s in (-1, 1): beam((mid + s * .9, Y0 - e, z2 + .02), (mid + s * .45, Y0 - e, z2 + rise * .36), .045, wood)
    for y in (1.2, .62): window('x', x0, y, .68, .16, wood, dark); window('x', X0, y, 1.7, .17, wood, dark)
    window('x', X0, -1.32, 1.7, .17, wood, dark); window('x', x0, -1.32, .68, .16, wood, dark)
    for x in (mid - .8, mid, mid + .8): window('y', y0, x, .68, .16, wood, dark); window('y', Y0, x, 1.7, .17, wood, dark)
    window('y', Y0, mid + .0, z2 + rise * .2 + .06, .14, wood, dark)
    shingle_roof(X0, Y0, X1, Y1, z2 + .07, rise, red, .13, 12, rng)
    # belfry: the door below, a clock, open bell floor, spire
    ty = -.5; q = .5; tx0, tx1 = x0 - .32, x0 - .32 + 2 * q; zt = 3.55
    ashlar(tx0, ty - q, tx1, ty + q, 0, zt, cut, rng, .19, .36)
    for z in (1.25, 2.5, zt): box(tx0 - .06, ty - q - .06, z, tx1 + .06, ty + q + .06, z + .08, stone)
    box(tx0 - .03, ty - .22, 0, tx0 + .02, ty + .22, 1.06, door); beam((tx0 - .045, ty, 0), (tx0 - .045, ty, 1.06), .025, dark)
    for s in (-1, 1): box(tx0 - .07, ty + s * .27 - .06, 0, tx0 + .02, ty + s * .27 + .06, 1.1, stone)
    box(tx0 - .08, ty - .34, 1.07, tx0 + .02, ty + .34, 1.19, stone)
    for k in range(2): box(tx0 - .2 + k * .1, ty - .4 + k * .06, 0, tx0, ty + .4 - k * .06, .05 + k * .05, stone)
    for s in (-1, 1):                                         # banners beside the door
        b = ty + s * .68; beam((x0 - .16, b, 1.13), (x0, b, 1.13), .03, wood); box(x0 - .14, b - .11, .45, x0 - .12, b + .11, 1.12, cloth); box(x0 - .145, b - .04, .72, x0 - .12, b + .04, .86, gold)
    window('x', tx0, ty, 1.75, .15, wood, dark); window('y', ty - q, (tx0 + tx1) / 2, 1.75, .15, wood, dark)
    face = mat('clock', ('#e6dcc0', '#f3ecd6', '#fffaf0'), 3, snow=False); cxm = (tx0 + tx1) / 2
    cyl((tx0 - .05, ty, 3.02), (tx0, ty, 3.02), .33, .33, wood, 20); cyl((tx0 - .07, ty, 3.02), (tx0 - .04, ty, 3.02), .27, .27, face, 20)
    beam((tx0 - .085, ty, 3.02), (tx0 - .085, ty, 3.22), .04, dark); beam((tx0 - .085, ty, 3.02), (tx0 - .085, ty - .14, 2.96), .04, dark)
    cyl((cxm, ty - q - .05, 3.02), (cxm, ty - q, 3.02), .33, .33, wood, 20); cyl((cxm, ty - q - .07, 3.02), (cxm, ty - q - .04, 3.02), .27, .27, face, 20)
    beam((cxm, ty - q - .085, 3.02), (cxm, ty - q - .085, 3.22), .04, dark); beam((cxm, ty - q - .085, 3.02), (cxm + .14, ty - q - .085, 2.96), .04, dark)
    zb = zt + .08; h = .62
    for sx in (-1, 1):
        for sy in (-1, 1): beam((cxm + sx * (q - .07), ty + sy * (q - .07), zb), (cxm + sx * (q - .07), ty + sy * (q - .07), zb + h), .1, wood)
    for s in (-1, 1): beam((tx0 + .05, ty + s * (q - .07), zb + .2), (tx1 - .05, ty + s * (q - .07), zb + .2), .04, wood); beam((cxm + s * (q - .07), ty - q + .05, zb + .2), (cxm + s * (q - .07), ty + q - .05, zb + .2), .04, wood)
    cyl((cxm, ty, zb + .22), (cxm, ty, zb + .5), .19, .09, gold, 12); beam((cxm, ty - q, zb + h - .05), (cxm, ty + q, zb + h - .05), .07, wood)
    for k in range(8):
        r0 = (q + .16) * (1 - k / 8) ; r1 = (q + .16) * (1 - (k + 1) / 8) + .015; za = zb + h + k * .155
        v = [(cxm + sx * r, ty + sy * r, z) for r, z in ((r0 + .02, za), (r1, za + .175)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        mesh('spire', v, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (3, 2, 1, 0), (4, 5, 6, 7)], red); n = max(1, 8 - k)
        for j in range(n):                                   # flat tiles on the two sides that show
            t0, t1 = (-1 + 2 * (j + g) / n for g in (.03, .95)); d = .02 + rng.uniform(0, .012); R0, R1 = r0 + .02, r1 + .01
            mesh('st', [(cxm - R0 - d, ty + R0 * t0, za), (cxm - R0 - d, ty + R0 * t1, za), (cxm - R1 - .004, ty + R1 * t1, za + .16), (cxm - R1 - .004, ty + R1 * t0, za + .16)], [(0, 3, 2, 1)], red)
            mesh('st', [(cxm + R0 * t0, ty - R0 - d, za), (cxm + R0 * t1, ty - R0 - d, za), (cxm + R1 * t1, ty - R1 - .004, za + .16), (cxm + R1 * t0, ty - R1 - .004, za + .16)], [(0, 1, 2, 3)], red)
    zp = zb + h + 1.24; cyl((cxm, ty, zp - .05), (cxm, ty, zp + .5), .022, .016, wood, 6); ball((cxm, ty, zp + .5), .045, gold, 2)
    for k in range(6): box(cxm - .012, ty - .07 * (k + 1), zp + .2 + .02 * k, cxm + .012, ty - .07 * k, zp + .44 - .012 * k, cloth)
    # the old well in the court
    wx, wy = -1.42, 1.1; water = mat('well', ('#1d3f5c', '#2f6f96', '#4a92b8'), 3, snow=False)
    for j in range(10):
        a, b = j * math.pi / 5, (j + .9) * math.pi / 5; m1 = [(wx + math.cos(t) * r, wy + math.sin(t) * r, z) for z in (0, .3) for t, r in ((a, .2), (a, .32), (b, .32), (b, .2))]
        mesh('ring', m1, [(4, 5, 6, 7), (1, 2, 6, 5), (0, 4, 7, 3), (0, 1, 5, 4), (2, 3, 7, 6)], stone)
    cyl((wx, wy, 0), (wx, wy, .2), .21, .21, water, 12)
    for s in (-1, 1): beam((wx, wy + s * .28, .2), (wx, wy + s * .28, .82), .05, wood)
    for s in (-1, 1): mesh('wr', [(wx, wy - .42, 1.02), (wx, wy + .42, 1.02), (wx + s * .34, wy + .42, .78), (wx + s * .34, wy - .42, .78)], [(0, 1, 2, 3), (3, 2, 1, 0)], red)
    # planters and a bench, so that the court is lived in
    green = mat('hedge', ('#2a5a35', '#3f7d3f', '#6ba74e'), 7, snow_min=.42); red2 = mat('flower', ('#c4163a', '#e83350', '#ff7a80'), 1, snow=False)
    for y in (-1.5, .22):
        box(x0 - .34, y - .13, 0, x0 - .12, y + .13, .14, wood); ball((x0 - .23, y, .2), (.13, .15, .1), green, 2, rough=.3)
        for _ in range(5): ball((x0 - .28 + rng.uniform(-.06, .06), y + rng.uniform(-.1, .1), .28), .028, red2, 1)

def sack(x, y, z, m, r=.12, lean=0):
    ball((x, y, z + r * .95), (r, r * .85, r * 1.15), m, 2, rough=.12, seed=x * 9 + y); cyl((x, y, z + r * 1.95), (x + lean, y, z + r * 2.4), r * .28, r * .45, m, 7)

def granary(season='summer', seed=12, stage=None):
    """3x3 tiles. A plank store on stone feet, away from damp and mice, with a loading ramp on the entrance tile."""
    rng = random.Random(seed); SNOW['on'] = season == 'winter'
    c = common(); stone, wood, dark = c['stone'], c['wood'], c['dark']
    plank = [mat(f'plank{i}', p, 7, (1, 1, .35), snow=False) for i, p in enumerate((('#7d5a3a', '#a07850', '#bd9468'), ('#735234', '#946c47', '#b0875c'), ('#896443', '#ad845a', '#c79f72')))]
    shake = mat('shake', ('#5e4c3b', '#7e6a54', '#a08b70'), 6, snow_min=.38); burlap = mat('burlap', ('#a5854f', '#c9a76c', '#e3c892'), 6, snow=False); straw = mat('strawload', ('#bf9650', '#dcbb74', '#f2d894'), 9, snow=False)
    x0, x1, y0, y1 = -.42, 1.3, -1.28, 1.28; zf, zw = .4, 1.75; rise = 1.35; mid = (x0 + x1) / 2
    if stage is not None:
        plot(-.62, -1.3, 1.32, 1.3, c, rng); logs(.0, -1.62, c['log'], 6, 3, .24)
        for j in range(5): beam((-1.0 + j * .1, .55, .05 + .0 * j), (-1.0 + j * .1, 1.25, .05), .07, c['raw'])
        wood = c['raw']
    for x in (x0 + .1, mid, x1 - .1):                         # mushroom stones
        for y in (y0 + .1, y0 / 2, 0, y1 / 2, y1 - .1): cyl((x, y, 0), (x, y, zf - .1), .13, .08, stone, 8); cyl((x, y, zf - .12), (x, y, zf - .03), .17, .13, stone, 8)
    if stage == 0: return
    for y in (y0 + .1, 0, y1 - .1): beam((x0, y, zf), (x1, y, zf), .09, wood)
    box(x0 - .05, y0 - .05, zf, x1 + .05, y1 + .05, zf + .08, wood)
    posts_y = [y0 + (y1 - y0) * k / 4 for k in range(5)]; posts_x = [x0 + (x1 - x0) * k / 3 for k in range(4)]
    if stage != 1:
        n = round((y1 - y0) / .16)
        for j in range(n):
            a = y0 + (y1 - y0) * j / n; box(x0 + rng.uniform(-.012, .006), a, zf + .08, x0 + .06, a + (y1 - y0) / n - .012, zw, plank[rng.randrange(3)])
        n = round((x1 - x0) / .16)
        for j in range(n):
            a = x0 + (x1 - x0) * j / n; b_ = a + (x1 - x0) / n - .012; t = 1 - abs((a + b_) / 2 - mid) / ((x1 - x0) / 2)
            box(a, y0 + rng.uniform(-.012, .006), zf + .08, b_, y0 + .06, zw + (rise * t * .98 if stage is None else 0), plank[rng.randrange(3)])
        box(x0 + .03, y0 + .03, zf + .06, x1, y1, zw, dark)
    e = .03
    for y in posts_y: beam((x0 - e, y, zf + .05), (x0 - e, y, zw), .075, wood)
    for x in posts_x: beam((x, y0 - e, zf + .05), (x, y0 - e, zw), .075, wood)
    for z in (zf + .1, zw): beam((x0 - e, y0, z), (x0 - e, y1, z), .075, wood); beam((x0, y0 - e, z), (x1, y0 - e, z), .075, wood)
    for a, b_ in ((0, 1), (4, 3)): beam((x0 - e, posts_y[a], zf + .1), (x0 - e, posts_y[b_], zw - .03), .055, wood)
    beam((posts_x[0], y0 - e, zf + .1), (posts_x[1], y0 - e, zw - .03), .055, wood); beam((posts_x[3], y0 - e, zf + .1), (posts_x[2], y0 - e, zw - .03), .055, wood)
    if stage == 1:
        for y in posts_y: beam((x1, y, zf + .05), (x1, y, zw), .075, wood)
        beam((x1, y0, zw), (x1, y1, zw), .075, wood); beam((x0, y1, zw), (x1, y1, zw), .075, wood)
        for x in posts_x: beam((x, y1, zf), (x, y1, zw), .075, wood)
        return
    if stage == 2:
        for j in range(8):
            y = y0 + (y1 - y0) * j / 7
            for s_ in (x0 - .12, x1 + .12): beam((s_, y, zw - .14), (mid, y, zw + rise), .055, wood)
        beam((mid, y0 - .1, zw + rise + .02), (mid, y1 + .1, zw + rise + .02), .07, wood)
        for t in (.28, .56, .82): [beam((mid + k * .98 * (1 - t), y0, zw + rise * t), (mid + k * .98 * (1 - t), y1, zw + rise * t), .035, wood) for k in (-1, 1)]
    # double door and ramp
    box(x0 - .05, -.32, zf + .1, x0 + .02, .32, zf + 1.12, c['door'] if stage is None else dark)
    for k in (-1, 0, 1): beam((x0 - .06, k * .33, zf + .08), (x0 - .06, k * .33, zf + 1.16), .06 if k else .03, c['wood'])
    beam((x0 - .06, -.38, zf + 1.15), (x0 - .06, .38, zf + 1.15), .08, c['wood'])
    if stage is None:
        for k in (-1, 1): beam((x0 - .065, k * .29, zf + .2), (x0 - .065, k * .04, zf + 1.02), .04, c['wood'])
    for j in range(7):                                        # ramp of planks on the entrance tile
        t0, t1 = j / 7, (j + .9) / 7; X = lambda t: x0 - .82 + .78 * t; Z = lambda t: .04 + (zf + .06) * t
        mesh('ramp', [(X(t0), -.34, Z(t0)), (X(t1), -.34, Z(t1)), (X(t1), .34, Z(t1)), (X(t0), .34, Z(t0)), (X(t0), -.34, Z(t0) - .05), (X(t1), -.34, Z(t1) - .05), (X(t1), .34, Z(t1) - .05), (X(t0), .34, Z(t0) - .05)],
             [(0, 1, 2, 3), (0, 4, 5, 1), (0, 3, 7, 4), (3, 2, 6, 7)], plank[j % 3] if stage is None else c['raw'])
    for k in (-1, 1): beam((x0 - .82, k * .34, .02), (x0 - .04, k * .34, zf + .04), .06, wood)
    if stage == 2: return
    shingle_roof(x0, y0, x1, y1, zw + .1, rise, shake, .2, 11, rng)
    # hoist under the gable, a hatch, sacks
    box(mid - .2, y0 - .05, zw + .12, mid + .2, y0 + .02, zw + .62, dark); [beam((mid + k * .22, y0 - .06, zw + .1), (mid + k * .22, y0 - .06, zw + .66), .05, c['wood']) for k in (-1, 1)]; beam((mid - .25, y0 - .06, zw + .66), (mid + .25, y0 - .06, zw + .66), .05, c['wood']); beam((mid - .25, y0 - .06, zw + .1), (mid + .25, y0 - .06, zw + .1), .05, c['wood'])
    beam((mid, y0 + .1, zw + .9), (mid, y0 - .5, zw + .9), .08, c['wood']); cyl((mid, y0 - .44, zw + .9), (mid, y0 - .44, zw - .12), .014, .014, burlap, 5); sack(mid, y0 - .44, zw - .42, burlap, .13)
    for x, y, z in ((-.78, .66, 0), (-.66, .93, 0), (-.95, .9, 0), (-.8, .8, .2), (-.7, -.62, 0), (-.92, -.72, 0)): sack(x, y, z, burlap, .125, rng.uniform(-.04, .04))
    cyl((-.72, -1.05, 0), (-.72, -1.05, .34), .15, .15, mat('barrel', ('#4a2f18', '#7a5230', '#9a6d42'), 8, (1, 1, .3)), 12)
    box(-.86, 1.1, 0, -.52, 1.42, .06, wood); ball((-.69, 1.24, .1), (.19, .17, .13), straw, 2, rough=.35)

def field_site(season='summer', seed=3):
    """3x3 tiles of land being cleared for a field: stakes, first furrows, tools."""
    rng = random.Random(seed); SNOW['on'] = season == 'winter'; c = common(); plot(-1.36, -1.36, 1.36, 1.36, c, rng)
    for x in range(5):
        for j in range(9):
            if rng.random() < .82 - .14 * x: ball((-1.1 + x * .5, -1.2 + j * .3, .02), (.13, .17, .07), c['earth'], 1, rough=.3, seed=x + j)
    logs(.5, .9, c['log'], 5, 2, .3)
    for k in range(7): ball((1 + rng.uniform(-.16, .16), -.9 + rng.uniform(-.2, .2), .06 + .06 * (k > 4)), .09, c['stone'], 1)
    beam((.1, -.3, 0), (.1, -.3, .72), .035, c['raw']); box(-.0, -.34, .0, .2, -.26, .12, c['dark'])

def scarecrow(season='summer', seed=1):
    """Stands in the middle of a field."""
    rng = random.Random(seed); SNOW['on'] = season == 'winter'; c = common(); shirt = mat('scare', ('#2f4f6e', '#44708f', '#6a94ad'), 4); straw = mat('strawload', ('#bf9650', '#dcbb74', '#f2d894'), 9, snow=False)
    beam((0, 0, 0), (0, 0, 1.0), .05, c['wood']); beam((.0, -.4, .72), (0, .4, .72), .045, c['wood'])
    cyl((0, 0, .42), (0, 0, .78), .15, .1, shirt, 9)
    for s in (-1, 1): cyl((0, s * .08, .72), (0, s * .32, .7), .065, .075, shirt, 8); [cyl((0, s * .32, .7), (rng.uniform(-.05, .05), s * .44, .68 + rng.uniform(-.06, .06)), .02, .008, straw, 4) for _ in range(5)]
    ball((0, 0, .92), .115, mat('burlap', ('#a5854f', '#c9a76c', '#e3c892'), 6, snow=False), 2); cyl((0, 0, .98), (0, 0, 1.0), .22, .21, straw, 12); cyl((0, 0, .99), (0, 0, 1.17), .12, .05, straw, 10)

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
    box(X - .8, X - .22, 0, X - .5, X + .22, 1.1, stone); box(X - .83, X - .17, 0, X - .66, X + .17, 1.02, door)   # a small porch, as the wall leans back
    for s in (-1, 1): beam((X - .82, X + s * .2, 0), (X - .82, X + s * .2, 1.08), .06, wood)
    beam((X - .82, X - .23, 1.07), (X - .82, X + .23, 1.07), .07, wood)
    box(X - .64, X - .1, 1.2, X - .55, X + .1, 1.42, dark)
    hub = Vector((X - .78, X, 2.0)); cyl((X - .3, X, 2.05), hub + d * .06, .06, .06, wood, 8)
    for k in range(4):
        a = math.radians(angle + 90 * k); u = Vector((0, math.cos(a), math.sin(a))); v = Vector((0, -math.sin(a), math.cos(a))); L = 1.18
        beam(hub, hub + u * L, .05, wood)
        o = mesh('sail', [hub + u * .25 + v * .02, hub + u * L + v * .02, hub + u * L + v * .3, hub + u * .25 + v * .3], [(0, 1, 2, 3)], cloth)
        for t in (.25, .48, .71, .94, 1.17): beam(hub + u * t + d * .015, hub + u * t + v * .31 + d * .015, .028, wood)
        beam(hub + u * .25 + v * .3 + d * .015, hub + u * L + v * .3 + d * .015, .028, wood)

def crenels(x0, y0, x1, y1, z, m, step=.22, h=.16, w=.1):
    """Battlements on the four sides."""
    for a, b_, f in ((x0, x1, lambda u, k: (u, k)), (y0, y1, None)):
        n = max(2, round((b_ - a) / step)); d = (b_ - a) / (n - .45)
        for i in range(n):
            u = a + i * d; v = u + d * .55
            if f: box(u, y0, z, v, y0 + w, z + h, m); box(u, y1 - w, z, v, y1, z + h, m)
            elif 0 < i < n - 1: box(x0, u, z, x0 + w, v, z + h, m); box(x1 - w, u, z, x1, v, z + h, m)

def barracks(season='summer', seed=14):
    """3x3 tiles. A stone hall with a watchtower at the back corner, a yard with a training dummy in front."""
    rng = random.Random(seed); SNOW['on'] = season == 'winter'; c = common(); wood, stone, dark = c['wood'], c['stone'], c['dark']
    cut = mat('cutb', ('#77736b', '#969084', '#b0a999'), 5, snow_min=.55); slate = mat('slate', ('#3f5560', '#587078', '#7d9298'), 6, snow_min=.38)
    red = mat('bannerred', ('#8c2f2a', '#b5443a', '#d0604f'), 3, snow=False); gold = mat('gold', ('#c98f24', '#f0b838', '#ffe08a'), 2, snow=False); iron = mat('ironb', ('#6f7a80', '#98a4aa', '#d0d8dc'), 3, snow=False); straw = mat('strawload', ('#bf9650', '#dcbb74', '#f2d894'), 9, snow=False)
    x0, x1, y0, y1 = -.45, 1.3, -1.3, .75; zw = 1.3; rise = 1.05; mid = (x0 + x1) / 2
    box(x0 - .06, y0 - .06, 0, x1 + .06, y1 + .06, .1, stone); ashlar(x0, y0, x1, y1, .1, zw, cut, rng)
    mesh('gable', [(x0, y0, zw), (x1, y0, zw), (mid, y0, zw + rise), (x0, y1, zw), (x1, y1, zw), (mid, y1, zw + rise)], [(0, 1, 2), (4, 3, 5)], c['plaster'])
    e = .012; beam((x0, y0 - e, zw), (x1, y0 - e, zw), .06, wood); beam((mid, y0 - e, zw), (mid, y0 - e, zw + rise * .92), .055, wood); beam((x0 + .32, y0 - e, zw + rise * .38), (x1 - .32, y0 - e, zw + rise * .38), .05, wood)
    for k in (-1, 1): beam((mid + k * .62, y0 - e, zw), (mid + k * .1, y0 - e, zw + rise * .6), .045, wood)
    shingle_roof(x0, y0, x1, y1, zw + .07, rise, slate, .13, 9, rng)
    box(x0 - .05, -.24, 0, x0 + .02, .24, 1.05, c['door']); beam((x0 - .06, 0, 0), (x0 - .06, 0, 1.05), .025, dark)
    for k in (-1, 1): box(x0 - .08, k * .3 - .06, 0, x0 + .02, k * .3 + .06, 1.08, stone)
    box(x0 - .09, -.37, 1.06, x0 + .02, .37, 1.18, stone); box(x0 - .2, -.34, 0, x0 - .04, .34, .05, stone)
    for z in (.3, .62): beam((x0 - .062, -.23, z), (x0 - .062, .23, z), .035, iron)
    for y in (-.95, -.6): window('x', x0, y, .72, .1, wood, dark, bars=(-1, 1))
    for x in (mid - .5, mid + .5): window('y', y0, x, .72, .11, wood, dark, bars=(-1, 1))
    def shield(x, y, z, face):
        p = (lambda d, u, h: (x - d, y + u, z + h)) if face == 'x' else (lambda d, u, h: (x + u, y - d, z + h))
        out = [(-.13, .14), (.13, .14), (.13, 0), (0, -.17), (-.13, 0)]; i = [(a * .72, b * .72) for a, b in out]
        mesh('sh', [p(.045, *q) for q in out], [(0, 1, 2, 3, 4)], iron); mesh('sh', [p(.06, *q) for q in i], [(0, 1, 2, 3, 4)], red)
    shield(mid, y0, .82, 'y'); shield(mid, y0, zw + .2, 'y')
    # watchtower
    tx0, tx1, ty0, ty1 = -.62, .3, .5, 1.42; zt = 2.75; ashlar(tx0, ty0, tx1, ty1, 0, zt, cut, rng, .19, .34)
    box(tx0 - .09, ty0 - .09, zt, tx1 + .09, ty1 + .09, zt + .14, stone); crenels(tx0 - .09, ty0 - .09, tx1 + .09, ty1 + .09, zt + .14, stone, .25, .19, .11); box(tx0 - .02, ty0 - .02, 1.42, tx1 + .02, ty1 + .02, 1.5, stone)
    tc = ((tx0 + tx1) / 2, (ty0 + ty1) / 2)
    for z in (.85, 2.05): box(tx0 - .012, tc[1] - .045, z, tx0 + .02, tc[1] + .045, z + .34, dark)
    box(tc[0] - .045, ty0 - .012, 2.05, tc[0] + .045, ty0 + .02, 2.39, dark)
    box(tx0 - .06, tc[1] - .19, 1.72, tx0 - .035, tc[1] + .19, 1.76, wood)
    cyl((*tc, zt), (*tc, zt + 1.15), .025, .018, wood, 6); ball((*tc, zt + 1.16), .04, gold, 2)
    for k in range(7): box(tc[0] - .012, tc[1] - .075 * (k + 1), zt + .74 + .015 * k, tc[0] + .012, tc[1] - .075 * k, zt + 1.08 - .012 * k, red)
    for y in (-.42, .42): box(x0 - .07, y - .1, .42, x0 - .05, y + .1, 1.12, red); box(x0 - .075, y - .035, .75, x0 - .05, y + .035, .86, gold); beam((x0 - .06, y - .13, 1.13), (x0 - .06, y + .13, 1.13), .03, wood)
    # yard: dummy, weapon rack, chopping block with a helmet
    dx, dy = -1.1, .98; beam((dx, dy, 0), (dx, dy, .8), .05, wood); beam((dx, dy - .27, .56), (dx, dy + .27, .56), .045, wood); cyl((dx, dy, .3), (dx, dy, .68), .12, .11, straw, 9); ball((dx, dy, .8), .09, straw, 2)
    mesh('tgt', [(dx - .13, dy - .07, .42), (dx - .13, dy + .07, .42), (dx - .13, dy + .07, .56), (dx - .13, dy - .07, .56)], [(0, 1, 2, 3)], red)
    for y in (-1.25, -.78): beam((-.98, y, 0), (-.98, y, .5), .05, wood)
    beam((-.98, -1.3, .44), (-.98, -.73, .44), .045, wood)
    for k in range(4): y = -1.18 + k * .115; cyl((-1.1, y, 0), (-.96, y, .86), .014, .014, wood, 5); cyl((-.96, y, .86), (-.94, y, .98), .03, .003, iron, 5)
    cyl((-.75, 1.22, 0), (-.75, 1.22, .16), .13, .13, c['log'], 9)

VILLAGERS = {                                                 # shirt, hair, skirt or None, beard
    'red': (('#7d2f2a', '#a3473c', '#c4695a'), ('#5a3015', '#7d451f', '#9c5b2b'), None, True),
    'blue': (('#2f4f6e', '#44708f', '#6a94ad'), ('#2c1c12', '#3d2819', '#5a3a22'), None, False),
    'cream': (('#a08a63', '#c9b489', '#e4d4ac'), ('#9a6a20', '#c98f34', '#e8b85a'), ('#5c3d22', '#7a5533', '#96704a'), False),
    'sky': (('#4b75a0', '#6a94ad', '#a0bccc'), ('#6b2f1a', '#94452a', '#b8623d'), ('#a08a63', '#c9b489', '#e4d4ac'), False)}
POSES = {'idle': 1, 'walk': 8, 'chop': 4, 'build': 4, 'pick': 4}   # frames of each
STRIDE = .24                                                  # tiles a foot swings to each side. Four of them pass in the 8 frames of a walk: WalkFramesPerTile in VillagerView.cs

def villager(kind='red', pose='walk', frame=0, heading=0):
    """0.88 tile high (1.75 m), head a little large so that it reads at 34 px. heading: degrees on the grid, 0 = towards +x."""
    SNOW['on'] = False; shirt, hair_c, skirt, beard = VILLAGERS[kind]; flat = dict(snow=False, per_object=False)
    skin = mat('skin', ('#d89a6c', '#eeb98a', '#f8cfa4'), 2, **flat); sh = mat('shirt', shirt, 3, **flat); pant = mat('pant', ('#4a3a2a', '#66513a', '#7d664a'), 3, **flat)
    boot = mat('boot', ('#2c1c12', '#3d2819', '#4a3222'), 2, **flat); hair = mat('hair', hair_c, 5, **flat); belt = mat('belt', ('#33200f', '#33200f', '#4a3018'), 2, **flat)
    eye = mat('eye', ('#1c1310', '#1c1310', '#1c1310'), 2, **flat); handle = mat('handle', ('#6b4a2c', '#8a6440', '#a87c50'), 5, **flat); iron = mat('iron', ('#6f7a80', '#98a4aa', '#d0d8dc'), 3, **flat)
    h = math.radians(heading); f = Vector((math.cos(h), math.sin(h), 0)); s = Vector((-math.sin(h), math.cos(h), 0)); up = Vector((0, 0, 1))
    walk = pose == 'walk'; t = frame / 8 * 2 * math.pi; a = math.sin(t) if walk else 0; bob = .035 * abs(math.cos(t)) - .02 if walk else 0
    crouch, lean = {'pick': (.13, .15), 'chop': (.03, (.0, .03, .1, .06)[frame % 4]), 'build': (.02, .05)}.get(pose, (0, .03 if walk else 0))
    hip = up * (.34 + bob - crouch) - f * crouch * .35; chest = hip + up * .27 + f * lean; neck = chest + up * .05 + f * lean * .3
    for side in (1, -1):
        p = hip + s * .062 * side; lift = max(0, math.cos(t) * side) * .09 if walk else 0; step = a * side * STRIDE if walk else {'chop': .07 * side, 'build': .05 * side, 'pick': .06 * side}.get(pose, 0)
        foot = s * .062 * side + f * step + up * (.045 + lift); knee = (p + foot) / 2 + f * (.035 + lift * .6 + crouch * .8)
        cyl(p, knee, .062, .052, pant, 8); cyl(knee, foot, .052, .042, pant, 8); ball(foot + f * .03, (.055, .055, .042), boot, 2)
        shd = chest + s * .125 * side
        if pose in ('chop', 'build') and (pose == 'chop' or side == 1):   # both hands on the axe, one on the hammer
            an = math.radians({'chop': (100, 60, -28, 5), 'build': (75, 35, -12, 25)}[pose][frame]); d = f * math.cos(an) + up * math.sin(an); hand = chest + d * .24 + (s * .02 * side if pose == 'chop' else s * .08)
            if side == 1:
                L = .34 if pose == 'chop' else .2; end = hand + d * L; beam(hand - d * .08, end, .034, handle); n = (up * math.cos(an) - f * math.sin(an))
                if pose == 'chop': beam(end - d * .03 - n * .12, end - d * .03 + n * .025, .075, iron, .03)
                else: beam(end - n * .085, end + n * .06, .07, iron)
        elif pose == 'pick': hand = chest + f * (.15 + .05 * math.sin(frame * math.pi / 2 + side)) - up * (.16 + .06 * math.sin(frame * math.pi / 2 + side * 1.2)) + s * .02 * side
        else: hand = shd - up * .22 - f * a * side * .16 + s * .03 * side
        el = (shd + hand) / 2 - f * .025 - (up * .03 if pose != 'walk' else up * 0)
        cyl(shd, el, .047, .042, sh, 8); cyl(el, hand, .042, .034, sh, 8); ball(hand, .04, skin, 2); ball(shd, .052, sh, 2)
    if skirt: cyl(hip - up * (.2 - crouch) + f * a * .0, hip + up * .06, .17, .1, mat('skirt', skirt, 3, **flat), 14)
    else: cyl(hip - up * .07, hip + up * .06, .135, .105, sh, 12)
    cyl(hip + up * .05, hip + up * .09 + f * lean * .2, .11, .11, belt, 12); cyl(hip + up * .08 + f * lean * .2, chest + up * .03, .108, .128, sh, 12); ball(chest + up * .02, (.125, .125, .06), sh, 2)
    head = chest + up * .155 + f * (.012 + lean * .5); ball(head, .122, skin, 3)
    ball(head + up * .052 - f * .045, .124, hair, 3)
    if skirt: ball(head - up * .05 - f * .085, (.085, .085, .13), hair, 2)
    if beard: ball(head - up * .065 + f * .045, (.085, .085, .07), hair, 2)
    for side in (1, -1): ball(head + f * .108 + s * .048 * side - up * .002, .027, eye, 1)
    ball(head + f * .122 - up * .03, .018, skin, 1)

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
