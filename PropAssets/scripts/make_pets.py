"""The pets' models (feature/s52-pets): the animals of the Pets feature and the things that stand for them, made by script.

    blender -b -P PropAssets/scripts/make_pets.py                  every one: models_pets/<id>/
    blender -b -P PropAssets/scripts/make_pets.py -- pet_bed       only those named (a name's beginning is enough: pet_cat_)

They are the props of a bundle of their own, the set "pets" of sets.json (README, "The pets' bundle"). A dog, a cat, the hamster or a
bird is one seamless skin (pets_sculpt) that its bones move: models_pets/<id>/<id>.npz with its points, normals, triangles and which
bones carry each point, its painted picture <id>.png and <id>_mask.png, and <id>.json. The things that stand in a home are plain parts
in the atlas's own finishes (pets_kit.Part): <id>.glb and <id>.json.

RIG below is the one table of where the joints are and how each animal sits and lies; Scripts/Pets/PetRig.cs holds the same numbers and
EconomyCheck's PetChecks reads this file's RIG to prove it. pets_pose.py is the same movement as PetRig.cs, for the previews. The
coats are painted in full colour, so each breed and each cat's coat is a model of its own and nothing is tinted by code; the three cats
share one set of joints.

A four-legged rig, all in metres in the side plane (y forward, z up) and radians:
    neck, head, tail, tail2   their joints
    front, hind               half the pair's spread, then the four joints of a leg: shoulder, elbow, wrist, paw; hip, knee, hock, paw
    sit                       the hip's height when it sits, and what share of their standing height the shoulders keep
    drop                      how far the trunk comes down when it lies
    sit_front, sit_hind, lie_front, lie_hind    a paw's place then: ahead of the shoulder (the hip), its height, and the way the last
                              piece of the leg points (0 straight down, forward positive)
    nod                       the neck's and the head's turn with the head let down to the ground, and the neck's when it lies
    bow                       how far the trunk leans down with it
    tail_sit, tail_lie        the tail's two turns then (the trunk's own pitch taken off), laid on the ground
    tail_up                   how far its two pieces are carried up when it is glad
    lift                      how high a paw is lifted in a stride
    eat                       the share of the head's way down that brings the nose to the food in pet_bowls, and how far ahead of the
                              animal's middle the nose is then
The hamster and the birds have few bones, listed with their joints (x, y, z): nod is how far the head goes down, open how far a wing
is opened (radians); face is only for the previews (where to look at it closely: y, z, how far round it).
"""
import json
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

from pets_kit import MODELS, Part, export  # noqa: E402

# RIG-BEGIN
RIG = json.loads("""
{
 "dog_retriever": {"length": 0.68, "neck": [0.225, 0.468], "head": [0.332, 0.602], "tail": [-0.290, 0.478], "tail2": [-0.405, 0.428],
  "front": [0.0755, [0.213, 0.378], [0.166, 0.257], [0.195, 0.093], [0.206, 0.038]],
  "hind": [0.0765, [-0.222, 0.388], [-0.138, 0.253], [-0.284, 0.130], [-0.262, 0.038]],
  "eat": [0.85, 0.450], "sit": [0.130, 0.985], "drop": 0.236, "sit_front": [-0.007, 0.038, 0.197], "sit_hind": [0.099, 0.038, 1.36],
  "lie_front": [0.148, 0.036, 1.30], "lie_hind": [0.092, 0.038, 1.36], "nod": [-1.62, -0.10, 0.10], "bow": 0.10, "tail_sit": [0.50, -0.12], "tail_lie": [0.55, -0.15], "tail_up": [0.45, 0.20], "lift": 0.055},
 "dog_terrier": {"length": 0.38, "neck": [0.116, 0.250], "head": [0.176, 0.322], "tail": [-0.160, 0.270], "tail2": [-0.186, 0.316],
  "front": [0.0455, [0.115, 0.200], [0.090, 0.1365], [0.105, 0.0515], [0.111, 0.0230]],
  "hind": [0.0455, [-0.124, 0.204], [-0.078, 0.134], [-0.159, 0.0695], [-0.146, 0.0230]],
  "eat": [0.62, 0.297], "sit": [0.074, 0.985], "drop": 0.122, "sit_front": [-0.004, 0.0230, 0.206], "sit_hind": [0.051, 0.0230, 1.36],
  "lie_front": [0.080, 0.0220, 1.30], "lie_hind": [0.045, 0.0230, 1.36], "nod": [-1.62, -0.10, 0.10], "bow": 0.10, "tail_sit": [0.30, 0.10], "tail_lie": [0.30, 0.10], "tail_up": [0.15, 0.10], "lift": 0.032},
 "dog_shepherd": {"length": 0.74, "neck": [0.238, 0.515], "head": [0.372, 0.660], "tail": [-0.318, 0.440], "tail2": [-0.408, 0.345],
  "front": [0.0790, [0.233, 0.415], [0.185, 0.2785], [0.218, 0.101], [0.234, 0.041]],
  "hind": [0.0800, [-0.245, 0.378], [-0.150, 0.2525], [-0.329, 0.1355], [-0.300, 0.041]],
  "eat": [0.87, 0.462], "sit": [0.130, 0.985], "drop": 0.240, "sit_front": [0.001, 0.041, 0.261], "sit_hind": [0.068, 0.041, 1.36],
  "lie_front": [0.195, 0.039, 1.30], "lie_hind": [0.070, 0.041, 1.45], "nod": [-1.62, -0.10, 0.10], "bow": 0.10, "tail_sit": [0.00, -0.75], "tail_lie": [0.10, -0.75], "tail_up": [0.55, 0.35], "lift": 0.058},
 "cat": {"length": 0.40, "neck": [0.110, 0.218], "head": [0.159, 0.266], "tail": [-0.176, 0.211], "tail2": [-0.242, 0.196],
  "front": [0.0360, [0.108, 0.174], [0.082, 0.1125], [0.100, 0.0405], [0.106, 0.0185]],
  "hind": [0.0380, [-0.118, 0.176], [-0.068, 0.1115], [-0.1515, 0.056], [-0.137, 0.0185]],
  "eat": [0.70, 0.219], "sit": [0.064, 0.985], "drop": 0.124, "sit_front": [-0.002, 0.0185, 0.266], "sit_hind": [0.046, 0.0185, 1.36],
  "lie_front": [0.040, 0.0180, 1.30], "lie_hind": [0.022, 0.0185, 1.36], "nod": [-1.55, -0.10, 0.08], "bow": 0.10, "tail_sit": [0.60, -0.58], "tail_lie": [0.85, -0.74], "tail_up": [1.05, 0.25], "lift": 0.026},
 "hamster": {"length": 0.15, "bones": ["body", "head", "fl", "fr", "hl", "hr"], "nod": 0.35, "face": [0.052, 0.038, 0.040],
  "joints": [[0, -0.010, 0.030], [0, 0.026, 0.038], [-0.0185, 0.042, 0.014], [0.0185, 0.042, 0.014], [-0.029, -0.026, 0.014], [0.029, -0.026, 0.014]]},
 "budgie": {"length": 0.12, "bones": ["body", "head", "tail", "wl", "wr"], "nod": 0.5, "open": 1.35, "face": [0.022, 0.140, 0.032],
  "joints": [[0, -0.005, 0.070], [0, 0.011, 0.124], [0, -0.036, 0.049], [-0.0215, 0.004, 0.108], [0.0215, 0.004, 0.108]]},
 "parrot": {"length": 0.25, "bones": ["body", "head", "tail", "wl", "wr"], "nod": 0.5, "open": 1.35, "face": [0.062, 0.282, 0.066],
  "joints": [[0, -0.010, 0.140], [0, 0.032, 0.250], [0, -0.078, 0.109], [-0.047, 0.018, 0.212], [0.047, 0.018, 0.212]]}
}
""")
# RIG-END


# ------------------------------------------------------------------------------------------------------------ what stands in the home

def bed():
    p = Part("pet_bed", "A round flat cushion with a rolled edge for an animal to lie on: 0.62 m across, its top 0.05 m up; the mod scales it to the animal. Origin: the ground under its middle.", 500)
    p.torus("wool_blue", 0.277, 0.033, (0, 0, 0.031), nu=22, nv=7, squash=0.94)
    p.tube("linen", (0.274, 0.274, 0.044), (0, 0, 0.026), seg=22, smooth=False)
    return [p]


def bowls():
    p = Part("pet_bowls", "Two steel bowls on a mat, one with water and one with food: 0.46 m long. Origin: the ground under the middle of the mat.", 450)
    p.box("plastic_grey", (0.46, 0.26, 0.012), (0, 0, 0.006))
    for x, fc in ((-0.11, None), (0.11, "bristle")):
        p.tube("stainless", (0.085, 0.085, 0.060), (x, 0, 0.042), seg=14, top=1.35, smooth=True)
        if fc:
            p.ball(fc, (0.075, 0.075, 0.030), (x, 0, 0.074), seg=(10, 5))
        else:
            p.tube("paint_blue", (0.078, 0.078, 0.004), (x, 0, 0.071), seg=14, smooth=False)
    return [p]


def litter():
    p = Part("pet_litter", "A cat's litter tray with a raised rim and a bed of litter: 0.42 x 0.32 m. Origin: the ground under its middle.", 260)
    p.box("plastic_grey", (0.42, 0.32, 0.10), (0, 0, 0.05))
    p.box("concrete", (0.37, 0.27, 0.02), (0, 0, 0.095))
    return [p]


def cage():
    p = Part("pet_cage", "A hamster cage: a plastic tray, wire sides and roof, a wheel to run in, a little house and a bottle; its floor is 0.095 m up. 0.50 x 0.34 x 0.32 m. Origin: the ground under its middle.", 900)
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
    for j in range(-3, 4):                                                                                          # the roof is bars too: it is looked at from above
        p.tube("aluminium", (0.0035, 0.0035, 0.49), (0, j * 0.0475, 0.314), (0, math.pi / 2, 0), seg=4, smooth=False)
    p.torus("orange_plastic", 0.087, 0.0028, (0.142, -0.065, 0.187), nu=18, nv=4, axis=(0, 1, 0), square=True, squash=17.0)   # the wheel: a band to run in
    for a in range(3):
        p.box("orange_plastic", (0.172, 0.004, 0.006), (0.142, -0.099, 0.187), (0, a * math.pi / 3, 0))                      # its spokes, behind
    p.box("aluminium", (0.010, 0.010, 0.095), (0.142, -0.108, 0.142))
    p.box("wood", (0.12, 0.09, 0.08), (-0.155, -0.095, 0.135))                                                       # the house, at the back
    p.box("wood_dark", (0.150, 0.055, 0.012), (-0.155, -0.072, 0.189), (-0.55, 0, 0))
    p.box("wood_dark", (0.150, 0.055, 0.012), (-0.155, -0.118, 0.189), (0.55, 0, 0))
    p.ball("plastic_grey", (0.022, 0.004, 0.026), (-0.155, -0.050, 0.121), seg=(8, 5))                              # its door
    p.ball("paint_blue", (0.012, 0.010, 0.030), (-0.235, 0.10, 0.22), seg=(6, 5))                                   # the water bottle
    return [p]


def birdcage():
    p = Part("pet_birdcage", "A bird cage on its tray: bars, a perch 0.26 m up, a seed dish and a ring on top. 0.42 x 0.34 x 0.67 m. Origin: the ground under its middle.", 1100)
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


def perch():
    p = Part("pet_perch", "A parrot's stand: a weighted round foot, a pole and a crossbar 1.05 m up with a seed cup at one end. Origin: the ground under the pole; the bird stands on the bar's middle.", 320)
    p.tube("plastic_grey", (0.19, 0.19, 0.03), (0, 0, 0.015), seg=14, smooth=False)
    p.tube("wood_dark", (0.016, 0.016, 1.02), (0, 0, 0.54), seg=7)
    p.tube("wood", (0.017, 0.017, 0.50), (0, 0, 1.05), (0, math.pi / 2, 0), seg=7)
    p.tube("stainless", (0.035, 0.035, 0.035), (0.215, 0, 1.085), seg=9, top=1.25)
    p.torus("aluminium", 0.04, 0.004, (-0.20, 0, 0.99), nu=10, nv=4, axis=(0, 1, 0))                                 # a ring to swing on
    return [p]


def scratch_post():
    p = Part("pet_scratch_post", "A cat's scratching post: a rope bound post 0.55 m high on a square foot, with a small platform. Origin: the ground under its middle.", 200)
    p.box("wool_blue", (0.36, 0.36, 0.03), (0, 0, 0.015))
    p.tube("cardboard", (0.045, 0.045, 0.50), (0, 0, 0.28), seg=9)
    for z in (0.12, 0.22, 0.32, 0.42):
        p.torus("bristle", 0.045, 0.004, (0, 0, z), nu=9, nv=3)
    p.box("wool_blue", (0.26, 0.26, 0.03), (0, 0, 0.545))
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
            p.ball("linen", (0.019, 0.019, 0.019), (sx * 0.012, sy * 0.080, 0.020), seg=(7, 5))
    return [p]


def food_bag():
    p = Part("pet_food_bag", "A sack of pet food, 0.30 x 0.14 x 0.46 m, with a red band. Origin: the ground under it.", 200)
    p.box("cardboard", (0.30, 0.14, 0.44), (0, 0, 0.22))
    p.box("nylon_red", (0.305, 0.145, 0.10), (0, 0, 0.24))
    p.box("cardboard", (0.28, 0.05, 0.04), (0, 0, 0.46), (0, 0, 0))
    return [p]


def lead_grip():
    p = Part("pet_lead_grip", "The grip of a dog's lead: a loop of red webbing in the hand. Origin: the loop's middle.", 160)
    p.torus("nylon_red", 0.04, 0.006, (0, 0, 0), nu=12, nv=4)
    return [p]


THINGS = (bed, bowls, litter, cage, birdcage, perch, scratch_post, ball, bone, food_bag, lead_grip)


def animals():
    """Every animal's name and who sculpts it."""
    import pets_cats
    import pets_dogs
    import pets_small
    return {**pets_dogs.SCULPTS, **pets_cats.SCULPTS, **pets_small.SCULPTS}


def rig_of(name):
    """The rig an animal is moved by: its own, or the one the cats share."""
    return RIG["cat" if name.startswith("cat_") else name]


def bones_of(name):
    """The bones that move an animal, in the mod's order (PetRig.cs)."""
    import pets_sculpt
    return rig_of(name).get("bones") or pets_sculpt.BONES


def make_animal(name):
    """Sculpts, paints and writes one animal; returns its triangles."""
    import pets_sculpt
    sculpt, skin = animals()[name]()
    folder = os.path.join(MODELS, sculpt.id)
    made = sculpt.make(skin, folder)
    return pets_sculpt.keep(sculpt, made, "cat" if name.startswith("cat_") else name)


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    total = 0
    for name in animals():
        if not wanted or any(("pet_" + name).startswith(w) for w in wanted):
            total += make_animal(name)
    for thing in THINGS:
        for part in thing():
            if wanted and not any(part.id.startswith(w) for w in wanted):
                part.free()
                continue
            total += export(part)
            for o in list(bpy.context.scene.objects):
                bpy.data.objects.remove(o, do_unlink=True)
    print("TOTAL triangles", total)


if __name__ == "__main__":
    main()
