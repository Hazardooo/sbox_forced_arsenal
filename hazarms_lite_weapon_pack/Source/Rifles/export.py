"""Blender -b -P export.py [-- output_directory]. Export numbered rifle meshes."""
import sys
from pathlib import Path
import bpy

source = Path(__file__).resolve().parent
sys.path.insert(0, str(source.parent))
from export_common import collect_numbered_groups, export_group_fbx, metre_to_engine_matrix, strip_image_nodes

assets = source.parents[1] / "Assets"
vmdl_dir = assets / "models/hazarms/rifles"
out = Path(sys.argv[sys.argv.index("--") + 1]).resolve() if "--" in sys.argv else vmdl_dir
out.mkdir(exist_ok=True, parents=True)

RIFLE_PIVOTS = [(-6, 0, 0), (0, 0, 0), (1, 0, 1), (4, 0, 0), (5, 0, 0), (10, 0, 0), (-4, 0, -1), (-2, 0, -1), (1, 0, -1)]
WEAPONS = {name: {"pivots": RIFLE_PIVOTS} for name in ("ak47", "m16a4")}
WEAPONS["ump45"] = {"pivots": [*RIFLE_PIVOTS[:3], (0, 0, 0), *RIFLE_PIVOTS[4:]]}
WEAPONS["awp"] = {"pivots": [*RIFLE_PIVOTS[:2], (-3, 0, .66), (0, 0, 3.55), *RIFLE_PIVOTS[4:]]}
WEAPONS["uzi"] = {"pivots": [(0, 0, 0)] * 2 + [(1, 0, 1)] + [(0, 0, 0)] * 5 + [(-4.44, 0, -2.99)]}

selected = list(WEAPONS.keys())
if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 2:
    name = sys.argv[sys.argv.index("--") + 2]
    if name not in WEAPONS:
        raise ValueError(f"Unknown rifle '{name}'. Expected one of: {list(WEAPONS)}")
    selected = [name]

for weapon in selected:
    cfg = WEAPONS[weapon]
    bpy.ops.wm.open_mainfile(filepath=str(source / f"{weapon}.blend"))
    groups = collect_numbered_groups(len(cfg["pivots"]))
    strip_image_nodes()
    for group, pivot in zip(groups, cfg["pivots"]):
        key = f"{weapon}_{group.name.split()[-1].lower()}"
        transform = metre_to_engine_matrix(pivot_inches=pivot, root_scale=cfg.get("root_scale", 1.0))
        export_group_fbx(group, key, transform, vmdl_dir, out)
