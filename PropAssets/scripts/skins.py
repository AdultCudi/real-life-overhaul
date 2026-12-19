"""The skinned models of a set that takes them ("skinned" in sets.json: the pets): one mesh whose points are carried by bones.

A skinned model is a folder <models>/<id>/ holding <id>.npz (pets_sculpt.keep: v, n, uv, t in Blender's axes, and for every point the
four bones that carry it, b, and their shares, w), <id>.png and <id>_mask.png (its picture, whole, into the set's atlas) and <id>.json
(the budget, the note, and the name of the rig whose joints make_pets.RIG lists). Its normals are the sculpture's own and are kept as
they are. models.py asks here first; every other model of the set goes its usual way.
"""
import json
import os

import numpy as np

import sets
from prop_kit import Prop, region


def _file(model, end):
    return os.path.join(sets.MODELS, model, model + end)


def has(model):
    return bool(sets.SET.get("skinned")) and os.path.exists(_file(model, ".npz"))


def settings(model):
    with open(_file(model, ".json"), encoding="utf-8") as f:
        out = json.load(f)
    if not isinstance(out.get("budget"), int) or out["budget"] <= 0 or not out.get("bones"):
        raise SystemExit("models/%s: %s.json wants a triangle budget and the name of its rig (bones)" % (model, model))
    return out


def entry(model):
    """What atlas.py paints for it: its picture and its mask."""
    for end in (".png", "_mask.png"):
        if not os.path.exists(_file(model, end)):
            raise SystemExit("models/%s: no %s%s" % (model, model, end))
    return {"id": model, "file": _file(model, ".npz"), "swatches": [],
            "pictures": [{"region": "model_" + model, "material": "coat", "file": _file(model, ".png"), "mask": _file(model, "_mask.png"), "metallic": 0.0, "smoothness": 0.06}]}


class Skin(Prop):
    """A skinned model as a prop: the same arrays the sculptor made, drawn on the model's patch of the atlas, with its bones."""

    def __init__(self, model):
        import make_pets
        import pets_pose
        rows = settings(model)
        super().__init__(model, "lit", pivot=rows.get("pivot", "the ground under its middle"), note=rows.get("note", ""))
        with np.load(_file(model, ".npz")) as z:
            self.data = {k: z[k] for k in z.files}
        names = make_pets.bones_of(model[len("pet_"):])
        rig = make_pets.RIG[rows["bones"]]
        joints = pets_pose.joints(rig)
        shares = self.data["w"].astype(np.float64)
        if len(self.data["b"]) != len(self.data["v"]) or self.data["b"].max() >= len(names) or abs(shares.sum(1) - 1.0).max() > 0.001:
            raise SystemExit("models/%s: its points and the bones that carry them do not match" % model)
        place = np.array([joints[n] for n in names], dtype=np.float64)
        self.skin = {"bones": list(names), "joints": np.round(place[:, (0, 2, 1)], 5).ravel().tolist(), "boneIndex": self.data["b"].ravel().tolist(),
                     "boneWeight": np.round(shares, 4).ravel().tolist()}

    def arrays(self):
        u0, v0, u1, v1 = region("model_" + self.name, 0.0)
        uv = self.data["uv"].astype(np.float64)
        uv = np.stack([u0 + (u1 - u0) * uv[:, 0], v0 + (v1 - v0) * uv[:, 1]], -1)
        self.triangle_part = np.zeros(len(self.data["t"]), dtype=np.int64)
        return self.data["v"].astype(np.float64), self.data["n"].astype(np.float64), uv, self.data["t"].astype(np.int64)
