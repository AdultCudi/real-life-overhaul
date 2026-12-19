# Writes recipes-<build>.json beside this file: what EconomyCheck's cold store checks (LogisticsChecks.Cold.cs, ColdWeights) need of
# the game's own data. Every factory recipe of the game: the pieces of each ingredient a batch takes and the pieces of the product it
# makes, read from the game's Addressables bundle of recipes.
# Reads the game's files only; writes only this one file.
# Usage, after a game update: python -I recipes.py <build> ["<Big Ambitions_Data folder>"]  (needs UnityPy)
import json
import os
import sys

import UnityPy

BUILD = sys.argv[1] if len(sys.argv) > 1 else "3682"
GAME = sys.argv[2] if len(sys.argv) > 2 else r"G:\Steam\steamapps\common\Big Ambitions\Big Ambitions_Data"
AA = os.path.join(GAME, "StreamingAssets", "aa", "StandaloneWindows64", "defaultlocalgroup_assets_factories")
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "recipes-" + BUILD + ".json")

bundles = [n for n in os.listdir(AA) if n.startswith("recipes_") and n.endswith(".bundle")]
if len(bundles) != 1:
    raise SystemExit("no single recipes bundle in " + AA)
recipes = {}
for o in UnityPy.load(os.path.join(AA, bundles[0])).objects:
    if o.type.name != "MonoBehaviour" or o.read(check_read=False).m_Script.read().m_ClassName != "Recipe":
        continue
    t = o.read_typetree()
    takes = {}
    for i in t["ingredients"]:
        takes[i["item"]] = takes.get(i["item"], 0) + i["amount"]
    recipes[t["m_Name"]] = {"takes": dict(sorted(takes.items())), "makes": t["output"]["item"], "amount": t["output"]["amount"]}

json.dump({"build": BUILD, "recipes": dict(sorted(recipes.items()))}, open(OUT, "w", encoding="utf-8", newline="\n"), indent=1)
print("wrote", OUT, len(recipes), "recipes")
