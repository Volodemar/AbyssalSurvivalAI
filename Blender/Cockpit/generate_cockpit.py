import bpy
import math
import os
from mathutils import Vector

root = os.path.dirname(os.path.abspath(__file__))
repo = os.path.dirname(os.path.dirname(root))
export_path = os.path.join(repo, "Abyssal Survival AI", "Assets", "!AbyssalSurvivalAI", "Models", "BathyscapheCockpit.fbx")
os.makedirs(os.path.dirname(export_path), exist_ok=True)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)


def material(name, color, metallic=0.0, roughness=0.55):
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    nodes = result.node_tree.nodes
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    result.node_tree.links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return result


hull_mat = material("HullDarkMetal", (0.055, 0.12, 0.16), 0.7, 0.32)
inside_mat = material("CabinBlueGrey", (0.16, 0.24, 0.28), 0.45, 0.5)
console_mat = material("ConsoleDark", (0.035, 0.055, 0.07), 0.55, 0.38)
metal_mat = material("InstrumentMetal", (0.36, 0.48, 0.52), 0.75, 0.25)
left_mat = material("LeverLeftCyan", (0.08, 0.65, 0.8), 0.35, 0.28)
right_mat = material("LeverRightOrange", (0.9, 0.38, 0.08), 0.35, 0.28)
stop_mat = material("StopRed", (0.7, 0.025, 0.025), 0.2, 0.32)
seat_mat = material("SeatFabric", (0.025, 0.04, 0.05), 0.0, 0.8)
suit_mat = material("Suit", (0.07, 0.16, 0.2), 0.1, 0.65)
skin_mat = material("Skin", (0.55, 0.32, 0.2), 0.0, 0.65)
black_mat = material("VisorBlack", (0.005, 0.012, 0.018), 0.6, 0.2)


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


def sphere(name, location, scale, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def cylinder(name, start, end, radius, mat, vertices=16):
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


def hull(name, rings, mat, inward=False, caps=False, segments=48):
    vertices = []
    faces = []
    for y, radius_x, radius_z in rings:
        for index in range(segments):
            angle = math.tau * index / segments
            vertices.append((radius_x * math.cos(angle), y, radius_z * math.sin(angle)))
    for ring_index in range(len(rings) - 1):
        for index in range(segments):
            next_index = (index + 1) % segments
            face = (
                ring_index * segments + index,
                ring_index * segments + next_index,
                (ring_index + 1) * segments + next_index,
                (ring_index + 1) * segments + index,
            )
            faces.append(face if inward else tuple(reversed(face)))
    if caps:
        for ring_index, reverse in ((0, True), (len(rings) - 1, False)):
            center = len(vertices)
            vertices.append((0.0, rings[ring_index][0], 0.0))
            for index in range(segments):
                a = ring_index * segments + index
                b = ring_index * segments + (index + 1) % segments
                face = (center, b, a)
                faces.append(tuple(reversed(face)) if reverse else face)
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    assign(obj, mat)
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    return obj


def ring(name, y, radius_x, radius_z, radius, mat):
    points = []
    for index in range(33):
        angle = math.tau * index / 32
        points.append((radius_x * math.cos(angle), y, radius_z * math.sin(angle)))
    for index in range(len(points) - 1):
        cylinder(f"{name}_{index:02d}", points[index], points[index + 1], radius, mat, 8)


def front_window_frame():
    points = []
    for index in range(33):
        angle = math.pi * index / 32
        points.append((1.92 * math.cos(angle), 2.48, -0.34 + 1.62 * math.sin(angle)))
    for index in range(len(points) - 1):
        cylinder(f"FrontWindowFrame_{index:02d}", points[index], points[index + 1], 0.11, metal_mat, 8)


outer_rings = [
    (-5.0, 0.25, 0.25),
    (-4.2, 1.55, 1.25),
    (-2.8, 2.35, 1.75),
    (2.8, 2.35, 1.75),
    (4.2, 1.55, 1.25),
    (5.0, 0.25, 0.25),
]
hull("OuterHull", outer_rings, hull_mat, inward=False, caps=True)
hull(
    "InnerCabin",
    [(-2.6, 2.1, 1.55), (0.5, 2.1, 1.55)],
    inside_mat,
    inward=True,
)
cube("CabinFloor", (0.0, 0.0, -1.3), (4.1, 5.2, 0.16), inside_mat)
for index, y in enumerate((-2.25, -0.75)):
    ring(f"CabinRib_{index}", y, 2.06, 1.51, 0.055, metal_mat)
front_window_frame()

cube("Console", (0.0, 1.25, -0.68), (3.1, 0.85, 0.5), console_mat, 0.08)
cube("ConsoleTop", (0.0, 1.22, -0.39), (3.0, 0.75, 0.1), metal_mat, 0.035)
cube("ChairSeat", (0.0, -0.85, -0.65), (1.05, 1.0, 0.18), seat_mat, 0.08)
chair_back = cube("ChairBack", (0.0, -1.3, 0.0), (1.05, 0.18, 1.45), seat_mat, 0.08)
chair_back.rotation_euler.x = math.radians(-8.0)
cylinder("ChairSupport", (0.0, -0.85, -1.25), (0.0, -0.85, -0.67), 0.12, metal_mat)


def make_lever(side, x, mat):
    parent = bpy.data.objects.new(f"Lever{side}", None)
    bpy.context.collection.objects.link(parent)
    parent.empty_display_type = "PLAIN_AXES"
    parent.empty_display_size = 0.25
    parent.location = (x, 1.1, -0.28)
    bpy.context.view_layer.update()
    direction = -1.0 if side == "Left" else 1.0
    parts = [
        cylinder(f"Lever{side}Stem", (x, 1.1, -0.28), (x, 1.1, 0.35), 0.055, metal_mat),
        cylinder(f"Lever{side}Grip", (x, 1.1, 0.35), (x + direction * 0.38, 1.1, 0.35), 0.085, mat),
        sphere(f"Lever{side}Base", (x, 1.1, -0.28), (0.13, 0.13, 0.08), console_mat),
    ]
    bpy.context.view_layer.update()
    for part in parts:
        world_matrix = part.matrix_world.copy()
        part.parent = parent
        part.matrix_world = world_matrix


make_lever("Left", -0.32, left_mat)
make_lever("Right", 0.32, right_mat)
cylinder("StopBase", (0.65, 1.15, -0.18), (0.65, 1.15, -0.05), 0.19, console_mat)
cylinder("StopButton", (0.65, 1.15, -0.05), (0.65, 1.15, 0.08), 0.15, stop_mat)

sphere("PlayerHips", (0.0, -0.83, -0.37), (0.42, 0.28, 0.25), suit_mat)
sphere("PlayerTorso", (0.0, -0.83, 0.03), (0.44, 0.28, 0.58), suit_mat)
cylinder("PlayerNeck", (0.0, -0.83, 0.5), (0.0, -0.83, 0.66), 0.1, skin_mat)
sphere("PlayerHead", (0.0, -0.83, 0.84), (0.25, 0.23, 0.29), skin_mat)
sphere("PlayerVisor", (0.0, -0.61, 0.86), (0.22, 0.055, 0.13), black_mat)

for side, sign in (("Left", -1.0), ("Right", 1.0)):
    shoulder = (sign * 0.38, -0.8, 0.3)
    elbow = (sign * 0.48, -0.2, 0.02)
    hand = (sign * 0.32, 0.78, -0.05)
    cylinder(f"Player{side}UpperArm", shoulder, elbow, 0.11, suit_mat)
    sphere(f"Player{side}Elbow", elbow, (0.12, 0.12, 0.12), suit_mat)
    cylinder(f"Player{side}Forearm", elbow, hand, 0.09, suit_mat)
    sphere(f"Player{side}Hand", hand, (0.1, 0.14, 0.08), skin_mat)
    hip = (sign * 0.24, -0.72, -0.43)
    knee = (sign * 0.27, -0.05, -0.75)
    foot = (sign * 0.28, 0.32, -1.14)
    cylinder(f"Player{side}Thigh", hip, knee, 0.15, suit_mat)
    sphere(f"Player{side}Knee", knee, (0.15, 0.15, 0.15), suit_mat)
    cylinder(f"Player{side}Shin", knee, foot, 0.12, suit_mat)
    cube(f"Player{side}Foot", (foot[0], foot[1] + 0.1, foot[2] - 0.02), (0.24, 0.42, 0.16), console_mat, 0.04)

def join_parts(name, parts):
    meshes = [obj for obj in parts if obj.type == "MESH"]
    if len(meshes) < 2:
        return
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.join()
    bpy.context.object.name = name


join_parts("PlayerModel", [obj for obj in bpy.context.scene.objects if obj.name.startswith("Player")])
for side in ("Left", "Right"):
    parent = bpy.data.objects.get(f"Lever{side}")
    join_parts(f"Lever{side}Assembly", list(parent.children))
join_parts("StopButton", [obj for obj in bpy.context.scene.objects if obj.name.startswith("Stop")])
remaining_static = []
for obj in bpy.context.scene.objects:
    if obj.type != "MESH" or obj.name == "OuterHull":
        continue
    if obj.name.startswith(("Player", "Lever", "Stop")):
        continue
    remaining_static.append(obj)
join_parts("CabinStatic", remaining_static)

world = bpy.context.scene.world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.025, 0.07, 0.1, 1.0)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.35


def area_light(name, location, energy, color, size):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.color = color
    data.shape = "DISK"
    data.size = size
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (Vector((0.0, 0.5, -0.1)) - obj.location).to_track_quat("-Z", "Y").to_euler()
    return obj


area_light("PreviewKey", (0.0, 0.0, 1.3), 450.0, (0.65, 0.85, 1.0), 3.0)
area_light("PreviewFill", (-1.5, -1.0, 0.4), 220.0, (0.35, 0.75, 1.0), 2.0)
camera_data = bpy.data.cameras.new("PreviewCamera")
camera = bpy.data.objects.new("PreviewCamera", camera_data)
bpy.context.collection.objects.link(camera)
camera.location = (0.0, -0.45, 0.82)
camera.rotation_euler = (Vector((0.0, 1.25, 0.0)) - camera.location).to_track_quat("-Z", "Y").to_euler()
camera_data.lens = 17.0
bpy.context.scene.camera = camera

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root, "BathyscapheCockpit.blend"))

bpy.ops.object.select_all(action="DESELECT")
for obj in bpy.context.scene.objects:
    if obj.type in {"MESH", "EMPTY"}:
        obj.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=export_path,
    use_selection=True,
    global_scale=1.0,
    apply_unit_scale=True,
    axis_forward="-Z",
    axis_up="Y",
    use_mesh_modifiers=True,
)

scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = os.path.join(root, "CockpitPreview.png")
bpy.ops.render.render(write_still=True)
print(export_path)
