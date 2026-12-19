"""Writes pets_table.json: poses worked out by pets_pose.py from make_pets.py's RIG, which EconomyCheck's PetChecks compares with what
Scripts/Pets/PetRig.cs works out in the game. Run it after a change to either of the two (python pets_table.py): the file holds a mark of
both, and the check fails with this line when they have changed since.
"""
import hashlib
import io
import json
import math
import os

import pets_pose

HERE = os.path.dirname(os.path.abspath(__file__))
NAMES = ("body", "neck", "head", "tail", "tail2") + tuple(leg + "." + part for leg in ("fl", "fr", "hl", "hr") for part in ("upper", "lower", "foot", "toe"))


def text(name):
    return io.open(os.path.join(HERE, name), encoding="utf-8").read().replace("\r\n", "\n")


def rig_text():
    whole = text("make_pets.py")
    block = whole[whole.index("# RIG-BEGIN"):whole.index("# RIG-END")]
    return block[block.index('"""') + 3:block.rindex('"""')]


def poses():
    """Standing, sitting, lying, half way between, the head down, glad, and a stroll, a trot and a run at eight places of the stride."""
    yield {}
    for share in (0.25, 0.5, 1.0):
        yield {"sit": share}
        yield {"lie": share}
    yield {"sit": 1.0, "glad": 1.0}
    for share in (0.4, 1.0):
        yield {"down": share}
    yield {"glad": 1.0}
    for pace in (0.5, 1.4, 3.4):            # metres a second: a stroll, a trot and a run
        for i in range(8):
            yield {"phase": i / 8.0 + 0.03, "going": 1.0, "speed": pace}
    yield {"phase": 0.3, "going": 0.5, "speed": 0.6, "glad": 0.5}


def main():
    rigs = json.loads(rig_text())
    rows = []
    for name, rig in rigs.items():
        if "joints" in rig:
            continue
        for how in poses():
            y, z, pitch, turns = pets_pose.solve(rig, **how)
            rows.append({"rig": name, "how": [how.get(k, 0.0) for k in ("sit", "lie", "phase", "going", "speed", "down", "glad")],
                         "y": round(y, 6), "z": round(z, 6), "turns": [round(pitch if n == "body" else turns[n], 5) for n in NAMES]})
    mark = hashlib.sha256((rig_text() + text("pets_pose.py")).encode("utf-8")).hexdigest()
    path = os.path.join(HERE, "pets_table.json")
    with io.open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write('{"mark": "%s",\n "rows": [\n' % mark + ",\n".join("  " + json.dumps(r) for r in rows) + "\n]}\n")
    assert all(math.isfinite(t) for r in rows for t in r["turns"])
    print("poses", len(rows), os.path.getsize(path), "bytes")


if __name__ == "__main__":
    main()
