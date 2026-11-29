import bpy
import math
import os

root = os.path.dirname(os.path.abspath(__file__))
repo = os.path.dirname(os.path.dirname(root))
output = os.path.join(repo, "Abyssal Survival AI", "Assets", "!AbyssalSurvivalAI", "Models", "Fish")
os.makedirs(output, exist_ok=True)


def material(name, color, roughness=0.5, metallic=0.0):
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
    for item in list(bpy.data.actions):
        bpy.data.actions.remove(item)


def assign(obj, mat):
    obj.data.materials.append(mat)
    return obj


def smooth(obj):
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def bone_group(obj, bone):
    group = obj.vertex_groups.new(name=bone)
    group.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    return obj


def sphere(name, location, scale, mat, bone="Root", segments=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    smooth(obj)
    bone_group(obj, bone)
    return obj


def cylinder(name, start, end, radius, mat, bone="Root", vertices=10):
    from mathutils import Vector
    start_vector = Vector(start)
    end_vector = Vector(end)
    direction = end_vector - start_vector
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=direction.length, location=(start_vector + end_vector) * 0.5)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    assign(obj, mat)
    smooth(obj)
    bone_group(obj, bone)
    return obj


def mesh_object(name, vertices, faces, mat, bone):
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    assign(obj, mat)
    bone_group(obj, bone)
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


def armature(name, length):
    data = bpy.data.armatures.new(name + "Rig")
    obj = bpy.data.objects.new(name + "Armature", data)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    root_bone = data.edit_bones.new("Root")
    root_bone.head = (0.0, -length * 0.5, 0.0)
    root_bone.tail = (0.0, length * 0.5, 0.0)
    tail = data.edit_bones.new("Tail")
    tail.head = (0.0, length * 0.45, 0.0)
    tail.tail = (0.0, length * 1.1, 0.0)
    tail.parent = root_bone
    left = data.edit_bones.new("FinL")
    left.head = (-0.25, 0.0, 0.0)
    left.tail = (-1.0, 0.2, 0.0)
    left.parent = root_bone
    right = data.edit_bones.new("FinR")
    right.head = (0.25, 0.0, 0.0)
    right.tail = (1.0, 0.2, 0.0)
    right.parent = root_bone
    bpy.ops.object.mode_set(mode="OBJECT")
    return obj


def tail_fin(name, joint_y, size, mat):
    vertices = [(0.0, joint_y, 0.0), (-size * 0.65, joint_y + size, size * 0.65), (0.0, joint_y + size * 0.75, 0.0), (-size * 0.65, joint_y + size, -size * 0.65), (size * 0.65, joint_y + size, size * 0.65), (size * 0.65, joint_y + size, -size * 0.65)]
    faces = [(0, 1, 2), (0, 2, 3), (0, 4, 5), (0, 5, 2), (0, 2, 4), (0, 3, 2)]
    return mesh_object(name, vertices, faces, mat, "Tail")


def side_fin(name, sign, sx, sy, sz, mat, bone):
    vertices = [(sign * sx * 0.7, 0.0, 0.0), (sign * sx * 1.8, sy * 0.15, -sz * 0.15), (sign * sx * 0.7, sy * 0.48, 0.0)]
    return mesh_object(name, vertices, [(0, 1, 2), (2, 1, 0)], mat, bone)


def animate(obj):
    if obj.animation_data is None:
        obj.animation_data_create()
    for action_name, amplitude, frames in (("Idle", 0.09, (1, 20, 40, 60)), ("Walk", 0.34, (1, 15, 30, 45, 60))):
        action = bpy.data.actions.new(action_name)
        action.use_fake_user = True
        obj.animation_data.action = action
        for index, frame in enumerate(frames):
            sign = 1.0 if index % 2 == 0 else -1.0
            tail = obj.pose.bones["Tail"]
            tail.rotation_mode = "XYZ"
            tail.rotation_euler.z = sign * amplitude
            tail.keyframe_insert("rotation_euler", frame=frame)
            for bone_name, direction in (("FinL", 1.0), ("FinR", -1.0)):
                fin = obj.pose.bones[bone_name]
                fin.rotation_mode = "XYZ"
                fin.rotation_euler.x = sign * amplitude * direction
                fin.keyframe_insert("rotation_euler", frame=frame)
    obj.animation_data.action = bpy.data.actions["Walk"]
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 60
    bpy.context.scene.frame_set(1)


def export(name, obj, mesh, length):
    animate(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    mesh.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(output, name + ".fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, global_scale=1.0, apply_unit_scale=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_use_all_bones=True, bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0.0)


def reef(name, body_color, fin_color, shape, striped=False, spines=False):
    clear()
    body_mat = material(name + "Body", body_color, 0.38)
    fin_mat = material(name + "Fin", fin_color, 0.45)
    white_mat = material(name + "White", (0.86, 0.94, 0.94), 0.45)
    black_mat = material(name + "Eye", (0.005, 0.01, 0.02), 0.25)
    sx, sy, sz = shape
    parts = [sphere("Body", (0.0, 0.0, 0.0), shape, body_mat), sphere("Belly", (0.0, -0.08, -sz * 0.38), (sx * 0.82, sy * 0.78, sz * 0.45), white_mat, segments=16, rings=10)]
    for sign in (-1.0, 1.0):
        parts.append(sphere("EyeWhite", (sign * sx * 0.65, -sy * 0.65, sz * 0.22), (sx * 0.2, sy * 0.15, sx * 0.2), white_mat, segments=12, rings=8))
        parts.append(sphere("EyeBlack", (sign * sx * 0.77, -sy * 0.72, sz * 0.23), (sx * 0.1, sy * 0.09, sx * 0.1), black_mat, segments=12, rings=8))
        parts.append(side_fin("SideFin", sign, sx, sy, sz, fin_mat, "FinL" if sign < 0 else "FinR"))
    dorsal = [(-sx * 0.1, -sy * 0.35, sz * 0.75), (0.0, sy * 0.2, sz * 1.55), (sx * 0.1, sy * 0.55, sz * 0.7)]
    parts.append(mesh_object("DorsalFin", dorsal, [(0, 1, 2), (2, 1, 0)], fin_mat, "Root"))
    if striped:
        for y in (-sy * 0.35, sy * 0.15):
            parts.append(sphere("Stripe", (0.0, y, 0.0), (sx * 1.015, sy * 0.12, sz * 1.015), fin_mat, segments=16, rings=10))
    if spines:
        for index in range(7):
            y = -sy * 0.45 + index * sy * 0.15
            parts.append(cylinder("Spine", (0.0, y, sz * 0.7), (0.0, y + sy * 0.08, sz * 1.75), 0.025, fin_mat))
    parts.append(tail_fin("TailFin", sy * 0.72, sy * 0.8, fin_mat))
    mesh = join(name + "Mesh", parts)
    rig = armature(name, sy * 2.0)
    mesh.parent = rig
    modifier = mesh.modifiers.new("Armature", "ARMATURE")
    modifier.object = rig
    export(name, rig, mesh, sy * 2.0)


def shark():
    clear()
    grey = material("SharkGrey", (0.18, 0.34, 0.42), 0.42)
    white = material("SharkBelly", (0.62, 0.76, 0.78), 0.55)
    black = material("SharkEye", (0.005, 0.008, 0.01), 0.25)
    parts = [sphere("Body", (0.0, 0.0, 0.0), (0.62, 1.8, 0.48), grey, segments=28, rings=16), sphere("Snout", (0.0, -1.42, -0.04), (0.48, 0.65, 0.35), grey), sphere("Belly", (0.0, -0.15, -0.28), (0.52, 1.5, 0.27), white)]
    for sign in (-1.0, 1.0):
        parts.append(sphere("Eye", (sign * 0.38, -1.4, 0.14), (0.055, 0.08, 0.055), black, segments=12, rings=8))
        vertices = [(sign * 0.42, -0.2, -0.08), (sign * 1.55, 0.65, -0.32), (sign * 0.42, 0.7, -0.05)]
        parts.append(mesh_object("Pectoral", vertices, [(0, 1, 2), (2, 1, 0)], grey, "FinL" if sign < 0 else "FinR"))
    vertices = [(0.0, -0.35, 0.38), (0.0, 0.25, 1.25), (0.0, 0.85, 0.35)]
    parts.append(mesh_object("Dorsal", vertices, [(0, 1, 2), (2, 1, 0)], grey, "Root"))
    parts.append(tail_fin("TailFin", 1.45, 1.05, grey))
    mesh = join("SharkMesh", parts)
    rig = armature("Shark", 3.6)
    mesh.parent = rig
    modifier = mesh.modifiers.new("Armature", "ARMATURE")
    modifier.object = rig
    export("Shark", rig, mesh, 3.6)


def ray():
    clear()
    blue = material("RayBlue", (0.12, 0.32, 0.42), 0.48)
    edge = material("RayEdge", (0.25, 0.58, 0.63), 0.45)
    white = material("RayBelly", (0.62, 0.78, 0.78), 0.6)
    black = material("RayEye", (0.005, 0.01, 0.015), 0.3)
    parts = [sphere("Body", (0.0, -0.1, 0.0), (0.58, 0.9, 0.17), blue, segments=24, rings=12)]
    for sign, bone in ((-1.0, "FinL"), (1.0, "FinR")):
        vertices = [(0.0, -1.05, 0.0), (sign * 1.75, 0.0, -0.02), (sign * 0.85, 0.72, 0.0), (0.0, 0.55, 0.08), (0.0, -0.1, 0.18), (0.0, -0.1, -0.12)]
        faces = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5)]
        parts.append(smooth(mesh_object("Wing", vertices, faces, edge, bone)))
    for sign in (-1.0, 1.0):
        parts.append(sphere("Eye", (sign * 0.28, -0.73, 0.13), (0.055, 0.07, 0.045), black, segments=12, rings=8))
    parts.append(sphere("Belly", (0.0, -0.1, -0.1), (0.48, 0.75, 0.08), white, segments=16, rings=10))
    parts.append(cylinder("Tail", (0.0, 0.55, 0.0), (0.0, 2.25, -0.05), 0.025, blue, "Tail", 8))
    mesh = join("RayMesh", parts)
    rig = armature("Ray", 2.0)
    mesh.parent = rig
    modifier = mesh.modifiers.new("Armature", "ARMATURE")
    modifier.object = rig
    export("Ray", rig, mesh, 2.0)


reef("ReefFishBlue", (0.03, 0.35, 0.72), (0.1, 0.85, 0.9), (0.34, 0.62, 0.25))
reef("ReefFishGold", (0.95, 0.48, 0.04), (0.95, 0.82, 0.12), (0.4, 0.58, 0.32), True)
reef("ReefFishAngel", (0.22, 0.12, 0.62), (0.65, 0.35, 0.9), (0.38, 0.5, 0.55), True)
reef("Clownfish", (0.95, 0.28, 0.03), (0.92, 0.92, 0.88), (0.32, 0.55, 0.24), True)
reef("BlueTang", (0.04, 0.2, 0.72), (0.95, 0.75, 0.05), (0.36, 0.62, 0.22))
reef("Butterflyfish", (0.9, 0.72, 0.08), (0.04, 0.08, 0.12), (0.42, 0.48, 0.58), True)
reef("Lionfish", (0.52, 0.12, 0.08), (0.85, 0.65, 0.35), (0.38, 0.65, 0.32), True, True)
reef("Grouper", (0.22, 0.38, 0.2), (0.5, 0.62, 0.28), (0.55, 0.95, 0.42), True)
shark()
ray()
print(output)
