"""Run in Blender background mode. The studio collection stays in the source files."""
import sys
from pathlib import Path
import bpy

source = Path(__file__).resolve().parent
sys.path.insert(0, str(source.parent))
from export_common import collect_numbered_groups, export_group_fbx, metre_to_engine_matrix, strip_image_nodes

assets = source.parents[1] / "Assets"
vmdl_dir = assets / "models/hazarms/sidearms"
out = Path(sys.argv[sys.argv.index("--") + 1]).resolve() if "--" in sys.argv else vmdl_dir
out.mkdir(parents=True, exist_ok=True)

WEAPONS = {
    "usp": {"root_scale": 0.77, "strip_textures": True},
    "magnum": {
        "root_scale": 0.75,
        "strip_textures": True,
        "pivot_slugs": {"cylinder", "cartridges"},
        "pivot_metres": (-2.36 * 0.0186, 0, -0.01 * 0.0184),
    },
    "glock17": {"root_scale": 0.75, "strip_textures": False},
}

selected = list(WEAPONS.keys())
if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 2:
    name = sys.argv[sys.argv.index("--") + 2]
    if name not in WEAPONS:
        raise ValueError(f"Unknown sidearm '{name}'. Expected one of: {list(WEAPONS)}")
    selected = [name]

for weapon in selected:
    cfg = WEAPONS[weapon]
    bpy.ops.wm.open_mainfile(filepath=str(source / f"{weapon}.blend"))
    if cfg.get("strip_textures"):
        strip_image_nodes()
    groups = collect_numbered_groups(9)
    pivot_slugs = cfg.get("pivot_slugs", set())
    for group in groups:
        slug = group.name.split()[-1].lower()
        pivot = cfg["pivot_metres"] if slug in pivot_slugs else (0, 0, 0)
        transform = metre_to_engine_matrix(pivot_metres=pivot, root_scale=cfg["root_scale"])
        export_group_fbx(group, f"{weapon}_{slug}", transform, vmdl_dir, out)
