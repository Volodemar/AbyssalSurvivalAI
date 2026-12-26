import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometry import Geometry, reset, export_static, blend
from math import pi, tau, sin, cos
from mathutils import Vector, Matrix

reset()
wood = "965237"
cedar = "C27742"
iron = "274455"
brass = "F6AD46"
dark = "132635"
base = Geometry()
base.box((0,0,.1),(1.72,1.08,.18),iron,.05)
for side in (-1,1):
    for i in range(3):
        base.box((0,side*.476,.25+i*.155),(1.68,.105,.15),wood if i%2 else cedar)
        base.box((side*.781,0,.25+i*.155),(.11,.88,.15),cedar if i%2 else wood)
    for x in (-.77,-.5,.5,.77):
        base.box((x,side*.531,.38),(.106,.06,.58),iron)
        for z in (.23,.54):
            base.tube((x,side*.55,z),(x,side*.58,z),.024,brass,n=8)
    base.box((side*.847,0,.37),(.06,1.06,.53),iron)
    base.box((side*.88,0,.4),(.05,.46,.15),brass)
    base.tube((side*.32,-.54,.69),(side*.66,-.54,.69),.056,brass,n=16)
    base.box((0,side*.49,.636),(1.74,.128,.088),brass)
    base.box((side*.797,0,.636),(.14,.9,.088),brass)
base.box((0,.568,.485),(.285,.08,.31),iron,.038)
base.box((0,.615,.485),(.195,.035,.19),brass,.02)
base.tube((0,.63,.495),(0,.66,.495),.044,dark)
base.object("Base")
lid = Geometry()
for i in range(12):
    a = (i+.5)*pi/12
    lid.box((0,.54-.525*cos(a),.04+.304*sin(a)),(1.73,.155,.086),wood if i%2 else cedar,.012,Matrix.Rotation(pi/2-a,3,"X"))
for x in (-.808,-.51,.51,.808):
    for i in range(12):
        a,b = i*pi/12,(i+1)*pi/12
        lid.tube((x,.54-.54*cos(a),.05+.336*sin(a)),(x,.54-.54*cos(b),.05+.336*sin(b)),.063,brass if abs(x)>.7 else iron,n=8,smooth=False)
    if abs(x)>.7:
        rows=[]
        for X in (x-.054,x+.054):
            rows.append([lid.add((X,.54-.524*cos(i*pi/12),.04+.305*sin(i*pi/12)),cedar) for i in range(13)])
        lid.shell(rows)
lid.box((0,.54,.041),(1.744,1.075,.082),iron)
lid.box((0,.54,.012),(1.52,.88,.023),wood)
lid.box((0,1.084,.092),(1.742,.044,.09),brass)
lid.tube((-.76,0,0),(.76,0,0),.04,iron,n=16)
lid.object("LidMesh")
gold = Geometry()
gold.box((0,0,.37),(1.49,.87,.38),"BC751C")
for x in range(-4,5):
    for y in range(-2,3):
        h=.573+((x*7+y*5)%4)*.018
        gold.tube((x*.162,y*.162,.54),(x*.162,y*.162,h),.083,brass,n=10,end_color="FFE16A" if (x+y)%3 else "FFB228")
gold.object("Gold")
export_static("Chest")
