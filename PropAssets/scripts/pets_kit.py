"""The kit the pets' models share (make_pets.py): colours, noise and pictures for the painted animals (pets_sculpt, pets_coat), and Part,
a thing of plain shapes, each face one of the atlas's finishes (swatch_<name>): what stands in a home, a bed, a bowl, a cage.

Numbers are metres in Blender's own axes: x right, y forward, z up. Colours are sRGB, 0 to 1.
"""
import json
import math
import os
import struct
import zlib

import bmesh
import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.join(os.path.dirname(HERE), "models_pets")

SWATCH = {   # the atlas's own finishes (scripts/atlas.py), sRGB, only for the preview renders
    "paint_white": (0.86, 0.87, 0.86), "rubber_black": (0.045, 0.045, 0.05), "gloss_black": (0.02, 0.02, 0.025),
    "stainless": (0.74, 0.75, 0.76), "wood": (0.60, 0.44, 0.26), "wood_dark": (0.30, 0.15, 0.07), "cardboard": (0.62, 0.47, 0.30),
    "wool_blue": (0.28, 0.36, 0.48), "nylon_red": (0.72, 0.07, 0.06), "plastic_grey": (0.10, 0.10, 0.11), "linen": (0.90, 0.90, 0.88),
    "plastic_green": (0.05, 0.42, 0.19), "paint_yellow": (0.95, 0.72, 0.05), "paint_blue": (0.06, 0.18, 0.50), "paint_red": (0.70, 0.07, 0.05),
    "orange_plastic": (0.92, 0.30, 0.05), "aluminium": (0.72, 0.74, 0.76), "concrete": (0.60, 0.59, 0.56), "gold": (0.86, 0.64, 0.24),
    "bristle": (0.36, 0.25, 0.12),
}


# ------------------------------------------------------------------------------------------------------------ painting

def col(r, g, b):
    return np.array((r, g, b), dtype=float)


def sstep(a, b, x):
    """0 at a, 1 at b, smooth between (a may be above b)."""
    t = np.clip((np.asarray(x, dtype=float) - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def mix(a, b, t):
    """a where t is 0, b where it is 1; a and b are colours or pictures, t a picture of shares."""
    t = np.asarray(t, dtype=float)[..., None]
    return np.asarray(a, dtype=float) * (1.0 - t) + np.asarray(b, dtype=float) * t


def near(P, c, r):
    """1 at the point c, falling to 0 at the distance r."""
    d = np.linalg.norm(P - np.asarray(c, dtype=float), axis=-1)
    return sstep(r, 0.0, d)


def _hash(ix, iy, iz, seed):
    n = (ix * 374761393 + iy * 668265263 + iz * 1274126177 + seed * 1013904223) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1103515245) & 0xFFFFFFFF
    n = n ^ (n >> 16)
    return (n & 0xFFFF) / 65535.0


def noise(Q, seed=0):
    """Value noise, 0 to 1, of points already multiplied by how many cells a metre they cross."""
    i = np.floor(Q).astype(np.int64)
    f = Q - i
    f = f * f * (3.0 - 2.0 * f)
    out = 0.0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[..., 0] if dx else 1.0 - f[..., 0]) * (f[..., 1] if dy else 1.0 - f[..., 1]) * (f[..., 2] if dz else 1.0 - f[..., 2])
                out = out + w * _hash(i[..., 0] + dx, i[..., 1] + dy, i[..., 2] + dz, seed)
    return out


def png(path, a):
    """Writes an 8 bit picture, RGB or RGBA, exactly as given (no colour management in the way)."""
    a = np.ascontiguousarray(np.clip(np.rint(a), 0, 255).astype(np.uint8))
    h, w, c = a.shape
    raw = b"".join(b"\x00" + a[y].tobytes() for y in range(h))

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2 if c == 3 else 6, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


# ------------------------------------------------------------------------------------------------------------ shapes

def wire(m, picture, mask):
    """Puts a part's picture on a material's colour and its mask's alpha (how glossy) on its roughness."""
    tree = m.node_tree
    bsdf = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
    tex = tree.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(picture)
    tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if mask and os.path.exists(mask):
        shine = tree.nodes.new("ShaderNodeTexImage")
        shine.image = bpy.data.images.load(mask)
        shine.image.colorspace_settings.name = "Non-Color"
        flip = tree.nodes.new("ShaderNodeMath")
        flip.operation = "SUBTRACT"
        flip.inputs[0].default_value = 1.0
        tree.links.new(shine.outputs["Alpha"], flip.inputs[1])
        tree.links.new(flip.outputs[0], bsdf.inputs["Roughness"])


# ------------------------------------------------------------------------------------------------------------ plain parts

class Part:
    """One mesh being built of plain shapes, each with a swatch, then made into an object."""

    def __init__(self, pid, note, budget, material="lit"):
        self.id, self.note, self.budget, self.material, self.sharp = pid, note, budget, material, None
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

    def torus(self, swatch, major, minor, loc=(0, 0, 0), nu=14, nv=6, squash=1.0, axis=(0, 0, 1), square=False, oval=1.0):
        """A ring round an axis through loc; square turns a four sided section flat side out, as a band is; oval widens it sideways."""
        turn = Vector((0, 0, 1)).rotation_difference(Vector(axis).normalized()).to_matrix()
        at = Vector(loc)
        verts = []
        rows = []
        for i in range(nu):
            row = []
            u = 2 * math.pi * i / nu
            for j in range(nv):
                v = 2 * math.pi * (j + (0.5 if square else 0.0)) / nv
                x = (major * oval + minor * math.cos(v)) * math.cos(u)
                y = (major + minor * math.cos(v)) * math.sin(u)
                z = minor * math.sin(v) * squash
                row.append(self.bm.verts.new(turn @ Vector((x, y, z)) + at))
            rows.append(row)
            verts.extend(row)
        for i in range(nu):
            for j in range(nv):
                self.bm.faces.new((rows[i][j], rows[(i + 1) % nu][j], rows[(i + 1) % nu][(j + 1) % nv], rows[i][(j + 1) % nv]))
        self._finish(verts, swatch, not square)

    def make(self, folder=None):
        self.bm.normal_update()
        mesh = bpy.data.meshes.new(self.id)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for name in self.mats:
            mesh.materials.append(material("swatch_" + name))
        obj = bpy.data.objects.new(self.id, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj

    def free(self):
        self.bm.free()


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


def export(part):
    """Writes models_pets/<id>/<id>.glb and <id>.json (and a painted part's two pictures) and returns its triangles."""
    folder = os.path.join(MODELS, part.id)
    os.makedirs(folder, exist_ok=True)
    obj = part.make(folder)
    for o in bpy.context.scene.objects:
        o.select_set(o is obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.gltf(filepath=os.path.join(folder, part.id + ".glb"), export_format="GLB", use_selection=True, export_yup=True,
                              export_apply=True, export_materials="EXPORT", export_image_format="NONE", export_cameras=False, export_lights=False)
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    settings = {"budget": max(part.budget, int(tris * 1.15) // 10 * 10 + 10), "material": part.material, "pivot": "see the note", "note": part.note}
    if part.sharp:
        settings["sharp"] = part.sharp
    with open(os.path.join(folder, part.id + ".json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(settings, f, indent=1)
        f.write("\n")
    print("MADE", part.id, "triangles", tris, "materials", part.mats)
    return tris
