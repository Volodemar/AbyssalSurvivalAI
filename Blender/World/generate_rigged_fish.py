import bpy
import math
import os

root = os.path.dirname(os.path.abspath(__file__))
repo = os.path.dirname(os.path.dirname(root))
output = os.path.join(repo, "Abyssal Survival AI", "Assets", "!AbyssalSurvivalAI", "Models", "Fish")
os.makedirs(output, exist_ok=True)


import sys
sys.path.insert(0, root)
from geometry import Geometry, blend, reset
from math import sin, cos, tau, pi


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


def animate(obj):
    if obj.animation_data is None:
        obj.animation_data_create()
    for action_name, amplitude, frames in (("Idle", 0.09, (1, 16, 31, 46, 61)), ("Walk", 0.34, (1, 11, 21, 31, 41, 51, 61))):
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
                fin.rotation_euler.x = sign * amplitude * (1.3 if obj.name.startswith('Ray') else .51)
                fin.keyframe_insert("rotation_euler", frame=frame)
    obj.animation_data.action = bpy.data.actions["Walk"]
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 61
    bpy.context.scene.frame_set(1)


def export(name, obj, mesh, length):
    animate(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    mesh.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(output, name + ".fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, colors_type="SRGB", global_scale=1.0, apply_unit_scale=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_use_all_bones=True, bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0.0)



def colors(name,t,z,back,flank):
    c=blend(flank,back,max(0,z*.92+.1))
    if z<-.42:
        c=blend(c,"E8FAE6",(-z-.42)*2)
    if name in ("Clownfish","Lionfish","ReefFishAngel","Butterflyfish"):
        centers = {"Clownfish":[.22,.51,.81],"Lionfish":[.11,.22,.33,.44,.55,.66,.77,.88],"ReefFishAngel":[.22,.45,.67],"Butterflyfish":[.14,.68]}[name]
        d=min(abs(t+k*z-.03*z*z-x) for x,k in [(x, -.043 if name!="Lionfish" else .082) for x in centers])
        w=.023 if name=="Lionfish" else .049
        if d<w+.032:
            c=blend("161732" if name!="Lionfish" else "AC2930","FFF6DD" if name!="Butterflyfish" else "111B32",(w+.022-d)*55)
    if name=="BlueTang" and abs(z-.28+.15*sin(t*8))<.32 and .22<t<.89:
        c="0C1C4E"
    if name=="ReefFishBlue" and -.04<z<.21:
        c="81FFFF"
    if name=="Grouper" and sin(42*t+sin(z*16))>.62:
        c=blend(c,"13374C",.52)
    if name=="Shark" and -.25<z<.32 and .21<t<.36 and cos(126*t-z*.6)>.32:
        c="243D51"
    return c


def fin(points,color,tip,bone):
    front=[g.add(p,color if i in (0,len(points)-1) else tip,bone) for i,p in enumerate(points)]
    center=sum((Vector(p) for p in points),Vector())/len(points)
    n=(Vector(points[1])-Vector(points[0])).cross(Vector(points[-1])-Vector(points[0])).normalized()
    for sign in (-1,1):
        m=g.add(center+n*.026*sy,color,bone)
        for i in range(len(points)):
            g.face([front[i-1],front[i],m])


from mathutils import Vector
species=[
    ("ReefFishBlue",.166,.72,.24,"145198","00BCCA","FFE66D"),
    ("ReefFishGold",.188,.61,.32,"D53215","FF9732","FFD857"),
    ("ReefFishAngel",.166,.54,.48,"3C2377","945AD9","FFCA4C"),
    ("Clownfish",.156,.51,.245,"F03D0B","FF781A","E43911"),
    ("BlueTang",.175,.62,.34,"1F34B7","228BF2","FFCA13"),
    ("Butterflyfish",.138,.49,.43,"F2A91A","FFDE43","FEF2AA"),
    ("Lionfish",.237,.66,.31,"672C45","FF9D6C","FFF7CE"),
    ("Grouper",.36,1.05,.427,"24465B","82A36B","F19543"),
    ("Shark",.47,1.95,.44,"243753","799AAE","4D7892"),
    ("Ray",.52,.98,.18,"104065","42AAB1","91EBEF")
]
for name,sx,sy,sz,back,flank,edge in species:
    reset()
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    shark=name=="Shark"
    ray=name=="Ray"
    g=Geometry()
    rows=[]
    for j in range(41):
        t=j/40
        y=(t*2-1)*sy
        radius=.075+max(0,sin(pi*t**.78))**.61*(1.12-.46*t)
        if t>.7:
            radius*=1-.39*(t-.7)/.3
        w=max(0,(t-.71)/.29)
        row=[]
        for i in range(16):
            a=tau*i/16
            z=sin(a)
            row.append(g.add((sx*radius*cos(a),y,sz*radius*z-.038*sz*(1-t)),colors(name,t,z,back,flank),{"Root":1-w,"Tail":w}))
        rows.append(row)
    g.shell(rows,True)
    for sign,bone in [(-1,"FinL"),(1,"FinR")]:
        ex,ey,ez=sign*sx*(.806 if shark else .727),-sy*.666,sz*(.42 if ray else .197)
        r=sy*(.035 if shark else .078)
        for offset,size,c in [(0,1.18,"EFBC55"),(.39,.87,"08172B"),(1,.26,"EDFFFF")]:
            g.ball((ex+sign*r*offset,ey,ez+.26*r*max(0,offset-.5)),(r*.69*size,r*size,r*size),c,10,6,"Root")
        if ray:
            fin([(sign*.15,-.84,.025),(sign*.92,-.53,.1),(sign*2.03,-.12,.06),(sign*1.07,.35,-.044),(sign*.36,.76,0),(sign*.11,.48,.015)],back,flank,bone)
            g.tube((sign*.194,-.72,.05),(sign*.275,-1.16,.11),.093,flank,.028,8,"Root")
        else:
            span=sx*(3.52 if shark or name=="Lionfish" else 2.45)
            fin([(sign*.63*sx,-sy*.37,-.24*sz),(sign*span,sy*.385,-sz*.83),(sign*sx*1.64,sy*.25,-sz*.35),(sign*.68*sx,sy*.28,-sz*.31)],back,edge,bone)
            if name=="Lionfish":
                for k in range(7):
                    g.tube((sign*.14,-.27,-.049),(sign*(.73-k*.045),.1+k*.076,-.26),.023,flank,.004,6,bone,end_color=edge)
            if shark:
                jaw=[(.156,-1.861,-.112),(.289,-1.722,-.103),(.36,-1.566,-.128),(.398,-1.383,-.16),(.38,-1.301,-.213)]
                for a,b in zip(jaw,jaw[1:]):
                    g.tube((sign*a[0],*a[1:]),(sign*b[0],*b[1:]),.022,"061426",.019,8,"Root")
            if name=="Lionfish":
                fin([(sign*.135,-.19,-.01),(sign*.618,.095,-.205),(sign*.465,.426,-.203),(sign*.133,.19,-.02)],"B33223","FF8950",bone)
            if name=="Grouper":
                for j in range(12):
                    t=.28+j*.036
                    z=.15+.32*sin(j*2.5)
                    r=(.075+sin(pi*t**.78)**.61*(1.12-.46*t))*(1-z*z)**.5
                    g.ball((sign*sx*r,(t*2-1)*sy,sz*z),(.018,.034,.029),"FFD059",6,4,"Root")
    if ray:
        g.tube((0,.63,0),(0,2.38,-.1),.072,back,.008,8,"Tail")
    else:
        if name in ("ReefFishAngel","Butterflyfish"):
            fin([(0,-.7*sy,-.39*sz),(0,.1*sy,-1.84*sz),(0,.59*sy,-.57*sz),(0,.32*sy,-.43*sz)],back,edge,"Root")
            for sign in (-1,1):
                g.tube((sign*.035,-.26*sy,-.66*sz),(sign*.043,.32*sy,-1.95*sz),.017,edge,.003,6,"Root")
        else:
            fin([(0,.1*sy,-.61*sz),(0,.55*sy,-1.06*sz),(0,.68*sy,-.37*sz)],back,edge,"Root")
        d=2.76 if shark else 1.53 if name!="ReefFishAngel" else 1.86
        fin([(0,-.47*sy,.59*sz),(0,.17*sy,d*sz),(0,.24*sy,1.32*sz),(0,.61*sy,.47*sz),(0,.29*sy,.31*sz)],back,back if shark else edge,"Root")
        if name=="Lionfish":
            for k in range(10):
                g.tube((0,-.31+k*.068,.132),(0,-.29+k*.095,.76-.039*k),.023,back,.003,6,"Root",end_color=edge)
        if name in ("Clownfish","Grouper"):
            fin([(0,sy*.9,0),(0,sy*1.27,-.63*sz),(0,sy*1.47,-.56*sz),(0,sy*1.51,0),(0,sy*1.47,.56*sz),(0,sy*1.27,.63*sz)],flank,edge,"Tail")
        for sign in ([] if name in ("Clownfish","Grouper") else (-1,1)):
            top=.61 if shark and sign>0 else .406 if shark else .55
            fin([(0,sy*.917,0),(0,sy*1.12,sign*sy*.132),(0,sy*(1.48 if sign>0 else 1.39),sign*sy*top),(0,sy*1.309,sign*sy*.267),(0,sy*1.19,0)],edge,back if shark else edge,"Tail")
        g.tube((0,sy*.88,0),(0,sy*1.159,0),sx*.212,flank,.022*sy,10,"Tail")
        if not shark:
            g.tube((-.14*sx,-sy,-.018*sy),(.14*sx,-sy,-.018*sy),sy*.016,"291D2C",n=8,bone="Root")
    mesh=g.object(name+"Mesh")
    rig=armature(name,sy*2)
    mesh.parent=rig
    mesh.modifiers.new("Armature","ARMATURE").object=rig
    export(name,rig,mesh,sy*2)
