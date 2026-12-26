import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometry import Geometry, reset, export_static, blend
from math import pi, tau, sin, cos
from mathutils import Vector, Matrix

steel,black,orange,trim,light="3D5768","102336","EF7828","A6C3BC","78FFF1"


def save(name):
    g.object(name+"Module")
    export_static(name+"Module","Modules")
    reset()


def turbine(center,axis,r):
    c=Vector(center)
    d=Vector(axis)
    u=Vector((0,0,1))
    v=d.cross(u)
    for start,end,rad,tint in [(-.61,.12,1,steel),(-.48,-.33,1.04,orange),(.11,.23,1,orange),(.225,.26,.88,black),(.26,.265,.75,light),(.265,.27,.68,black),(.25,.43,.28,trim)]:
        g.tube(c+start*r*d,c+end*r*d,r*rad,tint,n=32)
    for i in range(8):
        a=i*pi/4
        p=cos(a)*u+sin(a)*v
        q=cos(a+.38)*u+sin(a+.38)*v
        g.tube(c+r*(.29*d+.2*p),c+r*(.29*d+.61*q),.083*r,steel,.112*r,6)
        g.tube(c+r*(.12*d+.94*p),c+r*(.245*d+.94*p),.032*r,trim,n=6)


reset()
g=Geometry()
g.tube((0,-.7,0),(0,.48,0),.58,black,n=28)
turbine((0,.61,0),(0,1,0),.81)
save("Speed")
g=Geometry()
for s in (-1,1):
    turbine((s*2.56,0,0),(s,0,0),.55)
    g.box((s*2.35,.04,.48),(.47,.67,.085),orange)
    for z in (-.3,.3):
        g.tube((s*2.13,-.54,z),(s*2.51,-.31,z),.071,trim)
save("Turn")
g=Geometry()
g.box((0,0,-.156),(2,.96,.32),steel,.065)
for s in (-1,1):
    x=s*.669
    g.tube((x,0,-.28),(x,0,.49),.384,trim,n=24)
    g.ball((x,0,.48),(.382,.382,.23),orange,24)
    for z in (-.08,.34,.45):
        g.tube((x,0,z),(x,0,z+.065),.4,black if z<.4 else light,n=24)
    g.tube((x,0,.67),(x,0,.776),.13,steel)
    g.tube((x,0,.77),(0,0,.77),.047,trim)
save("Vertical")
g=Geometry()
g.box((0,0,0),(.81,.96,.86),steel,.085)
for y in (-.24,.24):
    g.tube((-.39,y,-.287),(-.39,y,.45),.206,"6DF59D",n=18)
    for z in (-.33,.16,.41):
        g.tube((-.39,y,z),(-.39,y,z+.077),.219,trim if z>.22 else black,n=18)
    g.tube((-.39,y,.49),(-.39,y,.61),.106,orange)
    g.tube((-.39,y,.61),(.04,y,.61),.041,trim)
    g.tube((.04,y,.61),(.04,y,.41),.041,trim)
save("Nutrition")
g=Geometry()
g.tube((0,0,-.21),(0,0,.14),.52,steel,n=24)
g.tube((0,0,.14),(0,0,.23),.455,orange,n=24)
g.tube((0,0,.2),(0,0,.85),.143,trim,n=16)
g.box((0,0,.92),(1.44,.28,.46),black,.092)
for i in range(-5,6):
    g.box((i*.112,-.146,.92),(.076,.03,.256),light)
for x in (-.694,.694):
    g.box((x,0,.92),(.15,.303,.471),orange,.028)
    g.tube((x,0,1.15),(x,0,1.48),.022,trim)
    g.ball((x,0,1.48),(.039,)*3,light,8,4)
save("Scanner")
g=Geometry()
for start,end,r,color in [(.22,-.22,.44,steel),(-.2,-.33,.49,orange),(-.33,-.377,.398,black),(-.37,-.402,.342,light),(-.4,-.418,.293,black)]:
    g.tube((0,start,0),(0,end,0),r,color,n=32)
g.ball((0,-.408,0),(.253,.137,.253),light,24)
for i in range(12):
    a=tau*i/12
    g.tube((.446*cos(a),-.325,.446*sin(a)),(.446*cos(a),-.36,.446*sin(a)),.03,trim,n=8)
save("Sonar")

g=Geometry()
g.box((0,0,0),(.66,.306,.168),black,.038)
g.box((0,.086,0),(.625,.04,.282),steel,.026)
g.box((0,.107,0),(.575,.02,.224),black,.017)
for side in (-1,1):
    for h in (-.094,.094):
        g.tube((side*.283,.104,h),(side*.283,.12,h),.014,trim,n=6)
g.object("Housing")
g=Geometry()
g.box((0,0,0),(.483,.068,.171),"FFFFFF",.025)
g.object("Keycap")
export_static("Station","Modules")


reset()
g=Geometry()
g.box((0,-.076,0),(.66,.158,.68),black,.044)
for h in (-.163,.163):
    g.box((0,.006,h),(.612,.055,.274),steel,.02)
    for k in range(-2,3):
        g.box((0,.037,h+k*.044),(.482,.015,.022),black,.006)
    for s in (-1,1):
        g.tube((s*.273,.016,h),(s*.273,.043,h),.019,orange,n=8)
g.object("Receiver")
g=Geometry()
g.box((0,0,-.152),(.53,.163,.265),black,.021)
for d,r,tint in [(-.054,.256,black),(.03,.24,steel),(.06,.224,orange),(.082,.211,black)]:
    g.tube((0,d,0),(0,d+.085,0),r,tint,n=40)
for i in range(-12,13):
    a=2.31*i/12
    x,z=sin(a),cos(a)
    c="FF4230" if i>8 else "82FDF5"
    r=.135 if i%4==0 else .162
    g.tube((x*r,.172,z*r),(x*.189,.172,z*.189),.006 if i%4 else .009,c,n=6)
g.tube((0,.16,0),(0,.199,0),.026,trim,n=16)
g.object("Dial")
g=Geometry()
g.tube((0,0,-.048),(0,0,.159),.016,"FF4C18",.004,8)
g.object("Needle")
g=Geometry()
g.box((0,0,-.277),(.525,.278,.091),steel,.022)
for i in [-1,1]:
    x=i*.123
    g.tube((x,0,-.274),(x,0,.185),.097,black,n=16)
    g.tube((x,0,-.18),(x,0,.128),.101,"33BC84" if i<0 else "ECB338",n=18)
    for a in [-.186,.127,.162]:
        g.tube((x,0,a),(x,0,a+.027),.108,trim if a<.16 else orange,n=18)
    g.tube((x,0,.16),(x,0,.239),.05,steel,n=12)
    g.tube((x,0,.241),(0,0,.241),.021,trim,n=8)
    for k in range(5):
        g.box((x,.098,k*.05-.136),(.088 if k%2==0 else .044,.014,.017),black,.005)
g.object("Canisters")
export_static("Instruments","Modules")
