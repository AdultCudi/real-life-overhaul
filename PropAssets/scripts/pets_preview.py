"""Pictures of the pets as the mod puts them together: blender -b -P PropAssets/scripts/pets_preview.py -- <out folder> [animal ...]

What is drawn is what ships: each animal's mesh from the set's build folder (build_pets/meshes/<id>.json) with its patch of the atlas,
posed by the same maths as Scripts/Pets/PetRig.cs (pets_pose.py) and the same four bones a point, in EEVEE on a floor: close up from the
front, the side and three quarters, its head, sitting, lying, walking and with its head down, and from the height of the game's camera
beside a post as tall as a person. One sheet an animal, <out>/<animal>.png, with every view on it whole. Animals: dog_retriever
dog_terrier dog_shepherd cat_ginger cat_tabby cat_black hamster budgie parrot things. Build the set first (build.ps1 -Set pets). The
pictures are only for looking at: nothing here is shipped. pets_look.py draws an animal straight from the sculptor with draw().
"""
import json
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(ROOT, "_tools", "pylib"))
import make_pets as mp  # noqa: E402
import pets_kit  # noqa: E402
import pets_pose  # noqa: E402

MODELS = pets_kit.MODELS
BUILD = os.path.join(ROOT, "build_pets")
TILE = (720, 540)
ANIMALS = ("dog_retriever", "dog_terrier", "dog_shepherd", "cat_ginger", "cat_tabby", "cat_black", "hamster", "budgie", "parrot")


# -------------------------------------------------------------------------------------------------- an animal, posed

_READ = {}


def animal(name, shipped):
    """An animal's arrays in Blender's axes and the pictures it is drawn with: (arrays, bones, picture, mask)."""
    key = (name, shipped)
    if key in _READ:
        return _READ[key]
    pid = "pet_" + name
    if shipped:
        with open(os.path.join(BUILD, "meshes", pid + ".json"), encoding="utf-8") as f:
            m = json.load(f)
        turn = np.array(((1, 0, 0), (0, 0, 1), (0, 1, 0)), dtype=float)          # the game's axes back to Blender's
        made = {"v": np.array(m["vertices"], dtype=float).reshape(-1, 3) @ turn.T, "n": np.array(m["normals"], dtype=float).reshape(-1, 3) @ turn.T,
                "uv": np.array(m["uv"], dtype=float).reshape(-1, 2), "t": np.array(m["triangles"]).reshape(-1, 3)[:, ::-1],
                "b": np.array(m["boneIndex"]).reshape(-1, 4), "w": np.array(m["boneWeight"], dtype=float).reshape(-1, 4)}
        names = m["bones"]
        folder = os.path.join(BUILD, "textures")
        pictures = os.path.join(folder, "props_base.png"), os.path.join(folder, "props_mask.png")
    else:
        z = np.load(os.path.join(MODELS, pid, pid + ".npz"))
        made = {k: z[k] for k in z.files}
        names = mp.bones_of(name)
        pictures = os.path.join(MODELS, pid, pid + ".png"), os.path.join(MODELS, pid, pid + "_mask.png")
    _READ[key] = (made, names) + pictures
    return _READ[key]


def put(name, shipped, at=(0, 0, 0), yaw=0.0, **how):
    """One animal standing in the scene, posed."""
    made, names, picture, mask = animal(name, shipped)
    v, n = pets_pose.posed(made, mp.rig_of(name), names, **how)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(v.tolist(), [], made["t"].tolist())
    layer = mesh.uv_layers.new(name="UVMap")
    corner = np.array([l.vertex_index for l in mesh.loops])
    layer.data.foreach_set("uv", np.asarray(made["uv"], dtype=np.float32)[corner].reshape(-1))
    mesh.shade_smooth()
    mesh.normals_split_custom_set_from_vertices(n.tolist())
    material = bpy.data.materials.get("coat " + name)
    if material is None:
        material = bpy.data.materials.new("coat " + name)
        material.use_nodes = True
        pets_kit.wire(material, picture, mask)
        material.use_backface_culling = True          # as the game draws it: a face seen from behind is not there
    mesh.materials.append(material)
    o = bpy.data.objects.new(name, mesh)
    o.location = at
    o.rotation_euler = (0, 0, yaw)
    bpy.context.scene.collection.objects.link(o)
    return o


def thing(pid, at=(0, 0, 0)):
    """One of the things of the home, from its export."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(MODELS, pid, pid + ".glb"))
    new = [o for o in bpy.data.objects if o not in before]
    root = next(o for o in new if o.type == "MESH")
    world = root.matrix_world.copy()
    root.parent = None
    root.matrix_world = world
    for o in new:
        if o is not root:
            bpy.data.objects.remove(o, do_unlink=True)
    root.location = at
    return root


# -------------------------------------------------------------------------------------------------- the light and the camera

def scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    try:
        s.render.engine = "BLENDER_EEVEE"
    except TypeError as e:
        print("ENGINE", e)
    s.render.resolution_x, s.render.resolution_y = TILE
    s.view_settings.view_transform = "Standard"
    s.eevee.taa_render_samples = 24
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.66, 0.71, 0.78, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.75
    s.world = world
    for energy, way in ((2.6, (52, 8, -150)), (0.7, (60, 0, 60))):
        sun = bpy.data.lights.new("sun", "SUN")
        sun.energy = energy
        sun.angle = math.radians(8)
        so = bpy.data.objects.new("sun", sun)
        so.rotation_euler = [math.radians(a) for a in way]
        s.collection.objects.link(so)
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
    paint(bpy.context.object, (0.33, 0.32, 0.30))
    return s


def paint(o, rgb):
    m = bpy.data.materials.new("plain")
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*rgb, 1)
    o.data.materials.append(m)


def post(at, height=1.78):
    """A grey post of a person's height, to judge an animal's size by."""
    bpy.ops.mesh.primitive_cylinder_add(radius=0.17, depth=height, location=(at[0], at[1], height / 2))
    paint(bpy.context.object, (0.25, 0.3, 0.4))
    return bpy.context.object


def shoot(s, path, objects, way, lens=70, fill=1.0, target=None, radius=None):
    """One picture with everything named whole in frame, seen from a direction."""
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in objects for c in o.bound_box]
    low = Vector([min(p[i] for p in pts) for i in range(3)])
    high = Vector([max(p[i] for p in pts) for i in range(3)])
    middle, r = ((low + high) / 2, (high - low).length / 2) if target is None else (Vector(target), radius)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = lens
    cam.data.clip_start = 0.01
    s.collection.objects.link(cam)
    half = math.atan(min(cam.data.sensor_width, cam.data.sensor_width * TILE[1] / TILE[0]) / 2 / lens)
    d = Vector(way).normalized()
    cam.location = middle + d * (r / math.sin(half) / fill)
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    s.camera = cam
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)


# -------------------------------------------------------------------------------------------------- the views of each kind

def four_legged(name, shipped):
    """The views of a dog or a cat: (tag, caption, what to stand, from where, more)."""
    rig = mp.rig_of(name)
    l = rig["length"]
    hy, hz = rig["head"]
    head = (0.0, hy + l * 0.13, hz + l * 0.05)
    yield "front", "front", [dict()], (0.0, 1.0, 0.10), dict(fill=1.22)
    yield "side", "side", [dict()], (1.0, 0.0, 0.08), dict(fill=1.22)
    yield "quarter", "three quarters", [dict()], (0.75, 1.0, 0.34), dict(fill=1.22)
    yield "back", "from behind", [dict()], (-0.75, -1.0, 0.42), dict(fill=1.22)
    yield "head", "the head, three quarters", [dict()], (0.62, 1.0, 0.16), dict(target=head, radius=l * 0.24)
    yield "face", "the head, front", [dict()], (0.0, 1.0, 0.06), dict(target=head, radius=l * 0.24)
    yield "sit", "sitting", [dict(sit=1.0, yaw=math.radians(-40))], (0.15, 1.0, 0.28), dict(fill=1.15)
    yield "lie", "lying", [dict(lie=1.0, yaw=math.radians(-50))], (0.15, 1.0, 0.42), dict(fill=1.15)
    yield "lieside", "lying, from the side", [dict(lie=1.0)], (1.0, 0.0, 0.08), dict(fill=1.15)
    yield "walk", "walking", [dict(phase=0.10, going=1.0, speed=1.5, wag=0.35, turn=0.0, yaw=math.radians(-72))], (0.1, 1.0, 0.22), dict(fill=1.15)
    yield "sitside", "sitting, from the side", [dict(sit=1.0)], (1.0, 0.0, 0.08), dict(fill=1.15)
    yield "down", "its head down at a bowl", [dict(down=1.0, yaw=math.radians(-60))], (0.1, 1.0, 0.25), dict(fill=1.15)
    yield "game", "from the game's camera, beside a person's height", [dict(phase=0.10, going=1.0, speed=1.5, at=(0.75, 0.3, 0)), "post"], (0.0, -0.80, 0.62), dict(lens=85)


def small(name, shipped):
    """The views of the hamster or a bird."""
    home, stand = {"hamster": ("pet_cage", (-0.02, 0.075, 0.095)), "budgie": ("pet_birdcage", (0, 0, 0.272)), "parrot": ("pet_perch", (0, 0, 1.067))}[name]
    yield "front", "front", [dict()], (0.0, 1.0, 0.12), dict(fill=1.2)
    yield "side", "side", [dict()], (1.0, 0.0, 0.08), dict(fill=1.2)
    yield "quarter", "three quarters", [dict()], (0.75, 1.0, 0.34), dict(fill=1.2)
    yield "back", "from behind", [dict()], (-0.75, -1.0, 0.45), dict(fill=1.2)
    rig = mp.rig_of(name)
    head = (0.0, rig["face"][0], rig["face"][1])
    yield "head", "the head, three quarters", [dict()], (0.62, 1.0, 0.16), dict(target=head, radius=rig["face"][2])
    yield "face", "the head, front", [dict()], (0.0, 1.0, 0.06), dict(target=head, radius=rig["face"][2])
    if name == "hamster":
        yield "move", "running", [dict(phase=0.15, going=1.0, yaw=math.radians(-60))], (0.1, 1.0, 0.3), dict(fill=1.15)
    else:
        yield "move", "wings beating", [dict(open=1.0, yaw=math.radians(-25))], (0.2, 1.0, 0.25), dict(fill=1.15)
    yield "top", "from above", [dict()], (0.35, -0.5, 1.2), dict(fill=1.2)
    yield "game", "from the game's camera, where it lives", [dict(at=stand, yaw=math.radians(60 if name == "hamster" else -20)), home, "post"], (0.0, 0.80, 0.62), dict(lens=85)


def views(name, out, shipped, only):
    """Draws an animal's views; returns their files and captions."""
    shots = []
    for tag, caption, stand, way, more in (small if name in ("hamster", "budgie", "parrot") else four_legged)(name, shipped):
        if only and tag not in only:
            continue
        s = scene()
        objects = []
        for what in stand:
            if what == "post":
                objects.append(post((0.0 if len(stand) == 2 else 0.75, 0.0)))
            elif isinstance(what, str):
                objects.append(thing(what))
            else:
                what = dict(what)
                objects.append(put(name, shipped, at=what.pop("at", (0, 0, 0)), yaw=what.pop("yaw", 0.0), look=what.pop("turn", 0.0), **what))
        path = os.path.join(out, "%s_%s.png" % (name, tag))
        shoot(s, path, objects, way, **more)
        shots.append((path, caption))
    return shots


def things(out):
    s = scene()
    row = []
    x = -1.1
    for pid in ("pet_bed", "pet_bowls", "pet_litter", "pet_cage", "pet_scratch_post"):
        row.append(thing(pid, (x, 0, 0)))
        x += 0.6
    x = -1.1
    for pid in ("pet_birdcage", "pet_perch", "pet_food_bag", "pet_ball", "pet_bone", "pet_lead_grip"):
        row.append(thing(pid, (x, -0.8, 0.05 if pid == "pet_lead_grip" else 0)))
        x += 0.5
    path = os.path.join(out, "things.png")
    shoot(s, path, row, (0.05, 1.0, 0.5))
    return [(path, "the things that stand in a home")]


def sheet(name, shots, out):
    from PIL import Image, ImageDraw
    cols = min(len(shots), 3 if len(shots) in (3, 5, 6, 9) else 4)
    rows = (len(shots) + cols - 1) // cols
    w, h, bar = TILE[0], TILE[1], 26
    page = Image.new("RGB", (cols * w, rows * (h + bar)), (24, 24, 26))
    draw_ = ImageDraw.Draw(page)
    for i, (path, caption) in enumerate(shots):
        x, y = (i % cols) * w, (i // cols) * (h + bar)
        page.paste(Image.open(path).convert("RGB"), (x, y + bar))
        draw_.text((x + 10, y + 7), "%s: %s" % (name, caption), fill=(235, 235, 235))
    target = os.path.join(out, name + ".png")
    page.save(target)
    return target


def draw(name, out, shipped=True, only=()):
    """One animal's sheet (or the things'); returns its file."""
    tiles = os.path.join(out, "views")
    os.makedirs(tiles, exist_ok=True)
    return sheet(name, things(tiles) if name == "things" else views(name, tiles, shipped, only), out)


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:]
    for one in argv[1:] or ANIMALS + ("things",):
        print("SHEET", draw(one, argv[0]))
