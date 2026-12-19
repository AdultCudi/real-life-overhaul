"""The cats of the pets (make_pets.py): one shape, sculpted once for each of its three coats, ginger, grey tabby and black (pets_sculpt)."""
import numpy as np

from pets_coat import collar, dark_line, eyeball, furred, lids, rough
from pets_dogs import collar_band, paws, upright
from pets_kit import col, mix, near, noise, sstep
from pets_sculpt import Sculpt, unit

COATS = {
    # the coat, its stripes, the pale parts (chin, chest, belly, toes), the nose, the eyes, the eye's rim, how strong the stripes and the
    # pale parts are, the ear's inside, the collar
    "ginger": dict(base=(0.845, 0.530, 0.270), dark=(0.640, 0.315, 0.125), pale=(0.960, 0.860, 0.720), nose=(0.860, 0.520, 0.470), iris=(0.80, 0.56, 0.14),
                   rim=(0.30, 0.14, 0.09), stripes=0.92, light=1.0, inner=(0.92, 0.70, 0.62), collar=(0.10, 0.24, 0.52)),
    "tabby": dict(base=(0.560, 0.525, 0.470), dark=(0.170, 0.150, 0.135), pale=(0.910, 0.890, 0.850), nose=(0.720, 0.430, 0.400), iris=(0.52, 0.66, 0.24),
                  rim=(0.10, 0.08, 0.07), stripes=0.84, light=0.95, inner=(0.86, 0.68, 0.62), collar=(0.66, 0.10, 0.09)),
    "black": dict(base=(0.150, 0.136, 0.138), dark=(0.075, 0.067, 0.070), pale=(0.215, 0.195, 0.192), nose=(0.120, 0.100, 0.105), iris=(0.86, 0.68, 0.16),
                  rim=(0.035, 0.03, 0.03), stripes=0.45, light=0.55, inner=(0.46, 0.34, 0.33), collar=(0.10, 0.24, 0.52)),
}


def _line(P, a, b, wide):
    """1 on the stroke from a to b, seen from the side (y, z), thinning to its ends."""
    a, b = np.asarray(a), np.asarray(b)
    q = P[:, 1:] - a
    t = np.clip(q @ (b - a) / ((b - a) @ (b - a)), 0.0, 1.0)
    d = np.linalg.norm(q - t[:, None] * (b - a), axis=1)
    return sstep(wide, wide * 0.45, d / (0.45 + 1.5 * np.sqrt(np.clip(t * (1 - t), 0, 1))))


def _bars(v, thin, wob):
    """Bars one a unit of v apart: 1 in the middle of each; thin is how much of the way they take."""
    d = np.abs(((v + wob) % 1.0) - 0.5) * 2.0
    return sstep(1.0 - thin, 1.0 - thin * 0.35, d)


def cat_coat(name):
    c = COATS[name]
    base, dark, pale = col(*c["base"]), col(*c["dark"]), col(*c["pale"])

    def coat(S):
        P, N, tags, tag = S["P"], S["N"], S["tags"], S["tag"]
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
        outside = N[:, 0] * np.sign(P[:, 0] + 1e-9)
        if tag == "eye":
            return eyeball(S, iris=c["iris"], ring=0.94, pupil=(0.20, 0.74), white=(0.70, 0.62, 0.45), light=(0.28, 0.34), glow=0.30)
        if tag in ("collar", "tag"):
            return collar(S, c["collar"])
        if tag == "whisker":
            return np.broadcast_to(col(0.93, 0.92, 0.90), P.shape) * (0.75 if name == "black" else 1.0), np.full(len(P), 0.2)
        head = np.clip(tags["head"] + tags["muzzle"] + tags["jaw"] + tags["nose"], 0, 1)
        leg, paw, tail = tags["leg"], tags["paw"], tags["tail"]
        trunk = np.clip(1.0 - head - leg - paw - tail, 0, 1)
        fine = rough(S, 0.0030, 0.020, 61)
        lock = rough(S, 0.0090, 0.045, 62)
        rgb = np.broadcast_to(base, P.shape).copy()
        back = sstep(0.35, 0.95, N[:, 2]) * np.clip(trunk + tail, 0, 1)
        rgb = mix(rgb, base * 0.80 + dark * 0.12, back * 0.55)
        # The stripes follow the body: across the flanks, bent back a little towards the belly, round the legs, in rings on the tail.
        wob = 0.95 * (noise(P * 19.0, 63) - 0.5) + 0.10 * fine + 0.12 * lock
        broken = sstep(0.26, 0.52, noise(P * np.array((26.0, 34.0, 40.0)), 64))
        thin = 0.30 + 0.22 * noise(P * 15.0, 66)
        across = _bars((y - 0.42 * (0.235 - z)) / 0.0375 + 0.2, thin, wob) * sstep(0.138, 0.182, z + 0.012 * lock) * (0.12 + 0.88 * broken)
        spine = sstep(0.0115, 0.0045, x + 0.002 * fine) * sstep(0.5, 0.8, N[:, 2])
        marks = trunk * np.clip(across + spine * 0.9, 0, 1)
        shin = _bars(z / 0.0235 + 0.15, thin, wob * 0.5) * sstep(0.024, 0.040, z) * (0.35 + 0.65 * sstep(-0.35, 0.45, outside))
        high = sstep(0.122, 0.150, z)
        marks = np.maximum(marks, leg * (shin * (1.0 - high) + across * high))
        along = np.hypot(y + 0.181, z - 0.211)
        marks = np.maximum(marks, tail * np.maximum(_bars(along / 0.0345, 0.46, wob * 0.4), sstep(0.205, 0.228, along)))
        # The face: the M over the brow, the lines from the eyes' corners over the cheeks.
        crown = head * sstep(0.15, 0.55, N[:, 2]) * sstep(0.2335, 0.2200, y)
        m = _bars(x / 0.0125 + 0.5 + 6.0 * np.maximum(0.0, y - 0.200), 0.42, wob * 0.16) * crown * sstep(0.034, 0.026, x)
        cheek = np.clip(_line(P, (0.2100, 0.2815), (0.1660, 0.2680), 0.0034) + _line(P, (0.2060, 0.2690), (0.1700, 0.2490), 0.0030), 0, 1) * head * (x > 0.018)
        neck = trunk * _bars((y * 0.7 - z * 0.7 + 0.2) / 0.030, 0.40, wob) * sstep(0.120, 0.150, y) * 0.7
        marks = np.clip(np.maximum(np.maximum(marks, np.maximum(m, cheek * 0.85)), neck), 0, 1)
        # Where the coat is pale: the chin and the lips, the chest, the belly, the insides of the legs, the toes.
        light = np.clip(head * np.clip(tags["muzzle"] * sstep(0.2205, 0.2300, y + 0.002 * fine) * sstep(0.2790, 0.2735, z) + tags["jaw"] * 1.2, 0, 1)
                        + trunk * sstep(0.128, 0.152, y + 0.006 * lock) * sstep(0.215, 0.185, z) * 0.85
                        + trunk * sstep(0.168, 0.146, z + 0.010 * lock) * 0.90 + paw * sstep(0.030, 0.012, z) * 0.75 + leg * sstep(0.15, -0.45, outside) * 0.45, 0, 1)
        rgb = mix(rgb, dark, marks * c["stripes"] * (1.0 - 0.75 * light))
        rgb = mix(rgb, pale, light * c["light"])
        rgb = mix(rgb, pale, near(np.stack([x, y, z], -1), (0.0205, 0.2240, 0.2870), 0.0175) * head * 0.45 * c["light"])
        if tag in ("ear", "earin"):
            rgb = mix(np.broadcast_to(base, P.shape), dark, sstep(0.35, 1.0, S["v"]) * 0.55 * c["stripes"])
            if tag == "earin":
                edge = np.abs(S["u"] - 0.5) * 2.0
                rgb = mix(np.broadcast_to(col(*c["inner"]), P.shape), np.broadcast_to(base * 0.8 + pale * 0.2, P.shape), sstep(0.55, 0.92, edge + 0.12 * fine))
                rgb = mix(rgb, pale, sstep(0.55, 0.15, S["v"]) * sstep(0.25, 0.75, edge + 0.3 * fine) * 0.75 * c["light"])
                rgb = mix(rgb, np.asarray(c["inner"]) * 0.55, sstep(0.45, 0.12, S["v"]) * sstep(0.55, 0.10, edge) * 0.65)
        rgb = furred(S, rgb, 0.0028, 0.018, 65, amp=0.85 - 0.25 * head, pale=0.16 if name != "black" else 0.10, fold=0.44)
        if tag == "lid":
            rgb = lids(S, rgb, c["rim"], wide=0.30)
        gloss = np.full(len(P), 0.07 if name != "black" else 0.14)
        rgb, gloss = dark_line(S, rgb, gloss, np.asarray(c["rim"]) * 0.9, front=0.2235, wide=0.0011, drop=(0.2620, 0.2730, 0.2330), corner=((0.2275, 0.2640), (0.2185, 0.2670)))
        nose = sstep(0.35, 0.60, tags["nose"])
        hole = near(np.stack([x, y, z], -1), (0.0028, 0.2440, 0.2732), 0.0021)
        rgb = mix(rgb, mix(np.broadcast_to(col(*c["nose"]), P.shape), np.asarray(c["nose"]) * 0.30, hole), nose)
        return rgb, np.where(nose > 0.5, 0.32, gloss)

    return coat


def cat(name):
    s = Sculpt("pet_cat_" + name, "A %s cat, 0.25 m at the shoulder, one skin moved by 21 bones (make_pets.py). Origin: the ground under its middle."
               % {"tabby": "grey tabby"}.get(name, name), 4000, cat_coat(name), cell=0.0012, soft=0.0075, picture=448, floor=0.0025, ao=(0.006, 0.015, 0.032),
               finer=(((0, 0.160, 0.266), ("head",), 1.75), ((0.036, 0.106, 0.020), ("fr.toe",), 1.6), ((0.038, -0.137, 0.020), ("hr.toe",), 1.5)),
               density={"head": 1.75, "toe": 1.1, "eye": 1.3, "collar": 0.8, "whisker": 0.5})
    back = (0, -1, -0.12)
    s.ball((0, 0.028, 0.197), (0.0530, 0.1120, 0.0600), rot=(-1, 0, 0), flow=back)
    s.ball((0, 0.086, 0.203), (0.0480, 0.0570, 0.0570), k=0.040, flow=(0, -0.9, -0.45))
    s.cone((0, 0.0, 0.192), (0, -0.100, 0.192), 0.0520, 0.0525, wide=0.96, k=0.040, flow=back)
    s.ball((0, -0.126, 0.194), (0.0480, 0.0620, 0.0520), k=0.036, flow=(0, -1, -0.35))
    s.ball((0, 0.130, 0.190), (0.0345, 0.0300, 0.0450), k=0.036, flow=(0, 0.1, -1))
    s.ball((0.0320, 0.0960, 0.2080), (0.0210, 0.0360, 0.0470), k=0.028, flow=(0, -0.5, -0.9), rot=(14, 0, 0))
    s.cone((0, 0.1060, 0.2160), (0, 0.1560, 0.2610), 0.0430, 0.0370, wide=0.96, k=0.040, bone="neck", tag="neck", flow=(0, -0.6, -0.8))
    # the head: round, wide at the cheeks, the muzzle short
    s.ball((0, 0.1900, 0.2880), (0.0440, 0.0450, 0.0390), k=0.028, bone="head", tag="head", flow=(0, -1, 0.1))
    s.ball((0, 0.2050, 0.3010), (0.0320, 0.0270, 0.0235), k=0.018, bone="head", tag="head", flow=(0, -1, 0.35))
    s.ball((0.0250, 0.1960, 0.2730), (0.0230, 0.0280, 0.0220), k=0.016, bone="head", tag="head", flow=(0.35, -1, -0.45))
    s.cone((0, 0.2080, 0.2880), (0, 0.2340, 0.2785), 0.0150, 0.0082, k=0.014, bone="head", tag="muzzle", flow=(0, -1, 0.5))
    s.ball((0.0090, 0.2290, 0.2690), (0.0125, 0.0130, 0.0094), k=0.009, bone="head", tag="muzzle", flow=(0.7, -1, -0.15))
    s.ball((0, 0.2255, 0.2590), (0.0115, 0.0120, 0.0082), k=0.006, bone="head", tag="jaw", flow=(0, -1, -0.5))
    s.ball((0, 0.2405, 0.2752), (0.0058, 0.0042, 0.0040), k=0.003, bone="head", tag="nose")
    s.ball((0.0200, 0.2280, 0.2890), (0.0078, 0.0070, 0.0070), k=0.010, cut=True)
    # the legs: slim, the hind ones strong above
    s.cone((0.0330, 0.1080, 0.1740), (0.0360, 0.0820, 0.1130), 0.0270, 0.0178, wide=0.86, k=0.024, bone="f.upper", tag="leg", flow=(0, -0.25, -1))
    s.cone((0.0360, 0.0820, 0.1120), (0.0360, 0.1000, 0.0410), 0.0172, 0.0118, k=0.010, bone="f.lower", tag="leg", flow=(0, -0.1, -1))
    s.cone((0.0360, 0.1000, 0.0400), (0.0360, 0.1060, 0.0185), 0.0120, 0.0126, k=0.008, bone="f.foot", tag="leg", flow=(0, 0.1, -1))
    s.ball((0.0360, 0.1140, 0.0140), (0.0158, 0.0190, 0.0140), k=0.009, bone="f.toe", tag="paw", flow=(0, 1, -0.6))
    s.cone((0.0320, -0.1180, 0.1760), (0.0400, -0.0680, 0.1130), 0.0460, 0.0265, wide=0.74, k=0.030, bone="h.upper", tag="leg", flow=(0, -0.35, -1))
    s.ball((0.0260, -0.1530, 0.1620), (0.0220, 0.0280, 0.0420), k=0.026, bone="h.upper", tag="leg", flow=(0, -0.4, -1))
    s.cone((0.0400, -0.0680, 0.1100), (0.0380, -0.1500, 0.0560), 0.0238, 0.0122, wide=0.92, k=0.016, bone="h.lower", tag="leg", flow=(0, -0.6, -1))
    s.cone((0.0380, -0.1530, 0.0560), (0.0380, -0.1370, 0.0185), 0.0120, 0.0122, k=0.008, bone="h.foot", tag="leg", flow=(0, 0.1, -1))
    s.ball((0.0380, -0.1280, 0.0138), (0.0152, 0.0185, 0.0136), k=0.009, bone="h.toe", tag="paw", flow=(0, 1, -0.6))
    paws(s, (0.0360, 0.0380), (0.1270, 0.0092), (-0.1150, 0.0090), 0.0150)
    # the tail, long and soft, carried low with its end lifted
    s.cone((0, -0.1740, 0.2110), (0, -0.2420, 0.1960), 0.0185, 0.0155, k=0.030, bone="tail", tag="tail", flow=(0, -1, -0.2))
    s.cone((0, -0.2420, 0.1960), (0, -0.3150, 0.1970), 0.0155, 0.0148, k=0.012, bone="tail2", tag="tail", flow=(0, -1, 0))
    s.cone((0, -0.3150, 0.1970), (0, -0.3800, 0.2250), 0.0148, 0.0130, k=0.012, bone="tail2", tag="tail", flow=(0, -1, 0.3))
    s.cone((0, -0.3800, 0.2250), (0, -0.4120, 0.2620), 0.0130, 0.0085, k=0.010, bone="tail2", tag="tail", flow=(0, -0.7, 0.8))
    s.eye((0.0198, 0.2205, 0.2880), 0.0094, (0.44, 1.0, 0.05), (0.98, 0.74, 0.66), tilt=15, lid=1.10, skirt=1.55, scale=3.4)
    upright(s, (0.0262, 0.1840, 0.3115), (0.0372, 0.1890, 0.3495), 0.0430, 0.0026, 0.0140, turn_out=0.60, sunk=0.014, round_=1.8, scale=1.7)
    for i, (dy, dz, oy, oz) in enumerate(((0.0020, 0.0040, -0.012, 0.016), (0.0035, 0.0015, -0.004, 0.006), (0.0035, -0.0010, -0.002, -0.004), (0.0020, -0.0035, -0.006, -0.014))):
        root = np.array((0.0135, 0.2310 + dy, 0.2690 + dz))
        s.whisker(root, root + np.array((0.050 - 0.004 * abs(i - 1), oy, oz)), (0, 0.002, -0.0028), 0.00048)
    rnd = np.random.RandomState(5)
    for px, py, pz, way, l in ((0.0, 0.158, 0.205, (0, 0.10, -1), 0.020), (0.014, 0.152, 0.196, (0.1, 0.05, -1), 0.020), (0.0, 0.152, 0.178, (0, -0.05, -1), 0.018)):
        j = rnd.uniform(-1, 1, 3) * 0.10
        s.tuft((px, py, pz), unit(way) + j * np.array((px > 0, 1, 1)), l, 0.0062, droop=(0, -0.1, 0), sink=0.5)
    s.tuft((0, -0.4100, 0.2620), (0, -0.6, 1), 0.018, 0.0060, sink=0.6)
    collar_band(s, (0, 0.1330, 0.2420), (0, 0.72, -0.70), 0.0046, 0.0030, seg=16)
    return s, 2700


SCULPTS = {"cat_" + name: (lambda name=name: cat(name)) for name in COATS}
