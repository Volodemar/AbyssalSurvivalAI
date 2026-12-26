import sys
from pathlib import Path
from math import cos, sin, tau, pi
from mathutils import Vector, Matrix

sys.path.insert(0, str(Path(__file__).parent))
from geometry import Geometry, export_static, reset, blend

reset()
g = Geometry()
black = "101921"
rubber = "202F3A"
weave = "334653"
seam = "4A6170"
paint = "E97920"
gold = "EFAB47"
metal = "85989D"
rim = "CBD5CA"
cream = "E2E4D3"
lamp = "41FFBC"


def box(x, y, z, w, d, h, color, angle=0, edge=.01):
    g.box((x,y,z), (w,d,h), color, edge, Matrix.Rotation(angle, 3, 'Y'))


def button(x, y, z, r, color, depth=.01, n=20):
    g.tube((x,y,z), (x,y+depth,z), r, color, n=n)


def section(rows, color, n=24):
    bands = []
    for x,y,z,w,d in rows:
        bands.append([g.add((x+w*cos(i*tau/n), y+d*sin(i*tau/n), z), color) for i in range(n)])
    g.shell(bands, True)


def hose(path, radius, color, ribbed=False):
    points = [Vector(p) for p in path]
    for i in range(len(points)-1):
        a,b = points[i:i+2]
        g.tube(a,b,radius,color,n=12)
        g.ball(a,(radius,)*3,color,12,5)
        if ribbed:
            count = max(1,round((b-a).length/.012))
            for j in range(count):
                g.tube(a.lerp(b,j/count),a.lerp(b,(j+.36)/count),radius*1.14,seam,n=12)


for side in [-1,1]:
    x = side*.205
    box(x,-.164,.32,.045,.044,.78,weave)
    box(x,-.138,.32,.018,.02,.69,metal)
    box(x,-.167,.75,.084,.085,.18,rubber)
    g.tube((x,-.15,.84),(side*.184,-.055,1.016),.021,metal,n=12)
    seat = (.348*x-.325)/.865
    g.tube((x,-.154,.775),(x,seat,.825),.026,metal,n=14)
    g.tube((x,seat,.825),(x,seat+.044,.825),.044,rubber,n=16)
    g.tube((x,seat+.043,.825),(x,seat+.055,.825),.038,gold,n=16)
    box(x,-.079,.545,.062,.157,.069,black)
    button(x,.005,.546,.018,gold)
    box(x,-.158,-.074,.095,.082,.134,rubber)
g.tube((-.24,-.05,1.02),(.24,-.05,1.02),.026,metal,n=16)
for j in range(7):
    box(-.149+j*.05,-.012,1.023,.022,.021,.041,paint if j%2==0 else black,-.28)
box(0,-.119,.42,.487,.042,.118,metal)
box(0,-.132,.025,.493,.05,.083,rubber)
box(0,-.083,1.09,.432,.078,.115,black)
box(0,-.036,1.09,.389,.023,.091,weave)
for s in [-1,1]:
    box(.18*s,-.022,1.09,.011,.01,.062,lamp)
    button(s*.21,-.135,.045,.014,metal)
g.object("SuitRack")

g = Geometry()
section([(0,0,-.16,.145,.091),(0,0,-.112,.196,.117),(0,0,.005,.178,.114),
         (0,0,.119,.162,.109),(0,0,.225,.194,.122),(0,0,.313,.208,.135),
         (0,0,.425,.232,.141),(0,0,.493,.221,.112),(0,0,.538,.166,.099),
         (0,0,.547,.126,.091)],weave)
box(0,-.084,.28,.352,.09,.511,black,edge=.035)
for i in range(4):
    z=.078+i*.037
    section([(0,0,z,.176+i*.003,.114+i*.003),(0,0,z+.009,.179+i*.003,.119+i*.003),
             (0,0,z+.022,.173+i*.003,.116+i*.003)],rubber)
section([(0,0,.407,.233,.145),(0,0,.485,.237,.135),(0,0,.554,.165,.113)],paint)
section([(0,0,.415,.238,.149),(0,0,.442,.242,.149)],cream)
section([(0,0,.003,.195,.134),(0,0,.074,.192,.132)],black)
box(0,.14,.04,.143,.032,.066,metal)
box(0,.159,.04,.105,.018,.041,black)
box(0,.17,.04,.049,.008,.03,paint)
for s in [-1,1]:
    box(s*.138,.108,.02,.1,.063,.133,rubber)
    box(s*.138,.142,.054,.096,.018,.045,seam)
    box(s*.138,.154,.04,.024,.016,.034,metal)
    box(s*.146,.121,.339,.062,.056,.387,black,-s*.145)
    box(s*.149,.154,.351,.035,.01,.361,"957649",-s*.145)
    box(s*.158,.169,.409,.068,.018,.081,metal,-s*.145)
    for k in [-1,1]:
        box(s*.158,.18,.406+k*.017,.04,.01,.012,black,-s*.145)
    box(s*.138,.159,.185,.049,.029,.056,metal)
    box(s*.138,.178,.186,.027,.02,.033,black)
    x=s*.112
    section([(x,.008,-.064,.094,.106),(x,0,-.154,.103,.101),(x,0,-.265,.088,.091),
             (x*1.04,.02,-.381,.077,.081),(x*1.04,.022,-.45,.077,.079),
             (x*1.06,0,-.529,.081,.094),(x*1.08,-.01,-.654,.072,.077),(x*1.09,0,-.805,.062,.062)],rubber)
    box(s*.126,.076,-.206,.143,.047,.212,weave,edge=.022)
    box(s*.126,.102,-.135,.128,.021,.048,paint)
    box(s*.126,.108,-.163,.031,.011,.043,black)
    for z in [-.344,-.379,-.503,-.543]:
        g.tube((x*1.05,.014,z),(x*1.05,.014,z+.017),.087,black,n=16)
    box(x*1.05,.098,-.423,.134,.057,.183,black,edge=.038)
    box(x*1.05,.126,-.423,.114,.021,.15,seam,edge=.026)
    for k in range(4):
        box(x*1.05,.142,-.467+k*.028,.081,.012,.008,black)
    box(x*1.08,.068,-.624,.097,.027,.131,weave)
    for k,c in enumerate([paint,rim,rubber]):
        g.tube((x*1.09,0,-.756+k*.03),(x*1.09,0,-.728+k*.03),.079,c,n=18)
    section([(x*1.09,0,-.75,.084,.085),(x*1.09,.01,-.811,.092,.097),
             (x*1.09,.045,-.874,.096,.147),(x*1.09,.053,-.922,.097,.159)],black,18)
    box(x*1.09,.055,-.924,.192,.322,.054,rubber,edge=.026)
    box(x*1.09,.158,-.877,.166,.115,.076,weave,edge=.022)
    for k in range(6):
        box(x*1.09,-.063+k*.048,-.955,.178,.024,.013,black)
    section([(s*.251,-.002,.469,.074,.089),(s*.254,0,.392,.094,.095),
             (s*.262,.011,.306,.078,.078),(s*.284,.015,.214,.067,.067),
             (s*.291,.015,.142,.061,.061),(s*.28,.045,.047,.064,.071),
             (s*.261,.083,-.052,.054,.055)],weave)
    g.ball((s*.233,.016,.454),(.108,.113,.087),paint,20,10)
    for z,r,c in [(.364,.091,black),(.331,.088,cream),(.302,.083,paint),(.187,.077,rubber),
                  (.149,.075,black),(.115,.073,rubber),(.083,.074,black)]:
        xx=s*(.26 if z>.27 else .286)
        y=.014 if z>.27 else .029
        g.tube((xx,y,z),(xx,y,z+.023),r,c,n=18)
    box(s*.277,.098,.029,.091,.032,.132,rubber,-s*.15)
    for k,c in enumerate([black,paint,metal,black]):
        g.tube((s*.261,.086,-.086+k*.017),(s*.261,.086,-.07+k*.017),.064,c,n=16)
    g.ball((s*.257,.097,-.138),(.052,.054,.079),black)
    for k in range(4):
        xx=s*(.222+.023*k)
        zz=-.245+abs(k-1)*.012
        g.tube((xx,.102,-.161),(xx,.119,zz),.014,rubber,tip=.01,n=9)
        g.ball((xx,.119,zz),(.01,.012,.013),rubber)
    g.tube((s*.223,.112,-.119),(s*.196,.159,-.173),.018,black,tip=.014)
    for j in range(3):
        box(s*.256,.148,-.111-.016*j,.068,.008,.007,seam)
box(0,.149,.298,.205,.068,.194,black,edge=.022)
box(0,.187,.3,.186,.019,.17,metal)
box(0,.2,.3,.163,.012,.145,rubber)
button(.026,.206,.311,.052,black)
button(.026,.219,.311,.045,rim)
button(.026,.232,.311,.039,"0A2330")
box(.036,.246,.321,.004,.004,.044,lamp,.7)
for j in range(3):
    box(-.049,.212,.268+j*.033,.023,.009,.017,[paint,cream,lamp][j])
for z,r,h,c in [(.54,.154,.034,black),(.572,.171,.023,metal),(.595,.176,.022,gold),(.617,.162,.027,black)]:
    g.tube((0,0,z),(0,0,z+h),r,c,n=36)
g.ball((0,0,.773),(.195,.183,.193),paint,36,19)
g.ball((0,-.012,.799),(.185,.174,.179),cream,32,18)
for s in [-1,1]:
    g.tube((s*.162,0,.75),(s*.214,0,.75),.079,rubber,n=24)
    g.tube((s*.212,0,.75),(s*.222,0,.75),.059,metal,n=24)
    g.tube((s*.22,0,.75),(s*.226,0,.75),.041,paint,n=16)
    g.ball((s*.147,.134,.695),(.032,.035,.043),weave)
    button(s*.149,.158,.697,.023,metal)
    button(s*.149,.169,.697,.015,black)
for y,rx,rz,c in [(.121,.189,.154,black),(.139,.183,.148,gold),(.15,.168,.132,metal),(.161,.16,.122,black)]:
    rings=[]
    for v in [y,y+.018]:
        rings.append([g.add((rx*cos(i*tau/44),v,.783+rz*sin(i*tau/44)),c) for i in range(44)])
    g.shell(rings, True)
rings=[]
for j in range(13):
    a=j*pi/26
    row=[]
    for i in range(48):
        t=i*tau/48
        u,v=cos(a)*cos(t),cos(a)*sin(t)
        tint=blend("061424","247C91",max(.0,v)**1.4*.8+max(0,-v-.4)*.35)
        tint=blend(tint,"81C7C6",max(0,1-abs(v-.59+u*.16)*10)*max(0,1-abs(u+.28)))
        row.append(g.add((.15*u,.18+sin(a)*.068,.783+.112*v),tint))
    rings.append(row)
g.shell(rings,True)
for i in range(12):
    a=tau*i/12
    button(.173*cos(a),.16,.783+.14*sin(a),.006,black)
box(0,.137,.931,.127,.089,.056,rubber)
box(0,.183,.932,.102,.016,.033,metal)
for i in range(4):
    box((i-1.5)*.021,.193,.933,.014,.008,.02,"B4EEEF")
hose([(-.146,.177,.694),(-.203,.196,.653),(-.237,.205,.558),(-.232,.208,.46),
      (-.21,.214,.37),(-.149,.215,.306),(-.089,.204,.285)],.021,black,True)
hose([(.147,.164,.696),(.195,.167,.643),(.198,.179,.541),(.155,.182,.502)],.012,"E9A43F")
for i in range(2):
    button(-.127-i*.029,.105,.514,.01,lamp)
g.object("Suit")
export_static("SuitStand","Modules")
