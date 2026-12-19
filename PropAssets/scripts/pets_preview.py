"""Pictures of the pets as the mod puts them together: blender -b -P PropAssets/scripts/pets_preview.py -- <out folder> [animal ...]

Each animal is built from its parts by the joints of make_pets.RIG, with the breed's tint, and drawn from the side, from three quarters
and from the front on a floor with a 1 m ruler, in EEVEE. The pictures are only for looking at: nothing here is shipped.
"""
import math
import os
import sys

import bpy
from mathutils import Euler, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import make_pets as mp  # noqa: E402

MODELS = mp.MODELS
TINT = {  # preview tints: the mod's own (Scripts/Pets/PetCatalogue) for the animals that are tinted
    "dog_retriever": (0.93, 0.74, 0.40), "dog_terrier": (0.97, 0.95, 0.90), "dog_shepherd": (0.55, 0.40, 0.26),
    "cat": (0.90, 0.55, 0.25), "cat_grey": (0.55, 0.55, 0.58), "cat_black": (0.10, 0.10, 0.11), "hamster": (0.86, 0.62, 0.30),
}


def load(pid):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(MODELS, pid, pid + ".glb"))
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]
    root = meshes[0]
    root.parent = None
    for o in new:
        if o is not root:
            bpy.data.objects.remove(o, do_unlink=True)
    root.matrix_world = root.matrix_world.copy()
    return root


def tinted(obj, tint, only_fur=True):
    for slot in obj.material_slots:
        m = slot.material
        if tint is not None and m and m.name.startswith("swatch_paint_white"):
            c = m.copy()
            bsdf = next(n for n in c.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            base = bsdf.inputs["Base Color"].default_value
            bsdf.inputs["Base Color"].default_value = (base[0] * tint[0] ** 2.2, base[1] * tint[1] ** 2.2, base[2] * tint[2] ** 2.2, 1.0)
            slot.material = c
        elif m and not m.name.startswith("swatch_"):
            pass


def put(obj, loc, rot=(0, 0, 0), scale=(1, 1, 1)):
    obj.location = loc
    obj.rotation_euler = rot
    obj.scale = scale
    return obj


def animal(key, name, tint, at=(0, 0, 0), swing=0.0, head_turn=0.0):
    rig = mp.RIG[key]
    base = "pet_%s" % name
    hx, hy, hz = rig["legs"]
    body = put(load(base + "_body"), (at[0], at[1], at[2]))
    tinted(body, tint)
    head = put(load(base + "_head"), (at[0] + rig["neck"][0], at[1] + rig["neck"][1], at[2] + rig["neck"][2]), (0.0, 0.0, head_turn))
    tinted(head, tint)
    tail = put(load(base + "_tail"), (at[0] + rig["tail"][0], at[1] + rig["tail"][1], at[2] + rig["tail"][2]), (0.0, 0.0, 0.0))
    tinted(tail, tint)
    k = 0
    for sy in (1, -1):
        for sx in (-1, 1):
            leg = put(load(base + "_leg"), (at[0] + sx * hx, at[1] + sy * abs(rig["legs"][1]), at[2] + rig["hip"]), (swing * (1 if (k % 3 == 0) else -1), 0, 0))
            tinted(leg, tint)
            k += 1


def scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    try:
        s.render.engine = "BLENDER_EEVEE"
    except TypeError as e:
        print("ENGINE", e)
    s.render.resolution_x, s.render.resolution_y = 1200, 500
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.72, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 1.2
    s.world = world
    sun = bpy.data.lights.new("sun", "SUN")
    sun.energy = 3.5
    so = bpy.data.objects.new("sun", sun)
    so.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
    s.collection.objects.link(so)
    bpy.ops.mesh.primitive_plane_add(size=6, location=(0, 0, 0))
    floor = bpy.context.object
    m = bpy.data.materials.new("floor")
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.30, 0.28, 0.25, 1)
    floor.data.materials.append(m)
    ruler = bpy.data.materials.new("ruler")
    ruler.use_nodes = True
    next(n for n in ruler.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.8, 0.1, 0.1, 1)
    return s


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
    which = argv[1:] or ["dog_retriever", "dog_terrier", "dog_shepherd", "cat", "small", "things"]
    for name in which:
        s = scene()
        if name.startswith("dog_"):
            animal(name, name, TINT[name], swing=0.35)
            c = (0.0, 0.05, RIGZ(name))
            views = [((2.2, 0.0, 0.5), (0, 0, c[2]), 50), ((1.6, 1.6, 0.9), (0, 0, c[2]), 50), ((0, 2.0, 0.5), (0, 0, c[2]), 50)]
        elif name == "cat":
            animal("cat", "cat", TINT["cat"], at=(-0.5, 0, 0))
            animal("cat", "cat", TINT["cat_grey"], at=(0.0, 0.0, 0.0), swing=0.4, head_turn=0.5)
            animal("cat", "cat", TINT["cat_black"], at=(0.5, 0.0, 0.0))
            views = [((0.0, -1.7, 0.45), (0, 0, 0.18), 50), ((1.4, -1.2, 0.8), (0, 0, 0.18), 50), ((2.0, 0, 0.35), (0, 0, 0.18), 50)]
        elif name == "small":
            h = put(load("pet_hamster"), (-0.30, 0, 0)); tinted(h, TINT["hamster"])
            b = put(load("pet_budgie"), (0.0, 0, 0))
            for sx in (-1, 1):
                w = put(load("pet_budgie_wing"), (sx * 0.044, 0.0, 0.18), (0, sx * 0.3, 0), (sx, 1, 1))
            p = put(load("pet_parrot"), (0.35, 0, 0))
            for sx in (-1, 1):
                w = put(load("pet_parrot_wing"), (0.35 + sx * 0.077, 0.0, 0.32), (0, sx * 0.3, 0), (sx, 1, 1))
            views = [((0.0, 2.6, 0.5), (0.0, 0, 0.16), 60), ((2.8, -0.4, 0.5), (0.1, 0, 0.16), 60)]
        else:
            x = -1.2
            for pid in ("pet_bed", "pet_bowls", "pet_litter", "pet_cage", "pet_birdcage", "pet_ball", "pet_bone", "pet_food_bag", "pet_lead_grip"):
                o = put(load(pid), (x, 0, 0.1 if pid == "pet_lead_grip" else 0))
                x += 0.55 if pid not in ("pet_cage",) else 0.65
            views = [((0.0, -3.4, 1.2), (0.0, 0, 0.2), 45), ((0.0, 3.4, 1.2), (0.0, 0, 0.2), 45)]
        shot(s, os.path.join(out, name + ".png"), views)
        print("PICTURES", name)


def RIGZ(name):
    return mp.RIG[name]["torso"]


main()
