# Writes goods-data-<build>.json beside this file: what EconomyCheck's GoodsChecks need of the game's own data that is not
# in its StreamingAssets folder as plain files and not in shop-goods-<build>.json. Read from the game's Addressables bundles:
# every kind of business that sells goods (what it sells and how strongly, how many of a main good a customer takes, where it
# buys, what it needs to open) and every importer's list of the goods it brings (Scripts/Goods).
# Reads the game's files only; writes only this one file.
# Usage, after a game update: python -I goods_data.py <build> ["<Big Ambitions_Data folder>"]  (needs UnityPy)
import json
import os
import sys

import UnityPy

BUILD = sys.argv[1] if len(sys.argv) > 1 else "3682"
GAME = sys.argv[2] if len(sys.argv) > 2 else r"G:\Steam\steamapps\common\Big Ambitions\Big Ambitions_Data"
AA = os.path.join(GAME, "StreamingAssets", "aa", "StandaloneWindows64")
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "goods-data-" + BUILD + ".json")


def bundle(prefix):
    for name in os.listdir(AA):
        if name.startswith(prefix) and name.endswith(".bundle"):
            return UnityPy.load(os.path.join(AA, name))
    raise SystemExit("no bundle " + prefix)


def behaviours(env):
    for o in env.objects:
        if o.type.name == "MonoBehaviour":
            tree = o.read_typetree()
            yield o.read(check_read=False).m_Script.read().m_ClassName, o.path_id, tree


reqs = {}
for cls, pid, t in behaviours(bundle("defaultlocalgroup_assets_businessrequirements_")):
    reqs[pid] = t["m_Name"]

types = {}
for cls, pid, t in behaviours(bundle("defaultlocalgroup_assets_businesstypes_")):
    if cls == "BusinessType" and t["businessProducts"]:
        types[t["businessTypeName"]] = {
            "max": round(t["maxAmountPerProduct"], 4), "sources": list(t["productSources"]),
            "requirements": [reqs.get(r["m_PathID"], "?") for r in t["businessRequirements"]],
            "player": "ba:businesstag_allowplayercreation" in t["tags"],
            "products": {p["itemName"]: round(p["impact"], 4) for p in t["businessProducts"]},
        }

importers = {}
for cls, pid, t in behaviours(bundle("defaultlocalgroup_assets_buildings_")):
    if cls == "ImportExportSettings":
        importers[t["m_Name"]] = list(t["itemsAvailable"])

json.dump({"build": BUILD, "types": dict(sorted(types.items())), "importers": dict(sorted(importers.items()))},
          open(OUT, "w", encoding="utf-8", newline="\n"), indent=1, sort_keys=False)
print("wrote", OUT, len(types), "types,", len(importers), "importers")
