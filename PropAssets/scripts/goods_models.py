"""
The goods' models (feature "Goods": gym goods and flowers): one small low-poly prop each, made by script in Blender and
exported to models/<id>/<id>.glb with its <id>.json, as README.md "Adding a prop from Blender" asks. Plain finishes only: every
material is a swatch (atlas.py MODEL_SWATCHES), so no picture is baked. Z up, Y forward, the origin on the ground under the
middle of the footprint, scale 1, rotation applied.

    blender -b -P PropAssets/scripts/goods_models.py                 # writes every model folder
    blender -b -P PropAssets/scripts/goods_models.py -- icons        # also renders the icons (EEVEE, the GPU) to the mod's Bundles/goods_icons/

The ids are the item names' second part with a "goods_" in front (the mod's Goods/GoodsCatalogue.cs lists the same).
"""
import json
import math
import os
import sys

import bpy
import bmesh
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
MODELS = os.path.join(ROOT, "models")
ICONS = os.path.join(os.path.dirname(ROOT), "Assets", "Mods", "RealLifeOverhaul", "Bundles", "goods_icons")
# The items' ids differ from the models' names where the model's name has an underscore the item's cannot have.
ICON_NAME = {"goods_protein_shake": "proteinshake", "goods_protein_bar": "proteinbar", "goods_supplement_tub": "supplements"}

# Swatch name -> (sRGB colour, metallic, roughness). The mod's atlas paints these (scripts/atlas.py MODEL_SWATCHES holds the same).
SWATCHES = {
    "bloom_red": ((0.78, 0.07, 0.10), 0.0, 0.55), "bloom_pink": ((0.93, 0.50, 0.65), 0.0, 0.55),
    "bloom_white": ((0.96, 0.95, 0.90), 0.0, 0.5), "bloom_yellow": ((0.97, 0.80, 0.10), 0.0, 0.55),
    "bloom_purple": ((0.45, 0.16, 0.62), 0.0, 0.5), "bloom_orange": ((0.95, 0.48, 0.10), 0.0, 0.55),
    "bloom_violet": ((0.55, 0.42, 0.80), 0.0, 0.6), "stem": ((0.18, 0.40, 0.14), 0.0, 0.6),
    "pot_clay": ((0.72, 0.38, 0.22), 0.0, 0.7), "soil": ((0.20, 0.12, 0.08), 0.0, 0.9),
    "sun_brown": ((0.30, 0.17, 0.07), 0.0, 0.7), "succulent": ((0.45, 0.62, 0.45), 0.0, 0.6),
    "tub_white": ((0.92, 0.92, 0.90), 0.0, 0.4), "tub_blue": ((0.10, 0.28, 0.62), 0.0, 0.4),
    "lid_dark": ((0.07, 0.07, 0.08), 0.0, 0.35), "shake_cream": ((0.90, 0.82, 0.66), 0.0, 0.35),
    "shake_choc": ((0.32, 0.18, 0.10), 0.0, 0.4), "bar_wrap": ((0.62, 0.10, 0.10), 0.0, 0.4),
    "bar_gold": ((0.88, 0.66, 0.22), 0.3, 0.35), "shaker_green": ((0.12, 0.55, 0.30), 0.0, 0.35),
    "carton": ((0.62, 0.47, 0.30), 0.0, 0.6),
}


def srgb_to_linear(c):
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def material(name):
    key = "swatch_" + name
    if key in bpy.data.materials:
        return bpy.data.materials[key]
    colour, metallic, rough = SWATCHES[name]
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = srgb_to_linear(colour) + (1.0,)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = rough
    return m


class Build:
    """One model: shapes added by swatch, joined into a single mesh with one slot a swatch. Every shape winds its faces outward
    itself (the game draws a face from its front only): a thin leaf or petal has a face on each side, an open pot its inner wall."""

    def __init__(self):
        self.parts = []   # (swatch, bmesh)

    def _bm(self, swatch):
        bm = bmesh.new()
        self.parts.append((swatch, bm))
        return bm

    def cyl(self, swatch, x, y, z0, r0, r1, h, seg=8, cap_bottom=True, cap_top=True):
        """A cone frustum from radius r0 at z0 to r1 at z0 + h, about the point (x, y)."""
        bm = self._bm(swatch)
        ring0 = [bm.verts.new((x + r0 * math.cos(2 * math.pi * i / seg), y + r0 * math.sin(2 * math.pi * i / seg), z0)) for i in range(seg)]
        ring1 = [bm.verts.new((x + r1 * math.cos(2 * math.pi * i / seg), y + r1 * math.sin(2 * math.pi * i / seg), z0 + h)) for i in range(seg)]
        for i in range(seg):
            j = (i + 1) % seg
            bm.faces.new((ring0[i], ring0[j], ring1[j], ring1[i]))
        if cap_bottom and r0 > 0:
            bm.faces.new(list(reversed(ring0)))
        if cap_top and r1 > 0:
            bm.faces.new(ring1)
        return bm

    def lip(self, swatch, z0, z1, outer, inner, seg=10):
        """A pot's rim: its outer wall from z0 to z1, the ring on top, and the inner wall back down to z0."""
        bm = self._bm(swatch)
        rings = [[bm.verts.new((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)]
                 for r, z in ((outer, z0), (outer, z1), (inner, z1), (inner, z0))]
        for a, b in zip(rings, rings[1:]):
            for i in range(seg):
                j = (i + 1) % seg
                bm.faces.new((a[i], a[j], b[j], b[i]))
        return bm

    def cup(self, swatch, x, y, z, rows, tips, heart, seg=6):
        """A closed flower cup about the point (x, y): from its foot at z over rings of (radius, height over z), the last one's
        every second corner raised by tips (its petals' points), closed over its heart, a point at that height."""
        bm = self._bm(swatch)
        rings = []
        for n, (r, h) in enumerate(rows):
            last = n == len(rows) - 1
            rings.append([bm.verts.new((x + r * math.cos(2 * math.pi * i / seg), y + r * math.sin(2 * math.pi * i / seg),
                                        z + h + (tips if last and i % 2 == 0 else 0.0))) for i in range(seg)])
        foot = bm.verts.new((x, y, z))
        for i in range(seg):
            bm.faces.new((foot, rings[0][(i + 1) % seg], rings[0][i]))
        for a, b in zip(rings, rings[1:]):
            for i in range(seg):
                j = (i + 1) % seg
                bm.faces.new((a[i], a[j], b[j], b[i]))
        middle = bm.verts.new((x, y, z + heart))
        for i in range(seg):
            bm.faces.new((rings[-1][i], rings[-1][(i + 1) % seg], middle))
        return bm

    def bead(self, swatch, x, y, z, r, low, high, seg=5):
        """A floret: a ring of radius r at z, drawn to a point low under it and to one high over it."""
        bm = self._bm(swatch)
        ring = [bm.verts.new((x + r * math.cos(2 * math.pi * i / seg), y + r * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)]
        foot, tip = bm.verts.new((x, y, z - low)), bm.verts.new((x, y, z + high))
        for i in range(seg):
            j = (i + 1) % seg
            bm.faces.new((ring[i], ring[j], tip))
            bm.faces.new((foot, ring[j], ring[i]))
        return bm

    def box(self, swatch, x0, y0, z0, x1, y1, z1):
        bm = self._bm(swatch)
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co = Vector((x0 + (v.co.x + 0.5) * (x1 - x0), y0 + (v.co.y + 0.5) * (y1 - y0), z0 + (v.co.z + 0.5) * (z1 - z0)))
        return bm

    def stem(self, swatch, x, y, z0, tx, ty, tz, r=0.004, seg=4):
        """A thin prism from (x, y, z0) to the point (tx, ty, tz)."""
        bm = self._bm(swatch)
        a, b = Vector((x, y, z0)), Vector((tx, ty, tz))
        d = (b - a)
        length = d.length
        rot = d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        ring0, ring1 = [], []
        for i in range(seg):
            c = Vector((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), 0))
            ring0.append(bm.verts.new(a + rot @ c))
            ring1.append(bm.verts.new(a + rot @ (c * 0.7 + Vector((0, 0, length)))))
        for i in range(seg):
            j = (i + 1) % seg
            bm.faces.new((ring0[i], ring0[j], ring1[j], ring1[i]))
        return bm

    def petals(self, swatch, x, y, z, n, length, width, tilt, spin=0.0, aim=None, off=0.0, round_tip=0.0):
        """A ring of n flat petals around (x, y, z), each tilted out by tilt degrees from the way the flower looks (straight up, or
        along aim), from off metres beside its middle. round_tip: how much of its width a petal keeps at its tip (0: a point)."""
        bm = self._bm(swatch)
        turn = Vector(aim).normalized().to_track_quat("Z", "Y").to_matrix() if aim else Matrix.Identity(3)
        for i in range(n):
            ang = spin + 2 * math.pi * i / n
            out = Vector((math.cos(ang), math.sin(ang), 0))
            side = Vector((-math.sin(ang), math.cos(ang), 0))
            axis = (Vector((0, 0, math.cos(math.radians(tilt)))) + out * math.sin(math.radians(tilt))).normalized()
            base = out * off
            tip, mid = base + axis * length, base + axis * (length * 0.55)
            if round_tip > 0:
                corners = [base, mid + side * width, tip + side * width * round_tip, tip - side * width * round_tip, mid - side * width]
            else:
                corners = [base, mid + side * width, tip, mid - side * width]
            corners = [Vector((x, y, z)) + turn @ c for c in corners]
            bm.faces.new([bm.verts.new(c) for c in corners])
            bm.faces.new([bm.verts.new(c) for c in reversed(corners)])   # its own corners: seen from both sides
        return bm

    def disc(self, swatch, x, y, z, aim, r0, r1, h, seg=8):
        """A short closed cylinder at (x, y, z) that looks along aim: a flower's heart."""
        bm = self._bm(swatch)
        turn = Vector(aim).normalized().to_track_quat("Z", "Y").to_matrix()
        rings = [[bm.verts.new(Vector((x, y, z)) + turn @ Vector((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), up)))
                  for i in range(seg)] for r, up in ((r0, 0.0), (r1, h))]
        for i in range(seg):
            j = (i + 1) % seg
            bm.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[1])
        return bm

    def finish(self, name):
        for o in list(bpy.data.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        mesh = bpy.data.meshes.new(name)
        bm_all = bmesh.new()
        slots = []
        for swatch, bm in self.parts:
            if swatch not in slots:
                slots.append(swatch)
        for swatch, bm in self.parts:
            bmesh.ops.triangulate(bm, faces=bm.faces[:])
            index = slots.index(swatch)
            offset = {}
            for v in bm.verts:
                offset[v] = bm_all.verts.new(v.co)
            for f in bm.faces:
                nf = bm_all.faces.new([offset[v] for v in f.verts])
                nf.material_index = index
                nf.smooth = False
            bm.free()
        bm_all.to_mesh(mesh)
        bm_all.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        for swatch in slots:
            mesh.materials.append(material(swatch))
        for poly in mesh.polygons:
            poly.use_smooth = False
        return obj


# ---------------------------------------------------------------------------------------------- the pot every flower stands in

def pot(b, radius=0.052, height=0.075):
    b.cyl("pot_clay", 0, 0, 0.0, radius * 0.72, radius * 0.98, height - 0.014, seg=10, cap_top=False)
    b.lip("pot_clay", height - 0.016, height, radius * 1.06, radius * 0.94)
    soil = b._bm("soil")
    soil.faces.new([soil.verts.new((radius * 0.95 * math.cos(2 * math.pi * i / 10), radius * 0.95 * math.sin(2 * math.pi * i / 10), height - 0.010)) for i in range(10)])
    return height


def rose(petal):
    b = Build()
    top = pot(b)
    for i, (dx, dy, h) in enumerate(((0.0, 0.0, 0.205), (0.026, 0.012, 0.17), (-0.024, -0.014, 0.185))):
        look = (dx * 6, dy * 6 + 0.12, 1.0)   # each bloom leans out a little
        b.stem("stem", dx * 0.3, dy * 0.3, top - 0.012, dx, dy, h, r=0.0035)
        b.petals(petal, dx, dy, h, 5, 0.034, 0.018, 48, spin=0.5 * i, aim=look, off=0.002, round_tip=0.62)
        b.petals(petal, dx, dy, h + 0.002, 5, 0.034, 0.015, 24, spin=0.5 * i + 0.63, aim=look, off=0.004, round_tip=0.62)
        b.petals(petal, dx, dy, h + 0.004, 3, 0.032, 0.012, 4, spin=0.5 * i, aim=look, off=0.006, round_tip=0.7)
        b.petals("stem", dx, dy, h - 0.003, 4, 0.022, 0.006, 75, spin=0.4 * i, aim=look)
    return b


def lily(petal):
    b = Build()
    top = pot(b)
    for i, (dx, dy, h, ts) in enumerate(((0.0, 0.0, 0.2, 0.0), (0.03, 0.01, 0.16, 0.8), (-0.028, -0.012, 0.175, 1.5))):
        b.stem("stem", dx * 0.3, dy * 0.3, top - 0.012, dx, dy, h - 0.006, r=0.0035)
        b.petals(petal, dx, dy, h - 0.012, 6, 0.058, 0.014, 58, spin=ts)
        b.stem("bloom_yellow", dx, dy, h - 0.004, dx, dy, h + 0.022, r=0.0022, seg=3)
    return b


def tulip(petal):
    b = Build()
    top = pot(b)
    for i, (dx, dy, h) in enumerate(((0.0, 0.0, 0.2), (0.03, 0.008, 0.17), (-0.03, -0.01, 0.185))):
        b.stem("stem", dx * 0.3, dy * 0.3, top - 0.012, dx, dy, h - 0.002, r=0.0035)
        b.cup(petal, dx, dy, h - 0.006, ((0.021, 0.012), (0.0235, 0.026), (0.019, 0.038)), 0.011, 0.03, seg=8)
        b.petals("stem", dx * 0.5, dy * 0.5, top - 0.012, 2, 0.115, 0.012, 20, spin=i)
    return b


def orchid(petal):
    b = Build()
    top = pot(b, 0.05, 0.07)
    # An arching spike with five open blooms along it.
    pts = [(0.0, 0.0, top - 0.01), (0.012, 0.0, 0.14), (0.035, 0.004, 0.19), (0.062, 0.006, 0.205)]
    for a, c in zip(pts, pts[1:]):
        b.stem("stem", a[0], a[1], a[2], c[0], c[1], c[2], r=0.0035)
    for i, (x, z) in enumerate(((0.016, 0.152), (0.034, 0.184), (0.056, 0.204), (0.074, 0.196), (0.004, 0.12))):
        look = (0.5 * (-1) ** i, 1.0, 0.55)   # the blooms look to the front, turned a little to either side
        b.petals(petal, x, 0.009, z, 5, 0.026, 0.012, 78, spin=math.pi / 2 + 0.15 * i, aim=look, round_tip=0.45)
        b.disc("bloom_yellow", x, 0.009, z, look, 0.006, 0.004, 0.006, seg=5)
    b.petals("stem", 0.0, 0.0, top - 0.012, 3, 0.105, 0.015, 40, spin=0.4)
    return b


def sunflower(petal="bloom_yellow"):
    b = Build()
    top = pot(b, 0.056, 0.08)
    look = (0.0, 1.0, 0.75)   # its face to the front, half up
    b.stem("stem", 0, 0, top - 0.012, 0.0, 0.0, 0.2, r=0.0055)
    b.stem("stem", 0, 0, 0.2, 0.0, 0.012, 0.209, r=0.0039)
    b.petals(petal, 0.0, 0.012, 0.21, 12, 0.062, 0.012, 84, spin=0.0, aim=look)
    b.petals(petal, 0.0, 0.013, 0.211, 12, 0.052, 0.010, 78, spin=math.pi / 12, aim=look)
    b.disc("sun_brown", 0.0, 0.012, 0.209, look, 0.028, 0.024, 0.013, seg=10)
    b.petals("stem", 0.0, 0.0, top + 0.02, 2, 0.085, 0.02, 55, spin=0.5)
    return b


def lavender(petal="bloom_violet"):
    b = Build()
    top = pot(b)
    for i in range(7):
        ang = 2 * math.pi * i / 7
        dx, dy = 0.022 * math.cos(ang), 0.022 * math.sin(ang)
        h = 0.2 + 0.02 * (i % 3)
        b.stem("stem", dx * 0.4, dy * 0.4, top - 0.012, dx * 1.2, dy * 1.2, h - 0.05, r=0.002, seg=3)
        for k in range(4):
            b.bead(petal, dx * 1.2, dy * 1.2, h - 0.05 + k * 0.017, 0.0085 - 0.0012 * k, 0.008, 0.02)
    return b


def daisy(petal="bloom_white"):
    b = Build()
    top = pot(b)
    for i, (dx, dy, h) in enumerate(((0.0, 0.0, 0.17), (0.028, 0.012, 0.145), (-0.026, -0.014, 0.155))):
        look = (dx * 8, dy * 8 + 0.3, 1.0)   # each looks up and out, the way it grows
        b.stem("stem", dx * 0.3, dy * 0.3, top - 0.012, dx, dy, h, r=0.003, seg=3)
        b.petals(petal, dx, dy, h, 9, 0.03, 0.0075, 80, spin=0.2 * i, aim=look, round_tip=0.5)
        b.disc("bloom_yellow", dx, dy, h - 0.001, look, 0.009, 0.007, 0.007, seg=6)
    return b


def succulent():
    b = Build()
    top = pot(b, 0.054, 0.07)
    b.petals("succulent", 0.0, 0.0, top - 0.006, 8, 0.075, 0.018, 28, spin=0.0)
    b.petals("succulent", 0.0, 0.0, top - 0.002, 6, 0.058, 0.014, 52, spin=0.5)
    b.petals("succulent", 0.0, 0.0, top + 0.004, 5, 0.04, 0.011, 70, spin=0.2)
    return b


# ---------------------------------------------------------------------------------------------- gym goods

def protein_shake():
    b = Build()
    b.cyl("shake_cream", 0, 0, 0.0, 0.032, 0.032, 0.125, seg=10)
    b.cyl("shake_cream", 0, 0, 0.125, 0.032, 0.02, 0.026, seg=10, cap_bottom=False)
    b.cyl("shake_choc", 0, 0, 0.03, 0.0335, 0.0335, 0.07, seg=10, cap_bottom=False, cap_top=False)
    b.cyl("lid_dark", 0, 0, 0.151, 0.022, 0.022, 0.026, seg=10, cap_bottom=False)
    return b


def protein_bar():
    b = Build()   # a carton of six bars standing on their ends, its front cut low
    b.box("carton", -0.08, -0.03, 0.0, 0.08, 0.03, 0.045)
    for i in range(6):
        x = -0.066 + i * 0.0264
        b.box("bar_wrap", x - 0.011, -0.012, 0.03, x + 0.011, 0.012, 0.15)
        b.box("bar_gold", x - 0.0115, -0.0125, 0.075, x + 0.0115, 0.0125, 0.092)
    return b


def supplement_tub():
    b = Build()
    b.cyl("tub_white", 0, 0, 0.0, 0.06, 0.06, 0.15, seg=12)
    b.cyl("tub_blue", 0, 0, 0.035, 0.0615, 0.0615, 0.085, seg=12, cap_bottom=False, cap_top=False)
    b.cyl("lid_dark", 0, 0, 0.15, 0.064, 0.058, 0.034, seg=12, cap_bottom=False)
    return b


def shaker():
    b = Build()
    b.cyl("shaker_green", 0, 0, 0.0, 0.034, 0.04, 0.17, seg=10)
    b.cyl("lid_dark", 0, 0, 0.17, 0.042, 0.042, 0.02, seg=10, cap_bottom=False)
    b.box("lid_dark", -0.012, 0.03, 0.18, 0.012, 0.052, 0.2)   # the flip tab
    b.cyl("tub_white", 0, 0, 0.06, 0.0405, 0.0405, 0.05, seg=10, cap_bottom=False, cap_top=False)
    return b


# id -> (builder, size note, what it is)
MODELS_TABLE = {
    "goods_rose_red": (lambda: rose("bloom_red"), "a red rose in a clay pot", 460),
    "goods_rose_pink": (lambda: rose("bloom_pink"), "a pink rose in a clay pot", 460),
    "goods_rose_white": (lambda: rose("bloom_white"), "a white rose in a clay pot", 460),
    "goods_lily_white": (lambda: lily("bloom_white"), "a white lily in a clay pot", 420),
    "goods_lily_orange": (lambda: lily("bloom_orange"), "an orange lily in a clay pot", 420),
    "goods_tulip_red": (lambda: tulip("bloom_red"), "a red tulip in a clay pot", 420),
    "goods_tulip_yellow": (lambda: tulip("bloom_yellow"), "a yellow tulip in a clay pot", 420),
    "goods_tulip_purple": (lambda: tulip("bloom_purple"), "a purple tulip in a clay pot", 420),
    "goods_orchid_purple": (lambda: orchid("bloom_purple"), "a purple orchid in a clay pot", 420),
    "goods_orchid_white": (lambda: orchid("bloom_white"), "a white orchid in a clay pot", 420),
    "goods_sunflower": (lambda: sunflower(), "a sunflower in a clay pot", 420),
    "goods_lavender": (lambda: lavender(), "lavender in a clay pot", 460),
    "goods_daisy": (lambda: daisy(), "daisies in a clay pot", 420),
    "goods_succulent": (lambda: succulent(), "a succulent in a clay pot", 420),
    "goods_protein_shake": (protein_shake, "a bottle of protein shake", 300),
    "goods_protein_bar": (protein_bar, "a carton of protein bars", 300),
    "goods_supplement_tub": (supplement_tub, "a tub of supplement powder", 300),
    "goods_shaker": (shaker, "a shaker bottle with a flip lid", 300),
}


def export(model_id, obj, note, budget):
    folder = os.path.join(MODELS, model_id)
    os.makedirs(folder, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.gltf(filepath=os.path.join(folder, model_id + ".glb"), export_format="GLB", use_selection=True,
                              export_apply=True, export_yup=True)
    size = [round(x, 3) for x in obj.dimensions]
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    meta = {"budget": budget, "material": "lit", "pivot": "ground centre",
            "note": "%s: %.3f m wide, %.3f m deep, %.3f m high. Made by scripts/goods_models.py for the mod's Goods feature "
                    "(item prefabs and shelf displays; Goods/GoodsGame.cs); plain finishes only." % (note.capitalize(), size[0], size[1], size[2])}
    with open(os.path.join(folder, model_id + ".json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(meta, f, indent=1)
        f.write("\n")
    return tris, size


def icon_render(model_id, obj):
    """A 128 px picture of the model on a clear ground, three-quarter view, EEVEE on the GPU."""
    os.makedirs(ICONS, exist_ok=True)
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE"
    except TypeError:
        scene.render.engine = next(e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items if "EEVEE" in e.identifier)
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"   # the swatches' own colours, not a film's
    scene.render.resolution_x = scene.render.resolution_y = 128
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    for o in [o for o in bpy.data.objects if o.type in ("CAMERA", "LIGHT")]:
        bpy.data.objects.remove(o, do_unlink=True)
    dims = obj.dimensions
    centre = Vector((0, 0, dims.z / 2))
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = max(dims.z, dims.x, dims.y) * 1.35
    cam = bpy.data.objects.new("cam", cam_data)
    scene.collection.objects.link(cam)
    direction = Vector((0.55, 1.0, 0.55)).normalized()   # from the front, which looks along +Y
    cam.location = centre + direction * 2.0
    cam.rotation_euler = (centre - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    sun_data = bpy.data.lights.new("sun", "SUN")
    sun_data.energy = 3.6
    sun = bpy.data.objects.new("sun", sun_data)
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(215))   # from behind the camera, over its shoulder
    scene.collection.objects.link(sun)
    fill_data = bpy.data.lights.new("fill", "SUN")
    fill_data.energy = 1.0
    fill = bpy.data.objects.new("fill", fill_data)
    fill.rotation_euler = (math.radians(70), 0, math.radians(60))
    scene.collection.objects.link(fill)
    world = scene.world or bpy.data.worlds.new("w")
    scene.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (0.8, 0.8, 0.8, 1.0)
    bg.inputs["Strength"].default_value = 0.6
    scene.render.filepath = os.path.join(ICONS, ICON_NAME.get(model_id, model_id.replace("goods_", "").replace("_", "")) + ".png")
    bpy.ops.render.render(write_still=True)


def main():
    want_icons = "icons" in sys.argv
    report = []
    for model_id, (builder, note, budget) in MODELS_TABLE.items():
        obj = builder().finish(model_id)
        tris, size = export(model_id, obj, note, budget)
        report.append((model_id, tris, size))
        if want_icons:
            icon_render(model_id, obj)
    for model_id, tris, size in report:
        print("GOODS MODEL %-22s %4d triangles  %s" % (model_id, tris, size))
    print("GOODS MODELS TOTAL", sum(t for _, t, _ in report), "triangles in", len(report), "models")


main()
