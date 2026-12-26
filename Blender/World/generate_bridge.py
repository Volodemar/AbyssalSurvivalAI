import sys
from pathlib import Path
from math import sin, cos, tau, pi
from mathutils import Matrix

sys.path.insert(0,str(Path(__file__).parent))
from geometry import Geometry, export_static, reset

reset()
g=Geometry()
steel="44515A"
edge="849098"
dark="1C242E"
black="080E14"
bone="E6E7D2"
safety="E9891A"
lights=["39FFC7","FFBB21","EE4127","4EBEFF","C4EBF3"]

def slab(x,z,w,h,y,t,c,r=.004):
    g.box((x,y,z),(w,t,h),c,r)

def bolt(x,z,y,r=.011):
    g.tube((x,y,z),(x,y+.006,z),r*1.35,black,n=9)
    g.tube((x,y+.006,z),(x,y+.01,z),r,edge,n=6,smooth=False)
    slab(x,z,r*1.63,.003,y+.011,.002,dark,.001)

def panel(x,z,w,h,y,c=steel):
    slab(x,z,w,h,y-.04,.071,black,.012)
    slab(x,z,w-.016,h-.014,y-.01,.02,c,.007)
    for i in [-1,1]:
        for j in [-1,1]:
            bolt(x+i*(w*.5-.035),z+j*(h*.5-.035),y)

def toggle(x,z,y,i):
    g.tube((x,y,z),(x,y+.015,z),.026,black,n=12)
    g.tube((x,y+.013,z),(x,y+.024,z),.021,edge,n=6,smooth=False)
    h=.031 if i%3==0 else -.031
    g.tube((x,y+.022,z),(x,y+.069,z+h),.009,"BAAEA0",.013,n=8)
    g.ball((x,y+.069,z+h),(.014,.019,.014),safety if i%5==1 else bone,8,4)

def lamp(x,z,y,c,w=.04,h=.022):
    slab(x,z,w+.014,h+.013,y+.004,.014,black,.003)
    slab(x,z,w,h,y+.015,.014,c,.004)

def bezel(x,z,r,y):
    for k,(ratio,c) in enumerate([(1,black),(.92,edge),(.88,dark),(.82,black)]):
        g.tube((x,y+k*.009,z),(x,y+k*.009+.011,z),r*ratio,c,n=48)
    for i in range(-16,17):
        a=i*.15
        k= .55 if i%4==0 else .69
        g.tube((x+sin(a)*r*k,y+.04,z+cos(a)*r*k),(x+sin(a)*r*.78,y+.04,z+cos(a)*r*.78),
               r*(.021 if i%4==0 else .009),"FC4D31" if i>11 else bone,n=5)
    g.tube((x,y+.041,z),(x,y+.062,z),r*.093,edge,n=16)

for s in [-1,1]:
    x=s*1.48
    panel(x,0,1.34,.425,-1.24,dark)
    panel(s*1.16,0,.618,.363,-1.207)
    for i in range(6):
        u=s*(.956+i*.082)
        lamp(u,.081,-1.207,lights[(i+(3 if s>0 else 0))%5] if i!=2 else dark)
        toggle(u,-.018,-1.207,i)
        slab(u,-.113,.047,.01,-1.205,.008,bone,.001)
    for i in range(4):
        for j in range(3):
            u=s*(1.576+.095*i)
            v=.102-j*.102
            slab(u,v,.087,.09,-1.228,.032,black)
            slab(u,v,.062,.063,-1.194,.047,[edge,"872F25","B25E16","246175"][(i*j+1)%4])
            lamp(u,v,-1.169,lights[(i+j)%5] if (i+j)%3 else dark,.043,.012)
    for i in range(6):
        slab(2.03*s,.105-i*.041,.12,.02,-1.23,.024,black)
    panel(s*1.382,.778,.897,.127,-1.705)
    for j in range(12):
        lamp(s*(1.024+.065*j),.778,-1.699,lights[j%4] if j%5==0 else black,.037,.036)
    for i in range(2):
        x=s*(1.111+i*.517)
        slab(x,.709,.068,.107,-1.764,.091,black,.012)
    for i in range(3):
        x=s*(1.96-.098*i)
        g.tube((x,-1.55,-.155),(x,-1.55,.208),.029,black,n=12)
        for z in (-.039,.176):
            g.tube((x,-1.55,z),(x,-1.55,z+.033),.035,edge,n=12)
    for j in range(2):
        y=.579
        z=.84+.102*j
        x=s*(1.778-.12*j)
        g.tube((x,y,z),(x,-1.96,z),.033,steel if j else "A7622B",n=12)
        for k in range(5):
            cy=y-.528*k
            g.tube((x,cy,z),(x,cy-.076,z),.044,black,n=12)
            g.tube((x,cy-.019,z),(x,cy-.045,z),.047,edge,n=12)
        for end in (.58,-1.95):
            g.tube((x,end-.040,z),(x,end+.04,z),.05,dark,n=8)
            g.tube((x,end,z),(x,end,z-.134),.036,steel,n=12)
    g.box((s*1.732,.565,.782),(.208,.091,.143),steel,.009,Matrix.Rotation(s*.677,3,'Y'))
    g.box((s*1.72,-1.931,.766),(.226,.102,.107),dark,.01)
    for y in (.525,-.91):
        g.box((s*1.922,y,-.021),(.118,.074,1.077),steel,.013)
        for z in (-.46,-.25,.211,.432):
            g.tube((1.872*s,y,z),(1.848*s,y,z),.028,edge,n=6,smooth=False)
    for layer,(x,r,c) in enumerate([(1.886,.154,dark),(1.833,.11,black),(1.796,.066,"90EFFF")]):
        g.box((s*x,-.23,.633),(.068,1.41-.089*layer,r),c,.012,Matrix.Rotation(s*.474,3,'Y'))
    for i in range(6):
        g.box((s*1.794,.401-i*.251,.634),(.092,.025,.126),steel,.006,Matrix.Rotation(s*.474,3,'Y'))
    for y in (-.591,-1.435):
        g.tube((s*1.491,y,1.046),(s*1.831,y,.759),.047,steel,n=8)
        g.box((s*1.492,y,1.035),(.156,.109,.114),dark,.017)
        g.box((s*1.811,y,.766),(.12,.122,.114),black,.017)
    for j in range(10):
        g.box((s*(.203+.043*j),-.878,-.308),(.021,.116,.01),safety if j%4 else black,.002,Matrix.Rotation(.33,3,'Z'))
    for i in range(2):
        g.box((s*.32,-1.112,-.304+i*.021),(.39-.028*i,.532-.028*i,.03),steel if not i else black,.008)
    for i in range(6):
        g.box((s*.48,-.948-i*.063,-.259),(.035,.009,.006),bone,.002)
    for u in (-.162,.162):
        g.tube((s*.32+u,-.886,-.274),(s*.32+u,-.886,-.26),.017,edge,n=6)
    for j in range(3):
        g.tube((s*.32,-1.11,-.277+j*.028),(s*.32,-1.11,-.255+j*.028),.154-j*.011,dark if j%2 else steel,n=24)
    panel(s*.726,-.138,.325,.396,-1.393,steel)
    for j in range(4):
        lamp(s*.727,-.12-j*.048,-1.384,lights[j],.18,.018)
panel(0,-.196,.507,.255,-1.369,dark)
for j in range(2):
    for i in range(7):
        lamp(-.15+i*.05,-.163-j*.066,-1.359,lights[j] if i<5 else dark,.022,.031)
panel(0,.044,.553,.556,-1.654,steel)
for j in range(2):
    panel(0,.171-.251*j,.49,.217,-1.63,dark)
    for i in range(5):
        slab(0,.239-.251*j-.034*i,.36,.017,-1.62,.023,black)
for s in [-1,1]:
    u=(.836 if s>0 else .978)*s
    station=-1.054 if s>0 else -1.171
    g.box((u,station,-.302),(.58,.41,.069),black,.013)
    g.box((u,station,-.26),(.562,.396,.023),steel,.009)
    for side in (-1,1):
        for end in (-1,1):
            g.tube((u+.246*side,station+.151*end,-.253),(u+.246*side,station+.151*end,-.237),.014,black,n=6)
    if s>0:
        g.box((u,station,-.246),(.409,.321,.016),dark,.009)
        for k in range(8):
            x=u+.045*(k-3.5)
            g.box((x,-1.054,-.232),(.024,.227,.026),black,.004)
            g.box((x,-1.034,-.213),(.016,.143,.014),edge,.003)
        for k in range(3):
            g.tube((u-.17,-.94-k*.12,-.196),(u+.17,-.94-k*.12,-.196),.008,steel,n=8)
    else:
        g.tube((u,station,-.259),(u,station,-.218),.174,dark,n=32)
        g.tube((u,station,-.226),(u,station,-.21),.154,edge,n=32)
        for i in range(7):
            g.box((u+.061*(i-3),station,-.241),(.031,.271,.016),safety if i%2 else dark,.003,Matrix.Rotation(-.4,3,'Z'))
g.object("Bridge")

g=Geometry()
panel(0,0,.58,.635,.056,dark)
bezel(0,.035,.243,.069)
for i in range(4):
    lamp(-.133+.088*i,-.236,.058,lights[(i+2)%5],.056,.023)
g.object("Meter")

g=Geometry()
panel(0,0,.658,.663,.015,dark)
for i in range(2):
    x=-.145+.29*i
    panel(x,.102,.276,.361,.037,steel)
    for j in range(8):
        lamp(x,.236-j*.036,.039,lights[2 if j==0 else i] if j>i+1 else dark,.153,.015)
    for j in range(3):
        toggle(x+(j-1)*.079,-.174,.02,i+j)
    slab(x,-.248,.184,.011,.036,.011,edge)
g.object("Buses")

g=Geometry()
slab(0,0,.916,1.176,-.068,.142,black,.021)
slab(0,0,.894,1.151,-.025,.089,steel,.016)
for side in [-1,1]:
    slab(.404*side,0,.05,1.07,.041,.045,dark,.008)
    for j in range(5):
        bolt(.404*side,.473-.236*j,.066,.015)
    slab(0,side*.524,.737,.055,.039,.025,black,.003)
    for j in range(13):
        slab((j-6)*.052,side*.524,.036,.012,.054,.008,edge if j%4 else safety,.002)
panel(0,0,.786,1.027,.027,dark)
for j in range(3):
    panel(0,.338-j*.335,.733,.31,.043,steel)
    for k in range(7):
        toggle(-.25+k*.083,.307-j*.335,.048,k*j)
        slab(-.25+k*.083,.232-j*.335,.048,.009,.05,.009,bone,.002)
        lamp(-.25+k*.083,.416-j*.335,.049,lights[(j+k)%5] if k%4 else black)
g.object('Fuseboard')

g=Geometry()
g.tube((0,0,-.042),(0,0,.171),.014,'FF5322',.003,8)
g.tube((0,-.006,0),(0,.008,0),.017,bone,n=16)
g.object('Pointer')

g=Geometry()
panel(0,0,.636,.289,.111,steel)
slab(0,0,.527,.207,.113,.035,black)
for s in (-1,1):
    for i in range(3):
        slab(.282*s,.031*(i-1),.027,.007,.117,.012,bone)
g.object('Keyframe')
export_static('Bridge','Modules')
