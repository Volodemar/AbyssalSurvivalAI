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


def arc(name, y, rx, rz, r, mat, half=False, z=0):
    vertices=[]
    faces=[]
    steps=40 if half else 80
    for i in range(steps+1 if half else steps):
        a = (math.pi if half else math.tau)*i/steps
        for j in range(10):
            b=math.tau*j/10
            vertices.append(((rx+r*math.cos(b))*math.cos(a),y+r*math.sin(b),z+(rz+r*math.cos(b))*math.sin(a)))
    for i in range(steps):
        k=(i+1) if half else (i+1)%steps
        for j in range(10):
            n=(j+1)%10
            faces.append((10*i+j,10*i+n,10*k+n,10*k+j))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    assign(obj,mat)
    for polygon in mesh.polygons:
        polygon.use_smooth=True


def ring(name,y,radius_x,radius_z,radius,mat):
    arc(name,y,radius_x,radius_z,radius,mat)


cabin_rx, cabin_rz = 2.185, 1.605


def cabin_skin():
    vertices = []
    faces = []
    for y in (-2.6, -.64, 2.10):
        for i in range(64):
            a = math.tau*i/64
            vertices.append((cabin_rx*math.cos(a), y, cabin_rz*math.sin(a)))
    for base in (0, 64):
        for i in range(64):
            if base and 8 <= i < 24:
                continue
            j = (i + 1) % 64
            faces.append((base+i, base+j, base+j+64, base+i+64))
    mesh = bpy.data.meshes.new("InnerCabin")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new("InnerCabin", mesh)
    bpy.context.collection.objects.link(obj)
    assign(obj, inside_mat)
    for face in mesh.polygons:
        face.use_smooth = True

    sections = []
    for y in (2.024, 2.102):
        section = [(cabin_rx*math.cos(a), y, cabin_rz*math.sin(a)) for a in
                   (math.pi+i*math.pi/32 for i in range(33))]
        sections.extend(section)
    faces = [tuple(range(33)), tuple(range(65,32,-1))]
    for i in range(33):
        j = (i+1)%33
        faces.append((i, i+33, j+33, j))
    mesh = bpy.data.meshes.new("LowerBulkhead")
    mesh.from_pydata(sections, [], faces)
    mesh.update()
    obj = bpy.data.objects.new("LowerBulkhead", mesh)
    bpy.context.collection.objects.link(obj)
    assign(obj, console_mat)


def front_window_frame():
    arc("FrontWindowFrame",2.10,2.117,1.546,.089,black_mat,True)
    points = []
    for i in range(41):
        a = math.pi*i/40
        points.append((2.117*math.cos(a), 2.01, 1.546*math.sin(a)))
    for a,b in zip(points,points[1:]):
        cylinder("RimInlay",a,b,.036,metal_mat,10)
        cylinder("RimBolt",(a[0],1.988,a[2]),(a[0],1.954,a[2]),.032,black_mat,6)
        cylinder("RimBolt",(a[0],1.96,a[2]),(a[0],1.947,a[2]),.021,metal_mat,6)
    for side in (-1,1):
        x,z=side*1.516,1.111
        cube("CanopySeal",(x,.723,z),(.14,2.75,.143),console_mat,.011)
        cube("CanopyTrim",(x-side*.069,.72,z),(.014,2.63,.036),metal_mat,.003)
        for k in range(5):
            cube("CanopyClip",(x,-.55+.628*k,z),(.167,.052,.167),black_mat,.005)
        cube("Wing",(side*1.503,1.51,-.092),(1.205,.427,.45),console_mat,.012)
        cube("PanelPost",(side*1.18,1.93,.36),(.19,.178,.783),console_mat,.018)
        cube("InstrumentPost",(side*1.73,1.645,.34),(.168,.309,.704),console_mat,.014)
        cube("Duct",(side*1.52,1.894,.346),(.112,.234,.633),console_mat,.013)
        cube("Casing",(side*1.451,1.864,.692),(.896,.207,.097),console_mat,.012)
        cube("Sill",(side*1.677,1.71,-.322),(.81,.83,.236),console_mat,.018)
        cube("Footwell",(side*1.57,1.50,-.583),(.558,1.09,.53),inside_mat,.038)
        for y in (-.127,.534):
            for z in (-.35,.35):
                outer=cabin_rx*math.sqrt(1-(z/cabin_rz)**2)
                cylinder("SideStud",(side*1.92,y,z),(side*outer,y,z),.065,metal_mat)
                cylinder("SideBracket",(side*1.971,y,z),(side*2.087,y,z),.095,console_mat,8)
        for z in (-.504,.504):
            cube("SideChannel",(side*2.006,.198,z),(.093,1.923,.077),console_mat,.009)
        for z in (-.69,-.775):
            x=side*1.813
            cylinder("Pipe",(x,-.76,z),(x,1.335,z),.038,metal_mat)
            for y in (-.46,.17,.80,1.164):
                cylinder("Ferrule",(x,y,z),(x,y+.067,z),.051,brass,12)
        for y in (-.748,.85):
            cube("PipeMount",(side*1.82,y,-.728),(.179,.14,.217),console_mat,.023)
            for z in (-.69,-.775):
                cylinder("PipeGland",(side*1.813,y+.073,z),(side*1.813,y+.136,z),.053,metal_mat,8)
        for y in (-.493,.89):
            cube("PanelEnd",(side*1.98,y,0),(.14,.062,1.067),console_mat,.008)


safety = material("EnamelOrange", (.97,.207,.022),.23,.33)
brass = material("BrushedBronze", (.72,.35,.095),.61,.28)
glow = material("TealLight", (.11,.92,.79),.08,.24)
lamp = material("Headlight", (1.0,.76,.38),.1,.22)
glass = material("OceanGlass", (.026,.19,.26),.65,.14)
hull("OuterHull", [(-4.84,.58,.54),(-4.65,.81,.76),(-3.83,1.76,1.36),(-2.51,2.25,1.69),(-1.22,2.32,1.77),(1.63,2.32,1.77),(2.47,2.19,1.72),(2.71,2.04,1.62)], safety, caps=True)
hull("OutsideGlass", [(2.6,2.078,1.627),(3.36,1.98,1.549),(3.97,1.702,1.351),(4.44,1.28,1.012),(4.77,.76,.61),(4.91,.176,.141)], glass, caps=True)
for idx,(y,rx,rz,r,mat) in enumerate([(-3.61,1.88,1.454,.088,metal_mat),(-2.5,2.27,1.72,.126,console_mat),(-2.32,2.3,1.75,.045,metal_mat),(-1.44,2.33,1.78,.053,hull_mat),(1.56,2.34,1.79,.1,hull_mat),(1.73,2.33,1.78,.042,metal_mat),(2.59,2.137,1.694,.16,console_mat),(2.77,2.075,1.637,.078,safety),(4.46,1.287,1.02,.054,safety)]):
    ring(f"OutsideRib{idx}",y,rx,rz,r,mat)
for side in (-1,1):
    for j in range(3):
        y=-1.96+j*1.72
        cylinder("OutsideStrut",(side*1.18,y,-1.34),(side*1.71,y,-2.015),.084,console_mat)
        cylinder("OutsideCollar",(side*1.62,y,-1.895),(side*1.71,y,-2.015),.136,safety)
    cylinder("OutsideSkid",(side*1.71,-2.92,-2.015),(side*1.71,2.82,-2.015),.115,hull_mat)
    cylinder("OutsideSkid",(side*1.71,2.82,-2.015),(side*1.71,3.34,-1.72),.116,metal_mat)
    cylinder("OutsideRail",(side*2.08,2.83,-.684),(side*2.08,-2.59,-.684),.215,console_mat)
    for y in (-2.47,-1.62,.75,1.76,2.41):
        cylinder("OutsideClamp",(side*2.08,y,-.684),(side*2.08,y+.073,-.684),.243,metal_mat)
    for j in range(3):
        x=side*1.349
        cylinder("OutsideLight",(x,2.44+j*.263,-1.16),(x,2.72+j*.263,-1.16),.32-j*.038,[console_mat,safety,metal_mat][j],24)
    sphere("OutsideLens",(x,3.248,-1.16),(.236,.114,.236),lamp)
    for y in (-.72,.81):
        for j,mat in enumerate((console_mat,brass,glass)):
            cylinder("OutsidePort",(side*(2.08+j*.061),y,.628),(side*(2.165+j*.061),y,.628),.389-j*.058,mat,28)
    for j in range(6):
        cube("OutsideGrille",(side*(2.136-j*.071),-2.67-j*.125,.17),(.255,.071,.472),hull_mat,.021)
    for j in range(8):
        y=-1.24+j*.345
        cylinder("OutsideRivet",(side*2.279,y,-.328),(side*2.349,y,-.328),.045,metal_mat,8)
    for z in (-.082,.082):
        cylinder("OutsideBulb",(side*2.293,.954,z),(side*2.382,.954,z),.065,glow)
    for i in range(12):
        a=i*math.pi/12
        cylinder("OutsideBolt",(side*2.133*math.cos(a),2.69,1.699*math.sin(a)),(side*2.133*math.cos(a),2.776,1.699*math.sin(a)),.044,metal_mat,6)
    for s in (-1,1):
        ps=[(side*rx*.819,y,s*rz*.588) for y,rx,rz in [(2.67,2.104,1.66),(3.36,1.996,1.578),(3.97,1.732,1.387),(4.44,1.313,1.037)]]
        for a,b in zip(ps,ps[1:]):
            cylinder("OutsideGlassRail",a,b,.052,safety)
cube("OutsideMount",(0,-1.86,1.662),(1.48,.77,.32),console_mat,.066)
cylinder("OutsideHatch",(0,-1.86,1.74),(0,-1.86,1.926),.53,metal_mat,32)
cylinder("OutsideHatch",(0,-1.86,1.926),(0,-1.86,1.997),.467,safety,32)

cabin_skin()
cube("CabinFloor", (0.0, -.243, -1.280), (2.747, 4.65, 0.12), inside_mat)
for index, y in enumerate((-2.25, -.676)):
    ring(f"CabinRib_{index}", y, 2.128, 1.556, .056, metal_mat)
front_window_frame()

cube("Console", (0.0, 1.25, -0.68), (3.1, 0.85, 0.5), console_mat, 0.009)
cube("ConsoleTop", (0.0, 1.22, -0.39), (3.0, 0.75, 0.1), console_mat, 0.006)
cube("ControlRail",(0,1.61,-.3),(2.3,.12,.17),console_mat,.026)
for x in (-.64,-.32,.32,.64):
    for k in range(4):
        cube("Notch",(x+.039*k,1.48,-.325),(.018,.064,.02),metal_mat,.004)
for x in (-.32,.32):
    cylinder("LeverMount",(x,1.1,-.35),(x,1.1,-.26),.146,black_mat,24)
    cylinder("LeverBand",(x,1.1,-.283),(x,1.1,-.255),.122,brass,24)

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
        cylinder(f"Lever{side}Stem", (x, 1.1, -0.28), (x, 1.1, 0.35), 0.039, metal_mat),
        cylinder(f"Lever{side}Grip", (x, 1.1, 0.35), (x + direction * 0.38, 1.1, 0.35), 0.075, black_mat),
        sphere(f"Lever{side}Base", (x, 1.1, -0.28), (0.13, 0.13, 0.08), console_mat),
    ]
    for j in range(12):
        x1=x+direction*(.029+.028*j)
        parts.append(cylinder("GripRing",(x1,1.1,.35),(x1+direction*.009,1.1,.35),.079,mat if j in (0,1,10,11) else console_mat,20))
    parts.append(cylinder("GripEnd",(x+direction*.37,1.1,.35),(x+direction*.411,1.1,.35),.077,metal_mat,20))
    for j in range(6):
        parts.append(cylinder("StemBand",(x,1.1,-.22+.031*j),(x,1.1,-.2+.031*j),.11-.009*j,black_mat))
    parts.append(cylinder("Mark",(x,1.1,.22),(x,1.1,.285),.05,mat))
    parts.append(cube("Joint",(x,1.1,.35),(.126,.143,.156),console_mat,.011))
    parts.append(cylinder("JointScrew",(x,1.02,.35),(x,1.004,.35),.037,metal_mat,6))
    bpy.context.view_layer.update()
    for part in parts:
        world_matrix = part.matrix_world.copy()
        part.parent = parent
        part.matrix_world = world_matrix


make_lever("Left", -0.32, left_mat)
make_lever("Right", 0.32, right_mat)
cylinder("StopBase", (0.65, 1.15, -0.18), (0.65, 1.15, -0.05), 0.17, black_mat,32)
cylinder("StopButton", (0.65, 1.15, -0.05), (0.65, 1.15, 0.08), 0.128, stop_mat,32)
cylinder("StopCollar",(.65,1.15,-.06),(.65,1.15,-.039),.164,brass,32)
cylinder("StopCap",(.65,1.15,.046),(.65,1.15,.078),.138,stop_mat,32)

sphere("PlayerHips", (0.0, -0.83, -0.37), (0.42, 0.28, 0.25), suit_mat)
sphere("PlayerTorso", (0.0, -0.83, 0.03), (0.44, 0.28, 0.58), suit_mat)
cylinder("PlayerNeck", (0.0, -0.83, 0.5), (0.0, -0.83, 0.66), 0.1, skin_mat)
sphere("PlayerHead", (0.0, -0.83, 0.84), (0.25, 0.23, 0.29), skin_mat)
sphere("PlayerVisor", (0.0, -0.61, 0.86), (0.22, 0.055, 0.13), black_mat)

for side, sign in (("Left", -1.0), ("Right", 1.0)):
    shoulder = (sign * 0.38, -0.8, 0.3)
    elbow = (sign * 0.55, -0.21, -0.25)
    hand = (sign * 0.32, 0.51, -0.49)
    cylinder(f"Player{side}UpperArm", shoulder, elbow, 0.11, suit_mat)
    sphere(f"Player{side}Elbow", elbow, (0.12, 0.12, 0.12), suit_mat)
    cylinder(f"Player{side}Forearm", elbow, hand, 0.09, suit_mat)
    sphere(f"Player{side}Hand", hand, (0.1, 0.14, 0.08), black_mat)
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


for obj in list(bpy.context.scene.objects):
    if obj.type=="MESH" and obj.modifiers:
        bpy.context.view_layer.objects.active=obj
        for modifier in list(obj.modifiers):
            bpy.ops.object.modifier_apply(modifier=modifier.name)
join_parts("OuterHull",[bpy.data.objects["OuterHull"]]+[obj for obj in bpy.context.scene.objects if obj.name.startswith("Outside")])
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
scene.render.engine = "CYCLES"
scene.cycles.samples = 5
scene.cycles.use_denoising = True
scene.cycles.device = "CPU"
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = os.path.join(root, "CockpitPreview.png")
bpy.data.objects["OuterHull"].hide_render=True
bpy.ops.render.render(write_still=True)
print(export_path)
