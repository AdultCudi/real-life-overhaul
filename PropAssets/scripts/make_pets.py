"""The pets' models (feature/s52-pets): the animals of the Pets feature and the things that stand for them, made by script.

    blender -b -P PropAssets/scripts/make_pets.py                  every part: models/<id>/<id>.glb and .json
    blender -b -P PropAssets/scripts/make_pets.py -- pet_cat_body  only the parts named

Each dog and the cat is a few parts the mod moves by code (Scripts/Pets/PetBody): the body with the neck, the head (turns to look at
the player), the tail (wags, hangs), a leg (four of the same, swung from the hip) and a collar. A part's origin is its joint:

    body, collar   the ground under the middle of the torso (the torso stands at its height above it)
    head, eyes     the neck's joint, at the top of the neck
    tail           the tail's root, inside the top of the rump
    leg            the hip joint (the leg hangs down from it)

In RIG, 'belly' is how far the frame comes down when the animal lies (the height of the breast's underside), and 'tail_flat' the
angle in degrees that lays the tail level behind it when it sits or lies (about X, positive turning a raised tail down).

RIG below is the one table of where the joints are; Scripts/Pets/PetRig.cs holds the same numbers and EconomyCheck's PetChecks
reads this file's RIG to prove it. Fur is the plain light swatch 'linen': the mod draws a furred part tinted with the breed's or the
coat's colour (PropLibrary.Tinted: the atlas times the colour), so three coats are one set of shapes. A tint leaves the dark swatches
dark (noses, eyes, the shepherd's saddle and muzzle) and makes a mid grey a darker shade of the coat (the cat's stripes, which a black
coat hides). What must keep its own colour under any coat is a part of its own, drawn untinted: the collar, and the cat's eyes.
The hamster is one piece, tinted whole; the birds are untinted, with a wing part of their own that flaps. Plain finishes only: no
picture goes into the bundle's atlas.
"""
import json
import math
import os
import sys

import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.join(os.path.dirname(HERE), "models")

# RIG-BEGIN
RIG = json.loads("""
{
 "dog_retriever": {"hip": 0.350, "torso": 0.395, "neck": [0.0, 0.340, 0.610], "tail": [0.0, -0.300, 0.495], "legs": [0.085, 0.215, -0.225], "length": 0.68, "belly": 0.245, "tail_flat": 22},
 "dog_terrier":   {"hip": 0.180, "torso": 0.215, "neck": [0.0, 0.190, 0.335], "tail": [0.0, -0.165, 0.285], "legs": [0.054, 0.120, -0.125], "length": 0.38, "belly": 0.120, "tail_flat": 0},
 "dog_shepherd":  {"hip": 0.385, "torso": 0.430, "neck": [0.0, 0.375, 0.665], "tail": [0.0, -0.330, 0.470], "legs": [0.082, 0.235, -0.250], "length": 0.74, "belly": 0.275, "tail_flat": -55},
 "cat":           {"hip": 0.150, "torso": 0.200, "neck": [0.0, 0.180, 0.285], "tail": [0.0, -0.180, 0.250], "legs": [0.042, 0.115, -0.125], "length": 0.40, "belly": 0.130, "tail_flat": 50},
 "budgie":        {"wing": [0.034, 0.002, 0.106]},
 "parrot":        {"wing": [0.064, 0.004, 0.201]}
}
""")
# RIG-END

SWATCH = {   # the atlas's own finishes (scripts/atlas.py), sRGB, only for the preview renders here
    "paint_white": (0.86, 0.87, 0.86), "rubber_black": (0.045, 0.045, 0.05), "gloss_black": (0.02, 0.02, 0.025),
    "stainless": (0.74, 0.75, 0.76), "wood": (0.60, 0.44, 0.26), "wood_dark": (0.30, 0.15, 0.07), "cardboard": (0.62, 0.47, 0.30),
    "wool_blue": (0.28, 0.36, 0.48), "nylon_red": (0.72, 0.07, 0.06), "plastic_grey": (0.10, 0.10, 0.11), "linen": (0.90, 0.90, 0.88),
    "plastic_green": (0.05, 0.42, 0.19), "paint_yellow": (0.95, 0.72, 0.05), "paint_blue": (0.06, 0.18, 0.50), "paint_red": (0.70, 0.07, 0.05),
    "orange_plastic": (0.92, 0.30, 0.05), "aluminium": (0.72, 0.74, 0.76), "concrete": (0.60, 0.59, 0.56), "gold": (0.86, 0.64, 0.24),
    "bristle": (0.36, 0.25, 0.12),
}
FUR, DARK, SHINE, MARK = "linen", "rubber_black", "gloss_black", "concrete"


class Part:
    """One mesh being built: shapes added with a swatch each, then made into an object."""

    def __init__(self, pid, note, budget, material="lit"):
        self.id, self.note, self.budget, self.material = pid, note, budget, material
        self.bm = bmesh.new()
        self.mats = []

    def mat(self, swatch):
        if swatch not in self.mats:
            self.mats.append(swatch)
        return self.mats.index(swatch)

    def _paint(self, faces, swatch, smooth=True):
        index = self.mat(swatch)
        for f in faces:
            f.material_index = index
            f.smooth = smooth

    def _finish(self, verts, swatch, smooth):
        self._paint({f for v in verts for f in v.link_faces}, swatch, smooth)

    @staticmethod
    def _m(size, loc, rot):
        return Matrix.Translation(loc) @ Euler(rot, "XYZ").to_matrix().to_4x4() @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))

    def ball(self, swatch, size, loc=(0, 0, 0), rot=(0, 0, 0), seg=(10, 7), smooth=True):
        r = bmesh.ops.create_uvsphere(self.bm, u_segments=seg[0], v_segments=seg[1], radius=1.0, matrix=self._m(size, loc, rot))
        self._finish(r["verts"], swatch, smooth)

    def box(self, swatch, size, loc=(0, 0, 0), rot=(0, 0, 0), smooth=False):
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=self._m(size, loc, rot))
        self._finish(r["verts"], swatch, smooth)

    def tube(self, swatch, size, loc=(0, 0, 0), rot=(0, 0, 0), seg=8, top=1.0, smooth=True, caps=True):
        """A cylinder along Z of unit radius and unit height scaled by size; top is the top's radius against the bottom's."""
        r = bmesh.ops.create_cone(self.bm, cap_ends=caps, cap_tris=False, segments=seg, radius1=1.0, radius2=top, depth=1.0, matrix=self._m(size, loc, rot))
        self._finish(r["verts"], swatch, smooth)

    def limb(self, swatch, a, b, ra, rb, seg=7, smooth=True):
        """A tapered limb from point a (radius ra) to point b (radius rb)."""
        a, b = Vector(a), Vector(b)
        d = b - a
        length = d.length
        if length < 1e-6:
            return
        rot = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
        m = Matrix.Translation((a + b) / 2) @ rot @ Matrix.Diagonal((ra, ra, length, 1.0))
        r = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg, radius1=1.0, radius2=rb / ra, depth=1.0, matrix=m)
        self._finish(r["verts"], swatch, smooth)

    def loft(self, swatch, rings, seg=10, smooth=True, paint=None):
        """A body lofted through rings along Y: each ring is (y, top, bottom, half width); both ends are closed. paint(band, k) may name
        another swatch for the face of a band (ring to ring) at place k round it: k 0 is the right side, seg / 4 the top."""
        made = []
        before = None
        faces = []
        for i, (y, top, bottom, rx) in enumerate(rings):
            zc, rz = (top + bottom) / 2, (top - bottom) / 2
            ring = [self.bm.verts.new((rx * math.cos(2 * math.pi * k / seg), y, zc + rz * math.sin(2 * math.pi * k / seg))) for k in range(seg)]
            made.extend(ring)
            if before is not None:
                for k in range(seg):
                    f = self.bm.faces.new((before[k], before[(k + 1) % seg], ring[(k + 1) % seg], ring[k]))
                    faces.append((f, paint(i - 1, k) if paint else None))
            before = ring
        first = made[:seg]
        ends = [self.bm.faces.new(first), self.bm.faces.new(before)]
        bmesh.ops.recalc_face_normals(self.bm, faces=[f for f, _ in faces] + ends)
        self._paint(ends, swatch, smooth)
        for f, other in faces:
            self._paint([f], other or swatch, smooth)

    def sweep(self, swatch, points, radii, seg=7, flat=1.0, tip=True, smooth=True, bands=None):
        """A skin round a path: a ring at each point, square to the path, of that radius (flat squashes its sideways width). The start is
        capped; the end closes to a point (tip) or a cap. bands(i) may name another swatch for the band from ring i to i + 1."""
        pts = [Vector(p) for p in points]
        n = len(pts)
        rings = []
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
            side = Vector((1, 0, 0)) if abs(t.x) < 0.9 else Vector((0, 1, 0))
            up = t.cross(side).normalized()
            side = up.cross(t).normalized()
            r = radii[i]
            rings.append([self.bm.verts.new(p + side * (r * flat * math.cos(2 * math.pi * k / seg)) + up * (r * math.sin(2 * math.pi * k / seg))) for k in range(seg)])
        last = len(rings) - 1
        faces = []
        point = None
        if tip:
            point = self.bm.verts.new(pts[-1])
            for v in rings[last]:
                self.bm.verts.remove(v)
            rings.pop()
            last -= 1
        for i in range(last):
            for k in range(seg):
                f = self.bm.faces.new((rings[i][k], rings[i][(k + 1) % seg], rings[i + 1][(k + 1) % seg], rings[i + 1][k]))
                faces.append((f, bands(i) if bands else None))
        if tip:
            for k in range(seg):
                f = self.bm.faces.new((rings[last][k], rings[last][(k + 1) % seg], point))
                faces.append((f, bands(last) if bands else None))
        else:
            faces.append((self.bm.faces.new(rings[last]), None))
        faces.append((self.bm.faces.new(rings[0]), None))
        bmesh.ops.recalc_face_normals(self.bm, faces=[f for f, _ in faces])
        for f, other in faces:
            self._paint([f], other or swatch, smooth)

    def torus(self, swatch, major, minor, loc=(0, 0, 0), nu=14, nv=6, squash=1.0, axis=(0, 0, 1), square=False):
        """A ring round an axis through loc; square turns a four sided section flat side out, as a band is."""
        turn = Vector((0, 0, 1)).rotation_difference(Vector(axis).normalized()).to_matrix()
        at = Vector(loc)
        verts = []
        rows = []
        for i in range(nu):
            row = []
            u = 2 * math.pi * i / nu
            for j in range(nv):
                v = 2 * math.pi * (j + (0.5 if square else 0.0)) / nv
                x = (major + minor * math.cos(v)) * math.cos(u)
                y = (major + minor * math.cos(v)) * math.sin(u)
                z = minor * math.sin(v) * squash
                row.append(self.bm.verts.new(turn @ Vector((x, y, z)) + at))
            rows.append(row)
            verts.extend(row)
        for i in range(nu):
            for j in range(nv):
                self.bm.faces.new((rows[i][j], rows[(i + 1) % nu][j], rows[(i + 1) % nu][(j + 1) % nv], rows[i][(j + 1) % nv]))
        self._finish(verts, swatch, not square)

    def make(self):
        self.bm.normal_update()
        mesh = bpy.data.meshes.new(self.id)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for name in self.mats:
            mesh.materials.append(material("swatch_" + name))
        obj = bpy.data.objects.new(self.id, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def material(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        rgb = SWATCH.get(name[len("swatch_"):], (0.5, 0.5, 0.5))
        bsdf.inputs["Base Color"].default_value = (*[c ** 2.2 for c in rgb], 1.0)
        bsdf.inputs["Roughness"].default_value = 0.8
    return m


def on_ball(centre, radii, way, out=0.0):
    """The point of a ball's surface (centre, radii) in a direction from its centre, pushed out a little: where an eye sits."""
    d = Vector(way)
    k = 1.0 / math.sqrt(sum((d[i] / radii[i]) ** 2 for i in range(3)))
    return Vector(centre) + d * k + d.normalized() * out


# ------------------------------------------------------------------------------------------------------------ the dogs and the cat

DOGS = {
    # torso length, width, height; the head's radius; the snout's length; the ears; the tail; a leg's thickness; the chest; the rump's drop
    "dog_retriever": dict(L=0.68, W=0.235, H=0.28, head=0.108, snout=0.092, ears="floppy", tail="plume", leg=0.050, chest=1.10, slope=0.0, collar="nylon_red"),
    "dog_terrier": dict(L=0.38, W=0.155, H=0.185, head=0.076, snout=0.052, ears="fold", tail="stub", leg=0.031, chest=1.0, slope=0.0, collar="paint_blue"),
    "dog_shepherd": dict(L=0.74, W=0.225, H=0.29, head=0.104, snout=0.112, ears="prick", tail="brush", leg=0.050, chest=1.06, slope=0.055, collar="nylon_red"),
}


def torso(part, rig, L, W, H, chest=1.0, slope=0.0, seg=12, paint=None, extra=None):
    """The trunk from the rump to the breast, lofted along Y: a tucked belly, a deep chest, the rump lower by slope. extra adds rings."""
    tz = rig["torso"]
    keys = [
        (-0.500 * L, tz + 0.20 * H - slope, tz - 0.04 * H - slope, 0.18 * W),
        (-0.465 * L, tz + 0.40 * H - slope, tz - 0.26 * H - slope * 0.7, 0.40 * W),
        (-0.340 * L, tz + 0.48 * H - slope * 0.75, tz - 0.40 * H, 0.50 * W),
        (-0.120 * L, tz + 0.47 * H - slope * 0.40, tz - 0.34 * H, 0.455 * W),
        (0.100 * L, tz + 0.48 * H - slope * 0.10, tz - 0.44 * H * chest, 0.50 * W * chest),
        (0.280 * L, tz + 0.51 * H, tz - 0.53 * H * chest, 0.52 * W * chest),
        (0.410 * L, tz + 0.50 * H, tz - 0.42 * H, 0.43 * W),
        (0.480 * L, tz + 0.36 * H, tz - 0.16 * H, 0.22 * W),
    ]
    rings = list(keys)
    for y in (extra or []):
        for a, b in zip(keys, keys[1:]):
            if a[0] < y < b[0]:
                t = (y - a[0]) / (b[0] - a[0])
                rings.append(tuple(a[j] + (b[j] - a[j]) * t for j in range(4)))
    rings.sort(key=lambda r: r[0])
    part.loft(FUR, rings, seg=seg, paint=(lambda band, k: paint(rings[band][0], rings[band + 1][0], k)) if paint else None)
    return keys


def neck(part, rig, L, W, H, thick=0.33, seg=9):
    """The neck, a skin of its own from inside the breast up to the head's joint; returns its line for the collar."""
    tz = rig["torso"]
    _, ny, nz = rig["neck"]
    a = Vector((0, 0.30 * L, tz + 0.12 * H))
    b = Vector((0, ny, nz))
    mid = a.lerp(b, 0.55) + Vector((0, 0.012, 0))
    part.sweep(FUR, [a, mid, b + (b - a).normalized() * 0.012], [thick * W * 1.18, thick * W, thick * W * 0.84], seg=seg, tip=False)
    return a, b, thick * W * 0.96


def collar(pid, rig_name, a, b, radius, swatch, tag=True):
    """The collar round the top of the neck, a part of its own so that it keeps its colour under any coat. Origin as the body's."""
    p = Part(pid, "The collar of %s: a band round the top of the neck with a small tag, drawn untinted over the body. Origin as the body's: the ground under the torso's middle." % rig_name, 140)
    d = (b - a).normalized()
    at = b - d * ((b - a).length * 0.30)
    half = 0.010 if radius > 0.05 else 0.0045          # half the band's thickness; its height is three times that
    p.torus(swatch, radius + half * 0.72 + 0.002, half, at, nu=12, nv=4, squash=3.0, axis=d, square=True)
    if tag:
        front = (Vector((0, 1, 0)) - d * d.y).normalized()
        p.ball("gold", (0.012, 0.005, 0.012) if radius > 0.05 else (0.008, 0.004, 0.008), at + front * (radius + half * 1.5 + 0.004) - d * (half * 2.6), seg=(6, 4))
    return p


def dog_parts(name):
    p = DOGS[name]
    rig = RIG[name]
    hip = rig["hip"]
    L, W, H = p["L"], p["W"], p["H"]
    out = []

    body = Part("pet_%s_body" % name, "The dog's body: torso, breast, rump and the neck up to its joint. Origin on the ground under the torso's middle. Joints: head %s, tail %s, legs %s (RIG)." % (rig["neck"], rig["tail"], rig["legs"]), 520)
    saddle = None
    if name == "dog_shepherd":
        saddle = lambda y0, y1, k: DARK if (-0.47 * L < (y0 + y1) / 2 < 0.36 * L and 1 <= k <= 4) else None   # the black saddle over the back
    torso(body, rig, L, W, H, p["chest"], p["slope"], seg=12, paint=saddle)
    a, b, r = neck(body, rig, L, W, H)
    out.append(body)
    out.append(collar("pet_%s_collar" % name, "the dog", a, b, r, p["collar"]))

    head = Part("pet_%s_head" % name, "The dog's head with its snout, nose, eyes and ears. Origin: the neck's joint; the face looks along +Y.", 640)
    r, s = p["head"], p["snout"]
    muzzle = DARK if name == "dog_shepherd" else FUR
    skull = ((0, r * 0.62, r * 0.50), (r * 0.92, r * 1.05, r * 0.92))
    head.ball(FUR, skull[1], skull[0], seg=(12, 8))
    head.ball(muzzle, (r * 0.54, s * 0.95, r * 0.44), (0, r * 1.32 + s * 0.35, r * 0.28), seg=(10, 7))        # the muzzle
    head.ball(FUR, (r * 0.47, s * 0.72, r * 0.20), (0, r * 1.26 + s * 0.30, r * 0.03), seg=(8, 5))           # the jaw
    head.ball(DARK, (r * 0.25, r * 0.19, r * 0.17), (0, r * 1.32 + s * 1.27, r * 0.38), seg=(7, 5))         # the nose
    for side in (-1, 1):
        head.ball(SHINE, (r * 0.13, r * 0.10, r * 0.14), on_ball(skull[0], skull[1], (side * 0.50, 0.78, 0.36), -r * 0.02), (0, 0, side * -0.5), seg=(6, 4))   # an eye
        if p["ears"] == "floppy":
            head.ball(FUR, (r * 0.15, r * 0.40, r * 0.60), (side * r * 0.95, r * 0.46, r * 0.40), (0.12, 0, side * -0.18), seg=(7, 5))
        elif p["ears"] == "prick":
            head.tube(DARK, (r * 0.36, r * 0.15, r * 1.00), (side * r * 0.52, r * 0.34, r * 1.42), (0, side * 0.20, 0), seg=4, top=0.10)
        else:   # fold: a small brown triangle flopped forward, and the terrier's brown patch round one eye
            head.tube("wood", (r * 0.34, r * 0.14, r * 0.62), (side * r * 0.62, r * 0.42, r * 1.24), (0.55, side * 0.35, 0), seg=4, top=0.2)
    if p["ears"] == "fold":
        head.ball("wood", (r * 0.38, r * 0.30, r * 0.44), on_ball(skull[0], skull[1], (0.50, 0.78, 0.36), -r * 0.20), (0, 0, -0.5), seg=(7, 5))
        head.ball(SHINE, (r * 0.13, r * 0.10, r * 0.14), on_ball(skull[0], skull[1], (0.50, 0.78, 0.36), r * 0.045), (0, 0, -0.5), seg=(6, 4))
    out.append(head)

    tail = Part("pet_%s_tail" % name, "The dog's tail from its root (the origin, inside the rump), back along -Y.", 160)
    if p["tail"] == "plume":
        tail.sweep(FUR, [(0, 0.05, -0.02), (0, -0.05, 0.0), (0, -0.17, 0.02), (0, -0.28, 0.07), (0, -0.37, 0.15)], [0.034, 0.037, 0.036, 0.028, 0.012], seg=7, flat=0.8)
    elif p["tail"] == "brush":
        tail.sweep(FUR, [(0, 0.05, 0.0), (0, -0.04, -0.03), (0, -0.12, -0.14), (0, -0.17, -0.28), (0, -0.19, -0.40)], [0.036, 0.042, 0.050, 0.044, 0.016], seg=7, flat=0.8,
                   bands=lambda i: DARK if i >= 3 else None)
    else:
        tail.sweep(FUR, [(0, 0.02, -0.02), (0, -0.015, 0.03), (0, -0.03, 0.09), (0, -0.035, 0.135)], [0.019, 0.019, 0.015, 0.008], seg=6)
    out.append(tail)

    leg = Part("pet_%s_leg" % name, "A dog's leg, the same for all four, hanging from the hip joint (the origin) down to the ground.", 220)
    t, z = p["leg"], hip
    leg.sweep(FUR, [(0, 0, 0.03), (0, 0.008, -z * 0.24), (0, 0.012, -z * 0.52), (0, 0.0, -z * 0.80), (0, 0.0, -z * 0.95)], [t * 1.15, t * 1.02, t * 0.66, t * 0.50, t * 0.52],
              seg=7, flat=0.88, tip=False)
    leg.ball(FUR, (t * 0.80, t * 1.30, t * 0.52), (0, t * 0.55, -z + t * 0.48), seg=(8, 5))                   # the paw
    out.append(leg)
    return out


def cat_parts():
    rig = RIG["cat"]
    hip = rig["hip"]
    L, W, H = 0.40, 0.125, 0.155
    out = []
    body = Part("pet_cat_body", "The cat's body: torso, breast, rump and the neck up to its joint, with the stripes a tabby's coat shows. Origin on the ground under the torso's middle. Joints: head %s, tail %s, legs %s (RIG)." % (rig["neck"], rig["tail"], rig["legs"]), 560)
    stripes = [-0.27 * L, -0.09 * L, 0.09 * L, 0.26 * L]
    width = 0.022
    edges = [y + d for y in stripes for d in (-width / 2, width / 2)]

    def striped(y0, y1, k):
        mid = (y0 + y1) / 2
        return MARK if any(abs(mid - y) < width / 2 for y in stripes) and 0 <= k <= 4 else None

    torso(body, rig, L, W, H, 1.0, 0.0, seg=10, paint=striped, extra=edges)
    a, b, r = neck(body, rig, L, W, H, thick=0.36, seg=8)
    out.append(body)
    out.append(collar("pet_cat_collar", "the cat", a, b, r, "paint_blue"))

    head = Part("pet_cat_head", "The cat's head with its muzzle, nose and pointed ears (its eyes are pet_cat_eyes). Origin: the neck's joint; looks along +Y.", 420)
    r = 0.064
    skull = ((0, r * 0.55, r * 0.45), (r * 1.06, r * 0.92, r * 0.84))
    head.ball(FUR, skull[1], skull[0], seg=(12, 8))
    head.ball(FUR, (r * 0.36, r * 0.24, r * 0.22), (0, r * 1.34, r * 0.20), seg=(8, 5))          # the muzzle
    head.ball(DARK, (r * 0.10, r * 0.07, r * 0.06), (0, r * 1.56, r * 0.27), seg=(6, 4))         # the nose
    head.ball(MARK, (r * 0.30, r * 0.50, r * 0.20), (0, r * 0.55, r * 1.12), seg=(6, 4))         # the mark between the ears
    for side in (-1, 1):
        head.tube(FUR, (r * 0.50, r * 0.17, r * 1.00), (side * r * 0.62, r * 0.42, r * 1.22), (0, side * 0.30, 0), seg=4, top=0.06)
        head.tube(DARK, (r * 0.30, r * 0.10, r * 0.66), (side * r * 0.61, r * 0.50, r * 1.16), (0, side * 0.30, 0), seg=4, top=0.06)   # the ear's inside
    out.append(head)

    eyes = Part("pet_cat_eyes", "The cat's eyes, yellow with upright pupils, drawn untinted in front of the head. Origin: the neck's joint.", 180)
    for side in (-1, 1):
        way = (side * 0.46, 0.84, 0.20)
        eyes.ball("paint_yellow", (r * 0.20, r * 0.09, r * 0.17), on_ball(skull[0], skull[1], way, -r * 0.03), (0, 0, side * -0.50), seg=(7, 5))
        eyes.ball(SHINE, (r * 0.055, r * 0.04, r * 0.14), on_ball(skull[0], skull[1], way, r * 0.045), (0, 0, side * -0.50), seg=(5, 4))
    out.append(eyes)

    tail = Part("pet_cat_tail", "The cat's tail from its root (the origin, inside the rump), curving up behind it along -Y, ringed towards the tip.", 160)
    n = 8
    pts = [(0, 0.035, -0.01)] + [(0, -0.15 * math.sin(0.62 * math.pi * i / n), 0.15 * (1 - math.cos(0.62 * math.pi * i / n))) for i in range(n + 1)]
    radii = [0.017] + [0.0165 - i * 0.0005 for i in range(n + 1)]
    tail.sweep(FUR, pts, radii, seg=6, bands=lambda i: MARK if i in (4, 6, 8) else None)
    out.append(tail)

    leg = Part("pet_cat_leg", "A cat's leg, the same for all four, hanging from the hip joint (the origin).", 160)
    z = hip
    leg.sweep(FUR, [(0, 0, 0.02), (0, 0.004, -z * 0.28), (0, 0.006, -z * 0.58), (0, 0.0, -z * 0.92)], [0.026, 0.022, 0.015, 0.0135], seg=6, flat=0.9, tip=False)
    leg.ball(FUR, (0.018, 0.027, 0.013), (0, 0.012, -z + 0.012), seg=(7, 4))
    out.append(leg)
    return out


# ------------------------------------------------------------------------------------------------------------ the small ones

def hamster():
    p = Part("pet_hamster", "A golden hamster sitting up, 0.12 m long: the whole animal in one piece, turned in place by code. Origin: the ground under it.", 560)
    p.ball(FUR, (0.050, 0.062, 0.048), (0, 0, 0.050), seg=(10, 7))                    # the body, fat
    p.ball(FUR, (0.040, 0.042, 0.036), (0, 0.044, 0.078), seg=(10, 7))               # the head
    p.ball(FUR, (0.022, 0.030, 0.018), (0, 0.075, 0.068), seg=(8, 5))                # the cheeks and muzzle
    p.ball(DARK, (0.007, 0.005, 0.005), (0, 0.101, 0.072), seg=(5, 4))               # the nose
    for side in (-1, 1):
        p.ball(SHINE, (0.006, 0.005, 0.006), (side * 0.020, 0.075, 0.091), seg=(5, 4))
        p.ball(FUR, (0.011, 0.005, 0.011), (side * 0.027, 0.036, 0.110), seg=(6, 4))      # an ear
        p.ball(FUR, (0.013, 0.021, 0.009), (side * 0.038, 0.014, 0.010), seg=(6, 4))      # a foot
        p.ball(FUR, (0.007, 0.011, 0.007), (side * 0.016, 0.062, 0.040), seg=(5, 4))      # a paw held up
    return [p]


def bird(name, s, body, head, beak, tail, tail_tip, face, notes):
    """A bird standing on short legs, leaning forward, its long tail behind: the wings are a part of their own that flaps."""
    p = Part("pet_%s" % name, notes, 560)
    big = face is not None
    p.ball(body, (0.036 * s, 0.047 * s, 0.060 * s), (0, -0.004 * s, 0.076 * s), (0.42, 0, 0), seg=(10, 7))          # the body
    skull = ((0, 0.020 * s, 0.142 * s), (0.030 * s, 0.032 * s, 0.031 * s))
    p.ball(head, skull[1], skull[0], seg=(10, 7))                                                                     # the head
    if big:   # a parrot's great hooked beak, pale above and dark below, and the bare white cheek
        p.sweep(beak, [(0, 0.036 * s, 0.150 * s), (0, 0.058 * s, 0.148 * s), (0, 0.067 * s, 0.134 * s), (0, 0.062 * s, 0.117 * s)],
                [0.015 * s, 0.013 * s, 0.009 * s, 0.003 * s], seg=6, flat=0.55)
        p.ball(DARK, (0.007 * s, 0.013 * s, 0.008 * s), (0, 0.045 * s, 0.125 * s), seg=(6, 4))
        for side in (-1, 1):
            way = (side * 0.80, 0.55, 0.12)
            p.ball(face, (0.0025 * s, 0.012 * s, 0.011 * s), on_ball(skull[0], skull[1], way, -0.0012 * s), (0, 0, side * 0.60), seg=(6, 4))
            p.ball(SHINE, (0.0034 * s, 0.0034 * s, 0.0038 * s), on_ball(skull[0], skull[1], way, 0.0012 * s), seg=(5, 4))
    else:
        p.tube(beak, (0.009 * s, 0.009 * s, 0.020 * s), (0, 0.049 * s, 0.136 * s), (math.radians(120), 0, 0), seg=5, top=0.1)
        for side in (-1, 1):
            p.ball(SHINE, (0.0048 * s, 0.004 * s, 0.0048 * s), on_ball(skull[0], skull[1], (side * 0.70, 0.62, 0.22), 0.001 * s), seg=(5, 4))
    for side in (-1, 1):
        p.limb(DARK if big else beak, (side * 0.014 * s, 0.0, 0.036 * s), (side * 0.014 * s, 0.004 * s, 0.006 * s), 0.0045 * s, 0.004 * s, seg=4)
        p.ball(DARK if big else beak, (0.009 * s, 0.017 * s, 0.0045 * s), (side * 0.014 * s, 0.010 * s, 0.0045 * s), seg=(6, 4))
    p.box(tail, (0.022 * s, 0.110 * s, 0.006 * s), (0, -0.078 * s, 0.040 * s), (0.42, 0, 0))                         # the long tail
    p.box(tail_tip, (0.013 * s, 0.085 * s, 0.006 * s), (0, -0.112 * s, 0.024 * s), (0.42, 0, 0))
    return p


def wing(name, s, swatch, band, notes):
    w = Part("pet_%s_wing" % name, notes, 160)
    w.ball(swatch, (0.008 * s, 0.031 * s, 0.054 * s), (0, -0.012 * s, -0.040 * s), (0.42, 0, 0), seg=(8, 5))
    if band:
        w.ball(band, (0.0086 * s, 0.026 * s, 0.022 * s), (0, -0.002 * s, -0.016 * s), (0.42, 0, 0), seg=(6, 4))
    return w


# ------------------------------------------------------------------------------------------------------------ what stands in the home

def bed():
    p = Part("pet_bed", "A round pet bed, 0.62 m across and 0.15 m high: a cushioned rim round a soft floor. Origin: the ground under its middle.", 500)
    p.torus("wool_blue", 0.235, 0.075, (0, 0, 0.075), nu=16, nv=7)
    p.tube("linen", (0.23, 0.23, 0.05), (0, 0, 0.035), seg=16, smooth=False)
    return [p]


def bowls():
    p = Part("pet_bowls", "Two steel bowls on a mat, one with water and one with food: 0.46 m long. Origin: the ground under the middle of the mat.", 450)
    p.box("plastic_grey", (0.46, 0.26, 0.012), (0, 0, 0.006))
    for x, fc in ((-0.11, None), (0.11, "bristle")):
        p.tube("stainless", (0.085, 0.085, 0.060), (x, 0, 0.042), seg=14, top=1.35, smooth=True)
        if fc:
            p.ball(fc, (0.075, 0.075, 0.030), (x, 0, 0.074), seg=(10, 5))
        else:
            p.tube("paint_blue", (0.078, 0.078, 0.004), (x, 0, 0.071), seg=14, smooth=False)
    return [p]


def litter():
    p = Part("pet_litter", "A cat's litter tray with a raised rim and a bed of litter: 0.42 x 0.32 m. Origin: the ground under its middle.", 260)
    p.box("plastic_grey", (0.42, 0.32, 0.10), (0, 0, 0.05))
    p.box("concrete", (0.37, 0.27, 0.02), (0, 0, 0.095))
    return [p]


def cage():
    p = Part("pet_cage", "A hamster cage: a plastic tray, wire sides, a wheel, a little house and a bottle. 0.50 x 0.34 x 0.32 m. Origin: the ground under its middle.", 900)
    p.box("plastic_green", (0.50, 0.34, 0.08), (0, 0, 0.04))
    p.box("wood", (0.46, 0.30, 0.02), (0, 0, 0.085))
    for i in range(-5, 6):
        x = i * 0.0455
        for y in (-0.165, 0.165):
            p.tube("aluminium", (0.0035, 0.0035, 0.22), (x, y, 0.20), seg=4, smooth=False)
    for j in range(-3, 4):
        y = j * 0.0475
        for x in (-0.245, 0.245):
            p.tube("aluminium", (0.0035, 0.0035, 0.22), (x, y, 0.20), seg=4, smooth=False)
    for z in (0.09, 0.31):
        p.box("aluminium", (0.50, 0.012, 0.008), (0, -0.165, z))
        p.box("aluminium", (0.50, 0.012, 0.008), (0, 0.165, z))
        p.box("aluminium", (0.012, 0.34, 0.008), (-0.245, 0, z))
        p.box("aluminium", (0.012, 0.34, 0.008), (0.245, 0, z))
    p.box("aluminium", (0.49, 0.33, 0.006), (0, 0, 0.318))
    p.tube("orange_plastic", (0.075, 0.012, 0.075), (0.17, 0.0, 0.16), (math.pi / 2, 0, 0), seg=12, smooth=False)   # the wheel
    p.tube("aluminium", (0.006, 0.006, 0.05), (0.17, 0, 0.12), seg=4, smooth=False)
    p.box("wood", (0.11, 0.09, 0.08), (-0.14, 0.04, 0.13))                                                           # the house
    p.tube("wood_dark", (0.06, 0.06, 0.05), (-0.14, 0.04, 0.19), (0, 0, 0), seg=4, top=0.1, smooth=False)
    p.ball("paint_blue", (0.012, 0.010, 0.030), (-0.24, -0.10, 0.22), seg=(6, 5))                                   # the water bottle
    return [p]


def birdcage():
    p = Part("pet_birdcage", "A bird cage on its tray: bars, a perch 0.26 m up, a seed dish and a ring on top. 0.42 x 0.34 x 0.67 m. Origin: the ground under its middle.", 1100)
    p.box("paint_white", (0.42, 0.34, 0.07), (0, 0, 0.035))
    n = 11
    for i in range(n):
        a = 2 * math.pi * i / n
        x, y = math.cos(a) * 0.19, math.sin(a) * 0.15
        p.tube("aluminium", (0.0032, 0.0032, 0.46), (x, y, 0.31), seg=4, smooth=False)
    for z in (0.10, 0.53):
        p.torus("aluminium", 0.17, 0.0045, (0, 0, z), nu=22, nv=4)
    p.tube("aluminium", (0.17, 0.14, 0.12), (0, 0, 0.59), seg=n * 2, top=0.12, smooth=False, caps=False)
    p.torus("aluminium", 0.03, 0.004, (0, 0, 0.665), nu=10, nv=4)
    p.tube("wood", (0.012, 0.012, 0.34), (0, 0, 0.26), (0, math.pi / 2, 0.0), seg=6, smooth=True)                    # the perch
    p.tube("stainless", (0.035, 0.035, 0.03), (0.10, 0, 0.12), seg=10, top=1.3, smooth=True)                         # the dish
    return [p]


def perch():
    p = Part("pet_perch", "A parrot's stand: a weighted round foot, a pole and a crossbar 1.05 m up with a seed cup at one end. Origin: the ground under the pole; the bird stands on the bar's middle.", 320)
    p.tube("plastic_grey", (0.19, 0.19, 0.03), (0, 0, 0.015), seg=14, smooth=False)
    p.tube("wood_dark", (0.016, 0.016, 1.02), (0, 0, 0.54), seg=7)
    p.tube("wood", (0.017, 0.017, 0.50), (0, 0, 1.05), (0, math.pi / 2, 0), seg=7)
    p.tube("stainless", (0.035, 0.035, 0.035), (0.215, 0, 1.085), seg=9, top=1.25)
    p.torus("aluminium", 0.04, 0.004, (-0.20, 0, 0.99), nu=10, nv=4, axis=(0, 1, 0))                                 # a ring to swing on
    return [p]


def scratch_post():
    p = Part("pet_scratch_post", "A cat's scratching post: a rope bound post 0.55 m high on a square foot, with a small platform. Origin: the ground under its middle.", 200)
    p.box("wool_blue", (0.36, 0.36, 0.03), (0, 0, 0.015))
    p.tube("cardboard", (0.045, 0.045, 0.50), (0, 0, 0.28), seg=9)
    for z in (0.12, 0.22, 0.32, 0.42):
        p.torus("bristle", 0.045, 0.004, (0, 0, z), nu=9, nv=3)
    p.box("wool_blue", (0.26, 0.26, 0.03), (0, 0, 0.545))
    return [p]


def ball():
    p = Part("pet_ball", "A play ball, 0.08 m across. Origin: the ground under it.", 220)
    p.ball("nylon_red", (0.04, 0.04, 0.04), (0, 0, 0.04), seg=(10, 7))
    p.torus("linen", 0.040, 0.0035, (0, 0, 0.04), nu=14, nv=4)
    return [p]


def bone():
    p = Part("pet_bone", "A chew bone, 0.20 m long. Origin: the ground under its middle.", 260)
    p.tube("linen", (0.016, 0.016, 0.14), (0, 0, 0.018), (0, math.pi / 2, math.pi / 2), seg=8)
    for sy in (-1, 1):
        for sx in (-1, 1):
            p.ball("linen", (0.019, 0.019, 0.019), (sx * 0.012, sy * 0.080, 0.020), seg=(7, 5))
    return [p]


def food_bag():
    p = Part("pet_food_bag", "A sack of pet food, 0.30 x 0.14 x 0.46 m, with a red band. Origin: the ground under it.", 200)
    p.box("cardboard", (0.30, 0.14, 0.44), (0, 0, 0.22))
    p.box("nylon_red", (0.305, 0.145, 0.10), (0, 0, 0.24))
    p.box("cardboard", (0.28, 0.05, 0.04), (0, 0, 0.46), (0, 0, 0))
    return [p]


def lead_grip():
    p = Part("pet_lead_grip", "The grip of a dog's lead: a loop of red webbing in the hand. Origin: the loop's middle.", 160)
    p.torus("nylon_red", 0.04, 0.006, (0, 0, 0), nu=12, nv=4)
    return [p]


def all_parts():
    out = []
    for name in DOGS:
        out.extend(dog_parts(name))
    out.extend(cat_parts())
    out.extend(hamster())
    out.append(bird("budgie", 1.0, "plastic_green", "paint_yellow", "orange_plastic", "paint_blue", "plastic_green", None,
                    "A budgie standing, 0.18 m tall: green with a yellow head and a blue tail. Origin: the ground under its feet; the wings are a part of their own (pet_budgie_wing)."))
    out.append(wing("budgie", 1.0, "plastic_green", "paint_yellow", "One budgie wing at its shoulder (the origin); two are put either side and flapped about the Y axis."))
    out.append(bird("parrot", 1.9, "paint_red", "paint_red", "linen", "paint_red", "paint_blue", "linen",
                    "A parrot standing, 0.34 m tall: red with blue and yellow wings, a long tail, a pale hooked beak and a white cheek. Origin: the ground under its feet; the wings are a part of their own (pet_parrot_wing)."))
    out.append(wing("parrot", 1.9, "paint_blue", "paint_yellow", "One parrot wing at its shoulder (the origin); two are put either side and flapped about the Y axis."))
    out.extend(bed())
    out.extend(bowls())
    out.extend(litter())
    out.extend(cage())
    out.extend(birdcage())
    out.extend(perch())
    out.extend(scratch_post())
    out.extend(ball())
    out.extend(bone())
    out.extend(food_bag())
    out.extend(lead_grip())
    return out


def export(part):
    obj = part.make()
    folder = os.path.join(MODELS, part.id)
    os.makedirs(folder, exist_ok=True)
    for o in bpy.context.scene.objects:
        o.select_set(o is obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.gltf(filepath=os.path.join(folder, part.id + ".glb"), export_format="GLB", use_selection=True, export_yup=True,
                              export_apply=True, export_materials="EXPORT", export_image_format="NONE", export_cameras=False, export_lights=False)
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    with open(os.path.join(folder, part.id + ".json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump({"budget": max(part.budget, int(tris * 1.15) // 10 * 10 + 10), "material": part.material,
                   "pivot": "see the note", "note": part.note}, f, indent=1)
        f.write("\n")
    print("MADE", part.id, "triangles", tris, "materials", part.mats)
    return tris


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    total = 0
    for part in all_parts():
        if wanted and part.id not in wanted:
            part.bm.free()
            continue
        total += export(part)
        for o in list(bpy.context.scene.objects):
            bpy.data.objects.remove(o, do_unlink=True)
    print("TOTAL triangles", total)


if __name__ == "__main__":
    main()
