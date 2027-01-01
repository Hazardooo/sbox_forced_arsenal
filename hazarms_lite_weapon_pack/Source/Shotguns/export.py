"""Blender -b -P export.py [-- output_directory [coach|p12]]. Export numbered shotgun meshes."""
import sys
from pathlib import Path
import bpy

source = Path(__file__).resolve().parent
sys.path.insert(0, str(source.parent))
from export_common import collect_numbered_groups, export_group_fbx, metre_to_engine_matrix, strip_image_nodes

assets = source.parents[1] / "Assets"
vmdl_dir = assets / "models/hazarms/shotguns"
out = Path(sys.argv[sys.argv.index("--") + 1]).resolve() if "--" in sys.argv else vmdl_dir
out.mkdir(exist_ok=True, parents=True)

WEAPONS = {
    "p12": {"pivots": [(0.0, 0.0, 0.0)] * 9},
    "coach": {
        "pivots": [
            (0.0, 0.0, 0.0),         # 01 grip
            (0.0, 0.0, 0.0),         # 02 breech
            (-2.310, 0.0, 0.852),    # 03 lever
            (1.190, 0.0, -0.758),    # 04 barrels
            (1.190, 0.0, -0.758),    # 05 forearm
            (0.0, 0.0, 0.0),         # 06 triggers
            (0.0, 0.0, 0.0),         # 07 locks
            (-1.343, 0.0, 0.453),    # 08 left
            (-1.343, 0.0, 0.453),    # 09 right
        ],
    },
}

selected = list(WEAPONS.keys())
if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 2:
    name = sys.argv[sys.argv.index("--") + 2]
    if name not in WEAPONS:
        raise ValueError(f"Unknown shotgun '{name}'. Expected one of: {list(WEAPONS)}")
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
