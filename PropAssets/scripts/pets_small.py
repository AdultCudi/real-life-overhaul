"""The small pets (make_pets.py): the hamster, and the budgie and the parrot with their feathers laid one row over the next (pets_sculpt)."""
import math

import numpy as np

from pets_coat import dark_line, eyeball, furred, lids, rough
from pets_kit import col, mix, near, noise, sstep
from pets_sculpt import Sculpt, hair, unit

HAMSTER_BONES = ["body", "head", "fl", "fr", "hl", "hr"]
BIRD_BONES = ["body", "head", "tail", "wl", "wr"]


# ------------------------------------------------------------------------------------------------------------ the hamster

GOLD, CREAM, SEPIA, PINK = col(0.790, 0.520, 0.270), col(0.965, 0.930, 0.870), col(0.300, 0.190, 0.120), col(0.900, 0.640, 0.590)


def hamster_coat(S):
    P, N, tags, tag = S["P"], S["N"], S["tags"], S["tag"]
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
    if tag == "eye":
        return eyeball(S, iris=(0.07, 0.045, 0.035), ring=0.97, pupil=(0.80, 0.80), white=(0.05, 0.035, 0.03), light=(0.26, 0.34), black=True)
    if tag == "whisker":
        return np.broadcast_to(col(0.93, 0.90, 0.86), P.shape), np.full(len(P), 0.2)
    if tag in ("foot", "toe"):
        return np.broadcast_to(PINK, P.shape) * (0.72 + 0.28 * S["ao"])[:, None], np.full(len(P), 0.16)
    fine = rough(S, 0.0016, 0.0085, 71)
    lock = rough(S, 0.0045, 0.018, 72)
    feet = tags["foot"]
    rgb = np.broadcast_to(GOLD, P.shape).copy()
    top = sstep(0.030, 0.072, z + 0.005 * lock) * sstep(-0.1, 0.75, N[:, 2])
    rgb = mix(rgb, GOLD * 0.62 + SEPIA * 0.22, top * 0.62)
    # The white of the belly climbs to the flank in a soft wave; the chin, the lips and a flash behind each cheek are white too.
    belly = sstep(0.0385, 0.0255, z + 0.0042 * lock + 0.0020 * fine + 0.006 * (noise(P * 60.0, 73) - 0.5))
    chin = sstep(0.0345, 0.0265, z + 0.0016 * fine) * sstep(0.030, 0.042, y)
    muzzle = near(np.stack([x, y, z], -1), (0.0050, 0.0700, 0.0300), 0.0175)
    flash = near(np.stack([x * 0.6, y, z], -1), (0.0170, 0.0240, 0.0370), 0.0150) * sstep(0.020, 0.026, x)
    rgb = mix(rgb, CREAM, np.clip(belly + chin + muzzle * 0.85 + flash * 0.9, 0, 1))
    # The dark flame of the breed, from under the ear back over the shoulder, above the flash: widest in its middle, broken into hairs.
    a, b = np.array((0.0380, 0.0415)), np.array((-0.0040, 0.0455))
    q = np.stack([y, z], -1) - a
    t = np.clip(q @ (b - a) / ((b - a) @ (b - a)), 0.0, 1.0)
    d = np.linalg.norm(q - t[:, None] * (b - a) - np.stack([t * 0, 0.0052 * np.sin(math.pi * t)], -1), axis=1)
    flame = d / (0.16 + 1.7 * np.sqrt(np.clip(t * (1.0 - t), 0.0, 1.0))) + 0.0022 * fine + 0.0022 * lock
    rgb = mix(rgb, SEPIA, sstep(0.0056, 0.0006, flame) * sstep(0.017, 0.025, x) * 0.72)
    if tag in ("ear", "earin"):
        rgb = np.broadcast_to(col(0.560, 0.440, 0.395), P.shape).copy()
        edge = np.abs(S["u"] - 0.5) * 2.0
        if tag == "earin":
            rgb = mix(np.broadcast_to(col(0.830, 0.600, 0.560), P.shape), col(0.500, 0.370, 0.330), np.clip(sstep(0.55, 0.95, edge) + sstep(0.72, 0.96, S["v"]), 0, 1) * 0.8)
            rgb = mix(rgb, (0.42, 0.27, 0.25), sstep(0.40, 0.05, S["v"]) * 0.6)
        return rgb * (0.80 + 0.20 * S["ao"])[:, None], np.full(len(P), 0.10)
    rgb = furred(S, rgb, 0.0016, 0.0085, 74, amp=0.95, pale=0.16, fold=0.40)
    if tag == "lid":
        rgb = lids(S, rgb, (0.12, 0.07, 0.06))
    rgb = mix(rgb, PINK * (0.75 + 0.25 * S["ao"])[:, None], sstep(0.35, 0.65, feet))
    gloss = np.full(len(P), 0.07)
    rgb, gloss = dark_line(S, rgb, gloss, (0.62, 0.40, 0.36), front=0.0600, wide=0.0010, drop=(0.0242, 0.0312, 0.0725), low=0.0240)   # wider than a texel, or it breaks into dots
    nose = sstep(0.35, 0.60, tags["nose"])
    hole = near(np.stack([x, y, z], -1), (0.0019, 0.0824, 0.0333), 0.0013)
    rgb = mix(rgb, mix(np.broadcast_to(PINK, P.shape), PINK * 0.35, hole), nose)
    return rgb, np.where(nose > 0.5, 0.34, gloss)


def hamster():
    s = Sculpt("pet_hamster", "A golden hamster, 0.15 m long, one skin moved by six bones (make_pets.py). Origin: the ground under its middle.", 2600,
               hamster_coat, cell=0.00085, soft=0.0055, picture=320, bones=HAMSTER_BONES, floor=0.0014, ao=(0.004, 0.010, 0.020),
               finer=(((0, 0.030, 0.038), ("head",), 1.5), ((0.020, 0.046, 0.008), ("fr",), 1.6), ((0.026, -0.030, 0.008), ("hr",), 1.5)),
               density={"head": 1.35, "eye": 1.2, "whisker": 0.5})
    back = (0, -1, 0.05)
    # A loaf: widest and highest behind, no neck; the head sits low in front, broader at the cheeks than at the skull.
    s.ball((0, -0.0260, 0.0405), (0.0430, 0.0480, 0.0385), flow=back)
    s.ball((0, 0.0060, 0.0400), (0.0375, 0.0410, 0.0345), k=0.030, flow=back)
    s.ball((0, -0.0200, 0.0255), (0.0420, 0.0500, 0.0235), k=0.022, flow=(0, -1, -0.1))
    s.ball((0, 0.0410, 0.0405), (0.0300, 0.0285, 0.0265), k=0.024, bone="head", tag="head", flow=(0, -1, 0.35))
    s.ball((0.0190, 0.0375, 0.0320), (0.0175, 0.0230, 0.0175), k=0.014, bone="head", tag="head", flow=(0.3, -1, -0.1))        # the pouches
    s.cone((0, 0.0530, 0.0375), (0, 0.0665, 0.0335), 0.0205, 0.0130, k=0.014, bone="head", tag="muzzle", flow=(0, -1, 0.4))
    s.ball((0.0060, 0.0695, 0.0292), (0.0080, 0.0074, 0.0062), k=0.006, bone="head", tag="muzzle", flow=(0.8, -1, -0.2))
    s.ball((0, 0.0655, 0.0234), (0.0072, 0.0082, 0.0050), k=0.004, bone="head", tag="jaw", flow=(0, -1, -0.4))
    s.ball((0, 0.0796, 0.0340), (0.0042, 0.0032, 0.0030), k=0.0020, bone="head", tag="nose")
    s.ball((0.0222, 0.0545, 0.0445), (0.0054, 0.0054, 0.0054), k=0.006, cut=True)
    # tiny pink hands and feet, just out of the fur
    s.cone((0.0185, 0.0400, 0.0160), (0.0185, 0.0480, 0.0060), 0.0080, 0.0042, k=0.008, bone="f", tag="coat", flow=(0, 0.2, -1))
    s.ball((0.0185, 0.0510, 0.0040), (0.0046, 0.0062, 0.0036), k=0.003, bone="f", tag="foot")
    for dx, dy in ((-0.0036, 0.0048), (-0.0012, 0.0066), (0.0012, 0.0066), (0.0036, 0.0048)):
        s.cone((0.0185 + dx * 0.7, 0.0520, 0.0034), (0.0185 + dx * 1.35, 0.0520 + dy, 0.0020), 0.0017, 0.0011, k=0.0012, bone="f", tag="foot")
    s.ball((0.0290, -0.0230, 0.0200), (0.0160, 0.0230, 0.0180), k=0.016, bone="h", tag="coat", flow=(0.2, -1, -0.5))
    s.cone((0.0300, -0.0260, 0.0042), (0.0320, -0.0080, 0.0034), 0.0048, 0.0042, k=0.004, bone="h", tag="foot")
    for dx, dy in ((-0.0040, 0.0050), (-0.0014, 0.0070), (0.0012, 0.0068), (0.0038, 0.0048)):
        s.cone((0.0320 + dx * 0.7, -0.0080, 0.0032), (0.0324 + dx * 1.3, -0.0080 + dy, 0.0020), 0.0018, 0.0011, k=0.0012, bone="h", tag="foot")
    s.cone((0, -0.0700, 0.0250), (0, -0.0790, 0.0230), 0.0034, 0.0016, k=0.004, tag="foot")                              # the stub of a tail
    s.eye((0.0222, 0.0542, 0.0452), 0.0066, (1.0, 0.86, 0.26), (0.95, 0.95, 0.92), lid=1.06, skirt=1.36, scale=3.2, seg=14, point=1.0)
    # thin round ears, set low at the sides of the crown, turned out
    base, up = np.array((0.0215, 0.0280, 0.0585)), unit((0.62, -0.22, 0.75))
    face = unit(np.array((0.70, 0.75, -0.05)) - up * (np.array((0.70, 0.75, -0.05)) @ up))
    wide = unit(np.cross(face, up))
    rows = []
    for v, w in ((-0.10, 0.50), (0.12, 0.72), (0.34, 0.96), (0.56, 1.0), (0.76, 0.84), (0.91, 0.54)):
        c = base + up * (0.0200 * v)
        rows.append((c - wide * 0.0098 * w, c + wide * 0.0098 * w, 0.0034, -face))
    s.flap("ear", rows, 0.0009, tip=base + up * 0.0200, inner="earin", flow=up, scale=1.5, cols=5)
    for dy, dz, oy, oz in ((0.0010, 0.0016, -0.010, 0.0090), (0.0018, 0.0000, -0.007, 0.0015), (0.0012, -0.0014, -0.008, -0.0060)):
        root = np.array((0.0100, 0.0712 + dy, 0.0292 + dz))
        s.whisker(root, root + np.array((0.0240, oy, oz)), (0, 0.0012, -0.0012), 0.00028)
    return s, 1600


# ------------------------------------------------------------------------------------------------------------ the birds

class Wing:
    """A folded wing laid on a bird's side: at(t, s) is the point a share t of the way from the shoulder to the tip and s across it
    (0 the edge along the back, 1 the one along the belly), as far off the body as lift says."""

    def __init__(self, sculpt, shoulder, tip, wide, least):
        self.s, self.a, self.b, self.wide, self.least = sculpt, np.asarray(shoulder, dtype=float), np.asarray(tip, dtype=float), wide, least
        self.way = self.b - self.a
        self.length = np.linalg.norm(self.way)
        self.across = np.array((self.way[1], -self.way[0])) / self.length
        if self.across[1] > 0:
            self.across = -self.across                 # towards the belly: down and forward

    def half(self, t):
        return self.wide * (np.interp(t, (-0.1, 0.0, 0.10, 0.28, 0.50, 0.75, 1.0, 1.3), (0.50, 0.66, 0.90, 1.0, 0.88, 0.58, 0.30, 0.18)))

    def at(self, t, s, lift):
        y, z = self.a + self.way * t + self.across * ((s - 0.5) * 2.0 * self.half(t))
        body = max(self.s.side(y, z, 0.12), self.s.side(y - self.across[0] * 0.006, z - self.across[1] * 0.006, 0.12))
        least = np.interp(t, (0.0, 0.35, 0.7, 1.0, 1.3), self.least)
        round_ = 1.0 - 0.80 * min(1.0, abs(2.0 * s - 1.0)) ** 2.5          # its two edges lie close to the body
        return np.array((max(body, least) + lift * round_, y, z))

    def out(self, t, s, lift):
        n = np.cross(self.at(t + 0.03, s, lift) - self.at(t - 0.03, s, lift), self.at(t, s + 0.06, lift) - self.at(t, s - 0.06, lift))
        n = unit(n)
        return n if n[0] > 0 else -n

    def feather(self, tag, t0, t1, s0, s1, wide, lift, camber, seat):
        """A feather from (t0, s0) to (t1, s1), wide a share of the wing's own width, its middle raised by camber."""
        rows, normals = [], []
        for q, w in ((0.0, 0.80), (0.55, 1.0), (0.88, 0.78)):
            t, m = t0 + (t1 - t0) * q, s0 + (s1 - s0) * q
            half = self.wide * wide * w
            mid = self.at(t, m, lift - seat * (1.0 - q) ** 3)
            out = self.out(t, m, lift)
            along = np.array((0.0,) + tuple(self.way / self.length))
            side = unit(np.cross(out, along))
            if side[2] > 0:
                side = -side
            rows.append([mid - side * half, mid + out * camber, mid + side * half])
            normals.append([unit(out - side * 0.55), out, unit(out + side * 0.55)])
        tip = self.at(t1, s1, lift)
        self.s.grid(tag, rows, N=np.concatenate([np.array(normals).reshape(-1, 3), [self.out(t1, s1, lift)]]), both=True, bone="w", rows_ends=(None, tip), scale=1.15,
                    flow=np.array((0.0,) + tuple(self.way / self.length)))

    def lining(self, tag, lift):
        """The wing's inner face: one sheet, seen only when the wing is opened."""
        ts, ss = (0.02, 0.28, 0.55, 0.82, 1.05), (0.06, 0.35, 0.65, 0.94)
        G = [[self.at(t, m, lift) for m in ss] for t in ts]
        N = [[-self.out(t, m, lift) for m in ss] for t in ts]
        self.s.grid(tag, G, N=N, both=True, bone="w", scale=0.7)


def tail_feathers(s, root, way, sizes, spread, wide, tag="tail", bone="tail", thick=0.0012, lift=0.0016, roof=0.34):
    """A long tail: the middle feather and pairs beside it, each a little shorter, lower, turned out more and tilted like a roof, so the
    tail has a body from the side too; seen from both sides."""
    root, way = np.asarray(root, dtype=float), unit(way)
    up = unit(np.cross((1.0, 0, 0), way))
    if up[2] < 0:
        up = -up
    for i, size in enumerate(sizes):
        turned = spread * i
        d = unit(way * math.cos(turned) + np.array((1.0, 0, 0)) * math.sin(turned))
        side = unit(np.cross(d, up))
        if side[0] < 0:
            side = -side
        c0 = root + np.array((wide * 0.55 * i, 0, 0)) - up * (lift * i)
        side, over = side * math.cos(roof * i) - up * math.sin(roof * i), up * math.cos(roof * i) + side * math.sin(roof * i)
        for face in (1.0, -1.0):
            rows, N = [], []
            for q, w in ((0.0, 0.62), (0.45, 0.95), (0.86, 0.85)):
                c = c0 + d * (size * q) + over * (size * 0.035 * math.sin(math.pi * q)) + over * (thick / 2 * face)
                rows.append([c - side * wide * w, c + over * (wide * 0.22), c + side * wide * w])
                N.append([unit(over * face - side * 0.35), over * face, unit(over * face + side * 0.35)])
            tip = c0 + d * size
            s.grid(tag if face > 0 else tag + "under", rows, N=np.concatenate([np.array(N).reshape(-1, 3), [over * face]]), both=i > 0, bone=bone, rows_ends=(None, tip),
                   scale=1.0, flow=d, root=None)


def vane(S, rgb, edge, shaft, seed, barbs=0.10):
    """A feather's own drawing: fine barbs slanting from its shaft, the shaft lighter, its rim in the colour edge."""
    u, v = S["u"], S["v"]
    off = np.abs(u - 0.5) * 2.0
    lines = np.sin((v * 46.0 + off * 13.0)) * 0.5 + 0.5
    rgb = rgb * (1.0 - barbs * lines)[:, None]
    rgb = mix(rgb, shaft, sstep(0.10, 0.02, off) * sstep(1.0, 0.7, v) * 0.55)
    rim = np.maximum(sstep(0.74, 0.98, off), sstep(0.86, 0.99, v))
    return mix(rgb, edge, rim)


def scales(P, size, stem, girth, seed=0):
    """Small feathers lying over one another like tiles, their round tips down and back. stem is the line through the bird's middle
    (y, z, how much y it gains with each z), girth about half as wide as the bird. Gives for each point the light rim of the feather it
    shows, the shadow under the tip above it, and a number from 0 to 1 that is the feather's own."""
    b = np.arctan2(np.abs(P[:, 0]), P[:, 1] - stem[0] - (P[:, 2] - stem[1]) * stem[2]) * girth / size
    a = (P[:, 1] * 0.62 + P[:, 2] * 0.78) / size

    def tile(row):
        c = b + 0.5 * (row % 2)
        cell = np.floor(c)
        return cell, 0.5 - np.sqrt(np.clip(0.25 - (c - cell - 0.5) ** 2, 0.0, 1.0))

    row = np.floor(a)
    _, arc = tile(row)
    under = (a - row) < arc                       # beyond this feather's tip: the one of the row below shows
    shadow = np.where(under, sstep(0.26, 0.0, arc - (a - row)), 0.0)
    row = row - under
    cell, arc = tile(row)
    rim = sstep(0.24, 0.02, a - row - arc)
    n = np.sin(row * 12.9898 + cell * 78.233 + seed) * 43758.5453
    return rim, shadow, n - np.floor(n)


def bird_feet(s, at, size, tag="foot", spread=0.36, grip=0.50):
    """A foot that holds a perch: two toes forward and two back, bent round it, each with a claw. at is the ankle."""
    x, y, z = at
    s.cone((x * 0.92, y - size * 0.10, z + size * 0.95), (x, y, z), size * 0.30, size * 0.20, k=size * 0.25, tag=tag, flow=(0, 0, -1))
    for way, turned in ((1, -0.5), (1, 0.62), (-1, -0.45), (-1, 0.55)):
        d = np.array((math.sin(turned * spread * 2.0), way * math.cos(turned * spread * 2.0), 0.0))
        far = size * (1.0 if way > 0 else 0.80)
        p0 = np.array((x, y, z))
        p1 = p0 + d * far * 0.62 + (0, 0, -size * 0.10)
        p2 = p0 + d * far * 1.02 + (0, 0, -size * grip)
        p3 = p0 + d * far * 1.10 + (0, 0, -size * (grip + 0.34))
        s.cone(p0, p1, size * 0.17, size * 0.155, k=size * 0.10, tag=tag, flow=d)
        s.cone(p1, p2, size * 0.155, size * 0.120, k=size * 0.06, tag=tag, flow=d)
        s.cone(p2, p3, size * 0.085, size * 0.025, k=size * 0.03, tag="claw", flow=d)


# -------------------------------------------------------------------------------------------------- the parrot

RED, WINE, SUN, LEAF, BLUE, NIGHT, BONE = col(0.790, 0.085, 0.070), col(0.480, 0.035, 0.045), col(0.965, 0.760, 0.130), col(0.180, 0.520, 0.290), col(0.085, 0.330, 0.700), \
    col(0.050, 0.130, 0.390), col(0.930, 0.890, 0.810)


def parrot_coat(S):
    P, N, tags, tag = S["P"], S["N"], S["tags"], S["tag"]
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
    shade = (0.66 + 0.34 * S["ao"])[:, None]
    if tag == "eye":
        return eyeball(S, iris=(0.90, 0.84, 0.50), ring=0.95, pupil=(0.46, 0.46), white=(0.30, 0.28, 0.25), light=(0.24, 0.28), glow=0.06)
    if tag.startswith("row"):
        v = S["v"]
        tone = {"row1": (RED, RED * 0.80), "row2": (SUN, SUN * (0.93, 0.80, 0.7)), "row3": (LEAF, BLUE * (0.9, 1.15, 0.95)), "row4": (BLUE, BLUE * 0.78), "row5": (BLUE * 0.86, NIGHT)}[tag]
        rgb = mix(np.broadcast_to(tone[0], P.shape), tone[1], sstep(0.35, 1.0, v))
        edge = {"row1": WINE, "row2": RED * 0.9 + SUN * 0.1, "row3": NIGHT, "row4": NIGHT, "row5": NIGHT * 0.55}[tag]
        rgb = vane(S, rgb, edge * 0.9 + tone[1] * 0.1, np.clip(tone[0] * 1.2 + 0.05, 0, 1), 81)
        return rgb * shade, np.full(len(P), 0.12)
    if tag == "lining":
        return mix(np.broadcast_to(WINE * 1.25, P.shape), BLUE * 0.6, sstep(0.35, 0.8, S["v"])) * shade, np.full(len(P), 0.08)
    if tag in ("tail", "tailunder"):
        v = S["v"]
        rgb = mix(np.broadcast_to(RED, P.shape), BLUE, sstep(0.50, 0.86, v + 0.9 * np.abs(S["u"] - 0.5) * (x > 0.004)))
        rgb = vane(S, rgb, mix(np.broadcast_to(WINE, P.shape), NIGHT, sstep(0.4, 0.8, v)), (0.95, 0.60, 0.45), 82)
        return (rgb if tag == "tail" else rgb * 0.72) * shade, np.full(len(P), 0.12)
    beak, jaw, foot = tags["beak"], tags["under"], np.clip(tags["foot"] + tags["claw"], 0, 1)
    stem = (-0.030, 0.090, 0.38)
    head = sstep(0.225, 0.262, z)
    big, small = scales(P, 0.0165, stem, 0.050), scales(P, 0.0085, stem, 0.042, 3)
    rim, shadow, each = (one * (1.0 - head) + other * head for one, other in zip(big, small))
    rgb = np.broadcast_to(RED, P.shape) * (0.93 + 0.12 * each)[:, None]
    rgb = mix(rgb, RED * (1.14, 2.0, 1.5), rim * (0.34 - 0.16 * head))
    rgb = mix(rgb, WINE, shadow * (0.62 - 0.26 * head))
    rgb = mix(rgb, RED * (1.16, 2.2, 1.5), sstep(0.2, 0.9, N[:, 2]) * 0.22)
    vent = sstep(0.085, 0.060, z) * sstep(-0.075, -0.030, y + 0.3 * z)
    rgb = mix(rgb, BLUE * 0.9, sstep(0.10, 0.07, z) * sstep(-0.045, -0.075, y) * 0.8)
    rgb = mix(rgb, WINE, vent * 0.25)
    rgb = rgb * (1.0 - 0.10 * np.clip(-hair(P, S["F"], 0.0022, 0.010, 83), 0, 1))[:, None]
    # The bare patch: white skin from the beak's root to behind the eye, crossed by thin rows of tiny red feathers.
    p = np.stack([y, z], -1) - np.array((0.0640, 0.2870))
    p = p @ np.array(((0.94, -0.34), (0.34, 0.94)))
    bare = sstep(1.06, 0.90, np.sqrt((p[:, 0] / 0.0265) ** 2 + (p[:, 1] / 0.0200) ** 2)) * sstep(0.006, 0.012, x) * (z > 0.2)
    rows = sstep(0.17, 0.05, np.abs(((p[:, 1] * 165.0 + p[:, 0] * 34.0 + 22.0 * p[:, 0] ** 2 / 0.0265) % 1.0) - 0.5)) * sstep(0.16, 0.40, noise(P * 420.0, 84)) \
        * sstep(0.0100, 0.0140, np.hypot(y - 0.0600, z - 0.2965))
    rgb = mix(rgb, mix(np.broadcast_to(col(0.945, 0.915, 0.890), P.shape), RED * 0.85, rows * 0.72), bare)
    rgb = rgb * shade
    if tag == "lid":
        rgb = lids(S, np.broadcast_to(col(0.900, 0.850, 0.820), P.shape), (0.20, 0.15, 0.14), wide=0.42)
    gloss = np.full(len(P), 0.09)
    # The beak: pale bone above, darkening at its root's lower corner and its point; the lower half black.
    tone = mix(np.broadcast_to(BONE, P.shape), BONE * (0.90, 0.84, 0.74), sstep(0.2960, 0.2560, z + 0.004 * (noise(P * 90.0, 85) - 0.5)) * 0.7)
    tone = mix(tone, (0.10, 0.09, 0.09), np.clip(sstep(0.2560, 0.2470, z) + sstep(0.0115, 0.0175, x) * sstep(0.2760, 0.2650, z) * 0.75, 0, 1))
    rgb = mix(rgb, tone * (0.78 + 0.22 * S["ao"])[:, None], sstep(0.40, 0.62, beak))
    rgb = mix(rgb, (0.085, 0.080, 0.085), sstep(0.40, 0.62, jaw))
    gloss = np.where(beak + jaw > 0.5, 0.42, gloss)
    rings = sstep(0.25, 0.10, np.abs(((np.hypot(y, z) * 420.0) % 1.0) - 0.5))
    rgb = mix(rgb, mix(np.broadcast_to(col(0.300, 0.280, 0.280), P.shape), (0.17, 0.155, 0.16), rings) * shade, sstep(0.35, 0.65, foot))
    rgb = mix(rgb, (0.07, 0.065, 0.07), sstep(0.35, 0.65, tags["claw"]))
    return rgb, np.where(foot > 0.5, 0.22, gloss)


def parrot():
    s = Sculpt("pet_parrot", "A red parrot with blue and yellow wings, 0.34 m tall on its feet, one skin moved by five bones (make_pets.py). Origin: the perch under its feet.", 3600,
               parrot_coat, cell=0.0014, soft=0.010, picture=448, bones=BIRD_BONES, floor=0.0, ao=(0.006, 0.014, 0.030),
               finer=(((0, 0.030, 0.240), ("head",), 1.7),), density={"head": 1.6, "eye": 1.2})
    s.floor = None
    down = (0, -0.62, -0.78)
    s.cone((0, -0.0300, 0.0900), (0, 0.0160, 0.1850), 0.0475, 0.0560, flow=down)
    s.ball((0, 0.0300, 0.1780), (0.0530, 0.0460, 0.0600), k=0.034, flow=down, rot=(20, 0, 0))
    s.cone((0, -0.0380, 0.0980), (0, -0.0860, 0.1060), 0.0430, 0.0210, wide=1.05, k=0.030, flow=(0, -1, 0.1))
    s.cone((0, 0.0180, 0.2000), (0, 0.0350, 0.2600), 0.0530, 0.0410, k=0.034, flow=down)
    s.ball((0, 0.0430, 0.2860), (0.0395, 0.0470, 0.0405), k=0.026, bone="head", tag="head", flow=(0, -0.85, -0.5))
    s.ball((0, 0.0560, 0.3040), (0.0270, 0.0310, 0.0230), k=0.018, bone="head", tag="head", flow=(0, -1, 0.1))
    s.ball((0.0180, 0.0600, 0.2760), (0.0200, 0.0260, 0.0220), k=0.014, bone="head", tag="head", flow=(0.2, -1, -0.3))
    # the thighs' feathers, then the feet
    s.ball((0.0250, -0.0080, 0.0560), (0.0190, 0.0230, 0.0290), k=0.018, flow=(0, -0.1, -1))
    bird_feet(s, (0.0250, -0.0020, 0.0110), 0.0300)
    # one hooked beak growing out of the face, and the half it closes over
    s.cone((0, 0.0780, 0.2880), (0, 0.1020, 0.2860), 0.0215, 0.0172, wide=0.86, k=0.005, bone="head", tag="beak", flow=(0, 1, 0))
    s.cone((0, 0.1020, 0.2860), (0, 0.1180, 0.2710), 0.0172, 0.0112, wide=0.80, k=0.006, bone="head", tag="beak", flow=(0, 1, -0.6))
    s.cone((0, 0.1180, 0.2710), (0, 0.1170, 0.2480), 0.0112, 0.0030, wide=0.80, k=0.005, bone="head", tag="beak", flow=(0, 0, -1))
    s.cone((0, 0.0760, 0.2580), (0, 0.0980, 0.2560), 0.0150, 0.0090, wide=0.95, k=0.0035, bone="head", tag="under", flow=(0, 1, 0))
    s.eye((0.0330, 0.0600, 0.2965), 0.0078, (1.0, 0.40, 0.06), (0.92, 0.88, 0.86), lid=1.07, skirt=1.42, scale=3.2, seg=12)
    w = Wing(s, (0.0230, 0.2060), (-0.1180, 0.0760), 0.0430, (0.0240, 0.0360, 0.0260, 0.0130, 0.0070))
    w.lining("lining", 0.0012)
    for i, m in enumerate((0.16, 0.34, 0.52, 0.70, 0.86)):                    # the long flight feathers, the innermost on top
        w.feather("row5", 0.50, 1.36 - 0.10 * i, 0.22 + 0.55 * m, 0.42 + 0.14 * m, 0.30, 0.0024 + 0.0003 * (4 - i), 0.0012, 0.0010)
    for i, m in enumerate((0.10, 0.28, 0.46, 0.64, 0.82)):
        w.feather("row4", 0.34, 0.92 - 0.04 * abs(i - 1), m, 0.16 + 0.68 * m, 0.27, 0.0044, 0.0013, 0.0012)
    for m in (0.08, 0.25, 0.42, 0.59, 0.76, 0.92):
        w.feather("row3", 0.22, 0.60 - 0.10 * abs(m - 0.45), m, 0.06 + 0.88 * m, 0.235, 0.0060, 0.0013, 0.0012)
    for m in (0.10, 0.27, 0.44, 0.61, 0.78, 0.93):
        w.feather("row2", 0.11, 0.41 - 0.06 * abs(m - 0.5), m, 0.04 + 0.92 * m, 0.215, 0.0075, 0.0012, 0.0012)
    for m in (0.14, 0.32, 0.50, 0.68, 0.86):
        w.feather("row1", -0.06, 0.25 - 0.05 * abs(m - 0.5), 0.5 + 0.8 * (m - 0.5), m, 0.225, 0.0092, 0.0012, 0.0150)
    tail_feathers(s, (0, -0.0800, 0.1080), (0, -0.885, -0.465), (0.2350, 0.2180, 0.1850, 0.1480), 0.050, 0.0125, lift=0.0026)
    return s, 1900


# -------------------------------------------------------------------------------------------------- the budgie

LIME, GRASS, LEMON, SOOT, SKY = col(0.480, 0.790, 0.200), col(0.265, 0.560, 0.150), col(0.975, 0.905, 0.350), col(0.095, 0.095, 0.085), col(0.400, 0.560, 0.850)


def budgie_coat(S):
    P, N, tags, tag = S["P"], S["N"], S["tags"], S["tag"]
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
    shade = (0.66 + 0.34 * S["ao"])[:, None]
    if tag == "eye":
        return eyeball(S, iris=(0.93, 0.92, 0.86), ring=0.97, pupil=(0.66, 0.66), white=(0.80, 0.80, 0.75), light=(0.24, 0.30), glow=0.04)
    if tag.startswith("row"):
        u, v = S["u"], S["v"]
        off = np.abs(u - 0.5) * 2.0
        if tag in ("row1", "row2", "row3"):
            # Each covert is black with a wide yellow rim: that is what bars a budgie's wing.
            rgb = mix(np.broadcast_to(SOOT, P.shape), LEMON * (0.97, 0.98, 0.9), np.maximum(sstep(0.52, 0.80, off), sstep(0.66, 0.84, v)))
            rgb = mix(rgb, GRASS * 0.8 + LEMON * 0.2, sstep(0.0, 1.0, v) * (0.12 if tag == "row3" else 0.0))
            return rgb * shade, np.full(len(P), 0.10)
        rgb = mix(np.broadcast_to(GRASS * (0.60, 0.80, 0.9), P.shape), SOOT, sstep(0.35, 0.95, v))
        rgb = vane(S, rgb, LEMON * 0.75 + GRASS * 0.25, (0.45, 0.60, 0.30), 91)
        return rgb * shade, np.full(len(P), 0.12)
    if tag == "lining":
        return np.broadcast_to(GRASS * (0.8, 0.95, 1.1), P.shape) * shade, np.full(len(P), 0.08)
    if tag in ("tail", "tailunder"):
        rgb = mix(np.broadcast_to(GRASS * (0.5, 0.85, 1.6), P.shape), np.broadcast_to(col(0.080, 0.230, 0.440), P.shape), sstep(0.15, 0.8, S["v"]))
        side = (x > 0.0035)
        rgb = mix(rgb, LEMON, sstep(0.35, 0.15, np.abs(S["v"] - 0.50)) * side * 0.80)
        rgb = vane(S, rgb, np.broadcast_to(col(0.05, 0.12, 0.22), P.shape), (0.35, 0.55, 0.60), 92)
        return (rgb if tag == "tail" else rgb * 0.75) * shade, np.full(len(P), 0.12)
    stem = (-0.012, 0.044, 0.286)
    rim, shadow, each = scales(P, 0.0078, stem, 0.0240)
    head = np.clip(tags["head"] + tags["beak"] + tags["cere"] + tags["under"], 0, 1)
    back = sstep(0.10, -0.30, N[:, 1] + 0.25 * N[:, 2]) * (z > 0.045)
    rgb = np.broadcast_to(LIME, P.shape) * (0.94 + 0.09 * each)[:, None]
    rgb = mix(rgb, LIME * (1.15, 1.08, 1.2), rim * 0.40)
    rgb = mix(rgb, GRASS, shadow * 0.58)
    neck = sstep(0.120, 0.1315, z + 0.002 * (each - 0.5))
    rgb = mix(rgb, LEMON, neck)
    # Black bars over the nape and the back of the head, finer towards the brow; scalloped black and yellow down to the wings.
    bar = np.sin((z - 0.35 * y) / np.interp(y, (-0.02, 0.028), (0.0056, 0.0030)) * 2.0 * math.pi + 1.2 * (noise(P * 260.0, 93) - 0.5))
    behind = sstep(0.0240, 0.0120, y) * neck
    rgb = mix(rgb, SOOT, sstep(0.05, 0.55, bar) * behind * 0.94)
    mantle = back * (1.0 - neck)
    rows, _, _ = scales(P, 0.0090, stem, 0.0240, 5)
    rgb = mix(rgb, mix(np.broadcast_to(SOOT, P.shape), LEMON * 0.94, rows), mantle * sstep(0.070, 0.085, z) * 0.95)
    # The mask: yellow face, a violet patch on each cheek, the black drops of the throat.
    P3 = np.stack([x, y, z], -1)
    cheek = np.sqrt((((P3 - np.array((0.0165, 0.0285, 0.1345))) / np.array((9.0, 0.0046, 0.0034))) ** 2).sum(-1)) + 0.10 * rough(S, 0.0010, 0.004, 95)
    rgb = mix(rgb, (0.330, 0.300, 0.800), sstep(1.10, 0.80, cheek) * (x > 0.008) * head)
    for px, pz in ((0.0042, 0.1262), (0.0128, 0.1268)):
        rgb = mix(rgb, SOOT, sstep(0.0026, 0.0016, np.hypot((x - px), (z - pz) * 0.8)) * sstep(0.020, 0.026, y))
    rgb = rgb * (1.0 - 0.08 * np.clip(-hair(P, S["F"], 0.0012, 0.006, 94), 0, 1))[:, None] * shade
    if tag == "lid":
        rgb = lids(S, rgb, (0.30, 0.30, 0.24), wide=0.36)
    gloss = np.full(len(P), 0.08)
    cere = sstep(0.35, 0.60, tags["cere"])
    rgb = mix(rgb, mix(np.broadcast_to(SKY, P.shape), SKY * 0.35, near(P3, (0.0026, 0.0420, 0.1476), 0.0011)), cere)
    rgb = mix(rgb, (0.800, 0.700, 0.420), sstep(0.35, 0.60, np.clip(tags["beak"] + tags["under"], 0, 1)))
    gloss = np.where(cere + tags["beak"] > 0.5, 0.36, gloss)
    foot = np.clip(tags["foot"] + tags["claw"], 0, 1)
    rgb = mix(rgb, col(0.640, 0.590, 0.640) * shade, sstep(0.35, 0.65, foot))
    rgb = mix(rgb, (0.20, 0.18, 0.19), sstep(0.35, 0.65, tags["claw"]))
    return rgb, np.where(foot > 0.5, 0.20, gloss)


def budgie():
    s = Sculpt("pet_budgie", "A green and yellow budgie, 0.17 m tall on its feet, one skin moved by five bones (make_pets.py). Origin: the perch under its feet.", 3000,
               budgie_coat, cell=0.0007, soft=0.0050, picture=320, bones=BIRD_BONES, floor=0.0, ao=(0.003, 0.007, 0.015),
               finer=(((0, 0.010, 0.122), ("head",), 1.5),), density={"head": 1.45, "eye": 1.1})
    s.floor = None
    down = (0, -0.50, -0.86)
    s.cone((0, -0.0120, 0.0440), (0, 0.0060, 0.0960), 0.0225, 0.0260, flow=down)
    s.ball((0, 0.0125, 0.0880), (0.0245, 0.0212, 0.0290), k=0.016, flow=down, rot=(16, 0, 0))
    s.cone((0, -0.0150, 0.0470), (0, -0.0400, 0.0480), 0.0205, 0.0095, wide=1.05, k=0.014, flow=(0, -1, 0))
    s.cone((0, 0.0070, 0.1000), (0, 0.0120, 0.1280), 0.0245, 0.0205, k=0.016, flow=down)
    s.ball((0, 0.0150, 0.1400), (0.0212, 0.0232, 0.0212), k=0.012, bone="head", tag="head", flow=(0, -0.8, -0.6))
    s.ball((0, 0.0215, 0.1470), (0.0160, 0.0160, 0.0132), k=0.010, bone="head", tag="head", flow=(0, -1, 0.1))
    s.ball((0.0090, 0.0265, 0.1335), (0.0110, 0.0120, 0.0105), k=0.007, bone="head", tag="head", flow=(0.2, -0.6, -0.8))
    s.ball((0.0115, -0.0020, 0.0240), (0.0092, 0.0110, 0.0140), k=0.008, flow=(0, 0, -1))
    bird_feet(s, (0.0115, 0.0010, 0.0050), 0.0135)
    s.ball((0.0024, 0.0378, 0.1468), (0.0034, 0.0038, 0.0028), k=0.0014, bone="head", tag="cere")                                # the blue skin over the beak
    s.cone((0, 0.0370, 0.1420), (0, 0.0432, 0.1385), 0.0060, 0.0042, wide=0.88, k=0.0020, bone="head", tag="beak", flow=(0, 0.6, -1))
    s.cone((0, 0.0432, 0.1385), (0, 0.0428, 0.1308), 0.0042, 0.0011, wide=0.80, k=0.0018, bone="head", tag="beak", flow=(0, 0, -1))
    s.cone((0, 0.0360, 0.1335), (0, 0.0395, 0.1325), 0.0042, 0.0026, k=0.0012, bone="head", tag="under", flow=(0, 1, 0))
    s.eye((0.0168, 0.0255, 0.1478), 0.0040, (1.0, 0.50, 0.06), (0.94, 0.92, 0.90), lid=1.07, skirt=1.40, scale=3.2, seg=10)
    w = Wing(s, (0.0060, 0.1040), (-0.0520, 0.0340), 0.0205, (0.0120, 0.0170, 0.0120, 0.0060, 0.0032))
    w.lining("lining", 0.0006)
    for i, m in enumerate((0.18, 0.40, 0.62, 0.84)):
        w.feather("row5", 0.50, 1.34 - 0.10 * i, 0.22 + 0.55 * m, 0.42 + 0.14 * m, 0.32, 0.0011 + 0.00015 * (3 - i), 0.0006, 0.0005)
    for i, m in enumerate((0.10, 0.28, 0.46, 0.64, 0.82)):
        w.feather("row4", 0.36, 0.90 - 0.04 * abs(i - 1), m, 0.16 + 0.68 * m, 0.27, 0.0021, 0.0006, 0.0006)
    for m in (0.08, 0.25, 0.42, 0.59, 0.76, 0.92):
        w.feather("row3", 0.25, 0.60 - 0.10 * abs(m - 0.45), m, 0.06 + 0.88 * m, 0.235, 0.0029, 0.0006, 0.0006)
    for m in (0.10, 0.27, 0.44, 0.61, 0.78, 0.93):
        w.feather("row2", 0.13, 0.42 - 0.06 * abs(m - 0.5), m, 0.04 + 0.92 * m, 0.215, 0.0037, 0.0006, 0.0006)
    for m in (0.14, 0.32, 0.50, 0.68, 0.86):
        w.feather("row1", -0.05, 0.27 - 0.05 * abs(m - 0.5), 0.5 + 0.8 * (m - 0.5), m, 0.225, 0.0045, 0.0006, 0.0075)
    tail_feathers(s, (0, -0.0370, 0.0490), (0, -0.895, -0.445), (0.1080, 0.0920, 0.0680), 0.050, 0.0056, thick=0.0006, lift=0.0013)
    return s, 1500


SCULPTS = {"hamster": hamster, "budgie": budgie, "parrot": parrot}
