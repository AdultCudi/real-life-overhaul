"""What every animal's coat is painted with (pets_dogs, pets_cats, pets_small): fur drawn along its own direction, eyes, lids, a mouth's
line, a collar. Every function takes the sculptor's S (pets_sculpt.Sculpt): points, normals, the fur's way, the light in the folds."""
import numpy as np

from pets_kit import col, mix, noise, sstep
from pets_sculpt import hair


def rough(S, width, length, seed):
    """Strokes along the fur, to break an edge between two colours the way hair breaks it."""
    return hair(S["P"], S["F"], width, length, seed)


def furred(S, rgb, width, length, seed=1, amp=1.0, deep=(0.74, 0.64, 0.55), pale=0.22, fold=0.46):
    """A coat's colour as fur: fine strokes and broader locks along the fur, the strokes' shadows deeper in tone and their tips paler,
    and the folds of the body darker. Matt: nothing here shines."""
    P, F = S["P"], S["F"]
    fine = hair(P, F, width, length, seed)
    lock = hair(P, F, width * 4.2, length * 2.4, seed + 5)
    soft = noise(P / (width * 22.0), seed + 9) * 2.0 - 1.0
    k = (0.52 * fine + 0.60 * lock + 0.22 * soft) * amp
    rgb = mix(rgb, rgb * np.asarray(deep), np.clip(-k, 0, 1) * 0.62)
    rgb = mix(rgb, 1.0 - (1.0 - rgb) * (1.0 - pale), np.clip(k, 0, 1) * 0.85)
    dark = np.clip(1.0 - S["ao"], 0, 1) ** 1.25
    return rgb * (1.0 - fold * dark)[..., None]


def eyeball(S, iris, ring=0.82, pupil=(0.40, 0.40), white=(0.80, 0.76, 0.70), light=(0.26, 0.30), glow=0.35, black=False):
    """An eye on its ball: the iris with a darker rim and a lighter lower half, the pupil, two highlights. Glossy, as the only thing of
    an animal beside its nose."""
    c, r, way, side, up = S["looks"]["eye"]
    P = S["P"]
    v = (P - c) / r
    ex, ey = v @ side, v @ up
    rr = np.sqrt(ex * ex + ey * ey)
    rgb = np.broadcast_to(np.asarray(white, dtype=float), P.shape).copy()
    iris = np.asarray(iris, dtype=float)
    tone = mix(np.broadcast_to(iris * 0.62, P.shape), np.clip(iris * (1.0 + glow) + 0.03, 0, 1), sstep(0.35, -0.6, ey))
    rgb = mix(rgb, tone, sstep(ring, ring - 0.05, rr))
    rgb = mix(rgb, iris * 0.28, sstep(ring - 0.20, ring - 0.02, rr) * sstep(ring + 0.06, ring - 0.02, rr))
    rgb = mix(rgb, (0.015, 0.013, 0.015), sstep(1.12, 0.90, np.sqrt((ex / pupil[0]) ** 2 + (ey / pupil[1]) ** 2)))
    if black:
        rgb = mix(np.broadcast_to(col(0.03, 0.025, 0.025), P.shape), (0.16, 0.12, 0.11), sstep(-0.1, -0.9, ey) * 0.5)
    # The light comes from above and before the animal, on the same side in both eyes' own sense.
    rgb = mix(rgb, (1.0, 1.0, 1.0), sstep(0.21, 0.13, np.sqrt((ex + light[0]) ** 2 + (ey - light[1]) ** 2)))
    rgb = mix(rgb, (0.85, 0.88, 0.92), sstep(0.11, 0.05, np.sqrt((ex - light[0] * 1.1) ** 2 + (ey + light[1] * 0.9) ** 2)) * 0.6)
    rgb = rgb * (1.0 - 0.45 * sstep(0.30, 0.80, ey))[..., None]      # the upper lid's shadow
    return rgb, np.full(len(P), 0.86)


def lids(S, rgb, rim, wide=0.34):
    """The lids: the coat's colour running into a dark rim along the eye."""
    return mix(rgb, rim, sstep(wide + 0.16, wide - 0.10, S["v"]))


def dark_line(S, rgb, gloss, dark, front, wide=0.0024, drop=None, corner=None, low=None):
    """The line of the mouth: where the jaw's own shapes are as near as the upper lip's, from the corner (front) forward, and never below
    low, where a small jaw meets the throat. drop is where the short line from the nose down to it runs: (its lowest and its highest
    point's z, how far forward the face must be there); corner the two ends (y, z) of the stroke that lifts its corner, seen from the
    side, which is what makes a face look content."""
    own = S["own"]
    if "jaw" not in own:
        return rgb, gloss
    P = S["P"]
    apart = np.abs(own["jaw"] - np.minimum(own["muzzle"], own["head"]))
    line = sstep(wide, wide * 0.35, apart) * sstep(front - 0.004, front + 0.010, P[:, 1]) * sstep(0.45, 0.2, S["tags"]["nose"])
    if low is not None:
        line = line * (P[:, 2] > low)
    if drop is not None:
        line = np.maximum(line, sstep(wide * 0.75, wide * 0.25, np.abs(P[:, 0])) * (P[:, 2] > drop[0]) * (P[:, 2] < drop[1]) * (P[:, 1] > drop[2]))
    if corner is not None:
        a, b = np.asarray(corner[0]), np.asarray(corner[1])
        q = P[:, 1:] - a
        t = np.clip(q @ (b - a) / ((b - a) @ (b - a)), 0.0, 1.0)
        line = np.maximum(line, sstep(wide * 0.8, wide * 0.3, np.linalg.norm(q - t[:, None] * (b - a), axis=1)) * (1.0 - 0.6 * t) * (np.abs(P[:, 0]) > 0.01))
    return mix(rgb, dark, line * 0.92), np.where(line > 0.5, 0.22, gloss)


def collar(S, colour):
    """A collar of webbing with stitching along both edges, and the disc that hangs from it."""
    P = S["P"]
    if S["tag"] == "tag":
        return np.broadcast_to(col(0.80, 0.62, 0.26), P.shape) * (0.75 + 0.25 * S["ao"])[..., None], np.full(len(P), 0.55)
    v = np.abs(S["v"] - 0.5) * 2.0
    rgb = np.broadcast_to(np.asarray(colour, dtype=float), P.shape).copy()
    stitch = sstep(0.70, 0.62, np.abs(v - 0.62) * 10.0) * (np.sin(S["u"] * 260.0) > -0.2)
    rgb = mix(rgb, np.clip(np.asarray(colour) * 1.5 + 0.10, 0, 1), stitch * 0.55)
    rgb = rgb * (0.80 + 0.20 * sstep(1.0, 0.75, v))[..., None] * (0.70 + 0.30 * S["ao"])[..., None]
    return rgb, np.full(len(P), 0.16)
