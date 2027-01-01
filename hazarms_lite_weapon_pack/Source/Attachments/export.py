"""Blender -b -P export.py [-- output_directory [reflex|suppressor]]."""
import sys
from pathlib import Path

import bpy

source = Path(__file__).resolve().parent
sys.path.insert(0, str(source.parent))
from export_common import collect_numbered_groups, export_group_fbx, metre_to_engine_matrix, strip_image_nodes

models = source.parents[1] / "Assets/models/hazarms/attachments"
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = Path(args[0]).resolve() if args else models
out.mkdir(parents=True, exist_ok=True)
keys = ("reflex", "suppressor")
if args[1:] and args[1] not in keys:
    raise ValueError(f"Unknown attachment: {args[1]}")

for key in args[1:2] or keys:
    bpy.ops.wm.open_mainfile(filepath=str(source / f"{key}.blend"))
    group, = collect_numbered_groups(1)
    strip_image_nodes()
    export_group_fbx(group, key, metre_to_engine_matrix(), models, out)
