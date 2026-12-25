"""Shared modelling helpers. All coordinates are written in UNITY space (x right, y up, z forward)."""
import bpy, bmesh, math, random, os
from mathutils import Vector, Matrix, noise

def U(p): return Vector((-p[0], -p[2], p[1]))          # Unity -> Blender
def UI(v): return Vector((-v[0], v[2], -v[1]))         # Blender -> Unity
def hexc(h):
    h = h.lstrip('#'); return tuple(int(h[i:i+2], 16)/255 for i in (0, 2, 4))
def mix(a, b, t):
    t = max(0., min(1., t)); return tuple(a[i]*(1-t)+b[i]*t for i in range(3))
def scale(c, k): return tuple(max(0., min(1., v*k)) for v in c[:3])

MATS = {}
def mat(name):
    if name not in MATS or MATS[name].name not in bpy.data.materials:
        m = bpy.data.materials.new(name); MATS[name] = m
    return MATS[name]

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); MATS.clear()

class Geo:
    """Accumulates primitives with per-corner colour (alpha = wind weight) and optional custom normals."""
    def __init__(s): s.v=[]; s.f=[]; s.c=[]; s.n=[]; s.uv=[]; s.m=[]
    def _face(s, idx, cols, norms=None, uvs=None, m=0):
        s.f.append(idx); s.c.append(cols); s.n.append(norms); s.uv.append(uvs); s.m.append(m)
    def col(s, c, p, n):
        c = c(p, n) if callable(c) else c
        return (c[0], c[1], c[2], c[3] if len(c) > 3 else 0.0)

    def blob(s, c, r, color, sub=2, rough=0., freq=1.5, seed=0., m=0, smooth=True, tilt=None, squash_bottom=None):
        r = (r, r, r) if isinstance(r, (int, float)) else r
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
        base = len(s.v); dirs=[]
        for v in bm.verts:
            d = UI(v.co).normalized()
            k = 1.0
            if rough: k += rough*noise.noise(d*freq + Vector((seed, seed*1.7, -seed)))*1.6
            p = Vector((d.x*r[0]*k, d.y*r[1]*k, d.z*r[2]*k))
            if squash_bottom is not None and p.y < 0: p.y *= squash_bottom
            if tilt is not None: p = tilt @ p
            s.v.append(tuple(Vector(c)+p)); dirs.append(d)
        for f in bm.faces:
            idx = [base+v.index for v in f.verts]
            pts = [Vector(s.v[i]) for i in idx]
            fn = sum((dirs[v.index] for v in f.verts), Vector()).normalized()
            if smooth:
                ns = [Vector((dirs[v.index].x/r[0], dirs[v.index].y/r[1], dirs[v.index].z/r[2])).normalized() for v in f.verts]
                if tilt is not None: ns=[(tilt@n).normalized() for n in ns]
            else:
                e = (pts[1]-pts[0]).cross(pts[2]-pts[0])
                if e.dot(fn) < 0: e = -e
                ns = [e.normalized()]*3
            s._face(idx, [s.col(color, pts[i], ns[i]) for i in range(3)], ns, None, m)
        bm.free()

    def limb(s, p0, p1, r0, r1, color, seg=8, caps=True, m=0, twist=0., wind=None):
        p0, p1 = Vector(p0), Vector(p1); ax = (p1-p0)
        if ax.length < 1e-6: return
        ax.normalize()
        a = ax.cross(Vector((0,0,1)) if abs(ax.z) < .9 else Vector((1,0,0))).normalized(); b = ax.cross(a)
        base = len(s.v); nn=[]
        for p, r in ((p0, r0), (p1, r1)):
            for i in range(seg):
                t = i/seg*math.tau+twist; d = a*math.cos(t)+b*math.sin(t)
                s.v.append(tuple(p+d*r)); nn.append(d)
        def cc(i):
            c = s.col(color, Vector(s.v[base+i]), nn[i])
            if wind: c = (c[0], c[1], c[2], wind[0] if i < seg else wind[1])
            return c
        for i in range(seg):
            j = (i+1) % seg; q = [i, j, seg+j, seg+i]
            s._face([base+k for k in q], [cc(k) for k in q], [nn[k] for k in q], None, m)
        if caps:
            for off, d, r in ((0, -ax, r0), (seg, ax, r1)):
                if r < .004: continue
                s._face([base+off+i for i in range(seg)], [cc(off+i) for i in range(seg)], [d]*seg, None, m)

    def tube(s, pts, radii, color, seg=8, m=0, wind=None):
        """Continuous smooth tube through points."""
        pts = [Vector(p) for p in pts]; n = len(pts); base = len(s.v); nn=[]
        prev = None
        for k, p in enumerate(pts):
            t = (pts[min(n-1, k+1)]-pts[max(0, k-1)]).normalized()
            a = prev - t*prev.dot(t) if prev is not None else t.cross(Vector((0,0,1)) if abs(t.z) < .9 else Vector((1,0,0)))
            a.normalize(); prev = a; b = t.cross(a)
            for i in range(seg):
                w = i/seg*math.tau; d = a*math.cos(w)+b*math.sin(w)
                s.v.append(tuple(p+d*radii[k])); nn.append(d)
        def cc(i):
            c = s.col(color, Vector(s.v[base+i]), nn[i])
            if wind is not None: c = (c[0], c[1], c[2], wind[i//seg] if isinstance(wind, list) else wind*(i//seg)/(n-1))
            return c
        for k in range(n-1):
            for i in range(seg):
                j = (i+1) % seg; q = [k*seg+i, k*seg+j, (k+1)*seg+j, (k+1)*seg+i]
                s._face([base+x for x in q], [cc(x) for x in q], [nn[x] for x in q], None, m)
        for k in (0, n-1):
            if radii[k] > .006:
                q = [k*seg+i for i in range(seg)]
                s._face([base+x for x in q], [cc(x) for x in q], [nn[x] for x in q], None, m)

    def leaf(s, base_p, tip, width, up, c0, c1, segs=3, bend=0., m=1, wind=(0., 0.), shape=None, normal=None, cup=0., centre=None):
        """Two-column strip: petals, leaves, feathers, blades."""
        b0, t = Vector(base_p), Vector(tip); ax = t-b0; L = ax.length
        if L < 1e-6: return
        up = Vector(up).normalized(); side = ax.normalized().cross(up)
        if side.length < 1e-3: side = ax.normalized().cross(Vector((1, 0, .1)))
        side.normalize(); nrm = side.cross(ax.normalized()).normalized()
        if nrm.dot(up) < 0: nrm = -nrm
        shape = shape or (lambda x: math.sin(math.pi*min(1, max(0, .12+.88*x)))**.8)
        rows = []
        for k in range(segs+1):
            x = k/segs; p = b0+ax*x+nrm*bend*L*(math.sin(x*math.pi*.5)-x if bend > 0 else -(x*x))*1.0 if bend else b0+ax*x
            w = width*.5*shape(x)
            cl = mix(c0, c1, x); wd = wind[0]*(1-x)+wind[1]*x
            i0 = len(s.v)
            if w < 1e-3: s.v.append(tuple(p)); rows.append(([i0], cl, wd))
            elif cup:
                s.v += [tuple(p-side*w+nrm*cup*w), tuple(p), tuple(p+side*w+nrm*cup*w)]; rows.append(([i0, i0+1, i0+2], cl, wd))
            else: s.v += [tuple(p-side*w), tuple(p+side*w)]; rows.append(([i0, i0+1], cl, wd))
        def nn(i): 
            if centre is not None: return (Vector(s.v[i])-Vector(centre)).normalized()
            return Vector(normal).normalized() if normal is not None else nrm
        for k in range(segs):
            (a, ca, wa), (b, cb, wb) = rows[k], rows[k+1]
            ca4 = (*ca, wa); cb4 = (*cb, wb)
            n = max(len(a), len(b))
            for i in range(n-1):
                q = []; cs = []
                for idx, c4 in ((a[min(i, len(a)-1)], ca4), (a[min(i+1, len(a)-1)], ca4), (b[min(i+1, len(b)-1)], cb4), (b[min(i, len(b)-1)], cb4)):
                    if idx not in q: q.append(idx); cs.append(c4)
                if len(q) >= 3: s._face(q, cs, [nn(x) for x in q], None, m)

    def build(s, name, pivot=(0, 0, 0), parent=None, mats=('VC', 'Foliage', 'Glow')):
        me = bpy.data.meshes.new(name); pv = Vector(pivot)
        # Blender drops duplicate/degenerate faces only in validate(); orient winding to stored normals first.
        faces = []
        for fi, f in enumerate(s.f):
            P = [Vector(s.v[i]) for i in f]; g = (P[1]-P[0]).cross(P[2]-P[0]); ns = s.n[fi]
            want = sum(ns, Vector()) if ns else g
            # Unity (left-handed) clockwise == Blender CCW after the U() mirror
            flip = g.dot(want) > 0
            if flip:
                f = list(reversed(f)); s.c[fi] = list(reversed(s.c[fi])); s.n[fi] = list(reversed(ns)) if ns else None
                if s.uv[fi]: s.uv[fi] = list(reversed(s.uv[fi]))
            faces.append(f)
        me.from_pydata([U(Vector(p)-pv) for p in s.v], [], faces)
        used = sorted(set(s.m)); 
        for u in used: me.materials.append(mat(mats[u]))
        ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
        uvl = me.uv_layers.new(name='UV') if any(s.uv) else None
        li = 0; normals = []
        for pi, poly in enumerate(me.polygons):
            poly.material_index = used.index(s.m[pi]); poly.use_smooth = True
            for k in range(poly.loop_total):
                ca.data[li].color = s.c[pi][k]
                if uvl and s.uv[pi]: uvl.data[li].uv = s.uv[pi][k]
                nn = s.n[pi][k] if s.n[pi] else UI(poly.normal)
                normals.append(U(nn).normalized()); li += 1
        me.normals_split_custom_set(normals)
        return add_obj(name, me, pivot, parent)

def add_obj(name, me, pivot, parent=None):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    o['pv'] = list(pivot)
    if parent:
        o.parent = parent; o.location = U(Vector(pivot)-Vector(parent['pv']))
    else: o.location = (0, 0, 0)
    return o

def empty(name, pivot=(0, 0, 0), parent=None):
    o = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(o); o['pv'] = list(pivot)
    if parent: o.parent = parent; o.location = U(Vector(pivot)-Vector(parent['pv']))
    return o

# ---------- organic (voxel-remeshed) bodies ----------
def sdf(prim, p):
    if prim[0] == 'b':
        d = p-Vector(prim[1]); r = prim[2]; q = Vector((d.x/r[0], d.y/r[1], d.z/r[2])); return (q.length-1)*min(r)
    a, b = Vector(prim[1]), Vector(prim[2]); ab = b-a; t = max(0, min(1, (p-a).dot(ab)/max(1e-9, ab.length_squared)))
    return (p-(a+ab*t)).length-(prim[3]*(1-t)+prim[4]*t)

def organic(name, prims, pivot=(0,0,0), parent=None, voxel=.05, smooth=5, tris=1200, color=None, extras=None, blend=.05):
    """prims: ('b',centre,(rx,ry,rz),colour) | ('l',p0,p1,r0,r1,colour). Fused into one skin, coloured by nearest part."""
    g = Geo()
    for pr in prims:
        if pr[0] == 'b': g.blob(pr[1], pr[2], (1, 1, 1), sub=3)
        else:
            g.limb(pr[1], pr[2], pr[3], pr[4], (1, 1, 1), seg=14)
            g.blob(pr[1], pr[3], (1, 1, 1), sub=2); g.blob(pr[2], pr[4], (1, 1, 1), sub=2)
    o = g.build('tmp_'+name)
    md = o.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = voxel
    sm = o.modifiers.new('s', 'SMOOTH'); sm.factor = .5; sm.iterations = smooth
    dc = o.modifiers.new('d', 'DECIMATE'); dc.ratio = 1.0
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    n = len(o.evaluated_get(dg).data.polygons)*2; dc.ratio = min(1., tris/max(1, n)); dg.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o)
    me.calc_loop_triangles()
    vcol = []
    for i, v in enumerate(me.vertices):
        p = UI(v.co); w = 0; acc = Vector((0, 0, 0))
        ds = [(sdf(pr, p), pr[-1]) for pr in prims]; mn = min(d for d, _ in ds)
        for d, c in ds:
            k = math.exp(-(d-mn)/blend*2.2)
            if k > .01: acc += Vector(c[:3])*k; w += k
        c = tuple(acc/w); nr = UI(v.normal)
        if color: c = color(p, nr, c)
        c = scale(c, .80+.20*(nr.y*.5+.5)+.04*noise.noise(p*6))
        vcol.append((*c, 0.))
    h = Geo(); h.v = [tuple(UI(v.co)) for v in me.vertices]
    vn = [UI(v.normal) for v in me.vertices]
    for poly in me.polygons:
        ix = list(poly.vertices); h._face(ix, [vcol[i] for i in ix], [vn[i] for i in ix], None, 0)
    bpy.data.meshes.remove(me)
    if extras: extras(h)
    return h.build(name, pivot, parent)

def export(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', colors_type='LINEAR', use_mesh_modifiers=False,
        bake_anim=False, add_leaf_bones=False, object_types={'EMPTY', 'MESH'}, path_mode='STRIP')
    t = sum(len(p.vertices)-2 for o in bpy.data.objects if o.type == 'MESH' for p in o.data.polygons)
    print('EXPORTED %-22s tris=%d' % (os.path.basename(path), t))
