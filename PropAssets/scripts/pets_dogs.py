"""The dogs of the pets (make_pets.py): the retriever, the terrier and the shepherd dog, each sculpted as its breed (pets_sculpt)."""
import math

import numpy as np

from pets_coat import collar, dark_line, eyeball, furred, lids, rough
from pets_kit import col, mix, near, noise, sstep
from pets_sculpt import Sculpt, unit


def paws(s, x, front_toe, hind_toe, size, spread=1.0, hind=0.93):
    """The four toes of a front and a hind paw, the outer two a little behind."""
    for leg, (y, z), k in (("f", front_toe, 1.0), ("h", hind_toe, hind)):
        cx = x[0] if leg == "f" else x[1]
        for dx, back in ((-0.76, 0.30), (-0.26, 0.0), (0.26, 0.0), (0.76, 0.30)):
            s.ball((cx + dx * size * spread * k, y - back * size * 0.62, z), (size * 0.29 * k, size * 0.62 * k, size * 0.50 * k), k=size * 0.16,
                   bone=leg + ".toe", tag="paw", flow=(0, 1, -0.4))


def collar_band(s, at, across, high, thick, seg=20, tag=True):
    """A thin round collar laid on the neck: a ring through the skin in a plane that leans along across, with a disc hanging from it."""
    at = np.asarray(at, dtype=float)
    across = unit(across)
    axis = unit(np.cross((1.0, 0, 0), across))                 # along the neck
    ring = []
    for i in range(seg + 1):
        a = math.pi * i / seg - math.pi / 2                    # the right half: from under the throat round the side to the nape
        way = np.array((math.cos(a), 0, 0)) - across * math.sin(a)
        lo, hi = 0.0, 0.2
        for _ in range(24):
            mid = (lo + hi) / 2
            lo, hi = (mid, hi) if s.field((at + way * mid)[None])[0] < 0 else (lo, mid)
        ring.append((at + way * lo, way))
    G, N = [], []
    for u, v in ((-1.0, -0.30), (-0.78, 0.62), (0.0, 1.0), (0.78, 0.62), (1.0, -0.30)):
        G.append([p + axis * (u * high) + way * (v * thick) for p, way in ring])
        N.append([unit(way * max(v, 0.15) + axis * u * 0.75) for p, way in ring])
    G, N = np.array(G), np.array(N)
    G[:, 0, 0] = G[:, -1, 0] = 0.0
    N[:, 0, 0] = N[:, -1, 0] = 0.0
    s.grid("collar", G, N=unit(N), both=True, bone="neck", scale=0.8)
    if tag:
        low, way = ring[0]
        s.ball_strip("tag", low + way * (thick + 0.0015) + np.array((0, 0, -high * 1.1)), (high * 0.95, 0.0026, high * 1.05), bone="neck")


# ------------------------------------------------------------------------------------------------------------ the retriever

GOLD, CREAM, DEEP = col(0.830, 0.620, 0.350), col(0.945, 0.840, 0.660), col(0.665, 0.425, 0.205)


def retriever_coat(S):
    P, N, tags, tag = S["P"], S["N"], S["tags"], S["tag"]
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
    if tag == "eye":
        return eyeball(S, iris=(0.30, 0.15, 0.06), ring=0.80, pupil=(0.42, 0.42), white=(0.62, 0.55, 0.48))
    if tag in ("collar", "tag"):
        return collar(S, (0.66, 0.10, 0.09))
    wob = 0.03 * (noise(P * 22.0, 4) - 0.5) + 0.016 * rough(S, 0.010, 0.05, 21)
    rgb = np.broadcast_to(GOLD, P.shape).copy()
    back = sstep(0.42, 0.95, N[:, 2]) * sstep(0.40, 0.52, z + wob) * sstep(0.30, 0.18, y)
    rgb = mix(rgb, DEEP, back * 0.42)
    low = sstep(0.36, 0.27, z + wob * 1.4) * sstep(-0.36, -0.20, y) * sstep(0.25, 0.10, y)
    chest = sstep(0.20, 0.30, y + wob) * sstep(0.60, 0.46, z) * (z > 0.2)
    rgb = mix(rgb, CREAM, np.clip(low * 0.75 + chest * 0.85, 0, 1) * (1.0 - tags["leg"] * 0.6))
    rgb = mix(rgb, CREAM, tags["leg"] * sstep(0.30, 0.08, z + wob) * 0.55)
    rgb = mix(rgb, CREAM, tags["paw"] * 0.55)
    rgb = mix(rgb, CREAM, tags["leg"] * sstep(-0.25, -0.31, y + wob) * sstep(0.16, 0.24, z) * 0.65)
    rgb = mix(rgb, CREAM, tags["tail"] * sstep(0.1, -0.5, N[:, 2]) * 0.7)
    # The face: a pale muzzle, paler brows, the crown warm.
    head = np.clip(tags["head"] + tags["muzzle"] + tags["jaw"] + tags["nose"], 0, 1)
    rgb = mix(rgb, GOLD * 1.03, head * 0.6)
    rgb = mix(rgb, CREAM, np.clip(tags["muzzle"] + tags["jaw"], 0, 1) * sstep(0.47, 0.52, y + wob) * 0.70)
    rgb = mix(rgb, CREAM, near(np.stack([x, y, z], -1), (0.030, 0.455, 0.690), 0.030) * 0.45)
    if tag in ("ear", "earin"):
        rgb = mix(np.broadcast_to(GOLD * (0.86, 0.78, 0.70), P.shape), DEEP, sstep(0.25, 0.95, S["v"]) * 0.75)
        if tag == "earin":
            rgb = mix(rgb, (0.80, 0.60, 0.48), 0.45)
    rgb = furred(S, rgb, 0.0042, 0.040, 1, amp=1.0 - 0.45 * head)
    if tag == "lid":
        rgb = lids(S, rgb, (0.17, 0.10, 0.07))
    gloss = np.full(len(P), 0.06)
    rgb, gloss = dark_line(S, rgb, gloss, (0.16, 0.095, 0.08), front=0.462, drop=(0.598, 0.640, 0.545), corner=((0.475, 0.5990), (0.459, 0.6080)))
    nose = sstep(0.35, 0.60, tags["nose"])
    hole = near(np.stack([x, y, z], -1), (0.0090, 0.5735, 0.6425), 0.0070)
    rgb = mix(rgb, mix(np.broadcast_to(col(0.15, 0.115, 0.11), P.shape), (0.02, 0.015, 0.015), hole), nose)
    gloss = np.where(nose > 0.5, 0.46 - 0.3 * hole, gloss)
    return rgb, gloss


def pendant(s, top, way, length, width, thick, fold=0.005, gap=0.0025, bow=0.011, scale=1.5, sunk=0.014, taper=0.0, least=0.0):
    """A hanging ear that grows out of the skull at top (y, z), folds over and lies against the cheek, rounded below. way is where it
    hangs to, seen from the side; least is how near the middle its root may come; taper (0 to 1) draws its lower half in to a point, as a terrier's is."""
    way = np.asarray(way, dtype=float) / math.hypot(*way)
    rows, xs = [], None
    for v, w, off, out in ((0.0, 0.80, -sunk, 0.2), (0.07, 0.90, fold * 0.8, 0.6), (0.18, 1.0, fold, 0.9), (0.36, 1.0, gap * 1.5, 1.0),
                           (0.56, 0.93, gap, 1.0), (0.74, 0.76, gap, 1.0), (0.89, 0.50, gap * 0.6, 0.7)):
        y, z = top[0] + way[0] * length * v, top[1] + way[1] * length * v
        w *= 1.0 - taper * 0.75 * max(0.0, v - 0.18)
        across = np.array((way[1], -way[0])) * -width / 2 * w
        edges = [(y + across[0], z + across[1]), (y - across[0], z - across[1])]
        own = [s.side(*e) for e in edges]
        wide = max(own + [s.side(y, z)])
        here = [max(0.7 * o + 0.3 * wide, least) + off for o in own]
        xs = here if xs is None else [max(h, b - length * 0.16) for h, b in zip(here, xs)]
        rows.append(((xs[0],) + edges[0], (xs[1],) + edges[1], bow * out * (0.6 + 0.4 * w), (1.0, 0.05, 0.35 * (1 - v))))
    y, z = top[0] + way[0] * length, top[1] + way[1] * length
    s.flap("ear", rows, thick, tip=(sum(xs) / 2 - 0.002, y, z), inner="earin", flow=(0.05, way[0], way[1]), scale=scale, cols=5)


def button(s, rows, tip, thick, scale=1.6):
    """A terrier's ear: up out of the side of the crown, folded over and lying on the temple. rows: for each its two edges seen from the
    side (y, z), how far off the skull they are, how far its middle bows out and the way out; tip: (y, z, how far off)."""
    def on(at, off):
        return s.side(*at) + off, at[0], at[1]

    s.flap("ear", [(on(a, off), on(b, off), bow, out) for a, b, off, bow, out in rows], thick, tip=on(tip[:2], tip[2]), inner="earin", flow=(0.1, 0.5, -0.7), scale=scale, cols=5)


def retriever():
    s = Sculpt("pet_dog_retriever", "A golden retriever, 0.55 m at the shoulder, one skin moved by 21 bones (make_pets.py). Origin: the ground under its middle.", 4200,
               retriever_coat, cell=0.0026, soft=0.016, picture=512, floor=0.006,
               finer=(((0, 0.325, 0.605), ("head",), 2.5), ((0.076, 0.205, 0.05), ("fr.toe",), 1.7), ((0.076, -0.262, 0.05), ("hr.toe",), 1.6)),
               density={"head": 1.9, "toe": 1.15, "eye": 1.3, "collar": 0.8})
    back = (0, -1, -0.22)
    s.ball((0, 0.070, 0.400), (0.107, 0.210, 0.152), rot=(-3, 0, 0), flow=back)
    s.ball((0, 0.180, 0.430), (0.100, 0.122, 0.124), k=0.08, flow=(0, -0.9, -0.5))
    s.cone((0, 0.0, 0.425), (0, -0.20, 0.432), 0.105, 0.097, wide=0.92, k=0.08, flow=back)
    s.ball((0, -0.030, 0.345), (0.070, 0.180, 0.066), k=0.08, rot=(-9, 0, 0), flow=(0, -0.9, -0.6))              # the long hair of the belly
    s.ball((0, -0.225, 0.434), (0.094, 0.115, 0.101), k=0.07, flow=(0, -1, -0.45))
    s.ball((0, 0.268, 0.392), (0.068, 0.062, 0.104), k=0.08, flow=(0, 0.1, -1))
    s.ball((0.066, 0.195, 0.415), (0.048, 0.076, 0.110), k=0.06, flow=(0, -0.5, -0.9), rot=(16, 0, 0))            # the shoulder blade
    for x, y, z, l in ((0.0, 0.306, 0.350, 0.085), (0.034, 0.296, 0.345, 0.075)):                               # the chest's heavy locks
        s.cone((x, y - 0.012, z + 0.05), (x * 1.15, y + 0.002, z - l * 0.62), 0.034, 0.008, wide=0.8, k=0.032, flow=(0, 0.05, -1))
    s.cone((0, 0.210, 0.458), (0, 0.322, 0.592), 0.106, 0.083, wide=0.92, k=0.09, bone="neck", tag="neck", flow=(0, -0.55, -0.85))
    # the head
    s.ball((0, 0.385, 0.650), (0.067, 0.081, 0.063), k=0.06, bone="head", tag="head", flow=(0, -1, 0.1))
    s.ball((0, 0.420, 0.667), (0.052, 0.047, 0.044), k=0.04, bone="head", tag="head", flow=(0, -1, 0.35))
    s.ball((0.039, 0.407, 0.626), (0.033, 0.054, 0.041), k=0.035, bone="head", tag="head", flow=(0.2, -1, -0.35))
    s.cone((0.0175, 0.438, 0.631), (0.0145, 0.528, 0.6255), 0.0360, 0.0295, k=0.024, bone="head", tag="muzzle", flow=(0.15, -1, -0.2))
    s.cone((0, 0.436, 0.655), (0, 0.540, 0.6460), 0.023, 0.0165, k=0.030, bone="head", tag="muzzle", flow=(0, -1, 0.1))
    s.ball((0.0215, 0.492, 0.6115), (0.0180, 0.044, 0.0190), k=0.020, bone="head", tag="muzzle", flow=(0.2, -0.8, -0.6))
    s.cone((0, 0.420, 0.6015), (0, 0.526, 0.5985), 0.0290, 0.0185, k=0.010, bone="head", tag="jaw", flow=(0, -1, -0.2))
    s.ball((0, 0.5620, 0.6455), (0.0192, 0.0130, 0.0152), k=0.008, bone="head", tag="nose")
    s.ball((0.0270, 0.4560, 0.6840), (0.0165, 0.0150, 0.0085), k=0.026, bone="head", tag="head", flow=(0.2, -1, 0.5))
    s.ball((0.0420, 0.4770, 0.6600), (0.0130, 0.0125, 0.0120), k=0.018, cut=True)
    # the legs
    s.cone((0.072, 0.213, 0.378), (0.0775, 0.166, 0.258), 0.061, 0.043, wide=0.82, k=0.055, bone="f.upper", tag="leg", flow=(0, -0.25, -1))
    s.cone((0.0775, 0.166, 0.255), (0.0755, 0.195, 0.095), 0.0405, 0.0255, k=0.024, bone="f.lower", tag="leg", flow=(0, -0.12, -1))
    s.cone((0.0755, 0.195, 0.093), (0.0755, 0.206, 0.040), 0.0262, 0.0265, k=0.018, bone="f.foot", tag="leg", flow=(0, 0.1, -1))
    s.ball((0.0755, 0.224, 0.030), (0.0345, 0.042, 0.0300), k=0.018, bone="f.toe", tag="paw", flow=(0, 1, -0.6))
    s.cone((0.066, -0.222, 0.388), (0.081, -0.138, 0.256), 0.092, 0.055, wide=0.74, k=0.065, bone="h.upper", tag="leg", flow=(0, -0.45, -1))
    s.ball((0.055, -0.290, 0.352), (0.046, 0.060, 0.098), k=0.055, bone="h.upper", tag="leg", flow=(0, -0.5, -1))
    s.cone((0.081, -0.138, 0.250), (0.0765, -0.282, 0.134), 0.0500, 0.0262, wide=0.88, k=0.038, bone="h.lower", tag="leg", flow=(0, -0.6, -1))
    s.ball((0.0765, -0.294, 0.140), (0.0150, 0.017, 0.022), k=0.018, bone="h.lower", tag="leg", flow=(0, -0.3, -1))
    s.cone((0.0765, -0.284, 0.125), (0.0765, -0.262, 0.040), 0.0240, 0.0250, k=0.016, bone="h.foot", tag="leg", flow=(0, 0.1, -1))
    s.ball((0.0765, -0.242, 0.029), (0.0320, 0.040, 0.0285), k=0.018, bone="h.toe", tag="paw", flow=(0, 1, -0.6))
    paws(s, (0.0755, 0.0765), (0.2555, 0.0195), (-0.2125, 0.0190), 0.0335)
    # the tail, thin from side to side and deep with hair below
    s.cone((0, -0.285, 0.478), (0, -0.405, 0.428), 0.038, 0.030, k=0.05, bone="tail", tag="tail", flow=(0, -1, -0.5))
    s.cone((0, -0.405, 0.428), (0, -0.520, 0.404), 0.030, 0.023, k=0.02, bone="tail2", tag="tail", flow=(0, -1, -0.5))
    s.cone((0, -0.520, 0.404), (0, -0.620, 0.412), 0.023, 0.009, k=0.02, bone="tail2", tag="tail", flow=(0, -1, -0.4))
    s.cone((0, -0.350, 0.425), (0, -0.425, 0.385), 0.030, 0.034, wide=0.50, k=0.03, bone="tail", tag="tail", flow=(0, -0.8, -1))
    s.cone((0, -0.425, 0.385), (0, -0.545, 0.378), 0.034, 0.020, wide=0.50, k=0.03, bone="tail2", tag="tail", flow=(0, -0.8, -1))
    # what is laid on: the eyes, the ears, the long hair of the breed
    s.eye((0.0405, 0.4625, 0.6590), 0.0138, (0.50, 1.0, 0.06), (0.90, 0.72, 0.60), tilt=-6, lid=1.12, skirt=1.70)
    pendant(s, (0.390, 0.686), (-0.06, -1.0), 0.124, 0.090, 0.0060, least=0.050)
    rnd = np.random.RandomState(7)

    def lock(root, way, length, width, droop=(0, 0, 0), **more):
        j = rnd.uniform(-1, 1, 5)
        s.tuft(root, unit(way) + np.array((j[0] * (abs(root[0]) > 0), j[1], j[2])) * 0.12, length * (1.0 + 0.16 * j[3]), width * (1.0 + 0.12 * j[4]), droop=droop, **more)

    for x, y, z, l in ((0.018, 0.325, 0.430, 0.060), (0.045, 0.305, 0.420, 0.060), (0.0, 0.325, 0.372, 0.062), (0.030, 0.315, 0.362, 0.062), (0.056, 0.285, 0.362, 0.060),
                       (0.014, 0.306, 0.312, 0.044), (0.036, 0.292, 0.305, 0.042), (0.056, 0.268, 0.302, 0.040), (0.0, 0.296, 0.290, 0.038), (0.024, 0.276, 0.280, 0.036)):
        lock((x, y, z), (0.10 * (x > 0), 0.02 if z < 0.33 else 0.10, -1), l, 0.0140, (0, -0.45 if z < 0.33 else -0.15, 0), sink=0.45)
    for x, y, l in ((0.024, 0.140, 0.044), (0.046, 0.105, 0.042), (0.020, 0.075, 0.046), (0.044, 0.040, 0.046), (0.018, 0.010, 0.046), (0.042, -0.025, 0.044),
                    (0.016, -0.055, 0.042), (0.038, -0.085, 0.038), (0.014, -0.115, 0.036)):
        lock((x, y, 0.24), (0.05, -0.60, -1), l, 0.0150, (0, -0.35, 0.1), sink=0.4)
    for z, l in ((0.285, 0.044), (0.258, 0.046), (0.230, 0.044), (0.202, 0.040), (0.174, 0.034), (0.146, 0.028)):
        lock((0.077, 0.120 + (0.285 - z) * 0.23, z), (0.02, -0.62, -1), l, 0.0105, (0, 0.05, -0.25), sink=0.4)
    for x, z, l in ((0.040, 0.405, 0.052), (0.066, 0.385, 0.052), (0.050, 0.355, 0.056), (0.078, 0.335, 0.050), (0.036, 0.322, 0.054), (0.062, 0.300, 0.050),
                    (0.046, 0.270, 0.046), (0.072, 0.262, 0.040)):
        lock((x, -0.345, z), (0.06, -0.55, -1), l, 0.0145, (0, 0.10, -0.2), sink=0.4)
    for i, y in enumerate((-0.345, -0.380, -0.415, -0.450, -0.485, -0.520, -0.552)):
        l = (0.050, 0.060, 0.068, 0.068, 0.062, 0.054, 0.046)[i]
        lock((0.010 if i % 2 else 0.0, y, 0.36), (0.05 * (i % 2), -0.72, -1), l, 0.0150, (0, -0.35, 0.22), sink=0.4)
        lock((0.015, y - 0.016, 0.395), (0.06, -0.80, -0.8), l * 0.8, 0.0135, (0, -0.2, 0.15), sink=0.4)
    lock((0, -0.612, 0.412), (0, -1, 0.02), 0.062, 0.012, (0, 0.0, 0.14), sink=0.6)
    lock((0.004, -0.590, 0.405), (0.05, -1, -0.35), 0.064, 0.013, (0, 0.0, 0.2), sink=0.6)
    collar_band(s, (0, 0.282, 0.543), (0, 0.80, -0.60), 0.0090, 0.0052)
    return s, 3100


# ------------------------------------------------------------------------------------------------------------ the terrier

WHITE, TAN, BROWN = col(0.930, 0.905, 0.855), col(0.700, 0.445, 0.225), col(0.430, 0.245, 0.115)


def terrier_coat(S):
    P, N, tags, tag = S["P"], S["N"], S["tags"], S["tag"]
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
    if tag == "eye":
        return eyeball(S, iris=(0.24, 0.12, 0.05), ring=0.84, pupil=(0.46, 0.46), white=(0.55, 0.48, 0.42))
    if tag in ("collar", "tag"):
        return collar(S, (0.10, 0.22, 0.50))
    wob = 0.022 * (noise(P * 36.0, 14) - 0.5) + 0.010 * rough(S, 0.006, 0.030, 22)
    rgb = np.broadcast_to(WHITE, P.shape).copy()
    # A tan saddle spot on one flank's height of the back and one at the tail's root: each with an edge the hair breaks.
    spot = sstep(0.072, 0.046, np.sqrt(((y + 0.075) * 0.80) ** 2 + (z - 0.262) ** 2) + wob)
    root = sstep(0.056, 0.036, np.sqrt((y + 0.178) ** 2 + (z - 0.290) ** 2) + wob)
    patch = np.clip(spot + root, 0, 1)
    rgb = mix(rgb, TAN, patch * 0.95)
    rgb = mix(rgb, BROWN, patch * sstep(0.55, 1.0, N[:, 2]) * 0.35)
    rgb = mix(rgb, WHITE * (0.90, 0.88, 0.86), tags["leg"] * 0.4)
    head = np.clip(tags["head"] + tags["muzzle"] + tags["jaw"] + tags["nose"], 0, 1)
    # The mask: tan round both eyes and over the cheeks, a white blaze between them and a white muzzle.
    mask = sstep(0.0090, 0.0155, x + wob * 0.35 + 0.16 * np.maximum(0.0, y - 0.262)) * sstep(0.291, 0.268, y + wob * 0.6) * sstep(0.318, 0.334, z + wob * 0.5) * head
    nape = sstep(0.196, 0.176, y) * sstep(0.330, 0.350, z + wob) * head
    rgb = mix(rgb, TAN, np.clip(mask + nape * sstep(0.004, 0.012, x), 0, 1) * 0.95)
    if tag in ("ear", "earin"):
        rgb = mix(np.broadcast_to(TAN * 0.94, P.shape), BROWN, sstep(0.2, 1.0, S["v"]) * 0.8)
        if tag == "earin":
            rgb = mix(rgb, (0.78, 0.56, 0.48), 0.6)
    rgb = furred(S, rgb, 0.0026, 0.016, 31, amp=0.85 - 0.30 * head, deep=(0.80, 0.75, 0.70), fold=0.42)
    if tag == "lid":
        rgb = lids(S, rgb, (0.12, 0.07, 0.05))
    gloss = np.full(len(P), 0.06)
    rgb, gloss = dark_line(S, rgb, gloss, (0.15, 0.09, 0.08), front=0.256, wide=0.0017, drop=(0.3225, 0.3420, 0.293), corner=((0.262, 0.3205), (0.2525, 0.3260)))
    nose = sstep(0.35, 0.60, tags["nose"])
    hole = near(np.stack([x, y, z], -1), (0.0052, 0.3145, 0.3425), 0.0042)
    rgb = mix(rgb, mix(np.broadcast_to(col(0.13, 0.10, 0.10), P.shape), (0.02, 0.015, 0.015), hole), nose)
    return rgb, np.where(nose > 0.5, 0.46 - 0.3 * hole, gloss)


def terrier():
    s = Sculpt("pet_dog_terrier", "A small white and tan terrier, 0.30 m at the shoulder, one skin moved by 21 bones (make_pets.py). Origin: the ground under its middle.", 4200,
               terrier_coat, cell=0.0015, soft=0.0090, picture=448, floor=0.0035, ao=(0.007, 0.018, 0.038),
               finer=(((0, 0.176, 0.322), ("head",), 1.9), ((0.045, 0.114, 0.026), ("fr.toe",), 1.7), ((0.046, -0.146, 0.026), ("hr.toe",), 1.6)),
               density={"head": 1.7, "toe": 1.1, "eye": 1.1, "collar": 0.8})
    back = (0, -1, -0.15)
    s.ball((0, 0.040, 0.212), (0.060, 0.118, 0.080), rot=(-2, 0, 0), flow=back)
    s.ball((0, 0.100, 0.224), (0.057, 0.066, 0.068), k=0.045, flow=(0, -0.9, -0.5))
    s.cone((0, 0.0, 0.222), (0, -0.112, 0.226), 0.0580, 0.0545, wide=0.94, k=0.045, flow=back)
    s.ball((0, -0.126, 0.226), (0.0530, 0.064, 0.056), k=0.04, flow=(0, -1, -0.4))
    s.ball((0, 0.146, 0.206), (0.037, 0.033, 0.052), k=0.04, flow=(0, 0.1, -1))
    s.ball((0.038, 0.106, 0.220), (0.026, 0.042, 0.058), k=0.032, flow=(0, -0.5, -0.9), rot=(16, 0, 0))
    s.cone((0, 0.112, 0.246), (0, 0.172, 0.318), 0.0565, 0.0440, wide=0.92, k=0.05, bone="neck", tag="neck", flow=(0, -0.5, -0.9))
    # the head: a flat crown, a strong foreface with its beard line
    s.ball((0, 0.205, 0.352), (0.0430, 0.0500, 0.0385), k=0.032, bone="head", tag="head", flow=(0, -1, 0.1))
    s.ball((0, 0.226, 0.361), (0.0340, 0.0290, 0.0270), k=0.022, bone="head", tag="head", flow=(0, -1, 0.3))
    s.ball((0.0245, 0.217, 0.338), (0.0200, 0.0320, 0.0245), k=0.020, bone="head", tag="head", flow=(0.2, -1, -0.35))
    s.cone((0.0100, 0.240, 0.3390), (0.0082, 0.292, 0.3340), 0.0215, 0.0168, k=0.014, bone="head", tag="muzzle", flow=(0.15, -1, -0.25))
    s.cone((0, 0.238, 0.3520), (0, 0.300, 0.3440), 0.0140, 0.0098, k=0.018, bone="head", tag="muzzle", flow=(0, -1, 0.1))
    s.ball((0.0122, 0.272, 0.3255), (0.0108, 0.0250, 0.0110), k=0.012, bone="head", tag="muzzle", flow=(0.2, -0.7, -0.7))
    s.cone((0, 0.228, 0.3210), (0, 0.2895, 0.3185), 0.0170, 0.0108, k=0.006, bone="head", tag="jaw", flow=(0, -1, -0.2))
    s.ball((0, 0.3085, 0.3440), (0.0112, 0.0078, 0.0090), k=0.005, bone="head", tag="nose")
    s.ball((0.0165, 0.2460, 0.3725), (0.0105, 0.0095, 0.0055), k=0.016, bone="head", tag="head", flow=(0.2, -1, 0.5))
    s.ball((0.0262, 0.2565, 0.3580), (0.0082, 0.0080, 0.0076), k=0.011, cut=True)
    # the legs
    s.cone((0.0430, 0.1150, 0.2000), (0.0460, 0.0900, 0.1370), 0.0335, 0.0235, wide=0.85, k=0.030, bone="f.upper", tag="leg", flow=(0, -0.25, -1))
    s.cone((0.0460, 0.0900, 0.1360), (0.0455, 0.1050, 0.0520), 0.0225, 0.0155, k=0.014, bone="f.lower", tag="leg", flow=(0, -0.1, -1))
    s.cone((0.0455, 0.1050, 0.0510), (0.0455, 0.1110, 0.0230), 0.0158, 0.0162, k=0.010, bone="f.foot", tag="leg", flow=(0, 0.1, -1))
    s.ball((0.0455, 0.1210, 0.0180), (0.0205, 0.0250, 0.0180), k=0.011, bone="f.toe", tag="paw", flow=(0, 1, -0.6))
    s.cone((0.0390, -0.1240, 0.2040), (0.0480, -0.0780, 0.1350), 0.0510, 0.0300, wide=0.76, k=0.036, bone="h.upper", tag="leg", flow=(0, -0.4, -1))
    s.ball((0.0320, -0.1600, 0.1900), (0.0250, 0.0320, 0.0480), k=0.030, bone="h.upper", tag="leg", flow=(0, -0.4, -1))
    s.cone((0.0480, -0.0780, 0.1330), (0.0455, -0.1580, 0.0710), 0.0275, 0.0155, wide=0.90, k=0.020, bone="h.lower", tag="leg", flow=(0, -0.5, -1))
    s.ball((0.0455, -0.1645, 0.0740), (0.0090, 0.0100, 0.0125), k=0.010, bone="h.lower", tag="leg", flow=(0, -0.3, -1))
    s.cone((0.0455, -0.1590, 0.0680), (0.0455, -0.1460, 0.0230), 0.0142, 0.0152, k=0.009, bone="h.foot", tag="leg", flow=(0, 0.1, -1))
    s.ball((0.0455, -0.1350, 0.0172), (0.0190, 0.0235, 0.0170), k=0.011, bone="h.toe", tag="paw", flow=(0, 1, -0.6))
    paws(s, (0.0455, 0.0455), (0.1395, 0.0118), (-0.1175, 0.0115), 0.0200)
    # the tail: short, thick at the root, carried up
    s.cone((0, -0.160, 0.268), (0, -0.186, 0.316), 0.0215, 0.0155, k=0.024, bone="tail", tag="tail", flow=(0, -0.4, 1))
    s.cone((0, -0.186, 0.316), (0, -0.183, 0.366), 0.0155, 0.0085, k=0.010, bone="tail2", tag="tail", flow=(0, 0, 1))
    s.eye((0.0248, 0.2490, 0.3570), 0.0088, (0.46, 1.0, 0.06), (0.92, 0.78, 0.66), tilt=-4, lid=1.12, skirt=1.65)
    # the button ears: up from the side of the crown, over, and forward, the tip behind the eye's corner
    button(s, [((0.2220, 0.3730), (0.1810, 0.3640), -0.0060, 0.0020, (1, 0, 0.5)), ((0.2280, 0.3850), (0.1820, 0.3790), 0.0050, 0.0055, (0.75, 0, 1)),
               ((0.2340, 0.3780), (0.1900, 0.3690), 0.0052, 0.0060, (1, 0.1, 0.5)), ((0.2365, 0.3655), (0.2020, 0.3545), 0.0036, 0.0050, (1, 0.1, 0.2)),
               ((0.2355, 0.3545), (0.2160, 0.3460), 0.0028, 0.0030, (1, 0.1, 0.1))], (0.2290, 0.3385, 0.0020), 0.0036)
    rnd = np.random.RandomState(3)

    def lock(root, way, length, width, droop=(0, 0, 0), **more):
        j = rnd.uniform(-1, 1, 5)
        s.tuft(root, unit(way) + np.array((j[0] * (abs(root[0]) > 0), j[1], j[2])) * 0.14, length * (1.0 + 0.16 * j[3]), width * (1.0 + 0.12 * j[4]), droop=droop, **more)

    for x, z, l in ((0.030, 0.196, 0.019), (0.044, 0.176, 0.018), (0.026, 0.165, 0.019), (0.040, 0.150, 0.017)):     # the back of the thighs
        lock((x, -0.19, z), (0.06, -0.50, -1), l, 0.0062, (0, 0.10, -0.2), sink=0.5)
    lock((0.0, -0.183, 0.368), (0, -0.15, 1), 0.016, 0.0055, (0, 0.1, 0), sink=0.55)
    lock((0.005, -0.186, 0.350), (0.1, -0.55, 1), 0.016, 0.0055, (0, 0.2, 0), sink=0.5)
    collar_band(s, (0, 0.142, 0.283), (0, 0.79, -0.61), 0.0058, 0.0034, seg=18)
    return s, 2700


# ------------------------------------------------------------------------------------------------------------ the shepherd dog

SAND, PALE, BLACK, UMBER = col(0.725, 0.515, 0.315), col(0.845, 0.705, 0.515), col(0.112, 0.096, 0.090), col(0.330, 0.205, 0.120)


def shepherd_coat(S):
    P, N, tags, tag = S["P"], S["N"], S["tags"], S["tag"]
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
    if tag == "eye":
        return eyeball(S, iris=(0.36, 0.20, 0.08), ring=0.80, pupil=(0.40, 0.40), white=(0.50, 0.42, 0.36))
    if tag in ("collar", "tag"):
        return collar(S, (0.66, 0.10, 0.09))
    head = np.clip(tags["head"] + tags["muzzle"] + tags["jaw"] + tags["nose"], 0, 1)
    neck, tail, leg = tags["neck"], tags["tail"], np.clip(tags["leg"] + tags["paw"], 0, 1)
    rgb = np.broadcast_to(SAND, P.shape).copy()
    rgb = mix(rgb, PALE, np.clip(sstep(0.33, 0.25, z) * (1 - leg) + sstep(0.30, 0.36, y) * sstep(0.62, 0.46, z) * 0.8, 0, 1) * 0.65)
    rgb = mix(rgb, PALE, leg * sstep(0.34, 0.10, z) * 0.45)
    # The saddle grows out of the tan: long black hairs over the back, thinning down the flanks over a hand's breadth, each reaching its
    # own way down. How deep a point lies under the coat's black is its height above a line that wanders, moved by the strokes of the fur.
    long_ = rough(S, 0.0085, 0.085, 41)
    fine = rough(S, 0.0045, 0.045, 43)
    wander = noise(P * np.array((0.0, 7.0, 0.0)) + 3.3, 45) - 0.5 + 0.7 * (noise(P * np.array((0.0, 17.0, 3.0)), 46) - 0.5)
    line = np.interp(y, (-0.50, -0.36, -0.28, -0.15, 0.00, 0.12, 0.22, 0.30, 0.37, 0.45), (0.50, 0.470, 0.440, 0.425, 0.415, 0.420, 0.455, 0.525, 0.600, 0.665))
    over = z - line - 0.055 * wander + 0.040 * long_ + 0.016 * fine
    black = sstep(-0.030, 0.085, over) * (1 - head)
    black *= 1.0 - 0.75 * leg * sstep(0.40, 0.33, z)
    grey = sstep(-0.095, 0.030, over) * (1 - head) * (1.0 - 0.75 * leg * sstep(0.38, 0.30, z))
    rgb = mix(rgb, UMBER, grey * 0.62)
    rgb = mix(rgb, BLACK, np.clip(black * 1.06, 0, 1))
    # single tan hairs still show in the black's upper reach
    rgb = mix(rgb, UMBER, np.clip(long_ - 0.35, 0, 1) * sstep(0.2, 0.75, black) * 0.75 * (1 - head))
    topline = tail * sstep(-0.55, 0.35, N[:, 2] * 0.6 - N[:, 1] * 0.25 + 0.30 * long_)
    end = tail * sstep(0.275, 0.215, z + 0.03 * long_)
    rgb = mix(rgb, BLACK, np.clip(topline * 0.85 + end, 0, 1) * 0.95)
    # The face: a black muzzle that runs up the stop and round the eyes, tan cheeks and brows, a dusky crown.
    face = np.clip(tags["muzzle"] + tags["jaw"] + tags["nose"], 0, 1)
    soot = np.clip(face * sstep(0.500, 0.555, y + 0.018 * long_ + 0.02 * fine) + sstep(0.020, 0.004, x - 0.006 * fine) * sstep(0.470, 0.520, y) * head * 0.85, 0, 1)
    ring = near(np.stack([x, y, z], -1), (0.042, 0.505, 0.728), 0.031) * head
    crown = head * sstep(0.45, 0.95, N[:, 2]) * sstep(0.500, 0.450, y) * 0.60
    rgb = mix(rgb, SAND * 1.02, head * 0.5)
    rgb = mix(rgb, PALE, near(np.stack([x, y, z], -1), (0.028, 0.498, 0.756), 0.022) * head * 0.55)
    rgb = mix(rgb, UMBER * 0.75, np.clip(crown + ring * 0.75, 0, 1) * (0.8 + 0.2 * fine))
    rgb = mix(rgb, BLACK, soot * 0.94)
    if tag in ("ear", "earin"):
        rgb = mix(np.broadcast_to(UMBER, P.shape), BLACK, sstep(0.05, 0.75, S["v"] + 0.15 * fine))
        if tag == "earin":
            edge = np.abs(S["u"] - 0.5) * 2.0
            rgb = mix(np.broadcast_to(col(0.78, 0.60, 0.50), P.shape), PALE, sstep(0.25, 0.8, edge + 0.25 * fine))
            rgb = mix(rgb, BLACK, np.clip(sstep(0.80, 0.98, edge) + sstep(0.78, 0.95, S["v"]), 0, 1) * 0.85)
            rgb = mix(rgb, (0.34, 0.20, 0.16), sstep(0.42, 0.10, S["v"]) * sstep(0.7, 0.2, edge) * 0.8)
    rgb = furred(S, rgb, 0.0046, 0.048, 47, amp=0.82 - 0.30 * head, pale=0.15)
    if tag == "lid":
        rgb = lids(S, rgb, (0.07, 0.05, 0.045))
    gloss = np.full(len(P), 0.06)
    rgb, gloss = dark_line(S, rgb, gloss, (0.03, 0.02, 0.02), front=0.500, wide=0.0030, drop=(0.652, 0.692, 0.600), corner=((0.508, 0.6560), (0.494, 0.6650)))
    nose = sstep(0.35, 0.60, tags["nose"])
    hole = near(np.stack([x, y, z], -1), (0.0090, 0.6235, 0.694), 0.0070)
    rgb = mix(rgb, mix(np.broadcast_to(col(0.135, 0.115, 0.115), P.shape), (0.015, 0.012, 0.012), hole), nose)
    return rgb, np.where(nose > 0.5, 0.46 - 0.3 * hole, gloss)


def upright(s, base, tip, width, thick, depth, turn_out=0.35, lean=0.0, scale=1.5, cols=6, flow=None, round_=1.0, sunk=0.014):
    """An ear that stands up: base and tip (x, y, z), width at its base, a hollow of so much depth open to the front and outwards.
    round_ is how full its sides are (1 straight to the tip, more bows them)."""
    base, tip = np.asarray(base, dtype=float), np.asarray(tip, dtype=float)
    up = unit(tip - base)
    face = unit(np.array((turn_out, 1.0, lean)))                # where the hollow looks
    side = unit(np.cross(up, face))
    if side[0] < 0:
        side = -side
    back = -unit(np.cross(side, up)) if np.cross(side, up) @ face > 0 else unit(np.cross(side, up))
    length = np.linalg.norm(tip - base)
    rows = []
    for v in (0.0, 0.16, 0.34, 0.54, 0.72, 0.87):
        w = (1.0 - v ** (1.25 * round_)) * (0.90 + 0.22 * math.sin(math.pi * min(1.0, v * 1.8)))
        c = base + up * (length * v) - up * (sunk * (1 - v / 0.16) if v < 0.16 else 0.0)
        half = side * width / 2 * w
        rows.append((c - half + back * 0.0, c + half * 0.96, depth * (1.0 - 0.72 * v), back))
    a, b = s.flap("ear", rows, thick, tip=tip, inner="earin", flow=up if flow is None else flow, scale=scale, cols=cols)
    return a, b


def shepherd():
    s = Sculpt("pet_dog_shepherd", "A shepherd dog with a black saddle, 0.60 m at the shoulder, one skin moved by 21 bones (make_pets.py). Origin: the ground under its middle.", 4200,
               shepherd_coat, cell=0.0028, soft=0.017, picture=512, floor=0.006,
               finer=(((0, 0.375, 0.655), ("head",), 2.4), ((0.079, 0.236, 0.05), ("fr.toe",), 1.7), ((0.080, -0.300, 0.05), ("hr.toe",), 1.6)),
               density={"head": 1.8, "toe": 1.1, "eye": 1.3, "collar": 0.8})
    back = (0, -1, -0.20)
    s.ball((0, 0.085, 0.428), (0.103, 0.220, 0.150), rot=(-5, 0, 0), flow=back)
    s.ball((0, 0.200, 0.468), (0.094, 0.125, 0.125), k=0.08, flow=(0, -0.9, -0.5))
    s.cone((0, 0.0, 0.450), (0, -0.21, 0.430), 0.100, 0.092, wide=0.90, k=0.08, flow=back)
    s.ball((0, -0.250, 0.418), (0.090, 0.118, 0.100), k=0.07, rot=(12, 0, 0), flow=(0, -1, -0.6))
    s.ball((0, 0.292, 0.425), (0.064, 0.060, 0.102), k=0.08, flow=(0, 0.1, -1))
    s.ball((0, -0.020, 0.372), (0.064, 0.170, 0.060), k=0.08, rot=(-8, 0, 0), flow=(0, -0.9, -0.5))
    s.ball((0.064, 0.212, 0.450), (0.046, 0.078, 0.112), k=0.06, flow=(0, -0.5, -0.9), rot=(16, 0, 0))
    s.cone((0, 0.232, 0.505), (0, 0.362, 0.650), 0.103, 0.079, wide=0.90, k=0.09, bone="neck", tag="neck", flow=(0, -0.6, -0.8))
    s.ball((0, 0.330, 0.555), (0.066, 0.052, 0.086), k=0.07, bone="neck", tag="neck", flow=(0, 0.0, -1), rot=(-30, 0, 0))            # the ruff
    # the head: a long wedge, the stop slight, the muzzle strong
    s.ball((0, 0.425, 0.712), (0.0640, 0.0800, 0.0590), k=0.06, bone="head", tag="head", flow=(0, -1, 0.1))
    s.ball((0, 0.462, 0.7270), (0.0480, 0.0460, 0.0400), k=0.04, bone="head", tag="head", flow=(0, -1, 0.3))
    s.ball((0.0360, 0.445, 0.6880), (0.0315, 0.0560, 0.0390), k=0.035, bone="head", tag="head", flow=(0.2, -1, -0.35))
    s.cone((0.0150, 0.480, 0.6880), (0.0110, 0.586, 0.6800), 0.0335, 0.0255, k=0.022, bone="head", tag="muzzle", flow=(0.15, -1, -0.15))
    s.cone((0, 0.474, 0.7130), (0, 0.598, 0.6980), 0.0220, 0.0150, k=0.030, bone="head", tag="muzzle", flow=(0, -1, 0.1))
    s.ball((0.0185, 0.545, 0.6640), (0.0165, 0.0480, 0.0165), k=0.018, bone="head", tag="muzzle", flow=(0.2, -0.8, -0.5))
    s.cone((0, 0.460, 0.6580), (0, 0.5820, 0.6530), 0.0280, 0.0165, k=0.010, bone="head", tag="jaw", flow=(0, -1, -0.2))
    s.ball((0, 0.6130, 0.6970), (0.0180, 0.0125, 0.0146), k=0.008, bone="head", tag="nose")
    s.ball((0.0270, 0.5000, 0.7450), (0.0165, 0.0150, 0.0085), k=0.026, bone="head", tag="head", flow=(0.2, -1, 0.5))
    s.ball((0.0415, 0.5190, 0.7220), (0.0125, 0.0120, 0.0110), k=0.018, cut=True)
    # the legs: the hind ones stand back, angled more than the other dogs'
    s.cone((0.0750, 0.2330, 0.4150), (0.0800, 0.1850, 0.2800), 0.0610, 0.0420, wide=0.80, k=0.055, bone="f.upper", tag="leg", flow=(0, -0.25, -1))
    s.cone((0.0800, 0.1850, 0.2770), (0.0790, 0.2180, 0.1020), 0.0385, 0.0245, k=0.024, bone="f.lower", tag="leg", flow=(0, -0.12, -1))
    s.cone((0.0790, 0.2180, 0.1000), (0.0790, 0.2340, 0.0410), 0.0250, 0.0258, k=0.018, bone="f.foot", tag="leg", flow=(0, 0.1, -1))
    s.ball((0.0790, 0.2530, 0.0300), (0.0335, 0.0430, 0.0295), k=0.018, bone="f.toe", tag="paw", flow=(0, 1, -0.6))
    s.cone((0.0680, -0.2450, 0.3780), (0.0840, -0.1500, 0.2550), 0.0920, 0.0540, wide=0.72, k=0.065, bone="h.upper", tag="leg", flow=(0, -0.45, -1))
    s.ball((0.0560, -0.3050, 0.3400), (0.0440, 0.0560, 0.0900), k=0.055, bone="h.upper", tag="leg", flow=(0, -0.5, -1))
    s.cone((0.0840, -0.1500, 0.2500), (0.0800, -0.3280, 0.1380), 0.0480, 0.0250, wide=0.88, k=0.036, bone="h.lower", tag="leg", flow=(0, -0.7, -0.8))
    s.ball((0.0800, -0.3420, 0.1450), (0.0145, 0.0170, 0.0220), k=0.018, bone="h.lower", tag="leg", flow=(0, -0.3, -1))
    s.cone((0.0800, -0.3300, 0.1330), (0.0800, -0.3000, 0.0410), 0.0232, 0.0245, k=0.016, bone="h.foot", tag="leg", flow=(0, 0.1, -1))
    s.ball((0.0800, -0.2790, 0.0290), (0.0315, 0.0410, 0.0285), k=0.018, bone="h.toe", tag="paw", flow=(0, 1, -0.6))
    paws(s, (0.0790, 0.0800), (0.2860, 0.0195), (-0.2480, 0.0190), 0.0330)
    # the tail hangs like a sabre, bushy
    s.cone((0, -0.320, 0.440), (0, -0.408, 0.345), 0.0360, 0.0385, wide=0.84, k=0.05, bone="tail", tag="tail", flow=(0, -0.8, -1))
    s.cone((0, -0.408, 0.345), (0, -0.452, 0.240), 0.0385, 0.0330, wide=0.80, k=0.03, bone="tail2", tag="tail", flow=(0, -0.45, -1))
    s.cone((0, -0.452, 0.240), (0, -0.505, 0.158), 0.0330, 0.0090, wide=0.80, k=0.03, bone="tail2", tag="tail", flow=(0, -0.7, -1))
    s.eye((0.0405, 0.5060, 0.7205), 0.0132, (0.52, 1.0, 0.06), (0.94, 0.62, 0.54), tilt=10, lid=1.12, skirt=1.70)
    upright(s, (0.0420, 0.4080, 0.7530), (0.0600, 0.4160, 0.8440), 0.0700, 0.0050, 0.0240, turn_out=0.80, sunk=0.022, round_=1.35)
    rnd = np.random.RandomState(11)

    def lock(root, way, length, width, droop=(0, 0, 0), **more):
        j = rnd.uniform(-1, 1, 5)
        s.tuft(root, unit(way) + np.array((j[0] * (abs(root[0]) > 0), j[1], j[2])) * 0.12, length * (1.0 + 0.16 * j[3]), width * (1.0 + 0.12 * j[4]), droop=droop, **more)

    for x, z, l in ((0.020, 0.530, 0.055), (0.052, 0.520, 0.052), (0.0, 0.470, 0.055), (0.034, 0.460, 0.054), (0.056, 0.440, 0.050), (0.016, 0.400, 0.048), (0.042, 0.385, 0.044)):
        lock((x, 0.36, z), (0.08 * (x > 0), 0.06, -1), l, 0.0140, (0, -0.20, 0), sink=0.5)                    # the ruff and the chest
    for x, z, l in ((0.046, 0.395, 0.050), (0.070, 0.370, 0.050), (0.052, 0.335, 0.052), (0.076, 0.315, 0.046), (0.048, 0.290, 0.048), (0.066, 0.270, 0.042)):
        lock((x, -0.36, z), (0.06, -0.50, -1), l, 0.0140, (0, 0.10, -0.2), sink=0.42)                          # the breeches
    for y, z, l in ((-0.395, 0.330, 0.052), (-0.425, 0.290, 0.056), (-0.445, 0.250, 0.056), (-0.470, 0.210, 0.052), (-0.490, 0.180, 0.044)):
        lock((0.016, y - 0.03, z), (0.10, -0.75, -1), l, 0.0140, (0, 0.1, -0.2), sink=0.45)
        lock((0.014, y + 0.045, z - 0.01), (0.10, -0.15, -1), l, 0.0135, (0, -0.25, -0.1), sink=0.45)
    lock((0, -0.502, 0.162), (0, -0.55, -1), 0.050, 0.0120, (0, 0.0, 0.1), sink=0.6)
    for z, l in ((0.250, 0.030), (0.215, 0.030), (0.180, 0.026)):
        lock((0.079, 0.150 + (0.25 - z) * 0.2, z), (0.02, -0.55, -1), l, 0.0090, (0, 0.05, -0.25), sink=0.45)
    collar_band(s, (0, 0.312, 0.590), (0, 0.80, -0.60), 0.0095, 0.0054)
    return s, 3100


SCULPTS = {"dog_retriever": retriever, "dog_terrier": terrier, "dog_shepherd": shepherd}
