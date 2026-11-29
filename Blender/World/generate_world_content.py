import bpy
import math
import os
import random
from mathutils import Vector

root = os.path.dirname(os.path.abspath(__file__))
repo = os.path.dirname(os.path.dirname(root))
output = os.path.join(repo, "Abyssal Survival AI", "Assets", "!AbyssalSurvivalAI", "Models", "World")
os.makedirs(output, exist_ok=True)


def material(name, color, roughness=0.55, metallic=0.0):
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    nodes = result.node_tree.nodes
    nodes.clear()
    output_node = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    result.node_tree.links.new(bsdf.outputs["BSDF"], output_node.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    return result


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for item in list(bpy.data.materials):
        bpy.data.materials.remove(item)


def assign(obj, mat):
    obj.data.materials.append(mat)
    return obj


def smooth(obj):
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def sphere(name, location, scale, mat, segments=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    smooth(obj)
    return obj


def cylinder(name, start, end, radius, mat, vertices=12):
    start_vector = Vector(start)
    end_vector = Vector(end)
    direction = end_vector - start_vector
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=direction.length, location=(start_vector + end_vector) * 0.5)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    assign(obj, mat)
    smooth(obj)
    return obj


def mesh_object(name, vertices, faces, mats, indices=None):
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for mat in mats:
        mesh.materials.append(mat)
    if indices is not None:
        for polygon, index in zip(mesh.polygons, indices):
            polygon.material_index = index
    return obj


def join(name, objects):
    meshes = [obj for obj in objects if obj.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    return obj


def export(name):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=os.path.join(output, name + ".fbx"), use_selection=True, global_scale=1.0, apply_unit_scale=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True)


def make_plant(name, colors, height, fronds, seed):
    clear()
    rng = random.Random(seed)
    mats = [material(name + "Leaf", colors[0], 0.72), material(name + "Tip", colors[1], 0.65)]
    vertices = []
    faces = []
    indices = []
    for frond in range(fronds):
        angle = math.tau * frond / fronds + rng.uniform(-0.35, 0.35)
        radial = rng.uniform(0.1, 0.48)
        base_x = math.cos(angle) * radial
        base_y = math.sin(angle) * radial
        frond_height = height * rng.uniform(0.65, 1.15)
        bend = rng.uniform(0.25, 0.75)
        width = rng.uniform(0.09, 0.2)
        start = len(vertices)
        segments = 9
        for segment in range(segments + 1):
            t = segment / segments
            center_x = base_x + math.cos(angle) * bend * t * t + math.sin(t * 5.0 + frond) * 0.08 * t
            center_y = base_y + math.sin(angle) * bend * t * t + math.cos(t * 4.0 + frond) * 0.08 * t
            center_z = frond_height * t
            side_x = -math.sin(angle)
            side_y = math.cos(angle)
            taper = math.sin(math.pi * (t * 0.92 + 0.04)) * width
            vertices.append((center_x + side_x * taper, center_y + side_y * taper, center_z))
            vertices.append((center_x - side_x * taper, center_y - side_y * taper, center_z))
        for segment in range(segments):
            a = start + segment * 2
            face = (a, a + 1, a + 3, a + 2)
            faces.extend((face, tuple(reversed(face))))
            material_index = 1 if segment > 5 else 0
            indices.extend((material_index, material_index))
    unity_vertices = [(x, z, -y) for x, y, z in vertices]
    obj = mesh_object(name, unity_vertices, faces, mats, indices)
    smooth(obj)
    export(name)


def tail_object(name, joint_y, size, mat):
    parent = bpy.data.objects.new("Tail", None)
    bpy.context.collection.objects.link(parent)
    parent.location = (0.0, joint_y, 0.0)
    vertices = [(0.0, joint_y, 0.0), (-size * 0.65, joint_y + size, size * 0.65), (0.0, joint_y + size * 0.75, 0.0), (-size * 0.65, joint_y + size, -size * 0.65), (size * 0.65, joint_y + size, size * 0.65), (size * 0.65, joint_y + size, -size * 0.65)]
    faces = [(0, 1, 2), (0, 2, 3), (0, 4, 5), (0, 5, 2), (0, 2, 4), (0, 3, 2)]
    obj = mesh_object("TailFin", vertices, faces, [mat])
    bpy.context.view_layer.update()
    matrix = obj.matrix_world.copy()
    obj.parent = parent
    obj.matrix_world = matrix
    return parent


def reef_fish(name, body_color, fin_color, shape, striped=False):
    clear()
    body_mat = material(name + "Body", body_color, 0.38)
    fin_mat = material(name + "Fin", fin_color, 0.45)
    white_mat = material(name + "White", (0.85, 0.95, 0.95), 0.4)
    black_mat = material(name + "Eye", (0.005, 0.01, 0.02), 0.25)
    sx, sy, sz = shape
    parts = [sphere("Body", (0.0, 0.0, 0.0), shape, body_mat)]
    parts.append(sphere("Belly", (0.0, -0.08, -sz * 0.38), (sx * 0.82, sy * 0.78, sz * 0.45), white_mat, 16, 10))
    for sign in (-1.0, 1.0):
        parts.append(sphere("EyeWhite", (sign * sx * 0.65, -sy * 0.65, sz * 0.22), (sx * 0.2, sy * 0.15, sx * 0.2), white_mat, 12, 8))
        parts.append(sphere("EyeBlack", (sign * sx * 0.77, -sy * 0.72, sz * 0.23), (sx * 0.1, sy * 0.09, sx * 0.1), black_mat, 12, 8))
        vertices = [(sign * sx * 0.7, 0.0, 0.0), (sign * sx * 1.8, sy * 0.15, -sz * 0.15), (sign * sx * 0.7, sy * 0.48, 0.0)]
        parts.append(mesh_object("SideFin", vertices, [(0, 1, 2), (2, 1, 0)], [fin_mat]))
    dorsal = [(-sx * 0.1, -sy * 0.35, sz * 0.75), (0.0, sy * 0.2, sz * 1.55), (sx * 0.1, sy * 0.55, sz * 0.7)]
    parts.append(mesh_object("DorsalFin", dorsal, [(0, 1, 2), (2, 1, 0)], [fin_mat]))
    if striped:
        for y in (-sy * 0.35, sy * 0.15):
            stripe = sphere("Stripe", (0.0, y, 0.0), (sx * 1.015, sy * 0.12, sz * 1.015), fin_mat, 16, 10)
            parts.append(stripe)
    join("Body", parts)
    tail_object("Tail", sy * 0.72, sy * 0.8, fin_mat)
    export(name)


def shark():
    clear()
    grey = material("SharkGrey", (0.18, 0.34, 0.42), 0.42)
    white = material("SharkBelly", (0.62, 0.76, 0.78), 0.55)
    black = material("SharkEye", (0.005, 0.008, 0.01), 0.25)
    parts = [sphere("Body", (0.0, 0.0, 0.0), (0.62, 1.8, 0.48), grey, 28, 16)]
    parts.append(sphere("Snout", (0.0, -1.42, -0.04), (0.48, 0.65, 0.35), grey, 20, 12))
    parts.append(sphere("Belly", (0.0, -0.15, -0.28), (0.52, 1.5, 0.27), white, 20, 12))
    for sign in (-1.0, 1.0):
        parts.append(sphere("Eye", (sign * 0.38, -1.4, 0.14), (0.055, 0.08, 0.055), black, 12, 8))
        vertices = [(sign * 0.42, -0.2, -0.08), (sign * 1.55, 0.65, -0.32), (sign * 0.42, 0.7, -0.05)]
        parts.append(mesh_object("Pectoral", vertices, [(0, 1, 2), (2, 1, 0)], [grey]))
    vertices = [(0.0, -0.35, 0.38), (0.0, 0.25, 1.25), (0.0, 0.85, 0.35)]
    parts.append(mesh_object("Dorsal", vertices, [(0, 1, 2), (2, 1, 0)], [grey]))
    join("Body", parts)
    tail_object("Tail", 1.45, 1.05, grey)
    export("Shark")


def ray():
    clear()
    blue = material("RayBlue", (0.12, 0.32, 0.42), 0.48)
    edge = material("RayEdge", (0.25, 0.58, 0.63), 0.45)
    white = material("RayBelly", (0.62, 0.78, 0.78), 0.6)
    black = material("RayEye", (0.005, 0.01, 0.015), 0.3)
    parts = [sphere("Body", (0.0, -0.1, 0.0), (0.58, 0.9, 0.17), blue, 24, 12)]
    vertices = [(0.0, -1.05, 0.0), (-1.75, 0.0, -0.02), (-0.85, 0.72, 0.0), (0.0, 0.55, 0.08), (0.85, 0.72, 0.0), (1.75, 0.0, -0.02), (0.0, -0.1, 0.18), (0.0, -0.1, -0.12)]
    faces = [(0, 1, 6), (1, 2, 6), (2, 3, 6), (3, 4, 6), (4, 5, 6), (5, 0, 6), (1, 0, 7), (2, 1, 7), (3, 2, 7), (4, 3, 7), (5, 4, 7), (0, 5, 7)]
    parts.append(smooth(mesh_object("Wings", vertices, faces, [blue, edge], [0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0])))
    for sign in (-1.0, 1.0):
        parts.append(sphere("Eye", (sign * 0.28, -0.73, 0.13), (0.055, 0.07, 0.045), black, 12, 8))
    parts.append(sphere("Belly", (0.0, -0.1, -0.1), (0.48, 0.75, 0.08), white, 16, 10))
    join("Body", parts)
    parent = bpy.data.objects.new("Tail", None)
    bpy.context.collection.objects.link(parent)
    parent.location = (0.0, 0.55, 0.0)
    tail = cylinder("TailFin", (0.0, 0.55, 0.0), (0.0, 2.25, -0.05), 0.025, blue, 8)
    bpy.context.view_layer.update()
    matrix = tail.matrix_world.copy()
    tail.parent = parent
    tail.matrix_world = matrix
    export("Ray")


make_plant("KelpEmerald", ((0.03, 0.34, 0.16), (0.18, 0.68, 0.3)), 2.6, 9, 10)
make_plant("KelpTeal", ((0.02, 0.3, 0.32), (0.12, 0.72, 0.64)), 2.1, 11, 20)
make_plant("CoralViolet", ((0.28, 0.08, 0.36), (0.72, 0.25, 0.62)), 1.45, 12, 30)
make_plant("SeaGrassGold", ((0.32, 0.34, 0.06), (0.72, 0.65, 0.18)), 1.7, 13, 40)
reef_fish("ReefFishBlue", (0.03, 0.35, 0.72), (0.1, 0.85, 0.9), (0.34, 0.62, 0.25))
reef_fish("ReefFishGold", (0.95, 0.48, 0.04), (0.95, 0.82, 0.12), (0.4, 0.58, 0.32), True)
reef_fish("ReefFishAngel", (0.22, 0.12, 0.62), (0.65, 0.35, 0.9), (0.38, 0.5, 0.55), True)
shark()
ray()
print(output)
