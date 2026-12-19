"""Pictures of the pets as the mod puts them together: blender -b -P PropAssets/scripts/pets_preview.py -- <out folder> [scene ...]

Each animal is built from its parts by the joints of make_pets.RIG, with the coat's tint, the collar and the eyes untinted, standing,
sitting and lying as Scripts/Pets/PetBody poses them (the same angles), and drawn in EEVEE on a floor. Scenes: dog_retriever,
dog_terrier, dog_shepherd, cat, small, things, street (a dog beside a person's height, from the game's camera). The pictures are only
for looking at: nothing here is shipped.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import make_pets as mp  # noqa: E402

MODELS = mp.MODELS
TINT = {  # the mod's own coats (Scripts/Pets/PetCatalogue)
    "dog_retriever": (0.93, 0.74, 0.40), "dog_terrier": (0.97, 0.95, 0.90), "dog_shepherd": (0.80, 0.58, 0.34),
    "cat_ginger": (0.90, 0.55, 0.25), "cat_tabby": (0.60, 0.60, 0.62), "cat_black": (0.13, 0.13, 0.14), "hamster": (0.86, 0.62, 0.30),
}


def load(pid):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(MODELS, pid, pid + ".glb"))
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]
    root = meshes[0]
    world = root.matrix_world.copy()
    root.parent = None
    root.matrix_world = world
    root.rotation_mode = "XYZ"      # the importer leaves quaternions: the poses here are Euler angles
    for o in new:
        if o is not root:
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.update()
    return root


def tinted(obj, tint):
    """The mod's tint: every finish of the part times the coat's colour."""
    if tint is None:
        return obj
    for slot in obj.material_slots:
        m = slot.material
        if m is None:
            continue
        c = m.copy()
        bsdf = next(n for n in c.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        base = bsdf.inputs["Base Color"].default_value
        bsdf.inputs["Base Color"].default_value = (base[0] * tint[0] ** 2.2, base[1] * tint[1] ** 2.2, base[2] * tint[2] ** 2.2, 1.0)
        slot.material = c
    return obj


def empty(name, parent=None, loc=(0, 0, 0), rot=(0, 0, 0)):
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent
    e.location = loc
    e.rotation_euler = rot
    return e


def hang(pid, parent, loc=(0, 0, 0), rot=(0, 0, 0), tint=None, scale=(1, 1, 1)):
    o = tinted(load(pid), tint)
    o.parent = parent
    o.location = loc
    o.rotation_euler = rot
    o.scale = scale
    return o


def animal(key, tint, at=(0, 0, 0), yaw=0.0, pose="stand", swing=0.0, look=0.0):
    """A dog or the cat as PetBody builds it. The angles here are PetRig's: change both together."""
    rig = mp.RIG[key]
    base = "pet_%s" % key
    hx, fy, by = rig["legs"]
    hip = rig["hip"]
    root = empty(key, None, at, (0, 0, yaw))
    sit = lie = 0.0
    if pose == "sit":
        rump = hip * 0.27
        sit = math.asin(min(0.95, (hip - rump) / (fy - by)))
        pivot = empty(key + "_pivot", root, (0, by, rump), (sit, 0, 0))
        frame = empty(key + "_frame", pivot, (0, -by, -hip))
    elif pose == "lie":
        lie = 1.0
        frame = empty(key + "_frame", root, (0, 0, -(rig["belly"] - 0.012)))
    else:
        frame = empty(key + "_frame", root)
    hang(base + "_body", frame, tint=tint)
    hang(base + "_collar", frame)
    head_pitch = -sit * 0.85 + lie * 0.20
    head = hang(base + "_head", frame, rig["neck"], (head_pitch, 0, look), tint=tint)
    if key == "cat":
        hang("pet_cat_eyes", frame, rig["neck"], (head_pitch, 0, look))
    flat = math.radians(rig["tail_flat"])
    hang(base + "_tail", frame, rig["tail"], ((flat - sit) if pose == "sit" else flat if pose == "lie" else 0.0, 0, 0), tint=tint)
    k = 0
    for front in (True, False):
        for sx in (-1, 1):
            if pose == "sit":
                angle = -sit if front else math.radians(80) - sit
            elif pose == "lie":
                angle = math.radians(80) if front else math.radians(74)
            else:
                angle = swing * (1 if k in (0, 3) else -1)
            hang(base + "_leg", frame, (sx * hx, fy if front else by, hip), (angle, 0, 0), tint=tint)
            k += 1
    return root


def bird(name, at, yaw=0.0, flap=0.0):
    root = empty(name, None, at, (0, 0, yaw))
    hang("pet_" + name, root)
    wx, wy, wz = mp.RIG[name]["wing"]
    for sx in (-1, 1):
        hang("pet_%s_wing" % name, root, (sx * wx, wy, wz), (0, sx * -(0.10 + flap), 0), scale=(sx, 1, 1))
    return root


def scene(size=(1200, 800)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    try:
        s.render.engine = "BLENDER_EEVEE"
    except TypeError as e:
        print("ENGINE", e)
    s.render.resolution_x, s.render.resolution_y = size
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.72, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 1.2
    s.world = world
    sun = bpy.data.lights.new("sun", "SUN")
    sun.energy = 3.5
    so = bpy.data.objects.new("sun", sun)
    so.rotation_euler = (math.radians(50), math.radians(10), math.radians(-145))
    s.collection.objects.link(so)
    bpy.ops.mesh.primitive_plane_add(size=12, location=(0, 0, 0))
    floor = bpy.context.object
    m = bpy.data.materials.new("floor")
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.30, 0.28, 0.25, 1)
    floor.data.materials.append(m)
    return s


def post(height, at):
    """A grey post of a person's height, to judge an animal's size by."""
    bpy.ops.mesh.primitive_cylinder_add(radius=0.17, depth=height, location=(at[0], at[1], height / 2))
    o = bpy.context.object
    m = bpy.data.materials.new("post")
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.25, 0.3, 0.4, 1)
    o.data.materials.append(m)


def camera(s, loc, target, lens=50):
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = lens
    s.collection.objects.link(cam)
    cam.location = loc
    d = Vector(target) - Vector(loc)
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    s.camera = cam
    return cam


def shot(s, path, views):
    for i, (loc, tgt, lens) in enumerate(views):
        camera(s, loc, tgt, lens)
        s.render.filepath = path.replace(".png", "_%d.png" % i)
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(s.camera, do_unlink=True)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out = argv[0]
    os.makedirs(out, exist_ok=True)
    which = argv[1:] or ["dog_retriever", "dog_terrier", "dog_shepherd", "cat", "small", "things", "street"]
    for name in which:
        s = scene()
        if name.startswith("dog_"):
            big = mp.RIG[name]["length"]
            gap = big * 1.9
            animal(name, TINT[name], at=(-gap, 0, 0), yaw=math.radians(-35), pose="stand", swing=0.35, look=0.3)
            animal(name, TINT[name], at=(0, 0, 0), yaw=math.radians(-20), pose="sit")
            animal(name, TINT[name], at=(gap, 0, 0), yaw=math.radians(-50), pose="lie")
            h = mp.RIG[name]["torso"]
            d = big * 6.4
            views = [((0.0, d, h * 2.6), (0, 0, h * 0.8), 50), ((-gap + big * 1.6, big * 2.4, h * 1.9), (-gap, 0, h * 0.9), 50), ((gap * 0.5 - big * 1.2, -big * 3.2, h * 2.4), (gap * 0.5, 0, h * 0.6), 50),
                     ((-gap - big * 0.2, big * 1.25, h * 1.75), (-gap + big * 0.25, big * 0.3, h * 1.55), 60)]
        elif name == "cat":
            animal("cat", TINT["cat_ginger"], at=(-0.62, 0, 0), yaw=math.radians(-35), pose="stand", swing=0.3, look=0.4)
            animal("cat", TINT["cat_tabby"], at=(0.0, 0.0, 0.0), yaw=math.radians(-15), pose="sit")
            animal("cat", TINT["cat_black"], at=(0.62, 0.0, 0.0), yaw=math.radians(-50), pose="lie")
            views = [((0.0, 1.9, 0.55), (0, 0, 0.16), 50), ((-0.25, 0.75, 0.42), (-0.62, 0, 0.20), 50), ((0.45, 0.8, 0.9), (0.0, 0, 0.12), 50),
                     ((-1.5, -1.1, 0.5), (-0.2, 0, 0.16), 50), ((-0.50, 0.55, 0.36), (-0.52, 0.12, 0.30), 70),
                     ((0.85, 0.50, 0.25), (0.70, 0.12, 0.12), 70)]
        elif name == "small":
            hang("pet_hamster", None, (-0.32, 0, 0), (0, 0, math.radians(-25)), tint=TINT["hamster"])
            bird("budgie", (0.0, 0, 0), math.radians(-30))
            bird("parrot", (0.36, 0, 0), math.radians(-35))
            bird("parrot", (0.80, 0, 0), math.radians(-80), flap=0.9)
            views = [((0.15, 1.25, 0.32), (0.15, 0, 0.14), 50), ((-0.15, 0.42, 0.16), (-0.25, 0, 0.07), 50), ((0.75, 0.62, 0.38), (0.30, 0, 0.18), 50)]
        elif name == "things":
            row = ("pet_bed", "pet_bowls", "pet_litter", "pet_cage", "pet_scratch_post")
            x = -1.1
            for pid in row:
                hang(pid, None, (x, 0, 0))
                x += 0.6
            x = -1.1
            for pid in ("pet_birdcage", "pet_perch", "pet_food_bag", "pet_ball", "pet_bone", "pet_lead_grip"):
                hang(pid, None, (x, -0.8, 0.05 if pid == "pet_lead_grip" else 0))
                x += 0.5
            bird("parrot", (-0.6, -0.8, 1.067), math.radians(20))
            bird("budgie", (-1.1, -0.8, 0.272), math.radians(20))
            hang("pet_hamster", None, (0.72, 0.03, 0.095), (0, 0, 0.5), tint=TINT["hamster"])
            views = [((0.1, 3.6, 1.7), (0.1, -0.3, 0.4), 50), ((0.45, 0.2, 0.5), (0.75, -0.8, 0.05), 50), ((-1.9, 1.3, 1.3), (-0.85, -0.8, 0.6), 50)]
        else:   # the street: a dog on a lead beside a person, as the game's camera sees a walk, and from the walker's own eyes
            post(1.78, (0, 0, 0))
            animal("dog_retriever", TINT["dog_retriever"], at=(0.75, 0.55, 0), pose="stand", swing=0.4)
            animal("dog_terrier", TINT["dog_terrier"], at=(-0.8, 0.5, 0), yaw=0.4, pose="stand", swing=0.4)
            animal("cat", TINT["cat_tabby"], at=(-0.5, 1.6, 0), yaw=2.4, pose="sit")
            animal("dog_shepherd", TINT["dog_shepherd"], at=(1.6, 1.8, 0), yaw=2.9, pose="stand")
            views = [((0.0, -6.5, 5.0), (0.2, 0.6, 0.5), 50), ((0.0, 0.30, 1.66), (0.55, 1.0, 0.2), 24)]
        shot(s, os.path.join(out, name + ".png"), views)
        print("PICTURES", name)


main()
