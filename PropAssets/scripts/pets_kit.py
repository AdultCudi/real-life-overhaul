"""The kit the pets' models are made with (make_pets.py): two kinds of part.

Part      plain shapes, each face one of the atlas's finishes (swatch_<name>): the things that stand in a home, and the collars.
Painted   an animal's part. Every surface is a grid of rings (a loft, a limb, a ball, a strap, a blade) and gets a patch of the part's
          own picture, <id>.png, with <id>_mask.png for how matt it is. The picture is painted here, by a function of where each point
          sits on the animal (the coat), so what meets at a joint has the same colour on both sides and no unwrap has to be kept by
          hand. A surface made with twin is built a second time mirrored in x, on the same patch; a loft folds its two halves onto one.

Numbers are metres in Blender's own axes: x right, y forward (the animal's front), z up. Colours are sRGB, 0 to 1.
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


def eye(P, c, r, way, lid, iris, pupil=(0.40, 0.40), ring=0.82, top=(0.46, 0.0), low=(-0.62, 0.0), slant=0.0, white=(0.80, 0.76, 0.70),
        rim=(0.10, 0.07, 0.06), light=(0.30, 0.36)):
    """An eye painted on its ball (centre c, radius r, looking along way): the iris, the pupil (half width and height, of the ball's
    radius), a highlight, and the lids in the colours given (lid) down to their edges, a dark rim along them. top and low are each lid's
    height at the middle and how fast it falls towards the corners (0 a level lid, about 0.9 an almond); slant lifts the outer corner.
    Returns the colours and how glossy each point is."""
    way = np.asarray(way, dtype=float) / np.linalg.norm(way)
    side = np.cross((0.0, 0.0, 1.0), way)
    side = side / np.linalg.norm(side)
    up = np.cross(way, side)
    v = (P - np.asarray(c, dtype=float)) / r
    ex, ey, ez = v @ side, v @ up, v @ way
    ex = np.abs(ex) if slant == 0.0 else ex
    upper = top[0] - top[1] * ex * ex + slant * ex
    lower = low[0] + low[1] * ex * ex + slant * ex
    rr = np.sqrt(ex * ex + ey * ey)
    rgb = np.broadcast_to(np.asarray(white, dtype=float), P.shape).copy()
    rgb = mix(rgb, iris, sstep(ring, ring - 0.05, rr))
    rgb = mix(rgb, np.asarray(iris, dtype=float) * 0.55, sstep(ring - 0.16, ring - 0.02, rr) * sstep(ring + 0.02, ring - 0.03, rr))
    rgb = mix(rgb, (0.02, 0.02, 0.025), sstep(1.0, 0.86, (ex / pupil[0]) ** 2 + (ey / pupil[1]) ** 2))
    rgb = mix(rgb, (1.0, 1.0, 1.0), sstep(0.15, 0.09, np.sqrt((ex - light[0]) ** 2 + (ey - light[1]) ** 2)))
    open_ = (ey < upper) & (ey > lower) & (ez > 0.0)
    edge = np.minimum(np.abs(ey - upper), np.abs(ey - lower))
    rgb = mix(rgb, rim, sstep(0.11, 0.03, edge))
    rgb = np.where(open_[..., None], rgb, mix(lid, rim, sstep(0.10, 0.0, edge) * (ez > 0.0)))
    return rgb, np.where(open_, 0.88, 0.06)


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


def strokes(A, fine, flow=1, seed=0, long=0.10):
    """Soft strokes along an axis (0 x, 1 y, 2 z), -1 to 1: fine is how many lie side by side in a metre, long how short they are."""
    f = np.full(3, float(fine))
    f[flow] = fine * long
    return (0.62 * noise(A * f, seed) + 0.38 * noise(A * f * 2.3 + 7.1, seed + 3)) * 2.0 - 1.0


def fur(rgb, A, fine, flow=1, seed=0, amp=0.10, blotch=0.05):
    """A coat's colour with strokes along the fur and a soft unevenness: matt, hand painted."""
    k = 1.0 + amp * strokes(A, fine, flow, seed) + blotch * (noise(A * (fine * 0.07), seed + 11) * 2.0 - 1.0)
    return np.clip(rgb * k[..., None], 0.0, 1.0)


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

def refine(keys, sub):
    """Rings between the keyed ones, on a smooth curve through them: sub (one number, or one for each gap) is how many steps a gap gets."""
    keys = np.asarray(keys, dtype=float)
    out = []
    for k in range(len(keys) - 1):
        p0, p1, p2, p3 = keys[max(k - 1, 0)], keys[k], keys[k + 1], keys[min(k + 2, len(keys) - 1)]
        n = sub[k] if isinstance(sub, (list, tuple)) else sub
        for i in range(n):
            t = i / n
            out.append(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    out.append(keys[-1])
    return np.array(out)


def oval(c, u, v, seg, n=2.0):
    """A ring of seg points round c: the first at c + u, the quarter one at c + v; n above 2 squares it."""
    phi = 2.0 * math.pi * np.arange(seg) / seg
    e = 2.0 / n
    cu, cv = np.cos(phi), np.sin(phi)
    a = np.sign(cu) * np.abs(cu) ** e
    b = np.sign(cv) * np.abs(cv) ** e
    return np.asarray(c, dtype=float) + a[:, None] * np.asarray(u, dtype=float) + b[:, None] * np.asarray(v, dtype=float)


class Surf:
    """One grid of a painted part: rings (rows) of the same number of points, and how it is closed."""

    def __init__(self, tag, G, wrap, fold, twin, caps, scale):
        self.tag, self.wrap, self.fold, self.twin, self.scale = tag, wrap, fold, twin, scale
        G = np.asarray(G, dtype=float)
        self.flat = [caps[0] is not None and isinstance(caps[0], str), caps[1] is not None and isinstance(caps[1], str)]
        rows = [r for r in G]
        self.point = [False] * len(rows)
        if caps[0] is not None and not isinstance(caps[0], str):
            rows.insert(0, np.repeat(np.asarray(caps[0], dtype=float)[None, :], G.shape[1], axis=0))
            self.point.insert(0, True)
        if caps[1] is not None and not isinstance(caps[1], str):
            rows.append(np.repeat(np.asarray(caps[1], dtype=float)[None, :], G.shape[1], axis=0))
            self.point.append(True)
        self.G = np.array(rows)
        self.R, self.C = self.G.shape[:2]
        self.rect = None

    def sample(self):
        """The grid as the patch is laid out: half the ring for a fold, the first point again at the end for a ring that closes."""
        if self.fold:
            return self.G[:, :self.C // 2 + 1]
        if self.wrap:
            return np.concatenate([self.G, self.G[:, :1]], axis=1)
        return self.G

    def size(self, density):
        S = self.sample()
        along = np.linalg.norm(np.diff(S, axis=0), axis=-1).sum(axis=0).mean() if self.R > 1 else 0.0
        girth = np.linalg.norm(np.diff(S, axis=1), axis=-1).sum(axis=1).max()
        k = density * self.scale
        return int(max(6, round(girth * k))), int(max(6, round(along * k)))

    def uv(self, i, j, size):
        C = self.C
        if self.fold:
            f, span = (j if j <= C / 2 else C - j), C / 2
        elif self.wrap:
            f, span = j, C
        else:
            f, span = j, C - 1
        x0, y0, w, h = self.rect
        px = x0 + 0.5 + f / span * (w - 1)
        py = y0 + 0.5 + i / max(1, self.R - 1) * (h - 1)
        return px / size[0], 1.0 - py / size[1]


def resample(G, h, w):
    R, C = G.shape[:2]
    fi, fj = np.linspace(0, R - 1, h), np.linspace(0, C - 1, w)
    i0 = np.minimum(fi.astype(int), max(R - 2, 0))
    j0 = np.minimum(fj.astype(int), max(C - 2, 0))
    i1, j1 = np.minimum(i0 + 1, R - 1), np.minimum(j0 + 1, C - 1)
    a, b = (fi - i0)[:, None, None], (fj - j0)[None, :, None]
    return (G[i0][:, j0] * (1 - b) + G[i0][:, j1] * b) * (1 - a) + (G[i1][:, j0] * (1 - b) + G[i1][:, j1] * b) * a


def normals(P):
    """Which way each point of a patch faces, outward from the patch's middle."""
    n = np.cross(np.gradient(P, axis=1), np.gradient(P, axis=0))
    length = np.linalg.norm(n, axis=-1, keepdims=True)
    n = n / np.maximum(length, 1e-12)
    if (n * (P - P.reshape(-1, 3).mean(axis=0))).sum() < 0:
        n = -n
    return n


class Loft:
    """A loft's grid kept for asking where its surface is: at(i, j) with a ring's number and a place round it, both may be between."""

    def __init__(self, G):
        self.G = np.asarray(G, dtype=float)

    def at(self, i, j, out=0.0):
        R, C = self.G.shape[:2]
        i0, j0 = int(min(max(i, 0), R - 1.001)), int(math.floor(j)) % C
        a, b = i - i0, j - math.floor(j)
        j1 = (j0 + 1) % C
        p = (self.G[i0, j0] * (1 - b) + self.G[i0, j1] * b) * (1 - a) + (self.G[i0 + 1, j0] * (1 - b) + self.G[i0 + 1, j1] * b) * a
        if out == 0.0:
            return p
        n = np.cross(self.G[i0, j1] - self.G[i0, j0], self.G[i0 + 1, j0] - self.G[i0, j0])
        n = n / max(np.linalg.norm(n), 1e-12)
        if np.dot(n, p - self.G[i0].mean(axis=0)) < 0:
            n = -n
        return p + n * out

    def way(self, i, j):
        """The outward direction at a place of the surface."""
        return self.at(i, j, 1.0) - self.at(i, j)


class Painted:
    """An animal's part: surfaces added as grids, then made into one mesh with one painted material and its picture."""

    GUTTER = 2
    SIDES = (32, 48, 64, 96, 128, 160, 192, 224, 256, 320, 384, 448, 512)

    def __init__(self, pid, note, budget, coat, at=(0, 0, 0), density=400.0, sharp=75.0):
        self.id, self.note, self.budget, self.material, self.sharp = pid, note, budget, "lit", sharp
        self.coat = coat                         # coat(tag, A, P, N) -> colours (h, w, 3) and how glossy (h, w) or one number
        self.at = np.asarray(at, dtype=float)    # where the part's origin is on the animal: A is P + at
        self.density = density
        self.surfs = []
        self.mats = ["painted"]

    def add(self, tag, G, wrap=True, fold=False, twin=False, caps=(None, None), scale=1.0):
        """A grid of rings. caps: for each end None (left open), "flat" (closed by one face) or a point (closed to that tip)."""
        self.surfs.append(Surf(tag, G, wrap, fold, twin, caps, scale))
        return self.surfs[-1]

    def loft(self, tag, stations, seg=12, sub=1, caps=("flat", "flat"), scale=1.0):
        """A body through stations in the middle plane: each (top y, top z, bottom y, bottom z, half width, n). The ring of a station
        stands on the line from its bottom to its top, so the two lines are the outline seen from the side. Its halves share a patch."""
        rows = refine(stations, sub)
        G = []
        for ty, tz, by, bz, hw, n in rows:
            T, B = np.array((0.0, ty, tz)), np.array((0.0, by, bz))
            G.append(oval((T + B) / 2, (T - B) / 2, (max(hw, 1e-4), 0, 0), seg, n))
        self.add(tag, G, fold=True, caps=caps, scale=scale)
        return Loft(G)

    def limb(self, tag, pts, rp, rx, seg=8, sub=1, dome=3, end="flat", n=2.0, scale=1.0, twin=False, x=0.0):
        """A limb along a path in the middle plane (y, z): rp its half thickness in that plane, rx sideways. dome closes the start with
        a round end whose outline is a circle about the first point, so a limb turned about that point keeps its outline there."""
        rows = refine([(p[0], p[1], a, b) for p, a, b in zip(pts, rp, rx)], sub)
        path = rows[:, :2]
        G = []
        first = None
        for i, (py, pz, a, b) in enumerate(rows):
            t = path[min(i + 1, len(rows) - 1)] - path[max(i - 1, 0)]
            t = t / max(np.linalg.norm(t), 1e-12)
            nrm = np.array((0.0, -t[1], t[0]))          # the limb's front, for one that hangs down
            if i == 0:
                first = (np.array((x, py, pz)), np.array((0.0, t[0], t[1])), a, b, nrm)
            G.append(oval((x, py, pz), nrm * a, (b, 0, 0), seg, n))
        cap0 = "flat"
        if dome:
            c, t, a, b, nrm = first
            head = []
            for k in range(dome, 0, -1):
                ang = (math.pi / 2) * k / (dome + 1)
                head.append(oval(c - t * (a * math.sin(ang)), nrm * (a * math.cos(ang)), (b * math.cos(ang), 0, 0), seg, n))
            G = head + G
            cap0 = c - t * a
        self.add(tag, G, fold=(x == 0.0), twin=twin, caps=(cap0, end), scale=scale)
        return Loft(G)

    def ball(self, tag, c, r, seg=(8, 5), pole=(0, 0, 1), twin=False, scale=1.0, turn=None):
        """An ellipsoid: r its three half sizes along x, y, z (turned by turn, Euler angles), pole the way its two tips point."""
        nu, nv = seg
        pole = np.asarray(pole, dtype=float) / np.linalg.norm(pole)
        side = np.cross(pole, (1.0, 0, 0) if abs(pole[0]) < 0.9 else (0, 1.0, 0))
        side = side / np.linalg.norm(side)
        other = np.cross(pole, side)
        m = np.array(Euler(turn, "XYZ").to_matrix()) if turn else np.eye(3)
        r = np.asarray(r, dtype=float)

        def place(d):
            return np.asarray(c, dtype=float) + (m @ (np.asarray(d) * r).T).T

        G = []
        for i in range(1, nv):
            lat = math.pi * i / nv
            ring = [pole * math.cos(lat) + (side * math.cos(2 * math.pi * k / nu) + other * math.sin(2 * math.pi * k / nu)) * math.sin(lat) for k in range(nu)]
            G.append(place(np.array(ring)))
        self.add(tag, G, twin=twin, caps=(place(pole), place(-pole)), scale=scale)

    def strap(self, tag, pts, wide, thin, axis=(0, 1, 0), seg=6, sub=1, tip=True, twin=False, scale=1.0, n=2.0):
        """A flat band along any path (an ear, a wing, a feather): wide across the axis given, thin the other way; closed to a tip."""
        rows = refine([tuple(p) + (a, b) for p, a, b in zip(pts, wide, thin)], sub)
        path = rows[:, :3]
        axis = np.asarray(axis, dtype=float)
        G = []
        for i, row in enumerate(rows):
            t = path[min(i + 1, len(rows) - 1)] - path[max(i - 1, 0)]
            t = t / max(np.linalg.norm(t), 1e-12)
            w = axis - t * np.dot(axis, t)
            w = w / max(np.linalg.norm(w), 1e-12)
            G.append(oval(path[i], w * row[3], np.cross(t, w) * row[4], seg, n))
        if tip:
            G.pop()                                     # the last key is the tip itself
        self.add(tag, G, twin=twin, caps=("flat", path[-1] if tip else "flat"), scale=scale)
        return Loft(G)

    def blade(self, tag, base, tip, width, thick, axis=(1, 0, 0), sides=4, twin=False, scale=1.0):
        """A pointed tuft or feather tip: a small pyramid from an oval foot at base to the tip."""
        base, tip = np.asarray(base, dtype=float), np.asarray(tip, dtype=float)
        t = (tip - base) / max(np.linalg.norm(tip - base), 1e-12)
        axis = np.asarray(axis, dtype=float)
        w = axis - t * np.dot(axis, t)
        w = w / max(np.linalg.norm(w), 1e-12)
        self.add(tag, [oval(base, w * width, np.cross(t, w) * thick, sides)], twin=twin, caps=("flat", tip), scale=scale)

    # -------------------------------------------------------------------------------------------------- the picture and the mesh

    def _pack(self):
        g = self.GUTTER
        wanted = [(s,) + s.size(self.density) for s in self.surfs]
        order = sorted(wanted, key=lambda e: (-e[2], -e[1]))
        for W, H in sorted(((a, b) for a in self.SIDES for b in self.SIDES if b <= a <= 2 * b), key=lambda e: (e[0] * e[1], e[0])):
            x = y = shelf = 0
            placed = []
            for s, w, h in order:
                if x + w + 2 * g > W:
                    x, y, shelf = 0, y + shelf, 0
                if x + w + 2 * g > W or y + h + 2 * g > H:
                    placed = None
                    break
                placed.append((s, (x + g, y + g, w, h)))
                x += w + 2 * g
                shelf = max(shelf, h + 2 * g)
            if placed is not None:
                for s, rect in placed:
                    s.rect = rect
                return W, H
        raise SystemExit("%s: its surfaces do not fit a picture of %d px; lower its density" % (self.id, self.SIDES[-1]))

    def picture(self, folder):
        """Paints <id>.png and <id>_mask.png (R metallic 0, G occlusion full, A how glossy) and returns the picture's size."""
        W, H = self._pack()
        g = self.GUTTER
        base = np.zeros((H, W, 3))
        gloss = np.zeros((H, W))
        done = np.zeros((H, W), dtype=bool)
        for s in self.surfs:
            x0, y0, w, h = s.rect
            P = resample(s.sample(), h, w)
            rgb, shine = self.coat(s.tag, P + self.at, P, normals(P))
            shine = np.broadcast_to(np.asarray(shine, dtype=float), (h, w))
            base[y0 - g:y0 + h + g, x0 - g:x0 + w + g] = np.pad(np.clip(rgb, 0, 1), ((g, g), (g, g), (0, 0)), mode="edge")
            gloss[y0 - g:y0 + h + g, x0 - g:x0 + w + g] = np.pad(shine, ((g, g), (g, g)), mode="edge")
            done[y0 - g:y0 + h + g, x0 - g:x0 + w + g] = True
        base[~done] = base[done].mean(axis=0)
        gloss[~done] = gloss[done].mean()
        png(os.path.join(folder, self.id + ".png"), base * 255.0)
        mask = np.zeros((H, W, 4))
        mask[..., 1] = 255.0
        mask[..., 3] = np.clip(gloss, 0, 1) * 255.0
        png(os.path.join(folder, self.id + "_mask.png"), mask)
        return W, H

    def make(self, folder):
        size = self.picture(folder)
        bm = bmesh.new()
        uv = bm.loops.layers.uv.new("UVMap")

        def face(verts, places, s):
            if len(set(verts)) < 3:
                return
            try:
                f = bm.faces.new(verts)
            except ValueError:
                return
            f.smooth = True
            for loop, (i, j) in zip(f.loops, places):
                loop[uv].uv = s.uv(i, j, size)

        for s in self.surfs:
            for mirror in ((1.0, -1.0) if s.twin else (1.0,)):
                rows = []
                for i in range(s.R):
                    if s.point[i]:
                        v = bm.verts.new((s.G[i, 0, 0] * mirror, s.G[i, 0, 1], s.G[i, 0, 2]))
                        rows.append([v] * s.C)
                    else:
                        rows.append([bm.verts.new((p[0] * mirror, p[1], p[2])) for p in s.G[i]])
                for i in range(s.R - 1):
                    for j in range(s.C if s.wrap else s.C - 1):
                        k = (j + 1) % s.C
                        if s.point[i]:
                            face([rows[i][j], rows[i + 1][k], rows[i + 1][j]], [(i, j + 0.5), (i + 1, j + 1), (i + 1, j)], s)
                        elif s.point[i + 1]:
                            face([rows[i][j], rows[i][k], rows[i + 1][j]], [(i, j), (i, j + 1), (i + 1, j + 0.5)], s)
                        else:
                            face([rows[i][j], rows[i][k], rows[i + 1][k], rows[i + 1][j]], [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)], s)
                if s.flat[0]:
                    face(rows[0], [(0, j) for j in range(s.C)], s)
                if s.flat[1]:
                    face(rows[-1], [(s.R - 1, j) for j in range(s.C)], s)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        bm.normal_update()
        mesh = bpy.data.meshes.new(self.id)
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.append(painted(self.id, folder))
        obj = bpy.data.objects.new(self.id, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj

    def free(self):
        self.surfs = []


def painted(pid, folder):
    """The one painted material of a part, with its picture and how matt it is, as the previews draw it."""
    m = bpy.data.materials.new("painted")
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = 0.92
    bsdf.inputs["Metallic"].default_value = 0.0
    wire(m, os.path.join(folder, pid + ".png"), os.path.join(folder, pid + "_mask.png"))
    return m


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
