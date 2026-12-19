"""How an animal holds itself and walks: the same maths as Scripts/Pets/PetRig.cs, for the previews (change both together; EconomyCheck's
PetChecks compares a table of both). Everything happens in the animal's side plane: y forward, z up. An angle turns about x, and a
positive one swings a hanging leg forward and lifts the trunk's front. A leg is four pieces; its paw is set on the ground and the two
upper pieces are found from it (two lengths and the way between), so a paw never slides or floats, sitting, lying or walking.
"""
import math

import numpy as np

PARENT = {"body": None, "neck": "body", "head": "neck", "tail": "body", "tail2": "tail"}
for _leg in ("fl", "fr", "hl", "hr"):
    PARENT.update({_leg + ".upper": "body", _leg + ".lower": _leg + ".upper", _leg + ".foot": _leg + ".lower", _leg + ".toe": _leg + ".foot"})

DUTY = 0.58          # the share of a stride a paw is on the ground
LEGS = (("fl", 0.06), ("fr", 0.56), ("hl", 0.50), ("hr", 0.0))     # each leg's place in the stride: the diagonal pairs, the hind ones a touch first


def lerp(a, b, t):
    return a + (b - a) * t


def joints(rig):
    """Every bone's joint at rest (x, y, z)."""
    if "joints" in rig:                     # the hamster and the birds: their few bones are listed with their joints
        return {name: np.array(at, dtype=float) for name, at in zip(rig["bones"], rig["joints"])}
    out = {"body": (0.0,) + tuple(rig["hind"][1]), "neck": (0.0,) + tuple(rig["neck"]), "head": (0.0,) + tuple(rig["head"]),
           "tail": (0.0,) + tuple(rig["tail"]), "tail2": (0.0,) + tuple(rig["tail2"])}
    for leg, side in (("fl", -1), ("fr", 1), ("hl", -1), ("hr", 1)):
        row = rig["front" if leg[0] == "f" else "hind"]
        for part, at in zip(("upper", "lower", "foot", "toe"), row[1:]):
            out[leg + "." + part] = (side * row[0],) + tuple(at)
    return {k: np.array(v, dtype=float) for k, v in out.items()}


def cycle(rig, speed):
    """Metres the animal covers in one stride at a speed: short at a stroll, longer at a trot."""
    return rig["length"] * (0.42 + 0.58 * min(1.0, speed / (rig["length"] * 3.4)))


def _way(a):
    return math.sin(a), -math.cos(a)


def _angle(y, z):
    return math.atan2(y, -z)


def sit_pitch(rig):
    """The trunk's pitch when it sits: the hips down at sit[0], the shoulders at sit[1] of their standing height."""
    (hy, hz), (sy, sz) = rig["hind"][1], rig["front"][1]
    vy, vz = sy - hy, sz - hz
    far = math.hypot(vy, vz)
    return math.asin(min(0.95, (sz * rig["sit"][1] - rig["sit"][0]) / far)) - math.atan2(vz, vy)


def solve(rig, sit=0.0, lie=0.0, phase=0.0, going=0.0, speed=0.0, down=0.0, glad=0.0):
    """The trunk's place and pitch and each bone's turn about x. sit, lie and going (walking) are shares, 0 to 1; down is how far the
    head is let down to the ground, glad how far the tail is carried up. Returns (trunk y, trunk z, {bone: turn against its parent})."""
    hip, shoulder = rig["hind"][1], rig["front"][1]
    pitch = sit_pitch(rig) * sit - rig["bow"] * down
    z = hip[1] + (rig["sit"][0] - hip[1]) * sit - rig["drop"] * lie
    vy, vz = shoulder[0] - hip[0], shoulder[1] - hip[1]
    y = shoulder[0] - (vy * math.cos(pitch) - vz * math.sin(pitch))
    turns = {}
    stride = cycle(rig, speed) * DUTY * going
    lift = rig["lift"] * going
    for leg, offset in LEGS:
        front = leg[0] == "f"
        row = rig["front" if front else "hind"]
        rest = row[1:]
        ay, az = rest[0][0] - hip[0], rest[0][1] - hip[1]
        root = (y + ay * math.cos(pitch) - az * math.sin(pitch), z + ay * math.sin(pitch) + az * math.cos(pitch))
        rests = [_angle(rest[i + 1][0] - rest[i][0], rest[i + 1][1] - rest[i][1]) for i in range(3)]
        sizes = [math.hypot(rest[i + 1][0] - rest[i][0], rest[i + 1][1] - rest[i][1]) for i in range(3)]
        paw_y, paw_z, heel, toe = rest[3][0], rest[3][1], rests[2], 0.0
        if going > 0.0:
            p = (phase + offset) % 1.0
            if p < DUTY:
                s = p / DUTY
                paw_y += stride * (0.5 - s)
                heel += lerp(0.10, -0.42, s * s) * going
            else:
                s = (p - DUTY) / (1.0 - DUTY)
                ease = s * s * (3.0 - 2.0 * s)
                paw_y += stride * (ease - 0.5)
                paw_z += lift * math.sin(math.pi * s)
                heel += (lerp(-0.42, 0.10, s) - (1.0 if front else 0.55) * math.sin(math.pi * s)) * going
                toe = -0.65 * math.sin(math.pi * s) * going
        for share, key in ((sit, "sit_front" if front else "sit_hind"), (lie, "lie_front" if front else "lie_hind")):
            if share > 0.0:
                reach, high, way = rig[key]
                paw_y = lerp(paw_y, (shoulder[0] if front else root[0]) + reach, share)
                paw_z = lerp(paw_z, high, share)
                heel = lerp(heel, way, share)
        fy, fz = _way(heel)
        ay, az = paw_y - fy * sizes[2], paw_z - fz * sizes[2]
        dy, dz = ay - root[0], az - root[1]
        far = min(max(math.hypot(dy, dz), abs(sizes[0] - sizes[1]) + 0.002), sizes[0] + sizes[1] - 0.0005)
        bend = math.acos(max(-1.0, min(1.0, (sizes[0] ** 2 + far * far - sizes[1] ** 2) / (2.0 * sizes[0] * far))))
        first = _angle(dy, dz) + (-bend if front else bend)
        ky, kz = _way(first)
        second = _angle(root[0] + dy / math.hypot(dy, dz) * far - root[0] - ky * sizes[0], root[1] + dz / math.hypot(dy, dz) * far - root[1] - kz * sizes[0])
        whole = [first - rests[0], second - rests[1], heel - rests[2], toe]
        before = pitch
        for part, w in zip(("upper", "lower", "foot", "toe"), whole):
            turns[leg + "." + part] = w - before
            before = w
    nod = rig["nod"]
    turns["neck"] = -pitch * 0.34 + lie * nod[2] + down * nod[0]
    turns["head"] = -pitch * 0.52 - lie * nod[2] + down * nod[1]
    up = glad * (1.0 - max(sit, lie))
    turns["tail"] = lie * rig["tail_lie"][0] + sit * (rig["tail_sit"][0] - pitch) - up * rig["tail_up"][0]
    turns["tail2"] = lie * rig["tail_lie"][1] + sit * rig["tail_sit"][1] - up * rig["tail_up"][1]
    return y, z, pitch, turns


def _rx(a):
    return np.array(((1, 0, 0), (0, math.cos(a), -math.sin(a)), (0, math.sin(a), math.cos(a))))


def _rz(a):
    return np.array(((math.cos(a), -math.sin(a), 0), (math.sin(a), math.cos(a), 0), (0, 0, 1)))


def _ry(a):
    return np.array(((math.cos(a), 0, math.sin(a)), (0, 1, 0), (-math.sin(a), 0, math.cos(a))))


def small(rig, names, yaw=0.0, phase=0.0, going=0.0, open=0.0, down=0.0, nod=0.0):
    """The hamster's scurry (its feet run in diagonal pairs, its body rocks) and a bird's wings, opened and beating about the line that
    runs forward through the shoulder; the head of either turns and nods."""
    rest = joints(rig)
    R = {n: np.eye(3) for n in names}
    T = {n: rest[n].copy() for n in names}
    if "hl" in rest:
        lift = np.array((0.0, 0.0, rig["length"] * 0.022 * abs(math.sin(2.0 * math.pi * phase)) * going))
        R["body"] = _rx(math.sin(4.0 * math.pi * phase) * 0.05 * going)
        T["body"] = rest["body"] + lift
        for name, offset in (("fl", 0.0), ("fr", 0.5), ("hl", 0.5), ("hr", 0.0)):
            R[name] = _rx(math.sin(2.0 * math.pi * (phase + offset)) * 0.75 * going)
            T[name] = rest[name] + lift
    else:
        for name, side in (("wl", -1), ("wr", 1)):
            R[name] = _ry(-side * open * rig["open"])
        R["tail"] = _rx(-open * 0.25)
    R["head"] = R["body"] @ _rz(yaw) @ _rx(nod - down * rig["nod"])
    T["head"] = T["body"] + R["body"] @ (rest["head"] - rest["body"])
    return R, T


def bones(rig, names, yaw=0.0, wag=0.0, **how):
    """Each bone's turn (3 x 3) and the place of its joint, posed."""
    if "joints" in rig:
        return small(rig, names, yaw=yaw, **how)
    y, z, pitch, turns = solve(rig, **how)
    rest = joints(rig)
    R, T = {}, {}
    for name in names:
        up = PARENT[name]
        if up is None:
            R[name], T[name] = _rx(pitch), np.array((0.0, y, z))
            continue
        local = _rx(turns.get(name, 0.0))
        if name == "head":
            local = _rz(yaw * 0.65) @ local
        elif name == "neck":
            local = _rz(yaw * 0.35) @ local
        elif name == "tail":
            local = _rz(wag) @ local
        elif name == "tail2":
            local = _rz(wag * 0.8) @ local
        R[name] = R[up] @ local
        T[name] = T[up] + R[up] @ (rest[name] - rest[up])
    return R, T


def posed(made, rig, names, look=0.0, **how):
    """The animal's points and normals as it stands posed: each point moved by the four bones that carry it."""
    R, T = bones(rig, names, yaw=look, **how)
    rest = joints(rig)
    v, n = np.zeros_like(made["v"], dtype=float), np.zeros_like(made["n"], dtype=float)
    for i, name in enumerate(names):
        for q in range(4):
            mine = (made["b"][:, q] == i) & (made["w"][:, q] > 0)
            if mine.any():
                w = made["w"][mine, q][:, None]
                v[mine] += w * ((made["v"][mine] - rest[name]) @ R[name].T + T[name])
                n[mine] += w * (made["n"][mine] @ R[name].T)
    return v, n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
