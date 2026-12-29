"""Shared kit: one camera, one sun, one scale for every sprite. 1 Blender unit = 1 tile side (2 m).
Axes match the game grid: low x and low y face the camera. Front-left face is x=min, front-right face is y=min."""
import bpy, math, random
from mathutils import Vector, noise

TILE_PX = 64                       # width of the tile diamond in the final sprite
UNIT_PX = TILE_PX / math.sqrt(2)   # screen pixels per tile side
SQ2 = math.sqrt(2)

def reset(samples=24):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = samples
    s.cycles.use_denoising = False; s.cycles.max_bounces = 3
    s.cycles.use_adaptive_sampling = True
    s.render.film_transparent = True
    s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'
    s.view_settings.view_transform = 'Standard'
    s.render.use_persistent_data = True
    w = bpy.data.worlds.new('w'); s.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.62, .74, 1, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = .75
    sun = bpy.data.lights.new('sun', 'SUN'); sun.energy = 3.6; sun.color = (1, .93, .78); sun.angle = .03
    o = bpy.data.objects.new('sun', sun); s.collection.objects.link(o)
    # from screen left, slightly towards the viewer, 57 degrees up
    d = Vector((-1, .55, 1.75)).normalized(); o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
    c = bpy.data.cameras.new('cam'); c.type = 'ORTHO'
    co = bpy.data.objects.new('cam', c); s.collection.objects.link(co); s.camera = co
    d = Vector((-1, -1, SQ2 * math.tan(math.radians(30)))).normalized()
    co.location = d * 40; co.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
    c.clip_end = 100

def render(path, w, h, below, ss=4, shadow=True, plane=6):
    """w,h: sprite size in final px. below: px between the sprite bottom and the footprint centre (the pivot)."""
    s = bpy.context.scene
    s.render.resolution_x = w * ss; s.render.resolution_y = h * ss; s.render.resolution_percentage = 100
    c = s.camera; big = max(w, h)
    c.data.ortho_scale = big / UNIT_PX
    c.data.shift_y = (h / 2 - below) / big
    if shadow and 'catch' not in bpy.data.objects:
        bpy.ops.mesh.primitive_plane_add(size=plane * 2); p = bpy.context.object; p.name = 'catch'; p.is_shadow_catcher = True
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)

# ---------- materials ----------
def lin(h):
    h = h.lstrip('#'); f = lambda v: v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4
    return tuple(f(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4)) + (1,)

SNOW = {'on': False}
def mat(name, cols, scale=6, stretch=(1, 1, 1), snow=True, per_object=True, translucent=False, snow_min=.45, coord='Object', wave=None):
    """cols: dark, mid, light. Noise picks between them. Snow covers what faces up when SNOW is on."""
    key = f'{name}_{SNOW["on"]}'
    if key in bpy.data.materials: return bpy.data.materials[key]
    m = bpy.data.materials.new(key); m.use_nodes = True
    nt = m.node_tree; n = nt.nodes; l = nt.links; b = n['Principled BSDF']; b.inputs['Roughness'].default_value = 1
    b.inputs['Specular IOR Level'].default_value = 0
    tc = n.new('ShaderNodeTexCoord'); mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = stretch
    l.new(tc.outputs[coord], mp.inputs[0])
    if wave:
        t = n.new('ShaderNodeTexWave'); t.bands_direction = wave; t.inputs['Scale'].default_value = scale; t.inputs['Distortion'].default_value = 1.5
        fac = t.outputs['Fac']
    else:
        t = n.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = scale; t.inputs['Detail'].default_value = 3
        fac = t.outputs[0]
    l.new(mp.outputs[0], t.inputs[0])
    if per_object:
        oi = n.new('ShaderNodeObjectInfo'); a = n.new('ShaderNodeMath'); a.operation = 'MULTIPLY_ADD'
        l.new(oi.outputs['Random'], a.inputs[0]); a.inputs[1].default_value = .24
        su = n.new('ShaderNodeMath'); su.operation = 'SUBTRACT'; l.new(fac, su.inputs[0]); su.inputs[1].default_value = .12
        l.new(su.outputs[0], a.inputs[2]); fac = a.outputs[0]
    r = n.new('ShaderNodeValToRGB'); l.new(fac, r.inputs[0]); e = r.color_ramp.elements
    e[0].position = .33; e[0].color = lin(cols[0]); e[1].position = .68; e[1].color = lin(cols[-1])
    if len(cols) == 3: x = e.new(.5); x.color = lin(cols[1])
    col = r.outputs[0]
    if snow and SNOW['on']:
        g = n.new('ShaderNodeNewGeometry'); sp = n.new('ShaderNodeSeparateXYZ'); l.new(g.outputs['Normal'], sp.inputs[0])
        ns = n.new('ShaderNodeTexNoise'); ns.inputs['Scale'].default_value = 5; l.new(tc.outputs['Object'], ns.inputs[0])
        ad = n.new('ShaderNodeMath'); ad.operation = 'MULTIPLY_ADD'; l.new(ns.outputs[0], ad.inputs[0]); ad.inputs[1].default_value = .5; l.new(sp.outputs[2], ad.inputs[2])
        gt = n.new('ShaderNodeMath'); gt.operation = 'GREATER_THAN'; l.new(ad.outputs[0], gt.inputs[0]); gt.inputs[1].default_value = snow_min + .25
        mx = n.new('ShaderNodeMix'); mx.data_type = 'RGBA'; l.new(gt.outputs[0], mx.inputs['Factor']); l.new(col, mx.inputs[6]); mx.inputs[7].default_value = lin('#eef4fb')
        col = mx.outputs[2]
    l.new(col, b.inputs['Base Color'])
    return m

# ---------- geometry ----------
def mesh(name, verts, faces, m):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); me.materials.append(m); return o

def box(x0, y0, z0, x1, y1, z1, m, name='box'):
    v = [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
    return mesh(name, v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m)

def beam(a, b, w, m, h=None):
    """Square beam between two points."""
    a, b = Vector(a), Vector(b); d = b - a; o = box(-w / 2, -(h or w) / 2, 0, w / 2, (h or w) / 2, d.length, m, 'beam')
    o.location = a; o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); return o

def cyl(a, b, r0, r1, m, seg=10):
    a, b = Vector(a), Vector(b); d = b - a
    v = [(r * math.cos(i * 2 * math.pi / seg), r * math.sin(i * 2 * math.pi / seg), z) for r, z in ((r0, 0), (r1, d.length)) for i in range(seg)]
    f = [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)] + [tuple(range(seg - 1, -1, -1)), tuple(range(seg, 2 * seg))]
    o = mesh('cyl', v, f, m); o.location = a; o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); return o

def ball(c, r, m, sub=2, squash=1, rough=0, seed=0):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1, location=c); o = bpy.context.object
    o.scale = (r, r, r * squash) if not isinstance(r, tuple) else r
    if rough:
        for v in o.data.vertices: v.co *= 1 + rough * noise.noise(v.co * 2.2 + Vector((seed, seed * 2, 0)))
    o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth = True
    return o

def leaves(blobs, size, count, m, rng, flat=.35):
    """Leaf cards over a set of blobs (centre, radius, squash), each card facing roughly outwards."""
    v, f = [], []
    tot = sum(r * r for _, r, _ in blobs)
    for c, r, sq in blobs:
        for _ in range(int(count * r * r / tot)):
            d = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()
            p = Vector(c) + Vector((d.x * r, d.y * r, d.z * r * sq)) * rng.uniform(.82, 1.08)
            n = (d + Vector((rng.gauss(0, flat), rng.gauss(0, flat), rng.gauss(0, flat)))).normalized()
            t = n.orthogonal().normalized(); t.rotate(__import__('mathutils').Quaternion(n, rng.uniform(0, 6.28))); u = n.cross(t)
            s = size * rng.uniform(.6, 1.2); i = len(v)
            v += [p + t * s, p + u * s * .6, p - t * s, p - u * s * .6]; f.append((i, i + 1, i + 2, i + 3))
    return mesh('leaves', v, f, m)
