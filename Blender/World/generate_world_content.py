import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometry import Geometry, reset, export_static, blend
from math import pi, tau, sin, cos
from mathutils import Vector, Matrix
from random import Random


random = Random(621)
rand = random.uniform


def fronds(g, origin, height, count, bottom, top, width):
    for i in range(count):
        a = i*2.4
        reach = rand(.14,.46)
        h = height*rand(.55,1.15)
        shade = blend(top,"FFE565",rand(0,.27))
        last = None
        for j in range(13):
            t = j/12
            w = h * width * (.012 + sin(pi*t)**.63) * (1+.16*sin(24*t+i))
            d = h*(reach*t**1.25+.026*sin(t*9+i))
            middle = Vector(origin)+Vector((cos(a)*d+h*.09*t*t, sin(a)*d, h*(t-.21*reach*t**3)))
            angle = a+1.57+1.82*t
            tint = blend(bottom,shade,t**.76)
            row = []
            for side in (-1,0,1):
                p=middle + Vector((w*cos(angle)*side,w*sin(angle)*side,w*.24*side*sin(t*14)))
                if not side:
                    p+=Vector((w*.24*sin(angle),-w*.24*cos(angle),0))
                row.append(g.add(p,blend(tint,"E3F7A3",.16 if side==0 else .015)))
            if last:
                g.connect(last,row,True,False)
            last=row


def fan(g, origin, h, color, angle, depth=4):
    def grow(pos, r, theta, level):
        d = h * (.32 - .036*level)*rand(.8,1.14)
        end = pos+Vector((cos(angle)*sin(theta)*d,sin(angle)*sin(theta)*d,cos(theta)*d))
        end+=Vector((rand(-.05,.05),rand(-.05,.05),0))*h
        tint=blend("993055",color,level/depth)
        tip=blend(color,"FFE4A0",.69) if level==depth else blend(tint,color,.43)
        g.tube(pos,end,r,tint,r*.69,6,end_color=tip)
        if level==depth:
            g.ball(end,(r*.86,)*3,tip,6,3)
            return
        grow(end,r*.72,theta*.74-rand(.25,.91),level+1)
        grow(end,r*.72,theta*.74+rand(.25,.91),level+1)
    grow(Vector(origin),h*.052,0,0)


def sponges(g, origin, size, hue):
    for j in range(7):
        a = j * 2.4
        h = size*rand(.48,1.12)
        r = size*rand(.105,.18)
        layers = []
        for t, w, tint in [(0,.75,"6C2446"),(.55,.95,hue),(.94,1.16,hue),(1,1.09,"FFE295"),(.99,.74,"FFE8A9"),(.54,.55,"592242")]:
            c=Vector(origin)+Vector((cos(a),sin(a),0))*(size*(.15+.22*t) if j else 0)+Vector((0,0,h*t))
            layers.append([g.add(c+Vector((cos(i*tau/10),sin(i*tau/10),.049*sin(i*2)))*r*w,tint) for i in range(10)])
        g.shell(layers,True)


def stone(g,center,r,h):
    rings=[]
    for z,scale,tint in [(-.72,.69,"13334A"),(.18,1,"295069"),(.66,.83,"36617A"),(.91,.6,"42858A"),(1,.42,"79A08B")]:
        row=[]
        for i in range(9):
            a=i*tau/9
            p=Vector((cos(a)*rand(.82,1.1)*scale*r+.17*z*r,sin(a)*scale*r*.78,(z+rand(-.072,.072))*h))
            row.append(g.add(Vector(center)+p,blend(tint,"126474",rand(.03,.38))))
        rings.append(row)
    g.shell(rings)


for name,height,count,base,tip,width in [
    ("KelpEmerald",4.6,13,"074747","6CB754",.042),
    ("KelpTeal",3.9,11,"12375D","2FDCC9",.068),
    ("SeaGrassGold",2.18,20,"625931","FFCC45",.032)]:
    reset()
    g=Geometry()
    fronds(g,(0,0,0),height,count,base,tip,width)
    g.object(name)
    export_static(name)
reset()
g=Geometry()
for i in range(3):
    fan(g,((i-1)*.52,0,0),[1.9,3.2,2.4][i],"FE5DAA",i*1.1,3)
sponges(g,(.19,.47,0),1.3,"CA54C5")
g.object("CoralViolet")
export_static("CoralViolet")
for variant,name in enumerate(("ReefGarden","ReefPinnacle","ReefTerrace")):
    reset()
    g=Geometry()
    for i in range(8):
        a=i*2.4
        r=rand(1.74,2.95) if i else 3.9
        d=rand(2,5.3) if i else 0
        h=rand(1.1,3.4) if i else (3.4,8.5,4.6)[variant]
        x,y=d*cos(a),d*sin(a)
        stone(g,(x,y,-.4),r,h)
        origin=(x+.17*r,y,h*.84-.43)
        if i%3==0:
            fan(g,origin,rand(1.94,3.54),("FF5940","FF8060","FF54A1")[variant],a,3)
        elif i%3==1:
            sponges(g,origin,rand(1.1,1.85),"FF862D")
        else:
            fronds(g,origin,rand(2.4,4.9),8,"0C393B","63C87B",.038)
        for j in range(3):
            p=(x+r*.62*cos(a+j*.42),y+r*.56*sin(a+j*.42),h*(.41+j*.13)-.45)
            g.ball(p,(r*.43,r*.39,.115),blend("C55A55","EF994B",j*.34),10,3,smooth=False)
    g.object(name)
    export_static(name)
