import bpy
import os
from mathutils import Vector

root = os.path.dirname(os.path.abspath(__file__))
repo = os.path.dirname(os.path.dirname(root))
output = os.path.join(repo, "Abyssal Survival AI", "Assets", "!AbyssalSurvivalAI", "Models", "World", "Chest.fbx")
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)


def material(name, color, metallic, roughness):
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    nodes = result.node_tree.nodes
    nodes.clear()
    output_node = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    result.node_tree.links.new(bsdf.outputs["BSDF"], output_node.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return result


def assign(obj, mat):
    obj.data.materials.append(mat)
    return obj


def cube(name, location, dimensions, mat, bevel=0.025):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    if bevel > 0:
        modifier = obj.modifiers.new("EdgeBevel", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
    return obj


def cylinder(name, location, radius, depth, mat):
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=radius, depth=depth, location=location)
    obj = bpy.context.object
    obj.name = name
    assign(obj, mat)
    bevel = obj.modifiers.new("EdgeBevel", "BEVEL")
    bevel.width = 0.01
    bevel.segments = 2
    return obj


def parent_keep(obj, parent):
    bpy.context.view_layer.update()
    matrix = obj.matrix_world.copy()
    obj.parent = parent
    obj.matrix_world = matrix


def join(name, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    result = bpy.context.object
    result.name = name
    return result


wood = material("ChestDarkWood", (0.12, 0.075, 0.035), 0.05, 0.72)
metal = material("ChestMetal", (0.08, 0.28, 0.32), 0.72, 0.32)
gold = material("ChestGold", (0.95, 0.62, 0.08), 0.8, 0.24)
root_object = bpy.data.objects.new("ChestRoot", None)
bpy.context.collection.objects.link(root_object)
parts = [cube("ChestBase", (0.0, 0.0, 0.35), (1.35, 0.95, 0.7), wood, 0.06)]
for x in (-0.55, 0.55):
    parts.append(cube("ChestBand", (x, 0.0, 0.36), (0.09, 1.0, 0.72), metal, 0.015))
parts.append(cube("ChestLock", (0.0, -0.51, 0.52), (0.2, 0.08, 0.25), gold, 0.025))
base = join("Base", parts)
parent_keep(base, root_object)
lid_pivot = bpy.data.objects.new("Lid", None)
bpy.context.collection.objects.link(lid_pivot)
lid_pivot.location = (0.0, 0.45, 0.7)
parent_keep(lid_pivot, root_object)
lid = cube("LidMesh", (0.0, 0.0, 0.82), (1.38, 0.98, 0.26), metal, 0.07)
parent_keep(lid, lid_pivot)
gold_root = bpy.data.objects.new("Gold", None)
bpy.context.collection.objects.link(gold_root)
parent_keep(gold_root, root_object)
for index in range(12):
    x = (index % 4 - 1.5) * 0.22
    y = (index // 4 - 1) * 0.2
    coin = cylinder("GoldCoin", (x, y, 0.72 + (index % 3) * 0.025), 0.1, 0.035, gold)
    parent_keep(coin, gold_root)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=output, use_selection=True, global_scale=1.0, apply_unit_scale=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True)
print(output)
