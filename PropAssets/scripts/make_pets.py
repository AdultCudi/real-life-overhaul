"""The pets' models (feature/s52-pets): the animals of the Pets feature and the things that stand for them, made by script.

    blender -b -P PropAssets/scripts/make_pets.py                  every part: models/<id>/<id>.glb and .json
    blender -b -P PropAssets/scripts/make_pets.py -- pet_cat_body  only the parts named

Each animal is a few parts the mod moves by code (Scripts/Pets/PetBody): the body with the neck, the head (turns to look at the
player), the tail (wags, hangs) and a leg (four of the same, swung from the hip). A part's origin is its joint:

    body   the ground under the middle of the torso (the torso stands at the hip height above it)
    head   the neck's joint, at the body's front
    tail   the tail's root at the body's back
    leg    the hip joint (the leg hangs down from it)

RIG below is the one table of where the joints are; Scripts/Pets/PetRig.cs holds the same numbers and EconomyCheck's PetChecks
reads this file's RIG to prove it. Fur is the plain light swatch 'paint_white': the mod draws it tinted with the breed's or the
coat's colour (PropLibrary.Tinted), so three breeds or coats are one set of shapes each, and the eyes, noses and pads are dark swatches
that a tint leaves dark. Birds are untinted (their own swatches). Plain finishes only: no picture goes into the bundle's atlas.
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
 "dog_retriever": {"hip": 0.30, "torso": 0.340, "neck": [0.00, 0.30, 0.52], "tail": [0.00, -0.31, 0.43], "legs": [0.075, 0.20, -0.20], "length": 0.60, "tint": [0.93, 0.74, 0.40]},
 "dog_terrier":   {"hip": 0.17, "torso": 0.205, "neck": [0.00, 0.18, 0.31], "tail": [0.00, -0.19, 0.26], "legs": [0.052, 0.12, -0.12], "length": 0.36, "tint": [0.97, 0.95, 0.90]},
 "dog_shepherd":  {"hip": 0.34, "torso": 0.385, "neck": [0.00, 0.34, 0.58], "tail": [0.00, -0.35, 0.47], "legs": [0.080, 0.22, -0.22], "length": 0.68, "tint": [0.55, 0.40, 0.26]},
 "cat":           {"hip": 0.14, "torso": 0.185, "neck": [0.00, 0.17, 0.26], "tail": [0.00, -0.18, 0.22], "legs": [0.045, 0.11, -0.11], "length": 0.34, "tint": [0.90, 0.55, 0.25]}
}
""")
# RIG-END

SWATCH = {   # the atlas's own finishes (scripts/atlas.py), sRGB, only for the preview renders here
    "paint_white": (0.86, 0.87, 0.86), "rubber_black": (0.045, 0.045, 0.05), "gloss_black": (0.02, 0.02, 0.025),
    "stainless": (0.74, 0.75, 0.76), "wood": (0.60, 0.44, 0.26), "wood_dark": (0.30, 0.15, 0.07), "cardboard": (0.62, 0.47, 0.30),
    "wool_blue": (0.28, 0.36, 0.48), "nylon_red": (0.72, 0.07, 0.06), "plastic_grey": (0.10, 0.10, 0.11), "linen": (0.90, 0.90, 0.88),
    "plastic_green": (0.05, 0.42, 0.19), "paint_yellow": (0.95, 0.72, 0.05), "paint_blue": (0.06, 0.18, 0.50), "paint_red": (0.70, 0.07, 0.05),
    "orange_plastic": (0.92, 0.30, 0.05), "aluminium": (0.72, 0.74, 0.76), "tent_yellow": (0.97, 0.80, 0.05), "canvas_mail": (0.20, 0.30, 0.42),
    "sausage": (0.62, 0.22, 0.12),
}
FUR, DARK, SHINE = "paint_white", "rubber_black", "gloss_black"


class Part:
    """One mesh being built: primitives added with a swatch each, then made into an object."""

    def __init__(self, pid, note, budget, material="lit"):
        self.id, self.note, self.budget, self.material = pid, note, budget, material
        self.bm = bmesh.new()
        self.mats = []

    def mat(self, swatch):
        if swatch not in self.mats:
            self.mats.append(swatch)
        return self.mats.index(swatch)

    def _finish(self, verts, swatch, smooth):
        index = self.mat(swatch)
        faces = {f for v in verts for f in v.link_faces}
        for f in faces:
            f.material_index = index
            f.smooth = smooth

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

    def loft(self, swatch, rings, seg=10, smooth=True):
        """A body lofted through rings along Y: each ring is (y, centre height, half width, half height); both ends are closed."""
        made = []
        before = None
        for (y, zc, rx, rz) in rings:
            ring = [self.bm.verts.new((rx * math.cos(2 * math.pi * k / seg), y, zc + rz * math.sin(2 * math.pi * k / seg))) for k in range(seg)]
            made.extend(ring)
            if before is not None:
                for k in range(seg):
                    self.bm.faces.new((before[k], before[(k + 1) % seg], ring[(k + 1) % seg], ring[k]))
            before = ring
        first = made[:seg]
        self.bm.faces.new(first)
        self.bm.faces.new(before)
        bmesh.ops.recalc_face_normals(self.bm, faces=list({f for v in made for f in v.link_faces}))
        self._finish(made, swatch, smooth)

    def torus(self, swatch, major, minor, loc=(0, 0, 0), nu=14, nv=6, squash=1.0):
        verts = []
        rows = []
        for i in range(nu):
            row = []
            u = 2 * math.pi * i / nu
            for j in range(nv):
                v = 2 * math.pi * j / nv
                x = (major + minor * math.cos(v)) * math.cos(u)
                y = (major + minor * math.cos(v)) * math.sin(u)
                z = minor * math.sin(v) * squash
                row.append(self.bm.verts.new((x + loc[0], y + loc[1], z + loc[2])))
            rows.append(row)
            verts.extend(row)
        for i in range(nu):
            for j in range(nv):
                self.bm.faces.new((rows[i][j], rows[(i + 1) % nu][j], rows[(i + 1) % nu][(j + 1) % nv], rows[i][(j + 1) % nv]))
        self._finish(verts, swatch, True)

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


# ------------------------------------------------------------------------------------------------------------ the dogs and the cat

DOGS = {
    # torso length, width, height; head radius; snout length; ear kind; tail kind; the leg's thickness
    "dog_retriever": dict(L=0.60, W=0.21, H=0.25, head=0.100, snout=0.085, ears="floppy", tail="plume", leg=0.050, chest=1.12),
    "dog_terrier": dict(L=0.36, W=0.15, H=0.18, head=0.074, snout=0.050, ears="fold", tail="stub", leg=0.034, chest=1.0),
    "dog_shepherd": dict(L=0.68, W=0.21, H=0.27, head=0.098, snout=0.105, ears="prick", tail="brush", leg=0.050, chest=1.08),
}


def dog_parts(name):
    p = DOGS[name]
    rig = RIG[name]
    hip, tz = rig["hip"], rig["torso"]
    L, W, H = p["L"], p["W"], p["H"]
    out = []

    body = Part("pet_%s_body" % name, "The dog's body: torso, chest, rump and the neck up to its joint. Origin on the ground under the torso's middle. Joints: head %s, tail %s, legs %s (RIG)." % (rig["neck"], rig["tail"], rig["legs"]), 1200)
    nx, ny, nz = rig["neck"]
    c = p["chest"]
    body.loft(FUR, [
        (-L * 0.50, tz + H * 0.02, W * 0.20, H * 0.24),
        (-L * 0.44, tz + H * 0.03, W * 0.42, H * 0.44),
        (-L * 0.30, tz + H * 0.02, W * 0.50, H * 0.49),
        (-L * 0.08, tz, W * 0.48, H * 0.48),
        (L * 0.12, tz + H * 0.03, W * 0.50 * c, H * 0.50 * c),
        (L * 0.30, tz + H * 0.07, W * 0.48 * c, H * 0.50 * c),
        (L * 0.43, tz + H * 0.20, W * 0.36, H * 0.40),
        ((L * 0.43 + ny) / 2, (tz + H * 0.20 + nz) / 2, W * 0.28, W * 0.30),
        (ny, nz - W * 0.05, W * 0.24, W * 0.24),
    ], seg=12)
    out.append(body)

    head = Part("pet_%s_head" % name, "The dog's head with its snout, nose, eyes and ears. Origin: the neck's joint; the face looks along +Y." , 700)
    r, s = p["head"], p["snout"]
    head.ball(FUR, (r * 0.92, r * 1.05, r * 0.92), (0, r * 0.70, r * 0.52), seg=(14, 9))
    head.ball(FUR, (r * 0.56, s * 0.95, r * 0.46), (0, r * 1.40 + s * 0.35, r * 0.30), seg=(12, 8))         # the muzzle
    head.ball(FUR, (r * 0.50, s * 0.75, r * 0.22), (0, r * 1.35 + s * 0.30, r * 0.04), seg=(10, 6))         # the jaw
    head.ball(DARK, (r * 0.27, r * 0.20, r * 0.18), (0, r * 1.40 + s * 1.28, r * 0.40), seg=(8, 6))        # the nose
    for side in (-1, 1):
        head.ball(SHINE, (r * 0.14, r * 0.10, r * 0.14), (side * r * 0.5, r * 1.32, r * 0.84), seg=(7, 5))   # an eye
        if p["ears"] == "floppy":
            head.ball(FUR, (r * 0.16, r * 0.42, r * 0.58), (side * r * 0.97, r * 0.55, r * 0.42), (0.12, 0, side * -0.18), seg=(8, 6))
        elif p["ears"] == "prick":
            head.tube(FUR, (r * 0.40, r * 0.16, r * 0.95), (side * r * 0.52, r * 0.42, r * 1.38), (0, side * 0.22, 0), seg=4, top=0.12)
        else:   # fold: a small triangle flopped forward
            head.tube(FUR, (r * 0.34, r * 0.14, r * 0.62), (side * r * 0.62, r * 0.5, r * 1.25), (0.5, side * 0.35, 0), seg=4, top=0.2)
    out.append(head)

    tail = Part("pet_%s_tail" % name, "The dog's tail from its root, hanging back and a little up along -Y." , 200)
    if p["tail"] == "plume":
        tail.limb(FUR, (0, 0, 0), (0, -0.20, 0.05), 0.034, 0.030, seg=7)
        tail.limb(FUR, (0, -0.20, 0.05), (0, -0.34, 0.12), 0.030, 0.010, seg=7)
    elif p["tail"] == "brush":
        tail.limb(FUR, (0, 0, 0), (0, -0.22, -0.04), 0.036, 0.034, seg=7)
        tail.limb(FUR, (0, -0.22, -0.04), (0, -0.38, -0.13), 0.034, 0.010, seg=7)
    else:
        tail.limb(FUR, (0, 0, 0), (0, -0.07, 0.07), 0.020, 0.010, seg=6)
    out.append(tail)

    leg = Part("pet_%s_leg" % name, "A dog's leg, the same for all four, hanging from the hip joint (the origin) down to the ground.", 260)
    t, z = p["leg"], hip
    leg.limb(FUR, (0, 0, 0), (0, 0.015, -z * 0.5), t * 1.00, t * 0.62, seg=7)
    leg.limb(FUR, (0, 0.015, -z * 0.5), (0, 0.0, -z * 0.92), t * 0.62, t * 0.50, seg=7)
    leg.ball(FUR, (t * 0.80, t * 1.35, t * 0.55), (0, 0.035, -z + t * 0.50), seg=(9, 6))
    leg.ball(DARK, (t * 0.50, t * 0.75, t * 0.12), (0, 0.04, -z + t * 0.10), seg=(8, 4))                    # the pad
    out.append(leg)
    return out


def cat_parts():
    rig = RIG["cat"]
    hip, tz = rig["hip"], rig["torso"]
    L, W, H = 0.34, 0.115, 0.15
    out = []
    body = Part("pet_cat_body", "The cat's body: torso, chest, rump and the neck up to its joint. Origin on the ground under the torso's middle. Joints: head %s, tail %s, legs %s (RIG)." % (rig["neck"], rig["tail"], rig["legs"]), 900)
    nx, ny, nz = rig["neck"]
    body.loft(FUR, [
        (-L * 0.50, tz + H * 0.02, W * 0.22, H * 0.26),
        (-L * 0.42, tz + H * 0.03, W * 0.46, H * 0.46),
        (-L * 0.25, tz + H * 0.02, W * 0.50, H * 0.50),
        (-L * 0.02, tz, W * 0.46, H * 0.47),
        (L * 0.18, tz + H * 0.04, W * 0.50, H * 0.52),
        (L * 0.34, tz + H * 0.10, W * 0.45, H * 0.48),
        (L * 0.45, tz + H * 0.24, W * 0.34, H * 0.38),
        (ny, nz - W * 0.06, W * 0.26, W * 0.27),
    ], seg=11)
    out.append(body)

    head = Part("pet_cat_head", "The cat's head with its nose, eyes, whiskerless muzzle and pointed ears. Origin: the neck's joint; looks along +Y.", 600)
    r = 0.062
    head.ball(FUR, (r * 1.0, r * 0.95, r * 0.88), (0, r * 0.7, r * 0.5), seg=(12, 8))
    head.ball(FUR, (r * 0.42, r * 0.36, r * 0.30), (0, r * 1.5, r * 0.32), seg=(8, 6))
    head.ball(DARK, (r * 0.12, r * 0.09, r * 0.08), (0, r * 1.82, r * 0.40), seg=(6, 4))
    for side in (-1, 1):
        head.ball(SHINE, (r * 0.15, r * 0.08, r * 0.17), (side * r * 0.46, r * 1.40, r * 0.66), seg=(7, 5))
        head.tube(FUR, (r * 0.52, r * 0.14, r * 0.86), (side * r * 0.60, r * 0.55, r * 1.22), (0, side * 0.26, 0), seg=4, top=0.1)
    out.append(head)

    tail = Part("pet_cat_tail", "The cat's tail from its root, curving up behind it along -Y.", 260)
    n = 9
    pts = [(0, -0.17 * math.sin(0.78 * math.pi * i / n), 0.15 * (1 - math.cos(0.78 * math.pi * i / n))) for i in range(n + 1)]
    for i in range(n):
        tail.limb(FUR, pts[i], pts[i + 1], 0.021 - i * 0.0008, 0.021 - (i + 1) * 0.0008, seg=6)
    out.append(tail)

    leg = Part("pet_cat_leg", "A cat's leg, the same for all four, hanging from the hip joint (the origin).", 200)
    z = hip
    leg.limb(FUR, (0, 0, 0), (0, 0.01, -z * 0.55), 0.028, 0.017, seg=7)
    leg.limb(FUR, (0, 0.01, -z * 0.55), (0, 0, -z * 0.92), 0.017, 0.015, seg=7)
    leg.ball(FUR, (0.022, 0.034, 0.017), (0, 0.018, -z + 0.012), seg=(8, 5))
    out.append(leg)
    return out


# ------------------------------------------------------------------------------------------------------------ the small ones

def hamster():
    p = Part("pet_hamster", "A golden hamster sitting up, 0.12 m long: the whole animal in one piece, turned in place by code. Origin: the ground under it.", 700)
    p.ball(FUR, (0.050, 0.062, 0.048), (0, 0, 0.050), seg=(12, 8))                    # the body, fat
    p.ball(FUR, (0.040, 0.042, 0.036), (0, 0.044, 0.078), seg=(10, 7))               # the head
    p.ball(FUR, (0.022, 0.030, 0.018), (0, 0.075, 0.068), seg=(8, 6))                # the cheeks and muzzle
    p.ball(DARK, (0.008, 0.006, 0.006), (0, 0.100, 0.072), seg=(6, 4))               # the nose
    for side in (-1, 1):
        p.ball(SHINE, (0.006, 0.005, 0.006), (side * 0.020, 0.074, 0.092), seg=(6, 4))
        p.ball(FUR, (0.014, 0.006, 0.014), (side * 0.030, 0.034, 0.112), seg=(7, 5))
        p.ball(FUR, (0.014, 0.022, 0.010), (side * 0.040, 0.014, 0.012), seg=(7, 4))      # a foot
        p.ball(FUR, (0.008, 0.012, 0.008), (side * 0.016, 0.062, 0.040), seg=(6, 4))      # a paw held up
    return [p]


def bird(name, body, belly, head, beak, wing, tail, size, notes):
    """A bird standing: body upright, the wings a part of their own that flaps."""
    s = size
    p = Part("pet_%s" % name, notes, 700)
    p.ball(body, (0.050 * s, 0.065 * s, 0.075 * s), (0, 0, 0.150 * s), (0.3, 0, 0), seg=(12, 8))
    p.ball(belly, (0.044 * s, 0.050 * s, 0.062 * s), (0, 0.022 * s, 0.140 * s), (0.3, 0, 0), seg=(10, 7))
    p.ball(head, (0.044 * s, 0.048 * s, 0.046 * s), (0, 0.036 * s, 0.245 * s), seg=(10, 7))
    p.tube(beak, (0.014 * s, 0.014 * s, 0.032 * s), (0, 0.086 * s, 0.238 * s), (math.radians(100), 0, 0), seg=5, top=0.15)
    for side in (-1, 1):
        p.ball(SHINE, (0.007 * s, 0.006 * s, 0.007 * s), (side * 0.034 * s, 0.062 * s, 0.256 * s), seg=(6, 4))
        p.limb(beak, (side * 0.020 * s, 0, 0.100 * s), (side * 0.020 * s, 0.01 * s, 0.006 * s), 0.007 * s, 0.006 * s, seg=5)
        p.ball(beak, (0.016 * s, 0.026 * s, 0.006 * s), (side * 0.020 * s, 0.020 * s, 0.006 * s), seg=(6, 4))
    p.box(tail, (0.030 * s, 0.006 * s, 0.150 * s), (0, -0.085 * s, 0.100 * s), (0.85, 0, 0))
    p.box(tail, (0.016 * s, 0.006 * s, 0.140 * s), (0.012 * s, -0.090 * s, 0.092 * s), (0.88, 0, 0.08))
    return p, size


def wing(name, swatch, size, notes):
    w = Part("pet_%s_wing" % name, notes, 160)
    s = size
    w.ball(swatch, (0.010 * s, 0.050 * s, 0.085 * s), (0, -0.012 * s, -0.055 * s), (0.25, 0, 0), seg=(8, 6))
    return w


# ------------------------------------------------------------------------------------------------------------ what stands in the home

def bed():
    p = Part("pet_bed", "A round pet bed, 0.60 m across and 0.14 m high: a cushioned rim round a soft floor. Origin: the ground under its middle.", 500)
    p.torus("wool_blue", 0.235, 0.075, (0, 0, 0.075), nu=16, nv=7)
    p.tube("linen", (0.23, 0.23, 0.05), (0, 0, 0.035), seg=16, smooth=False)
    return [p]


def bowls():
    p = Part("pet_bowls", "Two steel bowls on a mat, one with water and one with food: 0.46 m long. Origin: the ground under the middle of the mat.", 450)
    p.box("plastic_grey", (0.46, 0.26, 0.012), (0, 0, 0.006))
    for x, fc in ((-0.11, None), (0.11, "cardboard")):
        p.tube("stainless", (0.085, 0.085, 0.060), (x, 0, 0.042), seg=14, top=1.35, smooth=True)
        if fc:
            p.ball(fc, (0.075, 0.075, 0.030), (x, 0, 0.074), seg=(10, 5))
        else:
            p.tube("aluminium", (0.078, 0.078, 0.004), (x, 0, 0.060), seg=14, smooth=False)
    return [p]


def litter():
    p = Part("pet_litter", "A cat's litter tray with a raised rim and a heap of litter: 0.42 x 0.32 m. Origin: the ground under its middle.", 260)
    p.box("plastic_grey", (0.42, 0.32, 0.10), (0, 0, 0.05))
    p.box("cardboard", (0.37, 0.27, 0.02), (0, 0, 0.105))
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
    p = Part("pet_birdcage", "A bird cage on its tray: bars, a perch, a seed dish and a ring on top. 0.42 x 0.34 x 0.62 m. Origin: the ground under its middle.", 1100)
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
            p.ball("linen", (0.019, 0.019, 0.019), (sx * 0.012, sy * 0.098, 0.020), seg=(8, 6))
    return [p]


def food_bag():
    p = Part("pet_food_bag", "A sack of pet food, 0.30 x 0.14 x 0.46 m, with a stripe. Origin: the ground under it.", 200)
    p.box("cardboard", (0.30, 0.14, 0.44), (0, 0, 0.22))
    p.box("nylon_red", (0.305, 0.145, 0.10), (0, 0, 0.24))
    p.box("cardboard", (0.28, 0.05, 0.04), (0, 0, 0.46), (0, 0, 0))
    return [p]


def collar_lead():
    p = Part("pet_lead_grip", "The grip of a dog's lead: a loop of red webbing in the hand. Origin: the loop's middle.", 160)
    p.torus("nylon_red", 0.04, 0.006, (0, 0, 0), nu=12, nv=4)
    return [p]


def all_parts():
    out = []
    for name in DOGS:
        out.extend(dog_parts(name))
    out.extend(cat_parts())
    out.extend(hamster())
    b, _ = bird("budgie", "plastic_green", "plastic_green", "paint_yellow", "orange_plastic", "plastic_green", "paint_blue", 1.0,
                "A budgie standing, 0.20 m tall (0.30 with its tail): green with a yellow face. Origin: the ground under its feet; the wings are a part of their own (pet_budgie_wing).")
    out.append(b)
    out.append(wing("budgie", "plastic_green", 1.0, "One budgie wing at its shoulder (the origin); two are put either side and flapped about the Y axis."))
    b, _ = bird("parrot", "paint_red", "paint_red", "paint_red", "linen", "paint_blue", "paint_blue", 1.75,
                "A parrot standing, 0.36 m tall: red with blue wings and tail. Origin: the ground under its feet; the wings are a part of their own (pet_parrot_wing).")
    out.append(b)
    out.append(wing("parrot", "paint_blue", 1.75, "One parrot wing at its shoulder (the origin); two are put either side and flapped about the Y axis."))
    out.extend(bed())
    out.extend(bowls())
    out.extend(litter())
    out.extend(cage())
    out.extend(birdcage())
    out.extend(ball())
    out.extend(bone())
    out.extend(food_bag())
    out.extend(collar_lead())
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
    return obj


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for part in all_parts():
        if wanted and part.id not in wanted:
            part.bm.free()
            continue
        export(part)
        for o in list(bpy.context.scene.objects):
            bpy.data.objects.remove(o, do_unlink=True)


if __name__ == "__main__":
    main()
