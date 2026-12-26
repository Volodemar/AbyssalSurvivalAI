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


def hull(name, rings, mat, inward=False, caps=False, segments=48, open_front=False):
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
            if ring_index and open_front:
                continue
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
    hull("InnerCabin",[(-1.79,cabin_rx,cabin_rz),(-.661,cabin_rx,cabin_rz)], inside_mat, inward=True, segments=64)
    hull("AftWall",[(-1.85,2.218,1.685),(-1.745,2.219,1.686)],hull_mat,caps=True,segments=64)
    cube("AftDeck",(0,-1.185,-1.287),(2.81,1.139,.134),inside_mat,.009)
    for s in (-1,1):
        for i in range(3):
            x=s*(.332+i*.513)
            high=1.5*math.sqrt(1-(x/2.1)**2)
            cube("BulkheadTile",(x,-1.71,0),(.489,.082,high*1.83),inside_mat,.023)
        for z in (-.79,.811):
            cylinder("Hydraulic",(s*.23,-1.543,z),(s*1.646,-1.543,z),.046,metal_mat)
            cylinder("Hydraulic",(s*1.646,-1.543,z),(s*1.646,-.665,z),.046,metal_mat)
        for k in range(3):
            y=-1.52+k*.399
            cube("AftRib",(s*2.045,y,-.021),(.089,.091,.986),console_mat,.011)
        for y in (-.975,-1.399):
            cube("AftStrut",(s*1.81,y,.681),(.159,.096,.582),console_mat,.015)
    x=1.062
    for i,(w,h,y,mat) in enumerate([(1.076,1.789,-1.604,black_mat),(.993,1.717,-1.552,metal_mat),
                            (.941,1.656,-1.507,black_mat),(.891,1.598,-1.468,hull_mat)]):
        cube("CargoSeal",(x,y,-.176),(w,.132,h),mat,.059)
    for s in (-1,1):
        for i in range(6):
            z=-.81+i*.252
            cylinder("HatchBolt",(x+s*.467,-1.489,z),(x+s*.467,-1.465,z),.021,black_mat,8)
        cube("HatchBar",(x+s*.309,-1.382,-.165),(.054,.062,1.249),metal_mat,.01)
        for z in (-.579,.244):
            cube("HatchHinge",(x+s*.35,-1.358,z),(.187,.114,.117),safety,.015)
    cylinder("Lock",(x,-1.422,-.163),(x,-1.287,-.163),.105,metal_mat,24)
    cylinder("Lock",(x,-1.313,-.163),(x,-1.267,-.163),.062,black_mat,6)
    for j in range(24):
        a,b=j*math.tau/24,(j+1)*math.tau/24
        point=(x+.219*math.cos(a),-1.304,-.163+.219*math.sin(a))
        cylinder("DogWheel",point,(x+.219*math.cos(b),-1.304,-.163+.219*math.sin(b)),.024,safety)
        if j%6==0:
            cylinder("Spoke",point,(x,-1.304,-.163),.019,metal_mat)
    cube("DoorPlate",(x,-1.361,.428),(.596,.043,.194),black_mat,.011)
    cube("DoorLamp",(x,-1.357,.577),(.316,.048,.042),safety,.006)
    for i in range(3):
        x=-.65-i*.39
        cube("Locker",(x,-1.535,-.003),(.357,.28,1.38),console_mat,.014)
        for z in (-.323,.323):
            cube("LockerFace",(x,-1.379,z),(.308,.057,.602),inside_mat,.012)
            for k in range(4):
                cube("Vent",(x,-1.348,z+.149-.04*k),(.218,.017,.024),black_mat,.002)
            cube("Catch",(x,-1.336,z-.147),(.164,.061,.031),brass,.005)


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
        x,z=side*1.329,1.222
        cube("CanopySeal",(x,.723,z),(.092,2.75,.094),console_mat,.011)
        cube("CanopyTrim",(x-side*.044,.72,z),(.014,2.63,.036),metal_mat,.003)
        for k in range(5):
            cube("CanopyClip",(x,-.55+.628*k,z),(.114,.052,.116),black_mat,.005)
        for y in (-.625,2.084):
            cylinder("Pillar",(side*1.502,y,1.087),(side*1.77,y,.853),.062,console_mat)
        cylinder("BaseRail",(side*1.736,-.71,-.925),(side*1.736,2.112,-.925),.046,metal_mat)
        for j in range(4):
            y=-.62+.864*j
            cylinder("Clip",(side*1.736,y,-.925),(side*1.736,y+.086,-.925),.059,console_mat,10)
        cube("Wing",(side*1.503,1.51,-.092),(1.205,.427,.45),console_mat,.012)
        cube("PanelPost",(side*1.18,1.93,.36),(.088,.138,.783),console_mat,.018)
        cube("InstrumentPost",(side*1.73,1.645,.34),(.168,.309,.704),console_mat,.014)
        cube("Duct",(side*1.52,1.894,.346),(.082,.234,.633),console_mat,.013)
        if side < 0:
            for j in range(3):
                x=-1.24-j*.058
                cylinder("Line",(x,1.607,.13),(x,1.607,.709),.021,metal_mat if j==1 else hull_mat,12)
                for z in (.23,.372,.563):
                    cylinder("Ferrule",(x,1.607,z),(x,1.607,z+.023),.029,brass,12)
        cube("Casing",(side*1.451,1.864,.692),(.896,.207,.097),console_mat,.012)
        cube("Sill",(side*1.677,1.71,-.322),(.81,.83,.236),console_mat,.018)
        cylinder("ConsoleArm",(side*1.265,1.46,-.47),(side*1.736,1.54,-.933),.086,console_mat,12)
        cylinder("ConsoleBrace",(side*1.265,1.44,-.515),(side*1.265,1.71,-.531),.108,metal_mat,12)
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
hull("OuterHull", [(-4.84,.58,.54),(-4.65,.81,.76),(-3.83,1.76,1.36),(-2.51,2.25,1.69),(-1.22,2.32,1.77),(-.672,2.32,1.77)], safety, caps=True, open_front=True)
ring("OutsideSeal",-.684,2.334,1.787,.088,console_mat)
ring("OutsideFlange",-.569,2.329,1.785,.044,metal_mat)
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
    for j,mat in enumerate((console_mat,brass,hull_mat)):
        cylinder("OutsidePort",(side*(2.08+j*.061),-1.062,.628),(side*(2.165+j*.061),-1.062,.628),.363-j*.058,mat,28)
    cylinder("OutsideSpine",(side*1.394,-.64,1.416),(side*1.394,2.425,1.353),.067,safety,12)
    cylinder("OutsideSpine",(side*1.85,-.64,-1.04),(side*1.833,2.46,-.967),.063,metal_mat,12)
    for j in range(6):
        cube("OutsideGrille",(side*(2.136-j*.071),-2.67-j*.125,.17),(.255,.071,.472),hull_mat,.021)
    for j in range(8):
        y=-1.24+j*.345
        cylinder("OutsideRivet",(side*2.279,y,-.328),(side*2.349,y,-.328),.045,metal_mat,8)
    for j in range(3):
        cylinder("OutsideService",(side*2.282,-1.183+.101*j,.54),(side*2.282,-1.183+.101*j,.715),.023,metal_mat)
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
for side in (-1,1):
    x=side*.593
    cube("Footrest",(x,.442,-1.21),(.31,.463,.078),console_mat,.008)
    cube("FootrestMount",(x,.65,-1.262),(.139,.505,.06),metal_mat,.01)
    cylinder("PedalSupport",(x,.755,-1.246),(side*.938,1.43,-.484),.05,console_mat)
    cylinder("PedalLink",(x,.685,-1.24),(x,.763,-1.261),.075,brass,12)
    for k in range(7):
        cube("FootrestRidge",(x,.257+k*.056,-1.168),(.287,.024,.021),black_mat,.004)
    cylinder("KeelRail",(side*1.196,-.716,-1.254),(side*1.196,2.161,-1.254),.046,hull_mat)
    for j in range(6):
        cylinder("KeelBrace",(side*1.196,.51*j-.65,-1.254),(side*1.196,.51*j-.59,-1.254),.061,metal_mat,8)
    cylinder("KeelTie",(side*1.196,-.593,-1.254),(side*1.736,-.667,-.925),.063,black_mat)
    cylinder("KeelTie",(side*1.196,2.126,-1.254),(side*1.736,2.11,-.925),.063,black_mat)
for index, y in enumerate((-1.695, -.676)):
    ring(f"CabinRib_{index}", y, 2.128, 1.556, .056, metal_mat)
front_window_frame()

cube("Console", (0.0, 1.25, -0.48), (3.1, 0.76, 0.16), console_mat, 0.009)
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

def tailored(name, sections, mat, resolution=24):
    vertices=[]
    faces=[]
    for j,(center,u,v) in enumerate(sections):
        for i in range(resolution):
            a=math.tau*i/resolution
            vertices.append(Vector(center)+math.cos(a)*Vector(u)+math.sin(a)*Vector(v))
            if j:
                start=(j-1)*resolution
                first=start+i
                second=start+(i+1)%resolution
                faces.append((first,second,second+resolution,first+resolution))
    faces.append(tuple(reversed(range(resolution))))
    faces.append(tuple(range(len(vertices)-resolution,len(vertices))))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    assign(obj,mat)
    for f in mesh.polygons:
        f.use_smooth=True
    return obj


def sleeve(name,a,b,profiles,mat,steps=24):
    along=(b-a).normalized()
    u=Vector((1,0,0))
    if abs(u.dot(along))>.94:
        u=Vector((0,1,0))
    v=along.cross(u).normalized()
    u=v.cross(along)
    return tailored(name,[(a.lerp(b,t),u*w,v*h) for t,w,h in profiles],mat,steps)


def strap(name,a,b,start,width,size,mat):
    sleeve(name,a,b,[(start,size*.94,size*.94),(start+.009,size,size),
                     (start+width-.009,size,size),(start+width,size*.94,size*.94)],mat)


tailored("PlayerSuit",[((0,y,z),(rx,0,0),(0,ry,0)) for z,y,rx,ry in
        [(-.56,-.814,.238,.186),(-.49,-.796,.34,.211),(-.374,-.81,.351,.23),
         (-.271,-.826,.304,.205),(-.132,-.836,.292,.195),(-.09,-.828,.309,.205),
         (-.054,-.823,.302,.198),(.121,-.831,.339,.223),(.246,-.837,.38,.229),
         (.329,-.845,.39,.189),(.399,-.841,.29,.167),(.468,-.827,.165,.129)]],suit_mat)
for z in (-.269,-.241,-.213):
    cube("PlayerBelt",(0,-.624,z),(.569,.048,.033),black_mat,.011)
cube("PlayerBuckle",(0,-.59,-.241),(.145,.044,.111),metal_mat,.018)
cube("PlayerBuckleLatch",(0,-.562,-.241),(.108,.017,.066),brass,.009)
cylinder("PlayerNeck",(0,-.827,.399),(0,-.813,.647),.134,black_mat,24)
for z in (.451,.482,.515):
    cylinder("PlayerCollar",(0,-.821,z),(0,-.821,z+.022),.188,console_mat,24)
sphere("PlayerHead",(0,-.755,.791),(.23,.257,.311),safety)
sphere("PlayerVisorRim",(0,-.558,.84),(.23,.15,.197),metal_mat)
sphere("PlayerVisor",(0,-.537,.84),(.213,.153,.175),black_mat)
for sign in (-1,1):
    cylinder("PlayerEar",(sign*.201,-.752,.825),(sign*.251,-.752,.825),.115,console_mat,24)
    cylinder("PlayerEar",(sign*.242,-.752,.825),(sign*.261,-.752,.825),.071,metal_mat,24)
    shoulder=Vector((sign*.349,-.808,.296))
    elbow=Vector((sign*.622,-.562,-.19))
    palm=Vector((sign*.711,.074,-.298))
    wrist=elbow.lerp(palm,.801)
    sleeve("PlayerUpper",shoulder,elbow,[(-.13,.052,.059),(-.077,.104,.1),(.029,.133,.122),
          (.158,.135,.137),(.284,.119,.122),(.44,.108,.122),(.656,.115,.124),(.77,.097,.107),
          (.793,.111,.114),(.852,.09,.094),(1,.084,.085)],suit_mat)
    strap("PlayerPatch",shoulder,elbow,.24,.079,.135,safety)
    sleeve("PlayerArm",elbow,wrist,[(-.126,.04,.048),(-.097,.081,.087),(-.04,.098,.104),
          (.06,.1,.104),(.128,.096,.099),(.21,.105,.112),(.308,.11,.115),(.48,.098,.104),
          (.67,.084,.091),(.7,.089,.092),(.762,.081,.086),(.932,.073,.068),(1,.063,.071)],suit_mat)
    strap("PlayerStripe",elbow,wrist,.586,.045,.099,hull_mat)
    strap("PlayerStripe",elbow,wrist,.678,.041,.096,metal_mat)
    strap("PlayerWrist",elbow,wrist,.777,.219,.095,black_mat)
    strap("PlayerWristTrim",elbow,wrist,.802,.036,.098,safety)
    strap("PlayerWristRing",elbow,wrist,.94,.037,.098,metal_mat)
    sleeve("PlayerPalm",wrist,palm,[(0,.062,.047),(.24,.065,.044),(.626,.079,.049),
          (1,.081,.045),(1.36,.077,.034),(1.55,.052,.028)],black_mat)
    cube("PlayerGlovePlate",(palm.x,palm.y-.009,palm.z+.043),(.113,.091,.022),console_mat,.011)
    for i in range(4):
        x=sign*(i-1.5)*.037
        a=palm+Vector((x,.047,0))
        length=(.117,.128,.116,.094)[i]
        b=a+Vector((x*.136,length*.453,-.009))
        c=b+Vector((x*.107,length*.38,-.025))
        d=c+Vector((0,length*.147,-.041))
        sleeve("PlayerKnuckle",a,b,[(-.16,.019,.017),(.11,.021,.022),(.79,.019,.02),(1,.018,.019)],console_mat,12)
        sleeve("PlayerFinger",b,c,[(-.21,.018,.02),(.15,.018,.018),(1.23,.016,.018)],black_mat,12)
        sleeve("PlayerFinger",c,d,[(-.19,.017,.018),(.6,.015,.017),(.94,.014,.01),(1.11,.005,.006)],black_mat,12)
    thumb=palm+Vector((-sign*.051,-.047,-.019))
    knuckle=thumb+Vector((-sign*.057,.062,.006))
    tip=knuckle+Vector((-sign*.004,.061,-.044))
    sleeve("PlayerThumb",thumb,knuckle,[(-.32,.031,.028),(.3,.034,.029),(1.21,.024,.021)],black_mat,14)
    sleeve("PlayerThumb",knuckle,tip,[(-.12,.025,.02),(.77,.023,.019),(1,.009,.012)],black_mat,14)
    cube("Armrest",(sign*.688,-.177,-.371),(.246,.837,.089),seat_mat,.03)
    cylinder("SeatBrace",(sign*.688,-.493,-.419),(sign*.424,-.844,-.663),.052,metal_mat)
    hip=Vector((sign*.198,-.749,-.429))
    knee=Vector((sign*.484,-.026,-.528))
    ankle=Vector((sign*.591,.309,-1.052))
    sleeve("PlayerThigh",hip,knee,[(-.09,.124,.119),(.04,.164,.158),(.189,.165,.172),(.301,.159,.178),
          (.407,.152,.173),(.51,.147,.162),(.604,.142,.147),(.73,.132,.132),
          (.76,.136,.137),(.79,.124,.124),(.854,.119,.127),(.99,.112,.115),(1.102,.089,.078)],suit_mat)
    strap("PlayerHarness",hip,knee,.399,.121,.176,black_mat)
    strap("PlayerSafety",hip,knee,.422,.073,.178,safety)
    strap("PlayerHarness",hip,knee,.71,.055,.139,console_mat)
    sleeve("PlayerShin",knee,ankle,[(-.092,.078,.073),(-.039,.109,.115),(.04,.121,.129),
          (.173,.118,.123),(.232,.111,.116),(.369,.12,.136),(.49,.117,.127),(.568,.101,.118),
          (.75,.08,.096),(.91,.077,.081),(1.036,.068,.071)],suit_mat)
    sleeve("PlayerKneepad",knee+Vector((0,-.117,.055)),knee+Vector((0,.121,-.047)),
          [(0,.074,.073),(.151,.113,.087),(.521,.123,.093),(.9,.114,.063),(1,.077,.057)],console_mat)
    for j in range(4):
        rib=cube("PlayerPadRib",(knee.x,-.094+.044*j,-.426-.018*j),(.132,.027,.037),black_mat,.009)
        rib.rotation_euler.x=-.324
    strap("PlayerBootSeal",knee,ankle,.572,.08,.129,metal_mat)
    sleeve("PlayerBoot",knee,ankle,[(.637,.126,.125),(.771,.106,.114),(.89,.095,.105),(1.083,.11,.089)],black_mat)
    sleeve("PlayerShoe",ankle+Vector((0,-.108,-.011)),ankle+Vector((0,.312,-.015)),
           [(0,.066,.059),(.07,.101,.091),(.251,.112,.099),(.52,.111,.087),(.676,.115,.078),
            (.874,.122,.069),(1,.082,.051)],console_mat)
    cube("PlayerSole",(ankle.x,ankle.y+.093,-1.149),(.232,.434,.054),black_mat,.022)
    for j in range(3):
        cube("PlayerLace",(ankle.x,ankle.y+.058*j+.072,-.979-.007*j),(.182,.031,.019),black_mat,.007)
    for f in (.63,.93):
        buckle=elbow.lerp(wrist,f)
        cube("PlayerFastener",(buckle.x,buckle.y,buckle.z+.092),(.086,.045,.019),metal_mat,.007)
    if sign<0:
        center=elbow.lerp(wrist,.49)+Vector((.008,0,.104))
        cube("PlayerDepthMeter",center,(.123,.174,.059),black_mat,.016)
        cube("PlayerDepthFace",center+Vector((0,0,.03)),(.094,.128,.013),hull_mat,.004)
        for k in range(4):
            cube("PlayerDepthLights",center+Vector((0,.04-.024*k,.038)),(.063-k*.009,.011,.006),glow,.002)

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
join_parts("PlayerHelmet",[obj for obj in bpy.context.scene.objects if obj.name.startswith(("PlayerHead","PlayerVisor","PlayerEar","PlayerNeck"))])
join_parts("PlayerModel", [obj for obj in bpy.context.scene.objects if obj.name.startswith("Player") and obj.name!="PlayerHelmet"])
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
bpy.data.objects["PlayerHelmet"].hide_render=True
bpy.ops.render.render(write_still=True)
print(export_path)
