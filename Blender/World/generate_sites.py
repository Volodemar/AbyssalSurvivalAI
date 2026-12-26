import sys
import random
from pathlib import Path
from math import sin, cos, pi, tau
from mathutils import Vector, Matrix
sys.path.insert(0,str(Path(__file__).parent))
from geometry import Geometry, export_static, reset, blend

r=random.Random(597)
def begin():
    global g, wall
    reset()
    g=Geometry()
    wall=Geometry()

def scatter(name):
    rng=random.Random(name)
    shipwreck=name in ("Brig","Steamer")
    vehicle=name in ("Tank","Helicopter","Submarine")
    count=72 if shipwreck else 46
    for i in range(count):
        a=tau*i/count
        d=rng.uniform(1,1.42)
        if shipwreck:
            x,y=rng.choice((-1,1))*rng.uniform(4.2,6.6),rng.uniform(-12,11)
            if abs(y)<2.8:
                continue
        else:
            x,y=(3.34 if vehicle else 11.25)*cos(a)*d,(5.77 if vehicle else 11.25)*sin(a)*d
            if (vehicle and x< -2 and 0<y<4) or (not vehicle and i%2):
                continue
        s=rng.uniform(.27,1.26)
        g.ball((x,y,-.04),(.89*s,s,.61*s),rng.choice(["44675D","354E54","395343","785738"]),8,4,smooth=False)
        if i%3==0:
            for j in range(9):
                b=j*2.39
                h=rng.uniform(.48,1.61)*s
                tip=Vector((x+.62*cos(b)+.35*h,y+.52*sin(b),h))
                mid=Vector((x+.28*cos(b),y+.31*sin(b),h*.67))
                c=rng.choice(["79942C","64762E","4D831B","188764","A69532"])
                pipe((x,y,0),mid,.028,moss,.089,5)
                g.tube(mid,tip,.089,c,.006,5,smooth=False,end_color="D3D551")
        elif i%5==1:
            block((x,y,.18),(.39,2.24,.27),rust if name!="Brig" else "926343",.039,rot(a)@rot(-.22,'X'))

def finish(name,solid=True,folder="World"):
    if solid and name not in ("Temple","Rotunda","Arcade"):
        scatter(name)
    g.object(name)
    if solid:
        wall.object("Structure")
    export_static(name,folder)

def rot(a,axis='Z'):
    return Matrix.Rotation(a,3,axis)

def block(p,size,c,edge=.04,turn=None,solid=False):
    g.box(p,size,c,edge,turn)
    if solid:
        x,y,z=[s*.5 for s in size]
        wall.shell([[wall.add(Vector(p)+(turn@Vector((a,b,h)) if turn else Vector((a,b,h))),c)
                    for a,b in [(x,y),(-x,y),(-x,-y),(x,-y)]] for h in [-z,z]])

def pipe(a,b,radius,c,tip=None,n=12,solid=False):
    g.tube(a,b,radius,c,tip,n=n)
    if solid:
        wall.tube(a,b,radius,c,tip,n=min(n,12))

def ring(p,R,d,c,n=32,turn=None,m=6):
    rows=[]
    for i in range(n):
        a=tau*i/n
        row=[]
        for j in range(m):
            b=tau*j/m
            v=Vector(((R+d*cos(b))*cos(a),(R+d*cos(b))*sin(a),d*sin(b)))
            row.append(g.add(Vector(p)+(turn@v if turn else v),c))
        rows.append(row)
    for i,row in enumerate(rows):
        g.connect(rows[i-1],row,True)

dark="182631"
rust="A54D2C"
oxide="733923"
brass="DBA953"
steel="58737A"
bone="DCC8A0"
aqua="65FFEA"
glass="123D51"
moss="37644C"
stone="AD9978"

def coral(x,y,z,s):
    for i in range(6):
        a=tau*i/6
        w=s*r.uniform(.09,.23)
        b=(x+cos(a)*s*.31,y+sin(a)*s*.31,z+s*r.uniform(.22,1.1))
        c=r.choice(["F6983E","D7553D","DD6B42","DA827A"])
        pipe((x,y,z),b,w*.71,c,w,n=6)
        pipe(b,(b[0],b[1],b[2]+.018),w*.66,oxide,n=6)

def crate(x,y,z,w):
    block((x,y,z+w*.5),(w,w,w),"874829",.035,None,True)
    for i in [-1,1]:
        for j in [-1,1]:
            block((x+i*w*.452,y+j*w*.45,z+w*.5),(.12*w,.12*w,w*1.03),"D5A466")
            block((x+i*w*.453,y,z+w*(.5+j*.446)),(.12*w,w,.12*w),brass)
            block((x,y+i*w*.453,z+w*(.5+j*.446)),(w,.12*w,.12*w),"B98852")
        block((x+i*w*.5,y,z+w*.5),(.073*w,1.07*w,.101*w),bone,.01,rot(.785*i,'X'))

def barrel(x,y,z):
    for i in range(2):
        pipe((x,y,z+.67*i),(x,y,z+.67*(i+1)),.53 if i else .45,"8F5535",.45 if i else .53,12,True)
    for h in [.18,.52,.86,1.18]:
        ring((x,y,z+h),.48+.052*(1-abs(h-.67)),.043,dark,14)

def sail(x,y,z,size):
    for i in range(15):
        u=(i-7)/7
        if i in (3,12):
            continue
        length=r.uniform(.48,1) if i%3 else .34
        strips=[]
        for k in range(5):
            v=length*k/4
            row=[]
            for j in (-1,1):
                t=u+j/14
                row.append(g.add((x+size*(t+.14*v),y+size*(.35*sin(v*2)+.18*t*t),z-size*v),blend("B5AA83","544B38",v*.7)))
            strips.append(row)
        for a,b in zip(strips,strips[1:]):
            g.face([*a,*b[::-1]])

def ship(wood):
    begin()
    timber="6E3D24" if wood else "45585C"
    accents=brass if wood else rust
    planks=["915333","B47641","864732","75422D","A26537"] if wood else [rust,"7E3630","994734","833B2F","A74F39"]
    block((0,0,.26),(7.7,22,.55),timber,.15,None,True)
    block((0,0,5.25),(8.2,21.8,.4),timber,.06,None,True)
    for i in range(22):
        for h in [.572,5.484]:
            block(((i-10.5)*.352,0,h),(.342,21.8,.054),r.choice(planks) if wood else blend(timber,rust,r.random()*.42),.009)
    for s in [-1,1]:
        block((0,10.8*s,2.95),(7.92,.28,4.87),timber,.03,None,True)
        for end in (-1,1):
            block((s*3.93,end*6.65,2.86),(.23,8.65,4.86),timber,.06,None,True)
            for k in range(14):
                z=.26+.38*k
                length=8.75+(r.uniform(0,1.9) if k in [0,1,11,12,13] else r.uniform(-.42,.4))
                x=s*(4+.12*sin(z*.58))
                block((x,end*(11-length*.5),z),(.3,length,.36),r.choice(planks) if k<9 else (timber if wood else "B4A78C"))
                if not wood and k in [2,6,9,13]:
                    for i in range(16):
                        pipe((x,end*(2.9+.5*i),z),(x+s*.186,end*(2.9+.5*i),z),.048,oxide,n=6)
            for j in range(5):
                y=end*(3.25+j*1.71)
                block((s*3.69,y,3),(.28,.28,4.8),timber)
                block((s*3.26,y,4.73),(1.54,.26,.24),accents,.026,rot(.7*s,'Y'))
                if wood:
                    block((s*4.29,y,3.98),(.1,.94,.87),dark)
                    block((s*4.42,y,4.56),(.56,1,.13),timber,.02,rot(-s*.34,'Y'))
                    pipe((s*4.31,y,3.98),(s*4.92,y,3.98),.22,dark,.179)
                    pipe((s*4.92,y,3.98),(s*4.97,y,3.98),.146,"040D18")
                else:
                    pipe((s*4.24,y,4.25),(s*4.33,y,4.25),.315,glass,n=20)
                    ring((s*4.34,y,4.25),.31,.063,brass,18,rot(pi/2,'Y'))
                if j%2==0:
                    coral(s*4.23,y,.48,r.uniform(.5,1.55))
        for j in [-1,1]:
            block((s*3.94,j*2.35,2.94),(.62,.27,5.29),accents,.038,rot(.085*j,'X'),True)
            block((s*4.27,j*2.35,2.94),(.08,.38,1.22),dark,.02,rot(.085*j,'X'))
            pipe((s*4.35,j*2.35,3.34),(s*4.38,j*2.35,3.34),.117,"FFCF75")
        for h in [5.4,6.43]:
            block((s*4,0,h),(.21,22,.16),accents,.04,None,True)
        for j in range(24):
            y=(j-11.5)*.92
            if abs(y)<2:
                continue
            pipe((s*4,y,5.34),(s*4,y,6.44),.083,timber,.075)
        for y in [-9,-6,-3,0,3,6,9]:
            block((0,y,4.91),(7.95,.28,.32),timber)
        for h in range(11):
            a=3.96+.23*sin(h*.29)
            block((s*a*.5,-12.97,.28+h*.494),(.37,5.91,.488),r.choice(planks) if h<7 else timber,.04,rot(-s*.775))
        block((s*2,-12.94,2.81),(.31,5.69,5.37),timber,.05,rot(-s*.775),True)
        pipe((s*4,-11,6.41),(0,-15,6.66),.106,accents)
        for y in [12,13,14,15]:
            pipe((s*(15-y),-y,5.42),(s*(15-y),-y,6.55),.075,timber)
        block((s*2.66,10.92,2.73),(.32,.23,5.63),accents)
        pipe((s*1.86,11.02,1.12),(s*1.86,11.99,1.12),.22,brass)
        for j in range(4):
            a=j*pi*.5
            g.ball((s*1.86+.62*cos(a),11.75,1.12+.62*sin(a)),(.21+.39*abs(cos(a)),.12,.21+.39*abs(sin(a))),brass)
    for s in [-1,1]:
        for y in [-9.6,-7.7,-5.7,-3.3,3.8,5.8,7.8,9.8]:
            block((s*4.235,y,2.19),(.188,.18,4.27),oxide if wood else "503B30",.064,rot(-s*.041,"Y"))
            for k in range(8):
                pipe((s*4.235,y,.35+.51*k),(s*4.38,y,.35+.51*k),.044,brass if wood else steel,n=6)
        for k in range(6):
            y=(k-2.5)*3.54
            if abs(y)>3:
                block((s*4.28,y,1.44),(.16,3.49,.18),timber,.029)
            for i in range(6):
                d=y+i*.51-1.42
                if abs(d)<2.46:
                    continue
                end=r.uniform(.42,2.37)
                pipe((s*4.29,d,5.38),(s*4.38,d+.13,5.38-end),.091,moss,.024,6)
                for j in range(3):
                    a=5.21-end*j*.28
                    pipe((s*4.38,d+.09,a),(s*4.43,d+.32,a-.27),.068,"658337",.01,5)
    for k in range(10):
        block((0,-11.08-.394*k,5.27),(7.82-k*.78,.41,.42),timber,.05,None,True)
    for x,y in [(-2,-9),(-2.7,-8),(2.6,7),(2.6,8.5),(-2,6.8),(2,5.6),(2.8,-7),(-3,4)]:
        barrel(x,y,.606)
    for x,y,z in [(2,-9,.61),(-2.5,9,.61),(-2.6,7.56,.61),(2.76,-4.75,.61),(-2.67,-4.6,.61),(2,8,5.53),(-2,9,5.53)]:
        crate(x,y,z,1.35)
    for y in (-7.35,7.35):
        block((0,y,4.6),(1.7,.32,.28),dark)
        pipe((-.72,y,4.46),(.72,y,4.46),.087,"FFC256")
    if wood:
        for i,y in enumerate([-5,5]):
            h=17-3.1*i
            pipe((0,y,5.43),(.5,y,h),.36,timber,.12,16,True)
            for k in range(2):
                size=4.53-k*.84
                z=h-1.11-k*4
                pipe((-size,y,z),(size,y,z),.108,brass,.116)
                sail(0,y,z,size*.94)
            for s in [-1,1]:
                for j in range(4):
                    pipe((.42,y,h-1.7),(s*3.92,y+j-1.5,5.53),.035,"413128",n=5)
                for j in range(11):
                    t=j/12
                    x=s*3.92*(1-t)+.42*t
                    z=5.53+(h-7.23)*t
                    pipe((x,y-1.5*(1-t),z),(x,y+1.5*(1-t),z),.024,timber,n=5)
            pipe((.45,y,h-.92),(.5,y,h-.57),.63,timber,.82)
        pipe((0,-12.2,4.86),(0,-19.2,8.9),.25,timber,.123,12,True)
        pipe((0,-19.2,8.9),(.45,-5,16.3),.038,dark,n=6)
        pipe((0,-19.2,8.9),(0,-14.5,4.7),.053,dark)
        block((0,8.7,6.91),(6.85,4.55,2.9),timber,.12,None,True)
        for i in range(7):
            block(((i-3)*.875,11,6.95),(.71,.2,1.35),brass)
            block(((i-3)*.875,11.05,6.95),(.54,.18,1.17),glass)
        ring((0,3.61,6.68),.74,.093,brass,24,rot(pi/2,'X'))
        for i in range(8):
            pipe((0,3.61,6.68),(.98*cos(i*pi/4),3.61,6.68+.98*sin(i*pi/4)),.048,timber)
    else:
        for i,y in enumerate([2.35,6.65]):
            pipe((0,y,5.5),(.51,y+.4,11.3),1.32,rust,1.24,24,True)
            for z,c in [(8.8,bone),(9.3,dark),(10.9,dark)]:
                pipe((.085*(z-5),y+.06*(z-5),z),(.085*(z-5),y+.06*(z-5),z+.41),1.32,c,n=24)
            pipe((.51,y+.4,11.31),(.51,y+.4,11.35),1.145,"0D1621",n=24)
            for s in [-1,1]:
                pipe((2.3*s,y,5.4),(.42,y,10.5),.05,dark)
        for k in range(2):
            h=6.9+2.6*k
            block((0,-4,h),(6-k,5,2.63),bone,.16,None,True)
            block((0,-4,h+1.33),(6.44-k,5.52,.23),rust)
            for j in range(6):
                x=(j-2.5)*(.92-.145*k)
                block((x,-6.53,h+.15),(.72,.18,1.08),dark)
                for s in [-1,1]:
                    block((s*(3-.5*k),x-4,h+.22),(.19,.62,1.15),glass)
        pipe((0,-4,10.8),(0,-4,14.4),.117,rust)
        for i in range(3):
            block((0,-4,12.1+i*.88),(4-i,.16,.13),dark)
    for y,z in [(11.1,4.46),(11.1,2.87)]:
        block((0,y,z),(8.12,.315,.32),accents,.059)
    for j in range(6):
        x=(j-2.5)*1.13
        pipe((x,10.96,3.68),(x,11.26,3.68),.361,glass,n=20)
        ring((x,11.27,3.68),.356,.06,brass,18,rot(pi/2,"X"))
    block((0,11.65,1.31),(.26,1.86,2.73),oxide,.079,rot(.09))
    finish("Brig" if wood else "Steamer")

ship(True)
ship(False)


def column(x,y,h):
    pipe((x,y,.04),(x,y,h),.91,stone,.68,12,True)
    for i in range(10):
        a=tau*i/10
        pipe((x+.86*cos(a),y+.86*sin(a),.84),(x+.68*cos(a),y+.68*sin(a),h-.71),.128,"BAA47B",.092,7)
    for z,rad,c in [(.21,1.3,stone),(.61,1.13,"73644E"),(.94,1.09,brass),(h-.61,.8,oxide),(h-.31,.96,brass),(h,1.16,stone)]:
        pipe((x,y,z-.11),(x,y,z+.12),rad,c,n=16)
    block((x,y,h+.12),(2.3,2.3,.44),stone,.11,None,True)
    for j in [-1,1]:
        block((x+.935*j,y,h*.56),(.12,.45,.45),aqua,.05,rot(pi/4,'X'))
        block((x,y+.935*j,h*.56),(.45,.12,.45),aqua,.05,rot(pi/4,'Y'))
    coral(x+.81,y,.27,r.uniform(.4,1.48))

def arch(x,y,z,rad):
    for i in range(13):
        a=pi*(i+.5)/13
        key=i==6
        block((x+rad*cos(a),y,z+rad*sin(a)),(1.38 if key else 1.05,1.59,rad*.235),brass if key else blend(stone,"E4D9BD",r.random()*.55),.068,rot(-a,'Y'),True)
        for side in (-1,1):
            block((x+rad*cos(a),y+.807*side,z+rad*sin(a)),(.22,.077,.22),aqua if key else "605645",.029,rot(-a+.785,'Y'))

def ruins(index):
    begin()
    for i in range(25):
        a=i*tau/25
        d=r.uniform(10.7,14.4)
        x,y=d*cos(a),d*sin(a)
        block((x,y,.08),(r.uniform(.7,1.6),r.uniform(1,2.3),r.uniform(.5,1.3)),blend(stone,"57544A",r.random()),.19,rot(a+.2))
        if i%2==0:
            coral(x,y,.27,r.uniform(.65,1.33))
    for j in range(3):
        size=17.8-j*.93
        block((0,0,.11+.22*j),(size,size,.24),blend(stone,"6F675F",.32),.068,None,True)
    for x in range(-4,5):
        for y in range(-4,5):
            block((x*1.72,y*1.72,.704),(1.69,1.69,.105),blend("675C54","BAA480",r.random()),.034)
    for f,rad in enumerate([2.35,2.64,4.14,4.27]):
        ring((0,0,.76),rad,.049,aqua if f==1 else brass,56)
    for i in range(20):
        a=tau*i/20
        block((3.41*cos(a),3.41*sin(a),.766),(.44,.44,.037),brass if i%5 else aqua,.012,rot(a+.785))
    if index==0:
        for s in (-1,1):
            for j in range(4):
                column(s*5.96,6.12-j*4.08,7.37)
            block((s*5.96,0,8.06),(2.39,14.44,.81),stone,.1,None,True)
            for y in (-6.12,6.12):
                column(s*2.39,y,7.37)
        for y in (-6.12,6.12):
            block((0,y,8.15),(15.11,2.25,1.19),stone,.19,None,True)
            for i in range(4):
                block((0,y,9.12+i*.68),(13.14-i*3.1,2.1,.65),stone,.092,None,True)
            for s in [-1,1]:
                block((0,y+s*1.18,8.06),(14,.12,.25),brass)
                for i in range(13):
                    block(((i-6)*1.04,y+s*1.17,8.37),(.39,.14,.39),dark,.022,rot(.785,'Y'))
            block((0,y,9.78),(1.71,2.29,1.71),brass,.11,rot(.785,'Y'))
            block((0,y,9.78),(1.22,2.48,1.22),aqua,.09,rot(.785,'Y'))
    elif index==1:
        for y in [-5.5,5.5]:
            for i in range(4):
                x=(i-1.5)*7
                column(x,y,5.42)
                if i<3 and not (i==0 and y>0):
                    arch(x+3.5,y,5.71,3.52)
                    block((x+3.5,y,10),(7.05,2,.75),stone,.14,None,True)
                    block((x+3.5,y,10.43),(7.14,2.5,.25),brass)
                    for j in range(5):
                        block((x+1+j*1.25,y,10.91),(.85,1.64,.77),stone,.09)
        for s in [-1,1]:
            pipe((s*5,-3,.99),(s*5,2.8,1.26),.65,stone,.73,12,True)
    else:
        for i in range(12):
            a=tau*(i+.5)/12
            x,y=8.67*cos(a),8.67*sin(a)
            if i==4:
                pipe((x,y,.11),(x,y,2.62),.94,stone,.71,9,True)
                continue
            column(x,y,6.6)
            if i in (3,4):
                continue
            for j in range(3):
                h=a+(j+.5)*tau/36
                block((8.67*cos(h),8.67*sin(h),7.3),(2.12,1.59,.86),stone,.12,rot(h),True)
        ring((0,0,7.47),9.78,.108,brass,48)
        ring((0,0,7.28),9.78,.066,aqua,48)
        for s in [-1,1]:
            pipe((s*3.5,-2,1.26),(s*3.5,-2,9.4),.84,"476269",.18,6,True)
            ring((s*3.5,-2,5.6),1.31,.119,brass,32,rot(pi/2,'X'))
    finish(["Temple","Arcade","Rotunda"][index])

for i in range(3):
    ruins(i)

def alien(index):
    begin()
    M=rot([.22,.91,-.44][index],'Y')@rot([-.16,.19,-.38][index],'X')
    def at(x,y,h):
        return M@Vector((x,y,h))+Vector((0,-1,[1.17,1.41,1.8][index]))
    def radial(d,a,h):
        return at(d*cos(a),d*sin(a),h)
    for i in range(40):
        a=tau*(i+.5)/40
        if i in [[6,7,8,9,10],[13,14,15,16,17,18,19],[0,1,2,3,13,14,15,35,36,37,38,39]][index]:
            continue
        for geo in (g,wall):
            bands=[]
            for d,z,w,c in [(2.5,0,2.4,"735C86"),(4.7,.1,1.78,"8CA4C1"),(8.15,0,.91,"41516C"),(9.68,0,.24,"77799A")]:
                bands.append([geo.add(radial(d,a+u*.077,z+v*w),blend(c,dark,(i%3)*.14))
                              for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]])
            geo.shell(bands)
        P=M@rot(a)
        block(radial(9.52,a,.39),(.41,1.31,.14),"C39AFF" if i%4==0 else aqua,.04,P)
        block(radial(6.7,a,1.32),(2.7,.12,.11),dark,.02,P@rot(.224,'Y'))
        if i%2==0:
            block(radial(7.87,a,1.11),(.81,.8,.142),dark,.04,P)
            block(radial(7.87,a,1.19),(.4,.42,.09),"8AFFFC",.04,P)
    for j,(d,h,c) in enumerate([(3.2,2.3,dark),(2.97,2.52,aqua),(2.79,2.74,steel),(2.51,3.36,glass),(2.16,3.8,"206887"),(1.68,4.19,"4F91A0")]):
        pipe(at(0,0,h-.3),at(0,0,h+.23),d+.28,c,d,n=36,solid=True)
    for i in range(10):
        a=tau*i/10
        pipe(at(0,0,4.45),radial(3,a,2.73),.081,brass)
    for i in range(20):
        a=tau*i/20
        x,y=r.uniform(10.5,13)*cos(a),r.uniform(10.5,13)*sin(a)
        block((x,y,.18),(r.uniform(.43,1.3),r.uniform(1.16,3),.52),steel,.14,rot(a)@rot(.3,'X'))
        if i%2:
            coral(x,y,.35,.76)
    for i in range(5):
        a=.31*i
        pipe((-5+i*.88,6+a,.37),(-4+i*.52,6+a,1.31+.52*i),.4,"3F496B",.062,6)
    for i in range(18):
        a=i*2.399
        pos=radial(4.79,a,1.88)
        pipe(pos,radial(5.36,a,1.69),.118,brass)
    for i in range(9):
        x,y=r.uniform(-3.75,2),r.uniform(6.6,10.4)
        block((x,y,.13),(.67,2.48,.29),steel,.049,rot(i*.45)@rot(.26,"X"))
        pipe((x,y,.19),(x+.45,y+.23,.87),.151,aqua,.059,6)
    finish(["Impact","Rift","Saucer"][index])

for i in range(3):
    alien(i)

begin()
olive="606741"
sand="B1894A"
camo="3B4936"
block((0,0,1.66),(4.46,7.23,1.59),olive,.39,None,True)
block((0,-3.69,1.62),(4.49,1.1,1.66),olive,.11,rot(.4,'X'),True)
for s in (-1,1):
    x=2.22*s
    block((x,0,.96),(1.2,7.51,1.76),dark,.36,None,True)
    block((x,0,2.1),(1.44,8.33,.16),rust,.06)
    for i in range(6):
        y=(i-2.5)*1.24
        pipe((x,y,.94),(s*2.85,y,.94),.601,steel,n=20)
        ring((s*2.87,y,.94),.48,.088,oxide,22,rot(pi/2,'Y'))
        pipe((x,y,.94),(s*3,y,.94),.25,olive)
    for i in range(28):
        for z in [.08,1.77]:
            block((x,(i-13.5)*.298,z),(1.29,.256,.18),steel if i%4 else rust)
    for i in range(5):
        block((s*2.2,(i-2)*1.5,2.2),(1.37,1.45,.31),olive if i%2 else camo)
    coral(2.94*s,2.7,.1,1.52)
    pipe((s*1.52,-4.24,2.14),(s*1.52,-4.56,2.14),.241,dark)
    pipe((s*1.52,-4.56,2.14),(s*1.52,-4.59,2.14),.194,bone)
pipe((0,0,2.26),(0,0,2.85),1.96,dark,1.88,18,True)
block((0,.09,3.22),(3.96,4.36,1.37),olive,.41,rot(.17),True)
for s in [-1,1]:
    for j in range(4):
        block((s*1.947-.145*(j-1),j-.98,3.31),(.26,.9,.72),camo if j%2 else sand,.08,rot(.17))
pipe((.3,-1.7,3.31),(1.4,-7.97,4.02),.305,olive,.196,16,True)
pipe((1.36,-7.66,3.98),(1.5,-8.51,4.06),.32,oxide,n=16)
pipe((1.5,-8.51,4.06),(1.51,-8.55,4.06),.21,dark,n=16)
ring((-.69,.14,3.93),.692,.121,brass)
pipe((-.69,.14,3.91),(-.69,.14,3.97),.62,dark)
pipe((-.69,.72,4.52),(-.69,.91,4.52),.68,olive)
pipe((1.13,.77,3.36),(1.78,1.63,6.11),.041,dark,.026)
for s in [-1,1]:
    for end in [-1,1]:
        for i in range(6):
            a=pi*(i+.5)/6
            block((2.22*s,end*(3.74+.69*sin(a)),.936+.851*cos(a)),(1.29,.418,.173),steel,.026,rot(-a*end,'X'))
    pipe((1.36*s,-3.84,2.16),(1.36*s,-3.99,2.16),.198,steel)
    for j in range(7):
        block((1.17*s,2.64+j*.127,2.48),(1.51,.062,.083),dark)
    for j in range(3):
        pipe((1.54*s,3+j*.31,2.69),(2.65*s,3+j*.31,2.69),.147,oxide)
finish("Tank")

begin()
g.ball((0,-1.46,2.28),(2.09,3.38,1.9),olive,24,13)
pipe((0,-3.41,2.31),(0,1.41,2.31),1.84,dark,1.79,16,True)
g.ball((0,-3.01,2.67),(1.895,2.32,1.46),glass,24,11)
for s in (-1,1):
    pipe((s*.18,-5.24,1.96),(s*.18,-4.56,3.92),.09,olive)
    pipe((s*.18,-4.56,3.92),(s*1.79,-3.8,3.42),.095,olive)
    pipe((s*1.79,-3.8,3.42),(s*1.68,-4.15,1.91),.104,olive)
    pipe((s*.18,-5.24,1.96),(s*1.68,-4.15,1.91),.09,sand)
    block((s*1.96,-.96,2.47),(.26,2.69,2.42),camo,.15,None,True)
    block((s*2.09,-1.27,2.85),(.12,1.51,1.11),glass)
    block((s*2.07,-.19,2.81),(.13,.41,1.09),sand)
    pipe((s*.85,-1.83,4.18),(s*.85,1.41,4.18),.58,camo,.43,16)
    pipe((s*.85,-1.84,4.18),(s*.85,-2,4.18),.48,dark,n=16)
    ring((s*.85,-2,4.18),.45,.052,oxide,20,rot(pi/2,'X'))
    for y in (-2.4,.74):
        pipe((s*1.1,y,1.25),(s*1.9,y,.26),.125,steel)
    pipe((s*1.9,-3.5,.21),(s*1.9,1.85,.21),.151,rust)
    pipe((s*1.9,-3.5,.21),(s*1.9,-4,.71),.151,rust)
    block((s*2.39,.14,2),(2.61,1.39,.23),olive,.085,rot(s*.12,'Y'),True)
    coral(s*2.31,-1.95,.1,.79)
pipe((0,.27,2.37),(0,9.23,3.65),1.35,olive,.36,16,True)
for j in range(3):
    pipe((0,6.3+j*.62,3.23+j*.089),(0,6.56+j*.62,3.27+j*.089),.733-j*.061,sand,n=16)
block((0,9.29,4.59),(.39,1.5,3.61),camo,.15,rot(-.34,'X'),True)
block((0,7.09,3.59),(4.75,1.03,.22),olive)
pipe((0,9.81,5.51),(.77,9.81,5.51),.21,brass)
for k in range(4):
    a=k*pi/2+.24
    block((.79,9.81+cos(a)*.78,5.51+sin(a)*.78),(.11,1.57,.22),steel,.02,rot(a,'X'))
    b=k*pi/2+.37
    d=2.45 if k==1 else 4.65
    block((d*cos(b),-1+d*sin(b),5.56),(.22+d*2,.52,.133),dark,.055,rot(b),True)
    block((d*1.9*cos(b),-1+d*1.9*sin(b),5.56),(.45,.54,.144),brass,.05,rot(b))
pipe((0,-1,3.86),(0,-1,5.67),.36,steel,.23,14,True)
g.ball((0,-1,5.7),(.66,.66,.29),rust)
for s in [-1,1]:
    pipe((s*1.71,-4.22,1.91),(s*.14,-5.23,1.91),.089,olive)
    pipe((0,-1.05,5.53),(s*1.17,-.6,4.28),.077,steel)
    for j in range(7):
        block((s*2.13,-1.94+.344*j,1.56),(.075,.2,.11),sand)
    pipe((s*.57,-4.26,1.43),(s*.57,-4.75,1.43),.213,olive)
    pipe((s*.57,-4.75,1.43),(s*.57,-4.79,1.43),.128,bone)
    for k in range(8):
        ring((s*.85,.27+.115*k,4.18),.517,.029,steel,16,rot(pi/2,"X"))
    for j in range(3):
        pipe((s*(2.15+.36*j),-.85,1.61),(s*(2.15+.36*j),1.01,1.61),.153,steel)
finish("Helicopter")

begin()
g.ball((0,0,2.56),(2.74,5.12,2.36),olive,28,16)
pipe((0,-3.05,2.56),(0,3.12,2.56),2.29,dark,n=20,solid=True)
for j,y in enumerate([-3.26,-1.48,.78,2.92]):
    d=(1-(y/5.12)**2)**.5
    ring((0,y,2.56),2.63*d,.14,oxide if j%2 else steel,28,rot(pi/2,'X'))
g.ball((0,-4.03,2.55),(1.74,1.57,1.65),glass,24,12)
ring((0,-4.52,2.56),1.65,.18,brass,28,rot(pi/2,'X'))
for i in range(14):
    a=tau*i/14
    pipe((1.67*cos(a),-4.62,2.56+1.67*sin(a)),(1.67*cos(a),-4.77,2.56+1.67*sin(a)),.068,dark,n=6)
block((0,.71,5.63),(2.31,3.39,2.76),camo,.46,None,True)
block((0,.71,6.44),(2.36,3.44,.38),sand)
for i in range(4):
    block(((i-1.5)*.47,-1.03,5.91),(.32,.23,.46),glass)
pipe((0,1.17,6.79),(0,1.17,8.36),.211,steel)
pipe((0,1.17,8.16),(0,.22,8.16),.219,steel)
for s in [-1,1]:
    pipe((s*2,-2.36,1.5),(s*2,3.13,1.5),.67,camo,n=20,solid=True)
    ring((s*2,-2.38,1.5),.62,.092,rust,20,rot(pi/2,'X'))
    block((s*2.8,1.27,2.68),(3.96,1.72,.24),olive,.14,None,True)
    pipe((s*1.88,-3.79,.31),(s*1.88,3.61,.31),.25,rust)
    for i in range(3):
        y=(i-1)*1.68
        pipe((2.26*s,y,2.86),(2.74*s,y,2.86),.42,glass,n=18)
        ring((2.77*s,y,2.86),.39,.061,brass,18,rot(pi/2,'Y'))
    coral(s*2.22,-2.42,.09,1.2)
pipe((0,3.37,2.56),(0,5.91,2.56),1.33,steel,.43,16,True)
ring((0,5.91,2.56),1.42,.18,oxide,22,rot(pi/2,'X'))
for i in range(5):
    a=tau*i/5
    block((.83*cos(a),5.84,2.56+.83*sin(a)),(1.23,.22,.46),brass,.08,rot(-a,'Y'))
for s in [-1,1]:
    for y in (-2.77,.4,2.64):
        pipe((s*1.88,y,.28),(s*1.43,y,1.78),.126,steel)
    pipe((s*.78,4.27,2.56),(s*1.48,5.91,2.56),.114,steel)
    block((s*1.16,.71,5.91),(.052,2.53,.39),glass)
    for j in range(6):
        block((s*1.21,.71+(j-2.5)*.49,5.91),(.065,.083,.423),rust)
finish("Submarine")


begin()
for j in range(4):
    x=(j%2-.5)*.51
    z=.148+(j//2)*.267
    block((x,0,z),(.493,1.53,.237),["B46235","D69849","904724","B67241"][j],.021)
    for k in range(3):
        pipe((x+(k-1)*.117,.765,z),(x+(k-1)*.117,.776,z),.027,oxide,n=6)
for s in [-1,1]:
    block((0,s*.47,.278),(1.047,.139,.569),brass,.012)
    block((0,s*.47,.29),(1.061,.071,.584),dark,.01)
finish("Timber",False)

begin()
for j in range(3):
    block((0,0,.118+j*.167),(1.47,.85,.155),steel if j!=1 else rust,.038,rot(.073*j))
for s in [-1,1]:
    block((s*.44,0,.294),(.129,.96,.58),brass)
    block((s*.44,0,.31),(.051,.97,.611),dark)
    pipe((-.79,s*.166,.73),(.73,s*.166,.73),.14,steel,n=12)
    ring((.73,s*.166,.73),.134,.028,bone,14,rot(pi/2,'Y'))
finish("Scrap",False)

begin()
for j in range(10):
    a=j*2.39
    x,y=cos(a),sin(a)
    h=2.1-.133*j
    p=Vector((x*j*.067,y*j*.067,0))
    q=p+Vector((x*.58,y*.58,h))
    g.tube(p,q,.217,"6446B1",.199,5,smooth=False,end_color="87FFF6")
    g.tube(q,q+Vector((x*.09,y*.09,.36)),.2,"66FAF8",.009,5,smooth=False,end_color="FFFFFF")
finish("Shard",False)

begin()
for i in range(13):
    a=tau*i/13
    x,y=cos(a),sin(a)
    p=(x*.66,y*.66,.45)
    q=(x*1.41,y*1.41,.84+.5*(i%2))
    pipe((0,0,.15),p,.17,"590942",.28)
    pipe(p,q,.29,"B01443",.065)
    pipe(q,(x*1.55,y*1.55,q[2]+.38),.093,"FF4B62",.003)
    for j in range(3):
        u=.63+.23*j
        pipe((x*u,y*u,.4+.14*j),(x*u,y*u,1.14+.14*j),.112,"F97F27",.004,6)
    g.ball((x*.48,y*.48,.86),(.14,.14,.22),"CAFF32",7,5)
g.ball((0,0,.97),(.43,.43,.65),"DB183D",16,9)
for i in range(7):
    a=tau*i/7
    pipe((0,0,.93),(.43*cos(a),.43*sin(a),2.02),.154,"991447",.022)
    g.ball((.43*cos(a),.43*sin(a),2.02),(.151,.151,.22),"C3FF2D")
finish("Thorn",False)

begin()
block((0,0,.358),(1.27,.91,.72),dark,.125)
for x in [-.48,.48]:
    block((x,0,.366),(.138,.97,.754),"EB8029",.051)
block((0,0,.73),(.758,.66,.106),steel)
block((0,0,.798),(.654,.51,.041),aqua)
for k in range(5):
    block((-.063,0,.84),(.386-.043*(k%3),.01,.021),glass,.003,rot(k*.33))
for s in [-1,1]:
    block((0,.452*s,.38),(1.22,.04,.113),aqua,.01)
    pipe((s*.42,0,.7),(s*.42,0,1.05),.038,steel)
    pipe((s*.42,0,1.04),(s*.42,0,1.36),.035,aqua)
finish("Cipher",False)

for index,name in enumerate(["Field","Boost","Air"]):
    begin()
    block((0,0,0),(1.19,1.02,.37),dark,.083)
    for s in (-1,1):
        block((0,s*.42,.16),(1.29,.138,.26),steel)
        for x in (-.51,.51):
            pipe((x,s*.42,.26),(x,s*.42,.327),.057,brass,n=6)
    if index==0:
        pipe((0,0,.19),(0,0,.83),.31,steel,.23,n=18)
        for i in range(4):
            ring((0,0,.31+i*.154),.59-.067*i,.069,brass,24)
            ring((0,0,.305+i*.154),.511-.067*i,.029,aqua,24)
        g.ball((0,0,.85),(.205,.205,.164),aqua)
    if index==1:
        for s in [-1,1]:
            x=.315*s
            pipe((x,-.69,.42),(x,.66,.42),.289,steel,n=24)
            pipe((x,.65,.42),(x,1.01,.42),.27,dark,.172,n=18)
            for i in range(4):
                ring((x,.387-i*.195,.42),.297,.043,brass,22,rot(pi/2,'X'))
            pipe((x,1.02,.42),(x,1.046,.42),.116,aqua,n=18)
    if index==2:
        for i in range(3):
            x=(i-1)*.38
            pipe((x,-.527,.36),(x,.53,.36),.178,"ACD5CC",n=18)
            for y in [-.5,.51]:
                g.ball((x,y,.36),(.173,.121,.173),steel)
                ring((x,y*.68,.36),.176,.031,brass,22,rot(pi/2,'X'))
            ring((x,0,.36),.178,.046,aqua,22,rot(pi/2,'X'))
    finish(name,False,"Modules")
