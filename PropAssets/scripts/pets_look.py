"""A quick look at one animal while it is being sculpted: makes it and draws it, without the bundle's build.

    blender -b -P PropAssets/scripts/pets_look.py -- <out folder> <animal> [only view ...]     e.g. dog_retriever, cat_tabby, budgie
"""
import os
import sys
import time

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "_tools", "pylib"))

import make_pets  # noqa: E402
import pets_preview  # noqa: E402


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out, name, only = argv[0], argv[1], argv[2:]
    os.makedirs(out, exist_ok=True)
    t = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if "nomake" in only:
        only.remove("nomake")
    else:
        make_pets.make_animal(name)
        print("MADE in %.1f s" % (time.time() - t))
    t = time.time()
    print("SHEET", pets_preview.draw(name, out, shipped=False, only=only))
    print("DRAWN in %.1f s" % (time.time() - t))


main()
