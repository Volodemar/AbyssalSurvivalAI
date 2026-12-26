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
    start=len(g.vertices)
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
    if s<0:
        for i in range(start,len(g.vertices)):
            x,y,z=g.vertices[i]
            g.vertices[i]=(x,y,z*.761+.053)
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
    for y in (.525,-.91):
        g.box((s*1.922,y,-.021),(.118,.074,1.077),steel,.013)
        for z in (-.46,-.25,.211,.432):
            g.tube((1.872*s,y,z),(1.848*s,y,z),.028,edge,n=6,smooth=False)
    for layer,(x,r,c) in enumerate([(1.89,.089,dark),(1.84,.069,black),(1.81,.04,"90EFFF")]):
        g.box((s*x,-.23,.57),(.068,1.41-.089*layer,r),c,.012)
    for i in range(6):
        g.box((s*1.805,.401-i*.251,.57),(.092,.025,.077),steel,.006)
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
panel(0,.239,.55,.69,-1.535,steel)
panel(0,.379,.542,.382,-1.505,dark)
slab(0,.484,.485,.124,-1.494,.03,black)
slab(0,.331,.236,.149,-1.486,.025,black)
panel(0,.053,.492,.296,-1.234,dark)
for s in (-1,1):
    slab(s*.137,.071,.047,.21,-1.211,.045,black)
    slab(s*.137,.071,.018,.212,-1.184,.015,edge)
    for i in range(6):
        slab(s*.197,-.012+.036*i,.035,.01,-1.225,.015,bone)
    g.box((s*.19,-1.38,.043),(.074,.36,.33),steel,.008)
slab(0,.082,.341,.265,-1.145,.021,black)
panel(0,-.198,.452,.143,-1.154,steel)
slab(0,-.198,.38,.108,-1.131,.031,black)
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
g=Geometry()
panel(0,0,.69,.274,.013,dark)
slab(0,0,.603,.222,.018,.025,steel,.009)
slab(0,0,.568,.203,.037,.026,black,.011)
for s in (-1,1):
    g.box((s*.214,-.029,-.19),(.063,.114,.134),steel,.009)
x=.157
slab(x,-.058,.173,.027,.059,.022,"F8AC47",.011)
slab(x,-.024,.199,.026,.061,.023,"C97630",.011)
slab(x,.004,.191,.018,.061,.021,"8AF864",.006)
slab(x,.024,.185,.021,.061,.022,"FF6A31",.006)
g.ball((x,.061,.04),(.09,.013,.043),"F8B545",20,7)
for i in range(3):
    slab(x+(i-1)*.039,.056-.011*(i-1)**2,.013,.007,.075,.009,bone,.003)
for i in range(9):
    slab(-.235+i*.034,-.062,.026,.009,.057,.003,"396476",.001)
g.object("Display")

g=Geometry()
g.tube((-.151,0,0),(.151,0,0),.048,steel,n=20)
for s in (-1,1):
    g.tube((s*.138,0,0),(s*.169,0,0),.054,safety,n=16)
    g.tube((s*.13,-.017,0),(s*.13,-.12,0),.031,steel,n=10)
    for j in range(4):
        g.tube((s*(.074+.014*j),0,0),(s*(.082+.014*j),0,0),.052,black,n=16)
slab(0,0,.148,.083,.045,.045,black)
for k in range(3):
    lamp(0,-.019+k*.019,.064,"FFC264",.106,.006)
g.object("Throttle")

g=Geometry()
panel(0,0,.91,1.08,0,dark)
panel(.192,.025,.445,.962,.033)
bezel(.192,.206,.198,.045)
slab(.192,-.133,.409,.23,.062,.025,black)
for i in range(5):
    lamp(.197+.066*(i-2),-.352,.046,lights[0] if i<4 else safety,.043,.028)
for s in (-1,1):
    for k in range(4):
        slab(-.213,-.36+.2*k,.406,.043,-.004,.088,steel)
    g.box((s*.34,-.13,0),(.132,.216,.96),black,.014)
g.object("AirDock")
g=Geometry()
panel(0,0,1.52,1.06,0,dark)
panel(.192,0,1.031,1.029,.025)
slab(.192,0,.943,.943,.027,.039,black,.012)
slab(-.512,0,.38,.971,.026,.057,black,.009)
for i,c in enumerate(["FFAD3A","57FFAA","FF725E","DD90F5"]):
    lamp(-.385,.178-i*.096,.055,c,.032,.041)
for i in range(9):
    slab(-.516+(i-4)*.036,-.311,.018,.062,.054,.013,steel)
slab(-.516,.25,.345,.008,.056,.013,steel)
slab(-.516,-.203,.345,.008,.056,.013,steel)
for s in [-1,1]:
    g.box((s*.56,-.119,0),(.148,.147,.669),steel,.026)
g.object("ChartCase")
g=Geometry()
panel(0,0,.514,.194,.026,dark)
slab(0,0,.452,.149,.032,.015,black)
g.object("Medic")
g=Geometry()
x=-.211
g.tube((x,.173,-.392),(x,.173,.221),.148,"D0D9C6",n=32)
for z in (-.392,.221):
    g.ball((x,.173,z),(.149,.149,.106),"B7C7C4",24,9)
for i,(z,r,h,c) in enumerate([(-.471,.153,.102,dark),(-.334,.15,.077,safety),(-.222,.165,.062,black),(.075,.165,.062,black),(.166,.15,.056,"06B6A3"),(.296,.064,.073,edge),(.338,.042,.087,"B7A270")]):
    g.tube((x,.173,z),(x,.173,z+h),r,c,n=32)
    if c==black:
        g.tube((x,.173,z+.022),(x,.173,z+.041),r+.004,edge,n=32)
        slab(x,z+.03,.081,.077,.338,.046,steel)
        bolt(x,z+.03,.363)
g.tube((x,.173,.414),(x,.173,.448),.094,"CF3723",n=12,smooth=False)
g.tube((x,.169,.374),(.047,.169,.374),.024,"BA9560",n=12)
g.tube((.041,.169,.374),(.041,.032,.374),.037,dark,n=12)
g.object("AirCylinder")

g=Geometry()
rows=[]
for y,rx,rz in [(-.695,2.321,1.77),(1.63,2.321,1.77),(2.47,2.196,1.727),(2.66,2.083,1.641),
                (3.36,1.98,1.549),(3.97,1.702,1.351),(4.44,1.28,1.012),(4.77,.76,.61),(4.91,.176,.141),(4.919,.001,.001)]:
    rows.append([g.add((rx*cos(a*tau/64),-y,rz*sin(a*tau/64)),bone) for a in range(64)])
for a,b in zip(rows,rows[1:]):
    g.connect(a,b,smooth=True)
g.object("Viewport")
g=Geometry()
mint="91CBBB"
cream="E9C9A0"
panel(.487,0,.548,1.111,-.032,"538783")
slab(.487,.078,.514,.911,-.019,.083,"BFE4D7",.024)
slab(.487,.079,.477,.873,.023,.042,mint,.017)
slab(.487,.347,.441,.261,.048,.036,black,.012)
slab(.487,.346,.403,.217,.071,.016,"092532")
for s in (-1,1):
    for k in (-1,1):
        bolt(.487+.229*k,.484 if s>0 else -.318,.054,.009)
for i in range(7):
    slab(.487,-.407-.017*i,.406,.009,.006,.02,black,.003)
for y in (.057,.091):
    slab(.703,.044,.024,.285,y,.05,edge)
g.tube((.702,.134,-.101),(.702,.134,.19),.021,dark,n=12)
for z in (-.086,.171):
    g.tube((.703,.036,z),(.703,.134,z),.023,edge,n=10)
for k in range(2):
    slab(.248,.112-k*.376,.043,.153,.036,.089,edge,.008)
for k in range(6):
    lamp(.32+.045*k,.128,.045,lights[0] if k<3 else dark,.028,.011)
for i in range(4):
    a=pi*i/4
    g.tube((.488+.077*cos(a),.073,-.018+.077*sin(a)),(.488-.077*cos(a),.073,-.018-.077*sin(a)),.007,"28666B",n=8)
    for sign in (-1,1):
        for side in (-1,1):
            x=.488+sign*.057*cos(a)
            z=-.018+sign*.057*sin(a)
            g.tube((x,.073,z),(x-sign*.022*cos(a)-.018*side*sin(a),.073,z-sign*.022*sin(a)+.018*side*cos(a)),.005,"28666B",n=6)
g.object("Refrigerator")

g=Geometry()
slab(-.298,.058,.975,.832,-.211,.401,"A78967",.034)
slab(-.298,.064,.949,.792,.016,.063,cream,.017)
slab(-.623,.112,.29,.585,.161,.267,cream,.014)
slab(-.30,-.258,.932,.215,.164,.278,"C8A884",.014)
slab(-.30,-.256,.915,.186,.305,.024,cream,.012)
slab(-.302,.432,.949,.074,.147,.327,cream,.012)
slab(.165,.137,.063,.533,.15,.328,cream,.01)
slab(-.302,.414,.924,.014,.311,.009,"BE9D73",.003)
panel(-.151,.129,.652,.553,.063,black)
slab(-.151,.129,.592,.495,.072,.036,"102229",.009)
slab(-.151,.129,.561,.465,.101,.027,"394753",.006)
slab(-.151,.129,.542,.442,.118,.025,"122430")
for z in (-.13,.387):
    slab(-.151,z,.649,.046,.179,.231,"232F35",.008)
    slab(-.151,z,.622,.017,.302,.027,edge,.004)
for x in (.151,-.454):
    slab(x,.129,.052,.551,.179,.224,dark,.009)
    slab(x,.128,.026,.495,.3,.018,steel,.004)
slab(-.151,.341,.368,.021,.156,.036,"FFF2AC",.006)
for k in range(5):
    slab(-.151,.289-.027*k,.416,.012,.132,.007,"0D1C27",.002)
for z,c in [(-.082,edge),(-.063,"E3DFCF")]:
    g.ball((-.151,.237,z),(.224,.094,.017),c,36,6)
g.tube((-.445,.35,-.054),(-.445,.35,.313),.021,edge,n=12)
for z in (-.043,.299):
    g.tube((-.445,.276,z),(-.445,.35,z),.026,steel,n=12)
panel(-.624,.129,.25,.552,.342,"675848")
slab(-.624,.224,.215,.27,.355,.026,black)
for x in (-.675,-.571):
    g.tube((x,.341,-.052),(x,.39,-.052),.043,edge,n=16)
    g.tube((x,.39,-.052),(x,.405,-.052),.032,black,n=16)
    slab(x,-.036,.006,.019,.405,.008,bone,.001)
for i in range(4):
    lamp(-.697+.048*i,.032,.348,lights[i],.021,.009)
for s in (-1,1):
    for i in range(5):
        slab(-.298+s*.347,-.207-.025*i,.111,.011,.318,.02,black,.001)
panel(-.302,-.423,.921,.127,-.017,"B49774")
for k in range(15):
    slab(-.689+k*.055,-.42,.031,.061,-.012,.024,black,.003)
g.object("Oven")

g=Geometry()
g.face([g.add((x,.334,z),bone) for x,z in [(-.426,-.102),(.127,-.102),(.127,.358),(-.426,.358)]])
g.object("OvenWindow")

g=Geometry()
def bun(rows,color,ripple=0):
    rings=[]
    for z,r in rows:
        ring=[]
        for i in range(40):
            a=i*tau/40
            radius=r*(1+ripple*.29*sin(a*7)+ripple*.17*sin(a*13))
            ring.append(g.add((radius*cos(a),radius*sin(a),z+ripple*.094*sin(9*a)),color))
        rings.append(ring)
    g.shell(rings,True)
bun([(0,.1),(.009,.151),(.03,.166),(.049,.159)],"D58026")
bun([(.042,.132),(.051,.177),(.064,.179),(.073,.151)],"78BE30",.11)
bun([(.065,.14),(.071,.169),(.097,.168),(.107,.141)],"753216",.055)
g.box((0,0,.106),(.277,.277,.016),"FFD32C",.006,Matrix.Rotation(.468,3,'Z'))
bun([(.114,.162),(.134,.164)],"E74923")
bun([(.139,.15),(.149,.172),(.155,.168)],"8BCE38",.078)
bun([(.153,.14),(.158,.171),(.179,.171),(.208,.148),(.231,.109),(.244,.058),(.246,.009)],"E99D34")
for i in range(41):
    a=i*2.399
    r=.142*((i+.1)/41)**.5
    g.ball((cos(a)*r,sin(a)*r,.249-r*r*1.93),(.007,.012,.005),"FCE3A2",7,4)
g.object("Burger")

g=Geometry()
slab(0,-.013,.663,.089,.018,.397,"704628",.014)
for side in (-1,1):
    for i in range(3):
        slab(0,.034+.061*i,.669,.059,side*.206,.028,("995F2D","734128","945734")[i],.006)
        g.box((side*.331,0,.036+.061*i),(.026,.405,.058),"99592C",.006)
    for x in (-.273,.273):
        slab(x,.101,.047,.246,side*.223,.026,"D9A547")
        for z in (.017,.184):
            bolt(x,z,.238,.012)
    g.box((0,side*.211,.203),(.703,.042,.034),"CD9141",.005)
    g.box((side*.335,0,.203),(.035,.452,.033),"CD9141",.004)
    g.tube((side*.243,-.233,.19),(side*.168,-.233,.19),.037,"BC8537",n=12)
for j in range(5):
    a=pi*j/4
    z=.211+.049*j
    y=-.193-sin(a)*.044
    tilt=-.51*cos(a)
    g.box((0,y,z),(.676,.026,.067),"84502B" if j%2 else "67371E",.007,Matrix.Rotation(tilt,3,'X'))
    for x in (-.269,.269):
        g.box((x,y+.012,z),(.047,.036,.067),"CC8E3B",.005,Matrix.Rotation(tilt,3,'X'))
slab(0,.361,.438,.181,-.18,.075,"D69A41",.012)
slab(0,.361,.402,.14,-.132,.027,black,.008)
for i in range(2):
    g.tube((.129,-.115,.362),(.129,-.099+i*.006,.362),.049-i*.015,["FFAF39","FFD866"][i],n=20)
g.object("Purse")

g=Geometry()
for k in range(10):
    for i in range(9):
        x=-.194+(i%3)*.194
        y=-.129+(i//3)*.129
        u=x+.011*sin(i+5*k)
        v=y+.006*cos(i+k)
        z=k*.020
        start=len(g.vertices)
        g.tube((u,v,z),(u,v,z+.016),.058,"E89921",n=14,smooth=False)
        g.tube((u,v,z+.016),(u,v,z+.0199),.056,"FADC63",n=14)
        g.tube((u,v,z+.0199),(u,v,z+.0202),.042,"E9A31C",n=12)
        g.box((u,v,z+.0202),(.031,.031,.003),"FFCA42",.001,Matrix.Rotation(.729,3,'Z'))
        for index in range(start,len(g.vertices)):
            g.colors[index]=(*g.colors[index][:3],(9*k+(i*5)%9+1)/255)
g.object("GoldLoad")

export_static('Bridge','Modules')
