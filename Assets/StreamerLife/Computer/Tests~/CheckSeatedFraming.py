"""Perspective proof for authored desk-view landmarks; no render / no actual player acceptance."""
import json
import math
import re
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]  # Assets/StreamerLife
WORK=ROOT/'Workstation'
src=(WORK/'StudioDevices.cs').read_text(encoding='utf-8')
fov=float(re.search(r'PortraitVerticalFov\s*=\s*([\d.]+)f',src)[1])
point=re.search(r'NeutralFramingPoint\s*=>new Vector3\(([^)]+)\)',src)[1]
target=tuple(float(x.strip().rstrip('f')) for x in point.split(','))
layout={i['name']:i['p'] for i in json.loads((WORK/'Resources/Workstation/Placement.json').read_text())['objects']}

def add(a,b):return tuple(x+y for x,y in zip(a,b))
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def cross(a,b):return a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]
def mul(a,k):return tuple(x*k for x in a)
def unit(a):return mul(a,1/math.sqrt(dot(a,a)))
def lerp(a,b,t):return add(a,mul(sub(b,a),t))

def viewport(lens,point,look=target,angle=fov):
    ahead=unit(sub(look,lens));right=unit(cross((0,1,0),ahead));up=cross(ahead,right)
    offset=sub(point,lens);z=dot(offset,ahead)
    assert z>.065, f'behind physical lens: {point}'
    halfHeight=z*math.tan(math.radians(angle*.5));halfWidth=halfHeight*16/9
    return .5+.5*dot(offset,right)/halfWidth,.5+.5*dot(offset,up)/halfHeight

def turn(p,yaw,pitch):
    x,y,z=p;pa=math.radians(pitch);a=math.radians(yaw)
    y,z=y*math.cos(pa)-z*math.sin(pa),y*math.sin(pa)+z*math.cos(pa)
    return (x*math.cos(a)+z*math.sin(a),y,-x*math.sin(a)+z*math.cos(a))

# Current OriginalStudioCamera generation puts optical centres at rim + back*.0022:
# webcam y=.035, d=.014, depth=.005; cinema on desk y=.484, d=.020, depth=.032.
# Also check the optional cooked resource positions in StudioDevices and both desk-mat heights.
monitor=add(layout['Monitor'],(0,.452,-.026))
lenses={
    'original-hd/4k':add(monitor,(0,.035,-.014+.002-.005-.0022)),
    'original-cinema':add((.330,.7401,.273),(.007,.484,-.020+.002-.032-.0022)),
    'cooked-hd':add(monitor,(-.005,.065,-.060)),
    'cooked-4k':add(monitor,(0,.057,-.025)),
    'cooked-cinema':add(monitor,(.012,.035,-.0385)),
}
# Authored built-in cloth/hand targets from OriginalStudioHost, not an asserted
# private avatar mesh. The native probe uses the actual live landmarks of the public host.
fixed={}
for sign,name,wrist in [(-1,'left',(-.150,.773,-.20)),(1,'right',(.255,.773,-.182))]:
    shoulder=(sign*.166,.976,-.731);elbow=(sign*.233,.765,-.50)
    fixed[name+' shoulder']=shoulder;fixed[name+' elbow']=elbow
    fixed[name+' outer forearm']=lerp(elbow,wrist,.80)
head=(0,1.175,-.714)
assert viewport(lenses['original-hd/4k'],fixed['left elbow'],(0,1.097,-.64),49)[1]<0
assert viewport(lenses['original-hd/4k'],fixed['left outer forearm'],(0,1.097,-.64),49)[1]<0
n=0
for name,base in lenses.items():
    for height in (0,.00305):
        lens=add(base,(0,height,0))
        for yaw,pitch in [(0,0),(-27,10),(32,13),(-32,-5),(32,-5)]:
            points={**fixed,'crown':add(head,turn((-.006,.129,-.005),yaw,pitch)),
                    'face':add(head,turn((0,.022,.074),yaw,pitch))}
            for part,world in points.items():
                x,y=viewport(lens,world)
                assert .025<x<.975 and .025<y<.975,(name,part,yaw,pitch,x,y)
                n+=1
                if part=='face':assert .24<x<.76 and .55<y<.90,(name,part,x,y)
        if height==0:
            print(name, {part:tuple(round(c,3) for c in viewport(lens,world)) for part,world in points.items()})
assert 'Quaternion.LookRotation(framing.position-Lens.position,rig.transform.up)' in src
print(f'PASS {n} authored perspective samples; fixed physical mount, {fov:g}° vertical, {math.degrees(2*math.atan(math.tan(math.radians(fov/2))*16/9)):.1f}° horizontal. Native screenshots still required.')
