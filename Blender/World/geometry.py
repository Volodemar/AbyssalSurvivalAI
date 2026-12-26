import bpy
import bmesh
from math import sin, cos, tau, pi
from mathutils import Vector
from pathlib import Path


models = Path(__file__).resolve().parents[2] / "Abyssal Survival AI" / "Assets" / "!AbyssalSurvivalAI" / "Models"


def reset():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


def rgb(color):
    if isinstance(color, str):
        return tuple(v / 255 for v in bytes.fromhex(color))
    return color


def blend(a, b, factor):
    t = min(1, max(0, factor))
    return tuple(x * (1 - t) + y * t for x, y in zip(rgb(a), rgb(b)))


class Geometry:
    def __init__(self):
        self.vertices = []
        self.colors = []
        self.faces = []
        self.smooth = []
        self.groups = {}

    def add(self, position, color, bone=None):
        i = len(self.vertices)
        self.vertices.append(tuple(position))
        self.colors.append((*rgb(color), 1.0))
        if bone:
            for name, weight in (bone.items() if isinstance(bone, dict) else [(bone, 1)]):
                if weight > 0:
                    self.groups.setdefault(name, []).append((i, weight))
        return i

    def face(self, ids, smooth=False):
        self.faces.append(tuple(ids))
        self.smooth.append(smooth)

    def connect(self, a, b, smooth=False, closed=True):
        for i in range(len(a) if closed else len(a) - 1):
            j = (i + 1) % len(a)
            self.face((a[i], a[j], b[j], b[i]), smooth)

    def shell(self, rows, smooth=False):
        for a, b in zip(rows, rows[1:]):
            self.connect(a, b, smooth)
        self.face(rows[0][::-1])
        self.face(rows[-1])

    def tube(self, start, end, r, color, tip=None, n=10, bone=None, smooth=True, end_color=None):
        axis = (Vector(end) - Vector(start)).normalized()
        u = axis.orthogonal().normalized()
        v = axis.cross(u)
        rows = []
        for pos, radius, tint in [(start, r, color), (end, tip if tip is not None else r, end_color or color)]:
            rows.append([self.add(Vector(pos) + radius * (cos(i*tau/n)*u + sin(i*tau/n)*v), tint, bone) for i in range(n)])
        self.shell(rows, smooth)

    def box(self, center, size, color, bevel=0.015, rotation=None):
        x, y, z = (s / 2 for s in size)
        r = min(bevel, x*.65, y*.65, z*.65)
        rows = []
        for h, off in [(-z, r*.52), (-z+r, 0), (z-r, 0), (z, r*.52)]:
            a, b = x-off, y-off
            c = r * .8
            row = []
            for u, v in [(a,b-c),(a-c,b),(-a+c,b),(-a,b-c),(-a,-b+c),(-a+c,-b),(a-c,-b),(a,-b+c)]:
                p = Vector((u,v,h))
                row.append(self.add(Vector(center) + (rotation @ p if rotation else p),color))
            rows.append(row)
        self.shell(rows)

    def ball(self, center, size, color, n=12, steps=7, bone=None, smooth=True):
        x, y, z = size
        rows = []
        for j in range(steps+1):
            p = (j/steps-.5)*3.11
            rows.append([self.add(Vector(center) + Vector((x*cos(i*tau/n)*cos(p),y*sin(i*tau/n)*cos(p),z*sin(p))),color,bone) for i in range(n)])
        self.shell(rows, smooth)

    def object(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        for f, smooth in zip(mesh.polygons, self.smooth):
            f.use_smooth = smooth
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        data = mesh.color_attributes.new(name="Color", type="BYTE_COLOR", domain="POINT")
        for i, tint in enumerate(self.colors):
            data.data[i].color_srgb = tint
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        for group, values in self.groups.items():
            vg = obj.vertex_groups.new(name=group)
            for i, weight in values:
                vg.add([i], weight, "REPLACE")
        return obj


def export_static(name, folder="World"):
    dst = models / folder
    dst.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=str(dst / (name+".fbx")), use_selection=True, axis_forward="-Z", axis_up="Y",
        object_types={"MESH"}, bake_space_transform=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        colors_type="SRGB", bake_anim=False)
    print(name, [(o.name,len(o.data.vertices)) for o in bpy.context.scene.objects])
