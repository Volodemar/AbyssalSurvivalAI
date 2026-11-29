import bpy
import os
from mathutils import Vector

root = os.path.dirname(os.path.abspath(__file__))
repo = os.path.dirname(os.path.dirname(root))
output = os.path.join(repo, "Abyssal Survival AI", "Assets", "!AbyssalSurvivalAI", "Models", "Modules")
os.makedirs(output, exist_ok=True)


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


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


def assign(obj, mat):
    obj.data.materials.append(mat)
    return obj


def cylinder(name, start, end, radius, mat, vertices=20):
    start_vector = Vector(start)
    end_vector = Vector(end)
    direction = end_vector - start_vector
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=direction.length, location=(start_vector + end_vector) * 0.5)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    assign(obj, mat)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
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


def join(name, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    result = bpy.context.object
    result.name = name
    return result


def export(name):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=os.path.join(output, name + ".fbx"), use_selection=True, global_scale=1.0, apply_unit_scale=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True)


clear()
metal = material("ModuleMetal", (0.12, 0.3, 0.36), 0.75, 0.28)
cyan = material("SpeedCyan", (0.05, 0.72, 0.88), 0.45, 0.25)
parts = [cylinder("Nozzle", (0.0, 0.0, 0.0), (0.0, 1.25, 0.0), 0.55, metal), cylinder("Ring", (0.0, 1.0, 0.0), (0.0, 1.3, 0.0), 0.68, cyan)]
for index in range(4):
    blade = cube("Blade", (0.0, 1.15, 0.0), (1.05, 0.08, 0.16), metal)
    blade.rotation_euler.y = index * 1.5707963
    parts.append(blade)
join("SpeedModule", parts)
export("SpeedModule")
clear()
metal = material("TurnMetal", (0.16, 0.28, 0.34), 0.75, 0.3)
orange = material("TurnOrange", (0.9, 0.38, 0.06), 0.45, 0.28)
for sign in (-1.0, 1.0):
    parts = [cylinder("SidePod", (sign * 1.8, 0.0, 0.0), (sign * 2.5, 0.0, 0.0), 0.38, metal), cylinder("SideRing", (sign * 2.3, 0.0, 0.0), (sign * 2.55, 0.0, 0.0), 0.48, orange), cube("Fin", (sign * 2.0, 0.0, 0.45), (0.8, 0.5, 0.08), metal)]
    join("TurnPod" + str(sign), parts)
export("TurnModule")
print(output)

clear()
metal = material("VerticalMetal", (0.14, 0.3, 0.38), 0.75, 0.28)
cyan = material("VerticalCyan", (0.08, 0.65, 0.86), 0.45, 0.25)
parts = []
for x in (-0.75, 0.75):
    parts.append(cylinder("BallastTank", (x, 0.0, -0.55), (x, 0.0, 0.75), 0.38, metal))
    parts.append(cylinder("BallastBand", (x, 0.0, 0.35), (x, 0.0, 0.5), 0.43, cyan))
parts.append(cube("BallastBridge", (0.0, 0.0, 0.0), (1.8, 0.45, 0.2), metal))
join("VerticalModule", parts)
export("VerticalModule")
clear()
metal = material("NutritionMetal", (0.12, 0.28, 0.24), 0.65, 0.32)
green = material("NutritionGreen", (0.2, 0.72, 0.3), 0.35, 0.3)
parts = [cube("FoodProcessor", (0.0, 0.0, 0.0), (1.1, 0.8, 0.9), metal), cylinder("FoodTank", (0.0, 0.0, 0.3), (0.0, 0.0, 0.95), 0.3, green), cylinder("FoodPipe", (-0.55, 0.0, 0.1), (-0.9, 0.0, 0.1), 0.12, green)]
join("NutritionModule", parts)
export("NutritionModule")

clear()
metal = material("ScannerMetal", (0.1, 0.3, 0.34), 0.7, 0.28)
cyan = material("ScannerCyan", (0.05, 0.8, 0.9), 0.35, 0.25)
parts = [cylinder("ScannerMast", (0.0, 0.0, 0.0), (0.0, 0.0, 1.1), 0.1, metal)]
dish = cube("ScannerDish", (0.0, 0.0, 1.1), (1.1, 0.25, 0.65), cyan, 0.08)
dish.rotation_euler.x = 0.35
parts.append(dish)
join("ScannerModule", parts)
export("ScannerModule")
clear()
metal = material("SonarMetal", (0.16, 0.28, 0.34), 0.75, 0.28)
orange = material("SonarOrange", (0.95, 0.42, 0.06), 0.4, 0.25)
parts = [cylinder("SonarBody", (0.0, 0.0, 0.0), (0.0, -0.9, 0.0), 0.42, metal), cylinder("SonarRing", (0.0, -0.65, 0.0), (0.0, -1.0, 0.0), 0.58, orange), cylinder("SonarCore", (0.0, -0.95, 0.0), (0.0, -1.05, 0.0), 0.3, metal)]
join("SonarModule", parts)
export("SonarModule")
