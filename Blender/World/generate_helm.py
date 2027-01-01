import sys
from pathlib import Path
from math import atan2, hypot
from mathutils import Matrix

sys.path.insert(0,str(Path(__file__).resolve().parent))
from geometry import Geometry, reset, export_static

dark, frame, black, steel = '1B303C','526671','081922','A0B1B6'
ice, ivory, amber = '55FFE2','E9F9EF','FF9C32'

def box(x,y,z,w,d,h,tint,r=.004):
    g.box((-x,-z,y),(w,h,d),tint,r)

def bolt(x,y,z,r=.012):
    g.tube((-x,-z,y),(-x,-z,y+.004),r,black,n=12)
    g.tube((-x,-z,y+.004),(-x,-z,y+.008),r*.78,steel,n=6)
    box(x,y+.008,z,r,.002,.003,black,.0004)

def stroke(x,z,y,d,size,c):
    for a,b in zip(d,d[1:]):
        xx,zz=(b[0]-a[0])*size,(b[1]-a[1])*size
        p=(-x-(a[0]+b[0])*size*.5,-z-(a[1]+b[1])*size*.5,y)
        g.box(p,(hypot(xx,zz)+.005,.009,.002),c,.0004,Matrix.Rotation(atan2(zz,xx),3,'Z'))

letters={'A':[(-1,-1.2),(0,1.2),(1,-1.2)],'W':[(-1.16,1.2),(-.66,-1.2),(0,.2),(.66,-1.2),(1.16,1.2)],
         'D':[(-.84,-1.2),(-.84,1.2),(.24,1.2),(.9,.53),(.9,-.53),(.24,-1.2),(-.84,-1.2)],
         'S':[(.83,1.12),(-.54,1.12),(-.88,.8),(-.88,.32),(-.54,0),(.54,0),(.88,-.32),(.88,-.8),(.54,-1.12),(-.83,-1.12)]}
keys=[('W',0,.069),('A',-.134,-.06),('S',0,-.06),('D',.134,-.06)]
reset()
g=Geometry()
box(0,-.039,0,.526,.094,.36,dark,.013)
box(0,.01,0,.53,.024,.37,frame,.009)
box(0,.023,0,.47,.008,.328,black)
for s in (-1,1):
    for t in (-1,1):
        bolt(s*.249,.022,t*.158)
        box(s*.194,.028,t*.147,.062,.004,.006,ice)
        box(s*.222,.028,t*.123,.006,.004,.05,ice)
    for k in range(5):
        box(s*.247,.022,.068-.033*k,.021,.005,.012,amber if k<2 else dark)
for k,x,z in keys:
    box(x,.029,z,.109,.008,.107,frame)
    box(x,.034,z,.097,.005,.095,dark)
    stroke(x,z,.038,letters[k],.019,'76A8AE')
    if k=='A': stroke(x,z,.038,[(-.65,-.4),(.65,-.4)],.019,'76A8AE')
g.object('HelmBase')
export_static('HelmBase','Modules')
reset()
g=Geometry()
box(0,.049,0,.451,.023,.303,frame,.01)
box(0,.062,0,.432,.011,.289,dark)
for s in (-1,1):
    box(.148*s,.069,.086,.093,.003,.026,black)
    for i in range(4):
        box(s*(.119+i*.019),.073,.086,.012,.005,.012,ice if i<3 else amber)
    for i in range(3):
        box(.145*s,.069,.047-i*.014,.102,.004,.006,steel)
for k,x,z in keys:
    box(x,.073,z,.124,.014,.122,black)
    box(x,.084,z,.114,.014,.111,ice if k!='S' else amber)
    box(x,.103,z,.113,.034,.112,'245064' if k!='S' else 'A34A22',.009)
    box(x,.121,z,.088,.004,.091,dark)
    stroke(x,z,.125,letters[k],.024,ivory)
    if k=='A': stroke(x,z,.125,[(-.65,-.4),(.65,-.4)],.024,ivory)
g.object('HelmModule')
export_static('HelmModule','Modules')
