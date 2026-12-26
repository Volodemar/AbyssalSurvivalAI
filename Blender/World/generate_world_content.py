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
    noise=Random(8823+int(h*215)+int(r*111))
    for j in range(90):
        rand(0,1)
    n=12
    sizes=[noise.uniform(.82,1.08) for i in range(n)]
    for z,scale,tint in [(-.72,.84,"0C2535"),(.07,.99,"193B44"),(.23,1.03,"29515E"),
                         (.38,.89,"11374A"),(.46,.97,"26515E"),(.71,.86,"326275"),
                         (.77,.76,"193F50"),(.84,.80,"517271"),(.95,.65,"58766C"),(1,.36,"749975")]:
        row=[]
        for i in range(n):
            a=i*tau/n
            fac=sizes[i]*scale*noise.uniform(.94,1.03)*r
            ripple=.066*cos(a*3+2)+noise.uniform(-.033,.033)
            v=Vector((cos(a)*fac+.17*z*r,sin(a)*fac*.78,(z+ripple)*h))
            row.append(g.add(Vector(center)+v,blend(tint,"143847",noise.uniform(.08,.47))))
        rings.append(row)
    g.shell(rings)

def polyp(g,center,size,color):
    for i in range(19):
        a=i*2.4
        reach=size*(.18+i*.033)
        root=Vector(center)+Vector((cos(a)*reach*.42,sin(a)*reach*.42,0))
        tip=root+Vector((cos(a)*reach*.66,sin(a)*reach*.66,size*(.71-.021*i+.12*cos(a*7))))
        g.tube(root,tip,size*.069,"B82451",size*.028,5,end_color=color)
        g.ball(tip,(size*.05,)*3,blend(color,"FFE4B5",.65),5,3)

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
import json
rocks = []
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
        rocks.append(dict(reef=name,x=round(-x-.08*r,4),y=round(h*.38-.4,4),z=round(-y,4),
                          width=round(r*1.52,4),height=round(h*1.05,4),depth=round(r*1.18,4)))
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
    state=random.getstate()
    for k in range(7):
        a=k*2.4
        h=(3.4,8.5,4.6)[variant]
        z=rand(.31,.77)*h
        x,y=2.97*cos(a)+.21,2.38*sin(a)
        stone(g,(x,y,z-.66),rand(.72,1.64),1.02)
        if k%2:
            polyp(g,(x,y,z+.23),rand(.49,.85),"FF9553")
        else:
            fan(g,(x,y,z+.07),rand(1.37,2.6),"FF6541",a+1.57,4)
    for k in range(4):
        a=k*1.57
        fan(g,(1.27*cos(a),1.27*sin(a),h*.84-.43),rand(1.8,3.8),"F36348",a,4)
    random.setstate(state)
    g.object(name)
    export_static(name)

Path(__file__).with_name('ReefVolumes.json').write_text(json.dumps(dict(rocks=rocks),indent=2)+'\n')

for variant, name in enumerate(('Nursery','Seagrass','Anemones')):
    reset()
    g=Geometry()
    for i in range(12):
        a=i*2.4
        d=rand(1.05,2.65) if i else 0
        x,y=d*cos(a), d*sin(a)
        r=rand(.41,1.05) if i else 1.48
        h=rand(.18,.73) if i else .91
        stone(g,(x,y,-.12),r,h)
        root=(x,y,.74*h-.12)
        if i==0 and variant==0:
            for j in range(4):
                fan(g,(.22*cos(j*1.6),.22*sin(j*1.6),.44),1.85,["FF7A48","FB5583","FF9C5C","FF7063"][j],j*1.45,3)
        elif i%4==0 and variant!=1:
            fan(g,root,rand(1.25,2.1),"FF6C46" if variant==0 else "BB79FF",a,3)
        elif i%5==1 and variant!=1:
            sponges(g,root,rand(.48,1.34),"FF9B1C" if variant==0 else "E74288")
        elif i%3==0 or variant==1:
            fronds(g,root,rand(.73,2.15),6,"073A48","88CE61" if i%2 else "D9BE41",.024)
        else:
            for level in range(4):
                radius=r*(.67-.075*level)
                tint=blend("A62145","FFAC43",level/4)
                center=(x+.16*cos(a+level),y+.15*sin(a+level),h*.64+.082*level)
                g.ball(center,(radius,radius*.81,.072),tint,11,3)
                for k in range(7):
                    q=k*tau/7
                    b=Vector(center)+Vector((.77*radius*cos(q),.62*radius*sin(q),.04))
                    g.tube(b,b+Vector((.034*cos(q),.034*sin(q),.086)),.026,"FF9758",.013,5,end_color="FFE7AC")
    for j in range(3):
        a=j*2.32
        if variant != 1:
            polyp(g,(.63*cos(a),.63*sin(a),.67),.39,"FF8887" if j else "FFBC65")
    g.object(name)
    export_static(name)

reset()
g=Geometry()
rows=[]
for y,r in [(-.228,.008),(-.172,.057),(-.07,.08),(.045,.054),(.153,.015)]:
    rows.append([g.add((cos(tau*i/9)*r*.47,y,sin(tau*i/9)*r),blend("FFBA20","FFFAB4",.5-.5*sin(tau*i/9))) for i in range(9)])
g.shell(rows,True)
for sign in (-1,1):
    g.ball((sign*.025,-.161,.016),(.011,.013,.013),"162137",6,4)
    for points in [[(0,.14,0),(0,.265,sign*.091),(0,.206,0)],[(0,-.08,.056*sign),(0,.047,.093*sign),(0,.051,.035*sign)]]:
        g.face([g.add(pt,"FFB421") for pt in points])
g.object('Minnow')
g=Geometry()
curve=[]
for j in range(18):
    a=-.2+1.6*tau*j/17
    r=.12-.105*j/17
    curve.append((0,.079+r*cos(a),-.166-r*sin(a),.029-.022*j/17))
profile=[(0,-.045,.266,.065),(0,.05,.22,.059),(0,.079,.153,.049),(0,.052,.082,.062),
         (0,-.008,.018,.092),(0,.011,-.038,.086),(0,.075,-.084,.055),(0,.151,-.1,.035)]+curve
from mathutils import Vector
rows=[]
for j,(x,y,z,r) in enumerate(profile):
    tangent=(Vector(profile[min(len(profile)-1,j+1)][:3])-Vector(profile[max(j-1,0)][:3])).normalized()
    normal=tangent.cross(Vector((1,0,0)))
    row=[]
    for i in range(10):
        a=tau*i/10
        p=Vector((x,y,z))+r*(Vector((.62*cos(a),0,0))+normal*sin(a))
        row.append(g.add(p,blend("EA6223","FFE47A",.58+.32*sin(a)-.19*(j%2))))
    rows.append(row)
g.shell(rows)
g.ball((0,-.071,.254),(.063,.089,.073),"FFC435")
g.tube((0,-.105,.247),(0,-.238,.197),.035,"FF9F24",.023,12,end_color="FFE17A")
g.tube((0,-.238,.197),(0,-.246,.194),.023,"81321C",.021,12)
for side in [-1,1]:
    g.ball((side*.054,-.097,.267),(.015,.023,.023),"FFF3A6",10)
    g.ball((side*.063,-.103,.269),(.012,.017,.017),"161734",10)
    g.ball((side*.07,-.113,.277),(.006,)*3,"FFFFFF",6,4)
    for k in range(6):
        g.tube((side*.036,-.02+k*.009,.019+k*.009),(side*.071,.081+k*.008,.016+.016*k),.006,"FFDB71",.002,6)
for i in range(6):
    a=i*tau/6
    g.tube((.028*cos(a),-.035+.026*sin(a),.298),(.05*cos(a),.013+.043*sin(a),.376+.026*cos(a)),.021,"F38828",.003,7,end_color="FFF4B1")
for k in range(5):
    g.tube((0,.096,.217-.032*k),(0,.162-.006*k,.222-.032*k),.013,"F18A21",.002,6,end_color="FFDF78")
g.object('Seahorse')
export_static('Shoal')
