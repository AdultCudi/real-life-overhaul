"""The sculptor of the pets' animals (make_pets.py): one seamless skin an animal, painted, with the weights its bones move it by.

An animal is written as blobs (round cones and ellipsoids) joined softly, in the order they are added: a signed distance. From it come
the skin (surface nets on a fine grid, then thinned to the triangles wanted, the head and the paws kept finer), its exact normals, the
direction its fur lies, the parts' shares for the paint and how much each bone carries each point. What a soft union cannot draw (an
eye, a lid, an ear's thin shell, a hem of long hair, a whisker, a feather, a collar) is added as a strip: a small grid of its own, moved by the
bones of the skin it stands on. Both halves share one half's patches of the picture, so a texel is spent once.

The picture is painted per texel from the point in space it covers (the coat), never unwrapped by hand, so no seam shows.

Numbers are metres in Blender's own axes: x to the animal's left hand side of the picture (its right is -x in the game's), y forward,
z up. Colours are sRGB, 0 to 1.
"""
import json
import math
import os

import bmesh
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

from pets_kit import MODELS, col, mix, noise, png, sstep

LEG = ("upper", "lower", "foot", "toe")
# The bones of a four-legged animal, in the order the mod makes them (Scripts/Pets/PetRig.cs): the trunk, the neck, the head, two of
# the tail, then four of each leg: front at -x, front at +x, hind at -x, hind at +x.
BONES = ["body", "neck", "head", "tail", "tail2"] + [leg + "." + part for leg in ("fl", "fr", "hl", "hr") for part in LEG]


def unit(v):
    v = np.asarray(v, dtype=float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def turn(rx=0.0, ry=0.0, rz=0.0):
    """A rotation matrix from degrees about x, then y, then z."""
    a, b, c = (math.radians(d) for d in (rx, ry, rz))
    X = np.array(((1, 0, 0), (0, math.cos(a), -math.sin(a)), (0, math.sin(a), math.cos(a))))
    Y = np.array(((math.cos(b), 0, math.sin(b)), (0, 1, 0), (-math.sin(b), 0, math.cos(b))))
    Z = np.array(((math.cos(c), -math.sin(c), 0), (math.sin(c), math.cos(c), 0), (0, 0, 1)))
    return Z @ Y @ X


def hair(P, F, width, length, seed=0, steps=9):
    """Strokes along the fur, about -1 to 1: noise of a hair's width drawn out along its direction F over a length."""
    a = 0.0
    for i in range(steps):
        a = a + noise((P + F * ((i / (steps - 1.0) - 0.5) * length)) / width, seed)
    a = a / steps - 0.5
    return np.clip(a * (2.0 * math.sqrt(max(1.0, min(steps, length / width) * 0.8))), -1.0, 1.0)


class Blob:
    """One shape of a sculpture. kind: "ball" (an ellipsoid, turned) or "cone" (two balls and what lies between, wide: how wide in x)."""

    def __init__(self, kind, k, bone, tag, flow, both, cut, **shape):
        self.kind, self.k, self.bone, self.tag, self.both, self.cut = kind, k, bone, tag, both, cut
        self.flow = unit(flow)
        self.__dict__.update(shape)

    def dist(self, P):
        if self.kind == "ball":
            q = (P - self.c) @ self.m
            k0 = np.sqrt(((q / self.r) ** 2).sum(-1))
            k1 = np.sqrt(((q / self.r ** 2) ** 2).sum(-1))
            return np.where(k0 < 0.05, -self.r.min(), k0 * (k0 - 1.0) / np.maximum(k1, 1e-9))
        S = np.array((self.wide, 1.0, 1.0))
        a, b = self.a, self.a + (self.b - self.a) / S
        p = self.a + (P - self.a) / S
        ba = b - a
        l2 = float(ba @ ba)
        rr = self.ra - self.rb
        a2 = l2 - rr * rr
        il2 = 1.0 / l2
        pa = p - a
        y = pa @ ba
        z = y - l2
        x2 = ((pa * l2 - y[..., None] * ba) ** 2).sum(-1)
        y2, z2 = y * y * l2, z * z * l2
        k = math.copysign(1.0, rr) * rr * rr * x2
        d = np.where(np.sign(z) * a2 * z2 > k, np.sqrt(x2 + z2) * il2 - self.rb,
                     np.where(np.sign(y) * a2 * y2 < k, np.sqrt(x2 + y2) * il2 - self.ra, (np.sqrt(x2 * max(a2, 0.0) * il2) + y * rr) * il2 - self.ra))
        if self.wide == 1.0:
            return d
        out = unit(pa - np.clip(y * il2, 0.0, 1.0)[..., None] * ba)
        return d / np.sqrt(((out / S) ** 2).sum(-1))

    def reach(self):
        """The box that holds it: low and high corners."""
        if self.kind == "ball":
            e = np.sqrt(((self.m * self.r) ** 2).sum(1))
            return self.c - e, self.c + e
        w = np.array((max(self.wide, 1.0), 1.0, 1.0))
        return np.minimum(self.a - self.ra * w, self.b - self.rb * w), np.maximum(self.a + self.ra * w, self.b + self.rb * w)


class Strip:
    """A small surface beside the skin: corners, normals, triangles, and for each corner of a triangle its place on the patch (metres)
    and its place across and along it (0 to 1). both: made again mirrored. bone: a bone's name, or "skin" for those of the skin there."""

    def __init__(self, tag, V, N, F, M, W, both, bone, scale, root=None, flow=None):
        self.tag, self.V, self.N, self.F, self.M, self.W = tag, V, N, F, M, W
        self.both, self.bone, self.scale, self.root, self.flow = both, bone, scale, root, flow


class Sculpt:
    """One animal being made. coat(S) paints it: S holds, for every texel of one tag, P (the point), N (its normal), F (the fur's way),
    ao (0 in a fold to 1 in the open), tags (the shares of the blobs' tags there), u and v (a strip's place) and tag; it gives back the
    colours and how glossy each point is."""

    def __init__(self, pid, note, budget, coat, cell, soft, picture, bones=None, finer=(), density=None, floor=0.004, ao=(0.012, 0.03, 0.065)):
        self.id, self.note, self.budget, self.coat = pid, note, budget, coat
        self.cell, self.soft, self.picture = cell, soft, picture
        self.bones = bones or BONES
        self.finer = list(finer)               # (centre, bones, factor): parts thinned less, seen as if so much larger about a point
        self.density = density or {}           # bone (or a strip's tag) -> how many times the texels of the rest
        self.floor, self.ao = floor, ao
        self.blobs, self.strips, self.tags = [], [], []
        self.joints = {}

    # -------------------------------------------------------------------------------------------------- the shapes

    def _add(self, blob):
        if blob.tag not in self.tags:
            self.tags.append(blob.tag)
        self.blobs.append(blob)
        return blob

    def ball(self, c, r, k=0.03, bone="body", tag="coat", flow=(0, -1, -0.15), rot=(0, 0, 0), both=None, cut=False):
        c = np.asarray(c, dtype=float)
        return self._add(Blob("ball", k, bone, tag, flow, abs(c[0]) > 1e-6 if both is None else both, cut, c=c, r=np.asarray(r, dtype=float), m=turn(*rot)))

    def cone(self, a, b, ra, rb, k=0.03, bone="body", tag="coat", flow=None, wide=1.0, both=None, cut=False):
        a, b = np.asarray(a, dtype=float), np.asarray(b, dtype=float)
        return self._add(Blob("cone", k, bone, tag, b - a if flow is None else flow, (abs(a[0]) > 1e-6 or abs(b[0]) > 1e-6) if both is None else both, cut,
                              a=a, b=b, ra=ra, rb=rb, wide=wide))

    def field(self, P, full=False):
        """The distance to the skin (below 0 inside); with full also the fur's direction and the shares of the tags."""
        d = np.full(len(P), 10.0)
        if full:
            own = {t: np.full(len(P), 10.0) for t in self.tags}
            F = np.zeros((len(P), 3))
            T = np.zeros((len(P), len(self.tags)))
        for b in self.blobs:
            for side in ((1.0, -1.0) if b.both else (1.0,)):
                flip = np.array((side, 1.0, 1.0))
                e = b.dist(P * flip)
                if b.cut:
                    h = np.maximum(b.k - np.abs(d + e), 0.0) / b.k
                    d = np.maximum(d, -e) + h ** 3 * b.k / 6.0
                    continue
                h = np.maximum(b.k - np.abs(d - e), 0.0) / b.k
                if full:
                    own[b.tag] = np.minimum(own[b.tag], e)
                    m = h ** 3 * 0.5
                    share = np.where(d < e, m, 1.0 - m)[:, None]
                    F = F * (1.0 - share) + b.flow * flip * share
                    one = np.zeros(len(self.tags))
                    one[self.tags.index(b.tag)] = 1.0
                    T = T * (1.0 - share) + one * share
                d = np.minimum(d, e) - h ** 3 * b.k / 6.0
        if self.floor:
            h = np.maximum(self.floor - np.abs(d + P[:, 2]), 0.0) / self.floor
            d = np.maximum(d, -P[:, 2]) + h ** 3 * self.floor / 6.0
        if full:
            return d, F, {t: T[:, i] for i, t in enumerate(self.tags)}, own
        return d

    def slope(self, P, e=None):
        """Which way the skin faces at points near it."""
        e = e or self.cell * 0.5
        K = np.array(((1, -1, -1), (-1, -1, 1), (-1, 1, -1), (1, 1, 1)), dtype=float)
        return unit(sum(k * self.field(P + k * e)[:, None] for k in K))

    def onto(self, P, times=4):
        """The points of the skin nearest to some points."""
        P = np.array(P, dtype=float).reshape(-1, 3)
        for _ in range(times):
            P = P - self.slope(P) * np.clip(self.field(P), -0.03, 0.03)[:, None]
        return P

    def side(self, y, z, most=0.2):
        """The skin's half width at a place seen from the side: where a line from outside first meets it (0 where it does not)."""
        xs = np.linspace(most, 0.0, 160)
        d = self.field(np.stack([xs, np.full(160, y), np.full(160, z)], -1))
        inside = np.nonzero(d < 0)[0]
        if not len(inside) or inside[0] == 0:
            return 0.0
        i = inside[0]
        return float(xs[i - 1] + (xs[i] - xs[i - 1]) * d[i - 1] / (d[i - 1] - d[i]))

    def carried(self, P):
        """How much each bone carries points at x >= 0: from the distance to each bone's blobs, softly, four at the most."""
        W = np.full((len(P), len(self.bones)), 9.0)
        for b in self.blobs:
            if b.cut or b.bone is None:
                continue
            if b.both:
                for side, letter in ((1.0, "r"), (-1.0, "l")):
                    name = b.bone if b.bone in self.bones else b.bone[0] + letter + b.bone[1:]
                    i = self.bones.index(name)
                    W[:, i] = np.minimum(W[:, i], b.dist(P * np.array((side, 1.0, 1.0))))
            else:
                i = self.bones.index(b.bone)
                W[:, i] = np.minimum(W[:, i], b.dist(P))
        w = np.exp(-(W - W.min(1, keepdims=True)) / self.soft)
        return self._four(w)

    @staticmethod
    def _four(w):
        w = w / w.sum(1, keepdims=True)
        w[w < 0.03] = 0.0
        low = np.sort(w, axis=1)[:, -4][:, None]
        w[w < low] = 0.0
        return w / w.sum(1, keepdims=True)

    # -------------------------------------------------------------------------------------------------- the strips

    def grid(self, tag, G, N=None, wrap=False, both=None, bone="skin", scale=1.0, root=None, plane=None, flow=None, flip=False, rows_ends=(None, None), solid=False):
        """A grid of rings (rows, columns, 3) as a strip. rows_ends: a point that closes the first or the last row to a tip. plane: the
        patch's own places (rows, columns, 2) in metres where the grid's own lengths will not do (an eye's disc). Its faces are turned the
        way the normals given point, or outward from its middle when it is solid; flip is for a bare grid, which is as it is written."""
        G = np.asarray(G, dtype=float)
        R, C = G.shape[:2]
        V = list(G.reshape(-1, 3))
        ring = [[i * C + j for j in range(C)] for i in range(R)]
        along = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(G, axis=0), axis=-1).mean(1))]) if R > 1 else np.zeros(1)
        steps = np.diff(np.concatenate([G, G[:, :1]], axis=1) if wrap else G, axis=1)
        across = np.concatenate([[0.0], np.cumsum(np.linalg.norm(steps, axis=-1).max(0))])
        first = np.linalg.norm(np.asarray(rows_ends[0]) - G[0].mean(0)) if rows_ends[0] is not None else 0.0
        last = np.linalg.norm(np.asarray(rows_ends[1]) - G[-1].mean(0)) if rows_ends[1] is not None else 0.0
        total = max(first + along[-1] + last, 1e-9)
        span = C if wrap else C - 1

        def place(i, j):
            if plane is not None:
                return tuple(plane[i][j])
            return across[j], first + along[i]

        def share(i, j):
            return j / max(span, 1), (first + along[i]) / total

        F, M, W = [], [], []

        def face(ids, ms, ws):
            for a, b, c in ((0, 1, 2), (0, 2, 3))[:len(ids) - 2]:
                order = (a, c, b) if flip else (a, b, c)
                F.append([ids[q] for q in order])
                M.append([ms[q] for q in order])
                W.append([ws[q] for q in order])

        for i in range(R - 1):
            for j in range(span):
                k = (j + 1) % C
                ids = (ring[i][j], ring[i][k], ring[i + 1][k], ring[i + 1][j])
                face(ids, [place(i, j), place(i, j + 1), place(i + 1, j + 1), place(i + 1, j)], [share(i, j), share(i, j + 1), share(i + 1, j + 1), share(i + 1, j)])
        for end, i in ((0, 0), (1, R - 1)):
            if rows_ends[end] is None:
                continue
            V.append(np.asarray(rows_ends[end], dtype=float))
            t = len(V) - 1
            m = 0.0 if end == 0 else first + along[-1] + last
            for j in range(span):
                k = (j + 1) % C
                mid = (across[j] + across[j + 1]) / 2
                a, b = (ring[i][j], place(i, j), share(i, j)), (ring[i][k], place(i, j + 1), share(i, j + 1))
                tip = (t, (mid, m) if plane is None else tuple(np.mean([plane[i][q] for q in range(C)], axis=0)), ((j + 0.5) / max(span, 1), float(end)))
                three = (b, a, tip) if end == 0 else (a, b, tip)
                face([p[0] for p in three], [p[1] for p in three], [p[2] for p in three])
        V = np.array(V)
        F, M, W = np.array(F), np.array(M), np.array(W)
        f = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
        if solid or N is not None:
            toward = V[F].mean(1) - V.mean(0) if solid else np.asarray(N, dtype=float).reshape(-1, 3)[np.minimum(F, np.asarray(N).reshape(-1, 3).shape[0] - 1)].mean(1)
            if (f * toward).sum() < 0:
                F, M, W = F[:, ::-1], M[:, ::-1], W[:, ::-1]
        if N is None:
            N = np.zeros_like(V)
            f = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
            for q in range(3):
                np.add.at(N, F[:, q], f)
            N = unit(N)
        else:
            N = np.asarray(N, dtype=float).reshape(-1, 3)
            if len(N) < len(V):
                N = np.concatenate([N, [unit(N.mean(0))] * (len(V) - len(N))])
        self.strips.append(Strip(tag, V, N, F, M, W, abs(G[..., 0].mean()) > 1e-4 if both is None else both, bone, scale, root, flow))
        return self.strips[-1]

    def fringe(self, path, ways, lengths, lock, seed, droop=(0, 0, 0), thick=0.005, sink=0.35, both=None, tag="tuft", soft=0.72, scale=0.7):
        """A hem of long hair: locks side by side, each broad at its root and running out to a point, grown from a line on the skin. path:
        the line (points near the skin); ways and lengths: the hair's way and length at even places along it; lock: about how wide a lock
        is. Every column hangs from its own place on the skin, so the hem goes with the body in every pose. It has two faces that meet at
        the points and at both ends. Six triangles a lock."""
        rnd = np.random.RandomState(seed)
        path = np.asarray(path, dtype=float).reshape(-1, 3)
        run = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
        n = max(2, int(round(run[-1] / lock)))
        cut = np.linspace(0.0, 1.0, n + 1)
        cut[1:-1] += rnd.uniform(-0.28, 0.28, n - 1) / n                             # no two locks are as wide
        at = np.concatenate([cut, cut[:-1] + np.diff(cut) * rnd.uniform(0.34, 0.66, n)])                                    # the columns, then the points
        line = path[:, 0].max() < 1e-6
        along = np.stack([np.interp(at * run[-1], run, path[:, i]) for i in range(3)], -1)
        root = self.onto(along)
        if line:
            root[:, 0] = 0.0
        skin = self.slope(root)
        ways, lengths = np.asarray(ways, dtype=float).reshape(-1, 3), np.atleast_1d(np.asarray(lengths, dtype=float))
        way = unit(np.stack([np.interp(at, np.linspace(0, 1, len(ways)), ways[:, i]) for i in range(3)], -1))
        size = np.interp(at, np.linspace(0, 1, len(lengths)), lengths)
        size[n + 1:] *= rnd.uniform(0.74, 1.14, n)
        dip = rnd.uniform(0.30, 0.62, n + 1)                                         # how far down two locks part
        tangent = unit(np.gradient(along[:n + 1], axis=0))
        tangent = np.concatenate([tangent, unit(tangent[:-1] + tangent[1:])])
        face = unit(np.cross(tangent, way))
        if face[:, 0].mean() < 0:
            face = -face
        cols, tips = np.arange(n + 1), np.arange(n + 1, 2 * n + 1)
        ends = np.where((cols == 0) | (cols == n), 0.0, 1.0)[:, None]
        droop = np.asarray(droop, dtype=float)
        start = root[cols] - way[cols] * size[cols][:, None] * sink
        split = root[cols] + (way[cols] + droop * dip[:, None]) * (size[cols] * dip)[:, None]
        point = root[tips] + (way[tips] + droop) * size[tips][:, None]
        reach = float(size.max()) * (1.0 + sink)
        x = np.concatenate([at[cols], at[cols], at[tips]]) * run[-1]
        y = np.concatenate([np.zeros(n + 1), (sink + dip) * size[cols], (sink + 1.0) * size[tips]])
        for k in (1.0, -1.0):
            V = np.concatenate([start + face[cols] * thick * k * ends, split + face[cols] * thick * 0.75 * k * ends, point])
            F = np.array([t for j in range(n) for t in ((j, j + 1, n + 2 + j), (j, n + 2 + j, n + 1 + j), (n + 1 + j, n + 2 + j, 2 * n + 2 + j))])
            own = np.concatenate([face[cols], face[cols], face[tips]]) * k
            if (np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]) * own[F].mean(1)).sum() < 0:
                F = F[:, ::-1]
            N = unit(own * (1.25 - soft if line else 1.0 - soft) + np.concatenate([skin[cols], skin[cols], skin[tips]]) * soft)
            self.strips.append(Strip(tag, V, N, F, np.stack([x[F], y[F]], -1), np.stack([x[F] / run[-1], y[F] / reach], -1), (not line) if both is None else both, "skin", scale,
                                     np.concatenate([root[cols], root[cols], root[tips]]), unit(way.mean(0))))

    def whisker(self, root, tip, bend, width, tag="whisker", bone="head", both=True):
        """A whisker: a thin leaf seen from both sides, bent once."""
        root, tip = np.asarray(root, dtype=float), np.asarray(tip, dtype=float)
        mid = (root + tip) / 2 + np.asarray(bend, dtype=float)
        side = np.array((0.0, 0.0, width))
        for flip in (False, True):
            G = [[root - side, root + side], [mid - side * 0.7, mid + side * 0.7]]
            self.grid(tag, G, both=both, bone=bone, flip=flip, rows_ends=(None, tip), scale=0.4)

    def flap(self, tag, rows, thick, bone="head", both=True, cols=5, hollow=0.0, scale=1.2, tip=None, inner=None, flow=None):
        """A thin shell, an ear or a wing: rows of (one edge, the other edge, how far its middle bows out, the way out). Its outer face
        and its inner one, hollowed, share their edges; closed to a tip if one is given. The inner face is the tag inner."""
        outer, inside = [], []
        for e0, e1, bow, out in rows:
            e0, e1, out = np.asarray(e0, dtype=float), np.asarray(e1, dtype=float), unit(out)
            s = np.linspace(0.0, 1.0, cols)
            arch = np.sin(np.pi * s)
            line = e0 + (e1 - e0) * s[:, None]
            outer.append(line + out * (bow * arch)[:, None])
            inside.append(line + out * ((bow * (1.0 - hollow) - thick) * arch)[:, None])
        a = self.grid(tag, outer, both=both, bone=bone, scale=scale, rows_ends=(None, tip), flow=flow)
        b = self.grid(inner or tag, inside, both=both, bone=bone, scale=scale, rows_ends=(None, tip), flow=flow, flip=True)
        middle = np.mean([np.asarray(r[3], dtype=float) for r in rows], axis=0)
        for s, way in ((a, middle), (b, -middle)):
            if (s.N.mean(0) @ way) < 0:
                s.F = s.F[:, ::-1]
                s.M, s.W = s.M[:, ::-1], s.W[:, ::-1]
                s.N = -s.N
        return a, b

    def ball_strip(self, tag, c, r, bone="head", both=None, seg=(8, 5), rot=(0, 0, 0), scale=1.0, flow=None):
        """A small closed ball or disc of its own (a collar's tag, a claw, a bird's eye ring): r its half sizes."""
        c, r, m = np.asarray(c, dtype=float), np.asarray(r, dtype=float), turn(*rot)
        nu, nv = seg
        G, N = [], []
        for i in range(1, nv):
            lat = math.pi * i / nv
            d = np.array([(math.sin(lat) * math.cos(2 * math.pi * j / nu), math.sin(lat) * math.sin(2 * math.pi * j / nu), math.cos(lat)) for j in range(nu)])
            G.append(c + (d * r) @ m.T)
            N.append(unit(d / r) @ m.T)
        poles = [m @ np.array((0, 0, 1.0)), m @ np.array((0, 0, -1.0))]
        self.grid(tag, G, N=np.concatenate(N + [poles]), wrap=True, both=both, bone=bone, scale=scale, flow=flow, solid=True,
                  rows_ends=(c + poles[0] * r[2], c + poles[1] * r[2]))

    def eye(self, c, r, way, almond, tilt=0.0, lid=1.14, skirt=1.9, bone="head", seg=12, seat=0.05, close=75.0, scale=3.0, point=1.25):
        """An eyeball and the lids round it. almond: half its width, the upper lid's height and the lower one's, in the ball's radii; tilt
        lifts the outer corner, in degrees; point draws the corners out (1 is an oval). The lids' outer edge lies on the skin, so they
        grow out of it."""
        c, way = np.asarray(c, dtype=float), unit(way)
        side = unit(np.cross((0.0, 0.0, 1.0), way))
        if side[0] * c[0] < 0:
            side = -side                       # the outer corner
        up = unit(np.cross(way, side))
        if up[2] < 0:
            up = -up
        t = math.radians(tilt)
        side, up = side * math.cos(t) + up * math.sin(t), up * math.cos(t) - side * math.sin(t)
        self.looks = getattr(self, "looks", {})
        self.looks["eye"] = (c, r, way, side, up)
        angles = 2 * math.pi * np.arange(seg) / seg
        rings = [math.radians(close * q) for q in (0.36, 0.70, 1.0)]
        G = [[c + r * (math.cos(a) * way + math.sin(a) * (math.cos(g) * side + math.sin(g) * up)) for g in angles] for a in rings]
        disc = [[(r * a * math.cos(g), r * a * math.sin(g)) for g in list(angles) + [2 * math.pi]] for a in rings]
        N = unit(np.array(G).reshape(-1, 3) - c)
        self.grid("eye", G, N=np.concatenate([N, [way]]), wrap=True, both=True, bone=bone, scale=scale, plane=disc, rows_ends=(c + r * way, None))
        W, top, low = almond
        inner, middle, outer = [], [], []
        for g in angles:
            ex = W * math.cos(g)
            s = math.sin(g)
            ey = (top if s > 0 else low) * math.copysign(abs(s) ** point, s)
            q = math.sqrt(max(1.03 ** 2 - ex * ex - ey * ey, 0.01))
            inner.append(c + r * (ex * side + ey * up + q * way))
            f = 1.34
            q = math.sqrt(max(lid ** 2 - (ex * f) ** 2 - (ey * f) ** 2, 0.02))
            middle.append(c + r * (ex * f * side + ey * f * up + q * way))
            outer.append(c + r * (math.cos(g) * skirt * W * side + s * skirt * max(top, low) * up + 0.35 * way))
        outer = self.onto(outer, 6)
        on = self.slope(outer)
        rows = np.array([inner, middle, outer - on * (r * seat)])
        n0 = unit(np.array(inner) - c)
        n1 = unit(unit(np.array(middle) - c) * 0.6 + on * 0.6)
        self.grid("lid", rows, N=np.concatenate([n0, n1, on]), wrap=True, both=True, bone=bone, scale=1.8)

    # -------------------------------------------------------------------------------------------------- the skin

    def _nets(self):
        """The skin at x >= 0 as a fine mesh: surface nets over a grid that is only looked at near the skin."""
        h = self.cell
        low = np.min([b.reach()[0] for b in self.blobs if not b.cut], axis=0) - 4 * h
        high = np.max([b.reach()[1] for b in self.blobs if not b.cut], axis=0) + 4 * h
        step = 4
        n = [int(math.ceil(s / h / step)) for s in (high[0] + 1.5 * h, high[1] - low[1], high[2] - low[2])]
        axes = [(np.arange(n[0] * step + 1) - 1.5) * h, low[1] + np.arange(n[1] * step + 1) * h, low[2] + np.arange(n[2] * step + 1) * h]
        rough = [a[::step] for a in axes]
        X = np.stack(np.meshgrid(*rough, indexing="ij"), -1)
        C = self._many(X.reshape(-1, 3)).reshape(X.shape[:3])
        corner = np.full([s - 1 for s in C.shape], 9.0)
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    corner = np.minimum(corner, np.abs(C[dx:C.shape[0] - 1 + dx, dy:C.shape[1] - 1 + dy, dz:C.shape[2] - 1 + dz]))
        live = corner < step * h * 1.9
        D = np.repeat(np.repeat(np.repeat(C[:-1, :-1, :-1], step, 0), step, 1), step, 2)
        D = np.pad(D, ((0, 1), (0, 1), (0, 1)), mode="edge")
        grow = np.zeros([s + 1 for s in live.shape], dtype=bool)
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    grow[dx:dx + live.shape[0], dy:dy + live.shape[1], dz:dz + live.shape[2]] |= live
        near = np.repeat(np.repeat(np.repeat(live, step, 0), step, 1), step, 2)
        mark = np.zeros(D.shape, dtype=bool)
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    mark[dx:dx + near.shape[0], dy:dy + near.shape[1], dz:dz + near.shape[2]] |= near
        I = np.argwhere(mark)
        D[mark] = self._many(np.stack([axes[a][I[:, a]] for a in range(3)], -1))
        S = D < 0
        count = sum(S[dx:S.shape[0] - 1 + dx, dy:S.shape[1] - 1 + dy, dz:S.shape[2] - 1 + dz].astype(np.int8) for dx in (0, 1) for dy in (0, 1) for dz in (0, 1))
        mixed = (count > 0) & (count < 8)
        cells = np.argwhere(mixed)
        index = np.full(mixed.shape, -1, dtype=np.int64)
        index[mixed] = np.arange(len(cells))
        corners = np.array([(dx, dy, dz) for dx in (0, 1) for dy in (0, 1) for dz in (0, 1)])
        value = np.stack([D[cells[:, 0] + c[0], cells[:, 1] + c[1], cells[:, 2] + c[2]] for c in corners], 1)
        total, hits = np.zeros((len(cells), 3)), np.zeros(len(cells))
        for i in range(8):
            for j in range(i + 1, 8):
                if np.abs(corners[i] - corners[j]).sum() != 1:
                    continue
                a, b = value[:, i], value[:, j]
                cross = (a < 0) != (b < 0)
                t = np.where(cross, a / np.where(cross, a - b, 1.0), 0.0)[:, None]
                total += np.where(cross[:, None], corners[i] + t * (corners[j] - corners[i]), 0.0)
                hits += cross
        place = cells + total / hits[:, None]
        V = np.stack([axes[a][0] + place[:, a] * h for a in range(3)], -1)
        V[cells[:, 0] == 1, 0] = 0.0
        quads = []
        for axis in range(3):
            o = [a for a in range(3) if a != axis]
            low_, high_ = [slice(None)] * 3, [slice(None)] * 3
            low_[axis], high_[axis] = slice(0, -1), slice(1, None)
            A, B = S[tuple(low_)], S[tuple(high_)]
            E = np.argwhere(A != B)
            E = E[(E[:, 0] >= 2) & (E[:, o[0]] >= 1) & (E[:, o[1]] >= 1)]
            E = E[(E[:, o[0]] < index.shape[o[0]]) & (E[:, o[1]] < index.shape[o[1]])]
            inside = A[tuple(E.T)]
            ring = []
            for da, db in ((-1, -1), (0, -1), (0, 0), (-1, 0)):
                c = E.copy()
                c[:, o[0]] += da
                c[:, o[1]] += db
                ring.append(index[tuple(c.T)])
            q = np.stack(ring, 1)
            if axis == 1:
                inside = ~inside
            q[~inside] = q[~inside][:, ::-1]
            quads.append(q)
        Q = np.concatenate(quads)
        Q = Q[(Q >= 0).all(1)]
        used, back = np.unique(Q, return_inverse=True)
        Q = back.reshape(Q.shape)
        return V[used], np.concatenate([Q[:, (0, 1, 2)], Q[:, (0, 2, 3)]])

    def _many(self, P, chunk=200000):
        return np.concatenate([self.field(P[i:i + chunk]) for i in range(0, len(P), chunk)])

    def skin(self, wanted):
        """The half skin thinned to about so many triangles, its points put back on the exact surface."""
        V, F = self._nets()
        V = V - self.slope(V) * np.clip(self.field(V), -self.cell, self.cell)[:, None] * np.array((1.0, 1.0, 1.0))
        edge = V[:, 0] < self.cell * 0.3
        V[edge, 0] = 0.0
        W = self.carried(V)
        big = V.copy()
        for centre, bones, factor in self.finer:
            share = sum(W[:, self.bones.index(b)] for b in bones)[:, None]
            big = big + (factor - 1.0) * share * (V - np.asarray(centre, dtype=float))
        mesh = bpy.data.meshes.new("skin")
        mesh.from_pydata(big.tolist(), [], F.tolist())
        obj = bpy.data.objects.new("skin", mesh)
        bpy.context.scene.collection.objects.link(obj)
        mod = obj.modifiers.new("thin", "DECIMATE")
        mod.ratio = min(1.0, wanted / len(F))
        mod.use_collapse_triangulate = True
        done = obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        v = np.array([p.co for p in done.vertices], dtype=float)
        f = np.array([list(p.vertices) for p in done.polygons])
        tree = BVHTree.FromPolygons(big.tolist(), F.tolist())
        back = np.zeros_like(v)
        for i, p in enumerate(v):
            at, _, k, _ = tree.find_nearest(p)
            a, b, c = big[F[k]]
            at = np.array(at)
            e0, e1, e2 = b - a, c - a, at - a
            d00, d01, d11, d20, d21 = e0 @ e0, e0 @ e1, e1 @ e1, e2 @ e0, e2 @ e1
            den = d00 * d11 - d01 * d01
            g, w = ((d11 * d20 - d01 * d21) / den, (d00 * d21 - d01 * d20) / den) if abs(den) > 1e-24 else (0.0, 0.0)
            A, B, C = V[F[k]]
            back[i] = A + g * (B - A) + w * (C - A)
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.meshes.remove(mesh)
        links = {}
        for t in f:
            for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
                links[(min(a, b), max(a, b))] = links.get((min(a, b), max(a, b)), 0) + 1
        rim = sorted({q for pair, n in links.items() if n == 1 for q in pair})
        for _ in range(2):
            back = back - self.slope(back) * np.clip(self.field(back), -self.cell * 2, self.cell * 2)[:, None]
            back[rim, 0] = 0.0
        back[:, 0] = np.maximum(back[:, 0], 0.0)
        n = self.slope(back)
        n[rim, 0] = 0.0
        return back, unit(n), f, len(F)

    # -------------------------------------------------------------------------------------------------- the picture

    @staticmethod
    def _lay(V, F, angle):
        """Cuts the skin into patches and lays them flat, each at its true size: for every corner of every triangle its place in metres."""
        mesh = bpy.data.meshes.new("lay")
        mesh.from_pydata(V.tolist(), [], F.tolist())
        mesh.uv_layers.new(name="UVMap")
        obj = bpy.data.objects.new("lay", mesh)
        bpy.context.scene.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(angle), island_margin=0.0, area_weight=0.6, correct_aspect=False, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        uv = np.array([d.uv for d in mesh.uv_layers[0].data], dtype=float)
        loops = np.array([list(p.loop_indices) for p in mesh.polygons])
        corner = np.array([[mesh.loops[i].vertex_index for i in p.loop_indices] for p in mesh.polygons])
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.meshes.remove(mesh)
        assert (corner == F).all()
        M = uv[loops]
        group = Sculpt._patches(F, M)
        for g in range(group.max() + 1):
            mine = group == g
            v = V[F[mine]]
            a3 = np.linalg.norm(np.cross(v[:, 1] - v[:, 0], v[:, 2] - v[:, 0]), axis=-1).sum()
            e1, e2 = M[mine][:, 1] - M[mine][:, 0], M[mine][:, 2] - M[mine][:, 0]
            a2 = np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]).sum()
            M[mine] *= math.sqrt(a3 / max(a2, 1e-12))
        return M, group

    @staticmethod
    def _patches(F, M):
        """Which patch each triangle is in: triangles that share an edge with the same places at both its ends belong together."""
        root = list(range(len(F)))

        def find(i):
            while root[i] != i:
                root[i] = root[root[i]]
                i = root[i]
            return i

        seen = {}
        for t in range(len(F)):
            for q in range(3):
                a, b = (F[t][q], tuple(np.round(M[t][q], 7))), (F[t][(q + 1) % 3], tuple(np.round(M[t][(q + 1) % 3], 7)))
                key = (a, b) if a[0] < b[0] else (b, a)
                if key in seen:
                    root[find(t)] = find(seen[key])
                else:
                    seen[key] = t
        names = {}
        return np.array([names.setdefault(find(t), len(names)) for t in range(len(F))])

    def _pack(self, V, F, M, margin):
        """Packs the patches into the picture as large as they go, keeping their sizes against each other."""
        group = self._patches(F, M)
        # A patch is one island only when its corners are joined: the mesh handed over is welded within each patch and nowhere else.
        key = {}
        ids = np.array([[key.setdefault((group[t], F[t][q], tuple(np.round(M[t][q], 7))), len(key)) for q in range(3)] for t in range(len(F))])
        points = np.zeros((len(key), 3))
        points[ids.reshape(-1)] = V[F].reshape(-1, 3)
        mesh = bpy.data.meshes.new("pack")
        mesh.from_pydata(points.tolist(), [], ids.tolist())
        layer = mesh.uv_layers.new(name="UVMap")
        assert len(mesh.polygons) == len(F), "a triangle was lost in packing"
        low = M.reshape(-1, 2).min(0)
        size = (M.reshape(-1, 2).max(0) - low).max()
        for t, poly in enumerate(mesh.polygons):
            for q, i in enumerate(poly.loop_indices):
                layer.data[i].uv = ((M[t][q] - low) / size * 0.5).tolist()
        obj = bpy.data.objects.new("pack", mesh)
        bpy.context.scene.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.select_all(action="SELECT")
        bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method="FRACTION", margin=margin, shape_method="CONCAVE")
        bpy.ops.object.mode_set(mode="OBJECT")
        out = np.array([d.uv for d in mesh.uv_layers[0].data], dtype=float).reshape(-1, 3, 2)
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.meshes.remove(mesh)
        edge = 3.0 / self.picture                 # a patch at the picture's very edge would lose its border
        return edge + np.clip(out, 0.0, 1.0) * (1.0 - 2.0 * edge)

    def make(self, wanted, folder=None, angle=58.0, report=True):
        """Makes the animal: its arrays (Blender's axes), its picture and its mask in the folder. wanted: the whole skin's triangles."""
        V, N, F, fine = self.skin(wanted // 2)
        M, group = self._lay(V, F, angle)
        W = self.carried(V)
        rim = V[:, 0] < 1e-9
        mirror = [self.bones.index(self._other(b)) for b in self.bones]
        W[rim] = self._four((W[rim] + W[rim][:, mirror]) / 2)
        # How many texels a patch gets: by the bones that carry it (a head is looked at closer than a flank).
        dense = np.array([self.density.get(b.split(".")[-1] if "." in b else b, 1.0) for b in self.bones])
        own = (W[F].mean(1) * dense).sum(1)
        for g in range(group.max() + 1):
            mine = group == g
            M[mine] *= own[mine].mean()
        parts = [("skin", V, N, F, M, np.full(F.shape + (2,), 0.5), True, W, None)]
        tree = BVHTree.FromPolygons(V.tolist(), F.tolist())
        for s in self.strips:
            if s.bone == "skin":
                # What grows from the skin is moved as the thinned skin is moved there, and stands on it: each point goes with the three
                # corners of the triangle its root is in. So no root is ever seen, however far a thigh swings.
                at = np.repeat(s.root[None], len(s.V), 0) if s.root.ndim == 1 else s.root
                w = np.zeros((len(at), len(self.bones)))
                for i, p in enumerate(at):
                    q, _, k, _ = tree.find_nearest(p)
                    a, b, c = V[F[k]]
                    e0, e1, e2 = b - a, c - a, np.array(q) - a
                    d00, d01, d11, d20, d21 = e0 @ e0, e0 @ e1, e1 @ e1, e2 @ e0, e2 @ e1
                    den = max(d00 * d11 - d01 * d01, 1e-24)
                    g, h = np.clip((d11 * d20 - d01 * d21) / den, 0, 1), np.clip((d00 * d21 - d01 * d20) / den, 0, 1)
                    w[i] = np.clip(1.0 - g - h, 0, 1) * W[F[k][0]] + g * W[F[k][1]] + h * W[F[k][2]]
                    s.V[i] = s.V[i] + np.array(q) - p
                w = self._four(w)
                if not s.both:
                    w = self._four((w + w[:, mirror]) / 2)
            else:
                name = s.bone if s.bone in self.bones else s.bone[0] + "r" + s.bone[1:]
                w = np.zeros((len(s.V), len(self.bones)))
                w[:, self.bones.index(name)] = 1.0
            parts.append((s.tag, s.V, s.N, s.F, s.M * s.scale * self.density.get(s.tag, 1.0), s.W, s.both, w, s.flow))
        base = np.cumsum([0] + [len(p[1]) for p in parts])
        allV = np.concatenate([p[1] for p in parts])
        allN = np.concatenate([p[2] for p in parts])
        allF = np.concatenate([p[3] + base[i] for i, p in enumerate(parts)])
        allW = np.concatenate([p[5] for p in parts])
        allB = np.concatenate([p[7] for p in parts])
        which = np.concatenate([np.full(len(p[3]), i) for i, p in enumerate(parts)])
        both = np.concatenate([np.full(len(p[3]), p[6]) for p in parts])
        uv = self._pack(allV, allF, np.concatenate([p[4] for p in parts]), 3.2 / self.picture)
        if folder:
            self._paint(parts, which, allV, allN, allF, allW, uv, folder)
        # One corner for each point and place on the picture; then the other half, mirrored on the same places.
        key = {}
        ids = np.zeros(allF.shape, dtype=np.int64)
        rows = []
        for t in range(len(allF)):
            for q in range(3):
                k = (allF[t][q], round(uv[t][q][0], 6), round(uv[t][q][1], 6))
                if k not in key:
                    key[k] = len(rows)
                    rows.append((allF[t][q], uv[t][q]))
                ids[t][q] = key[k]
        at = np.array([r[0] for r in rows])
        place = np.array([r[1] for r in rows])
        P, Q, B = allV[at], allN[at], allB[at]
        twin = np.arange(len(at))
        needs = np.zeros(len(at), dtype=bool)
        needs[np.unique(ids[both])] = True
        middle = needs & (at < base[1]) & (P[:, 0] < 1e-9)
        split = needs & ~middle
        twin[split] = len(at) + np.arange(split.sum())
        flip = np.array((-1.0, 1.0, 1.0))
        P = np.concatenate([P, P[split] * flip])
        Q = np.concatenate([Q, Q[split] * flip])
        B = np.concatenate([B, B[split][:, mirror]])
        place = np.concatenate([place, place[split]])
        T = np.concatenate([ids, twin[ids[both]][:, ::-1]])
        best = np.argsort(-B, axis=1)[:, :4]
        share = np.take_along_axis(B, best, 1)
        best = np.where(share > 0, best, 0)
        made = {"v": P, "n": unit(Q), "uv": place, "t": T, "b": best, "w": share / share.sum(1, keepdims=True)}
        if report:
            print("SCULPT %-22s skin %d (from %d), strips %d, all %d triangles, %d corners, %d patches, texels %.0f%%" % (
                self.id, len(F) * 2, fine * 2, len(T) - len(F) * 2, len(T), len(P), group.max() + 1, 100 * self.filled if folder else 0))
        return made

    @staticmethod
    def _other(bone):
        if bone[:2] in ("fl", "fr", "hl", "hr", "wl", "wr"):
            return bone[0] + ("l" if bone[1] == "r" else "r") + bone[2:]
        return bone

    def _paint(self, parts, which, V, N, F, W, uv, folder):
        size = self.picture
        owner = np.full((size, size), -1, dtype=np.int64)
        depth = np.full((size, size), -9.0)
        bary = np.zeros((size, size, 3))
        XY = np.stack([uv[..., 0] * size - 0.5, (1.0 - uv[..., 1]) * size - 0.5], -1)
        for t in range(len(F)):
            p = XY[t]
            x0, y0 = np.maximum(np.floor(p.min(0)).astype(int) - 1, 0)
            x1, y1 = np.minimum(np.ceil(p.max(0)).astype(int) + 1, size - 1)
            den = (p[1][0] - p[0][0]) * (p[2][1] - p[0][1]) - (p[2][0] - p[0][0]) * (p[1][1] - p[0][1])
            if abs(den) < 1e-9 or x1 < x0 or y1 < y0:
                continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
            b1 = ((gx - p[0][0]) * (p[2][1] - p[0][1]) - (p[2][0] - p[0][0]) * (gy - p[0][1])) / den
            b2 = ((p[1][0] - p[0][0]) * (gy - p[0][1]) - (gx - p[0][0]) * (p[1][1] - p[0][1])) / den
            b0 = 1.0 - b1 - b2
            # How far inside, in texels: a texel just over the edge is taken too, where no triangle covers it better.
            tall = [abs(den) / max(np.linalg.norm(p[(q + 2) % 3] - p[(q + 1) % 3]), 1e-9) for q in range(3)]
            deep = np.minimum(np.minimum(b0 * tall[0], b1 * tall[1]), b2 * tall[2])
            part = depth[y0:y1 + 1, x0:x1 + 1]
            take = (deep > -0.8) & (deep > part) & (part < 0)
            part[take] = deep[take]
            owner[y0:y1 + 1, x0:x1 + 1][take] = t
            bary[y0:y1 + 1, x0:x1 + 1][take] = np.clip(np.stack([b0, b1, b2], -1)[take], 0.0, 1.0)
        ys, xs = np.nonzero(owner >= 0)
        self.filled = len(ys) / float(size * size)
        t = owner[ys, xs]
        b = bary[ys, xs]
        b = b / b.sum(1, keepdims=True)
        P = (V[F[t]] * b[..., None]).sum(1)
        Nn = unit((N[F[t]] * b[..., None]).sum(1))
        w = (W[t] * b[..., None]).sum(1)
        rgb = np.zeros((len(t), 3))
        gloss = np.zeros(len(t))
        open_ = np.ones(len(t))
        for i, part in enumerate(parts):
            mine = which[t] == i
            if not mine.any():
                continue
            p, n = P[mine], Nn[mine]
            _, flow, tags, own = self.field(p, True)
            if part[8] is not None:
                flow = np.broadcast_to(part[8], p.shape)
            flow = unit(flow - n * (flow * n).sum(-1, keepdims=True))
            ao = np.ones(len(p))
            if part[0] not in ("eye",):
                shade = 0.0
                for k, reach in enumerate(self.ao):
                    d = self.field(p + n * reach)
                    shade = shade + np.clip((reach - d) / reach, 0.0, 1.0) * (0.45, 0.33, 0.22)[k]
                ao = np.clip(1.0 - shade, 0.0, 1.0)
            S = {"P": p, "N": n, "F": flow, "tags": tags, "own": own, "ao": ao, "u": w[mine, 0], "v": w[mine, 1], "tag": part[0], "looks": getattr(self, "looks", {})}
            c, g = self.coat(S)
            rgb[mine] = c
            gloss[mine] = g
            open_[mine] = ao
        pic = np.zeros((size, size, 3))
        mask = np.zeros((size, size, 4))
        done = np.zeros((size, size), dtype=bool)
        pic[ys, xs] = np.clip(rgb, 0, 1)
        mask[ys, xs, 1] = 0.45 + 0.55 * open_
        mask[ys, xs, 3] = gloss
        done[ys, xs] = True
        rest = pic[done].mean(0), mask[done].mean(0)
        for _ in range(10):
            total, hits = np.zeros((size, size, 7)), np.zeros((size, size, 1))
            both = np.concatenate([pic, mask], -1)
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)):
                moved = np.roll(done, (dy, dx), (0, 1))
                total += np.roll(both, (dy, dx), (0, 1)) * moved[..., None]
                hits += moved[..., None]
            fresh = ~done & (hits[..., 0] > 0)
            both[fresh] = total[fresh] / hits[fresh]
            pic, mask = both[..., :3], both[..., 3:]
            done |= fresh
        pic[~done], mask[~done] = rest
        os.makedirs(folder, exist_ok=True)
        png(os.path.join(folder, self.id + ".png"), pic * 255.0)
        png(os.path.join(folder, self.id + "_mask.png"), mask * 255.0)


def keep(sculpt, made, rig, folder=None):
    """Writes models_pets/<id>/: the animal's arrays (<id>.npz), its settings (<id>.json); its two pictures are there already."""
    folder = folder or os.path.join(MODELS, sculpt.id)
    os.makedirs(folder, exist_ok=True)
    np.savez_compressed(os.path.join(folder, sculpt.id + ".npz"), v=made["v"].astype(np.float32), n=made["n"].astype(np.float32), uv=made["uv"].astype(np.float32),
                        t=made["t"].astype(np.int32), b=made["b"].astype(np.uint8), w=made["w"].astype(np.float32))
    tris = len(made["t"])
    settings = {"budget": max(sculpt.budget, int(tris * 1.1) // 10 * 10 + 10), "material": "lit", "pivot": "see the note", "note": sculpt.note,
                "bones": rig, "triangles": tris}
    with open(os.path.join(folder, sculpt.id + ".json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(settings, f, indent=1)
        f.write("\n")
    return tris
