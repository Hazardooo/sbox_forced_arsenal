"""Shared Blender FBX export helper for Forced Arsenal weapons."""
from math import pi
from pathlib import Path
import bpy
from mathutils import Matrix


def strip_image_nodes():
    """Remove TEX_IMAGE nodes before FBX export so workstation paths never leak into FBX."""
    for material in bpy.data.materials:
        if material.node_tree:
            for node in list(material.node_tree.nodes):
                if node.type == "TEX_IMAGE":
                    material.node_tree.nodes.remove(node)


def collect_numbered_groups(expected_count=9):
    groups = sorted(
        (g for g in bpy.context.scene.collection.children if g.name[:2].isdigit()),
        key=lambda g: g.name,
    )
    if expected_count is not None and len(groups) != expected_count:
        raise ValueError(f"Expected {expected_count} numbered collections, found {len(groups)}")
    unpacked = [im.name for im in bpy.data.images if im.source == "FILE" and not im.packed_file]
    if unpacked:
        raise ValueError(f"Unpacked images in blend file: {unpacked}")
    return groups


def export_group_fbx(group, key, transform, vmdl_dir, out_dir):
    remaps = (Path(vmdl_dir) / f"{key}.vmdl").read_text(encoding="utf-8")
    depsgraph = bpy.context.evaluated_depsgraph_get()
    copies = []
    bpy.ops.object.select_all(action="DESELECT")

    for obj in group.all_objects:
        if obj.type != "MESH":
            continue
        evaluated = obj.evaluated_get(depsgraph)
        mesh = bpy.data.meshes.new_from_object(evaluated, depsgraph=depsgraph)
        mesh.transform(transform @ evaluated.matrix_world)
        for material in mesh.materials:
            if f'from = "{material.name}.vmat"' not in remaps:
                raise ValueError(f"{key} needs a VMDL remap for {material.name}")
        copy = bpy.data.objects.new(f"export_{obj.name}", mesh)
        bpy.context.scene.collection.objects.link(copy)
        copies.append(copy)
        copy.select_set(True)

    if not copies:
        raise ValueError(f"Collection '{group.name}' has no MESH objects to export")

    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.export_scene.fbx(
        filepath=str(Path(out_dir) / f"{key}.fbx"),
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=False,
        global_scale=0.01,
        axis_forward="-Y",
        axis_up="Z",
        use_triangles=True,
        use_tspace=True,
        add_leaf_bones=False,
        bake_anim=False,
    )
    for copy in copies:
        bpy.data.objects.remove(copy, do_unlink=True)


def metre_to_engine_matrix(pivot_inches=(0, 0, 0), pivot_metres=None, root_scale=1.0):
    """Build standard Blender-metre -> Source2-inch transform."""
    if pivot_metres is not None:
        m = Matrix.Rotation(-pi / 2, 4, "Z") @ Matrix.Translation(pivot_metres).inverted()
        return Matrix.Scale(1.0 / (0.0254 * root_scale), 4) @ m
    return (
        Matrix.Rotation(-pi / 2, 4, "Z")
        @ Matrix.Translation(pivot_inches).inverted()
        @ Matrix.Scale(1.0 / (0.0254 * root_scale), 4)
    )
