"""Run in Blender background mode. The studio collection stays in the source files."""
import sys
from pathlib import Path
from math import pi

import bpy
from mathutils import Matrix

source = Path(__file__).resolve().parent
assets = source.parents[1] / "Assets"
out = assets / "models/forced/sidearms"
if "--" in sys.argv:
    out = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
out.mkdir(parents=True, exist_ok=True)


def export_group(weapon, group):
    slug = group.name.split()[-1].lower()
    key = f"{weapon}_{slug}"
    pivot = (-2.36 * 0.0186, 0, -0.01 * 0.0184) if slug in {"cylinder", "cartridges"} else (0, 0, 0)
    to_engine = Matrix.Rotation(-pi / 2, 4, "Z") @ Matrix.Translation(pivot).inverted()
    # Convert metre-based sources to inches and compensate for the prefab root.
    root_scale = {"glock17": 0.75, "usp": 0.77, "magnum": 0.75}.get(weapon)
    if root_scale:
        to_engine = Matrix.Scale(1 / (0.0254 * root_scale), 4) @ to_engine
    ctx = bpy.context
    depsgraph = ctx.evaluated_depsgraph_get()
    remaps = (assets / "models/forced/sidearms" / (key + ".vmdl")).read_text()
    copies = []
    bpy.ops.object.select_all(action="DESELECT")
    for obj in group.all_objects:
        if obj.type != "MESH":
            continue
        evaluated = obj.evaluated_get(depsgraph)
        mesh = bpy.data.meshes.new_from_object(evaluated, depsgraph=depsgraph)
        mesh.transform(to_engine @ evaluated.matrix_world)
        for material in mesh.materials:
            if f'from = "{material.name}.vmat"' not in remaps:
                raise ValueError(f"{key} needs a VMDL remap for {material.name}")
        copy = bpy.data.objects.new("export_" + obj.name, mesh)
        ctx.scene.collection.objects.link(copy)
        copies.append(copy)
        copy.select_set(True)
    ctx.view_layer.objects.active = copies[0]
    bpy.ops.export_scene.fbx(
        filepath=str(out / (key + ".fbx")), use_selection=True,
        object_types={"MESH"}, apply_unit_scale=False, global_scale=0.01,
        axis_forward="-Y", axis_up="Z", use_triangles=True, use_tspace=True,
        add_leaf_bones=False, bake_anim=False,
    )
    for copy in copies:
        bpy.data.objects.remove(copy, do_unlink=True)


weapons = ("usp", "magnum", "glock17")
if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 2:
    selected = sys.argv[sys.argv.index("--") + 2]
    if selected not in weapons:
        raise ValueError(selected)
    weapons = (selected,)

for weapon in weapons:
    bpy.ops.wm.open_mainfile(filepath=str(source / (weapon + ".blend")))
    # VMDL supplies the materials. Keep workstation texture paths out of USP and Magnum FBX.
    if weapon in {"usp", "magnum"}:
        for material in bpy.data.materials:
            if material.node_tree:
                for node in list(material.node_tree.nodes):
                    if node.type == "TEX_IMAGE":
                        material.node_tree.nodes.remove(node)
    groups = [g for g in bpy.context.scene.collection.children if g.name[:2].isdigit()]
    assert len(groups) == 9
    assert all(im.packed_file for im in bpy.data.images if im.source == "FILE")
    for group in groups:
        export_group(weapon, group)
