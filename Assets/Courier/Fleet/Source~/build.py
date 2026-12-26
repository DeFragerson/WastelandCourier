import json,struct, numpy as np
def get(f):
 b=open(f+'.glb','rb').read();o=int.from_bytes(b[12:16],'little')+20;d=json.loads(b[20:o]);o+=8
 def arr(i):
  a=d['accessors'][i];v=d['bufferViews'][a['bufferView']]
  return np.frombuffer(b[o+v.get('byteOffset',0):o+v.get('byteOffset',0)+v['byteLength']],dtype=np.float32 if a['componentType']==5126 else np.uint16).reshape(a['count'],-1)
 for node in d['nodes']:
  p=d['meshes'][node['mesh']]['primitives'][0]
  yield node['name'],arr(p['attributes']['POSITION'])+node['translation'],arr(p['attributes']['TEXCOORD_0']),arr(p['indices']).reshape(-1,3)

# Each emitted face has one 8-bit palette index and 3 unshared positions.
import math
triangles=[]
def tri(c,v):
 if np.linalg.norm(np.cross(v[1]-v[0],v[2]-v[0]))>1e-7:triangles.append(struct.pack('<B9f',c,*v.flatten()))
def write(name):
 print(name,len(triangles))
 open(name+'.bin','wb').write(b''.join(triangles));triangles.clear()
def block(c,x,y,z,w,h,d,rx=0,rz=0):
 a,b=math.cos(rx),math.sin(rx)
 r,s=math.cos(rz),math.sin(rz)
 m=np.array([[r,-s,0],[s,r,0],[0,0,1]])@np.array([[1,0,0],[0,a,-b],[0,b,a]])
 v=np.array([m@np.array([w*(i%2-.5),h*((i//2)%2-.5),d*(i//4-.5)])+[x,y,z] for i in range(8)])
 for i,j,k,l in ((0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)):
  tri(c,v[[i,j,k]]);tri(c,v[[i,k,l]])
models={name:(v,uv,idx) for name,v,uv,idx in get('delivery-flat')}
# Widen cab, steepen windshield, lengthen nose.
v,uv,idx=models['body']
for face in idx:
 a=v[face].copy()
 if a[:,2].min()<.44: continue
 u,t=uv[face].mean(0)
 c=0 if u>.8 else 3 if u<.1 else 7 if u<.3 else 2 if u<.4 else 1
 if c==0 and t>.49:c=6
 for pt in a:
  x,y,z=pt
  pt[0]=-x*1.75
  pt[1]=np.interp(y,[.15,.3,.5,.69,.8,1.3,1.35],[.23,.40,.73,1.02,1.29,2.23,2.28])
  pt[2]=np.interp(z,[.447,.63,1.01,1.39,1.6],[-.29,.79,1.516,2.20,2.6]) if y<.799 else np.interp(z,[.447,.55,.93,1.037,1.20,1.5],[-.29,-.155,.66,.82,.96,2.44])
 tri(c,a[[0,2,1]])
# Reinforced bumper, bonnet, vertical grille, windshield brace
block(1,0,.45,2.56,2.16,.21,.22)
block(0,0,1.05,1.665,1.27,.51,1.54)
block(5,0,1.31,1.677,1.18,.045,1.535)
block(2,0,.961,2.46,1.16,.72,.08)
for i in range(-6,7):block(1,i*.083,.963,2.505,.044,.654,.055)
block(1,0,1.75,.887,.045,.89,.048,-.148)
block(9,0,1.426,.975,.88,.04,.06)
block(1,0,.47,.13,1.82,.29,.90)
# frame, deck, planking, headboard
block(1,0,.49,-1.90,1.16,.32,3.96)
# Clear the six larger tires under the planks at full bump.
block(1,0,.74,-2.05,1.28,.24,3.51)
for side in [-1,1]:
 block(1,side*1.131,.74,-2.05,.025,.24,3.51)
for i in range(12):
 block(4 if i%3 else 10, (i-5.5)*.175,.88,-2.05,.171,.040,3.30)
block(5,0,1.181,-.354,2.25,.562,.088)
for y in [1.535,1.715,1.895]:
 block(1,0,y,-.349,2.20,.053,.068)
for x in [-1.06,-.64,.64,1.06]:
 block(5,x,1.42,-.341,.067,1.08,.105)
block(0,0,1.96,-.344,2.21,.082,.095)
for s in [-1,1]:
 # fuel tank, grille headlights, brush guard, folding steps
 block(1,.81*s,.82,2.401,.52,.36,.172)
 block(6,.81*s,.838,2.49,.254,.241,.034)
 block(7,.997*s,.838,2.49,.078,.24,.034)
 block(1,.81*s,.838,2.521,.359,.029,.026)
 block(1,.69*s,.62,2.62,.08,.55,.085)
 block(1,.69*s,.89,2.62,.31,.08,.085)
 block(5,.74*s,.528,-.711,.51,.40,.627)
 for z in [-.91,-.50]:block(2,.74*s,.528,z,.54,.43,.064)
 block(1,.95*s,.343,.22,.385,.126,.794)
 block(9,.95*s,.409,.22,.37,.026,.774)
 block(1,1.012*s,.621,.24,.21,.101,.776)
 block(0,.85*s,1.031,1.62,.53,.073,1.44)
 # mirrors, door pull, marker, half-height bumper wear
 block(1,1.16*s,1.336,.666,.37,.05,.062)
 block(1,1.308*s,1.559,.664,.047,.47,.056)
 block(2,1.302*s,1.805,.684,.164,.306,.076)
 block(3,1.302*s,1.805,.641,.127,.262,.023)
 block(1,.983*s,1.133,-.048,.061,.053,.217)
 block(7,.615*s,2.242,.63,.146,.091,.201)
 block(6,.879*s,.456,2.68,.20,.071,.018)
 # rear rails leave 2.12m clear
 for i in range(3):
  y=.968+.139*i
  block(0 if i!=1 else 5,1.1*s,y,-2.05,.08,.131,3.327)
 block(1,1.1*s,1.392,-2.05,.10,.059,3.48)
 for z in [-.44,-1.488,-2.61,-3.681]:
  block(1,1.166*s,1.065,z,.065,.752,.103)
  for y in [.813,1.32]:block(9,1.202*s,y,z,.012,.04,.04)
 for z in [-1.01,-2.06,-3.115]:
  block(7,1.15*s,.775,z,.063,.061,.212)
 block(2,.91*s,.469,-3.18,.476,.539,.042)
 block(1,.933*s,.574,-3.71,.44,.222,.14)
 block(8,.87*s,.588,-3.79,.20,.12,.027)
 block(7,1.039*s,.588,-3.79,.105,.12,.027)
 block(1,.981*s,1.098,-3.776,.114,.724,.083)
 block(9,.984*s,1.315,-3.828,.137,.081,.068)
 block(1,.782*s,.86,-3.791,.269,.107,.079)
 block(6,.663*s,1.103,-3.767,.439,.061,.015)
 block(7,.663*s,1.019,-3.767,.439,.043,.015)
 block(1,.503*s,.37,-3.65,.061,.35,.061)
block(1,0,.256,-3.649,1.11,.08,.147)
block(1,0,.449,-3.735,2.25,.129,.156)
block(2,0,.638,-3.768,.45,.245,.06)
block(6,0,.636,-3.802,.376,.177,.02)
for i in range(3):block(0 if i!=1 else 5,0,.968+.139*i,-3.73,2.24,.131,.06)
block(1,0,1.392,-3.744,2.29,.068,.09)
for x in [-.401,.401]:block(1,x,1.09,-3.779,.048,.59,.044)
# Tail number 07
for x in [-.204,-.046]:block(6,x,1.105,-3.779,.047,.252,.022)
for y in [.981,1.229]:
 block(6,-.125,y,-3.779,.20,.047,.022)
block(6,.117,1.23,-3.779,.197,.047,.022)
block(6,.14,1.101,-3.779,.05,.268,.022,rz=-.4)
# Tall snorkel with rain cap, exhaust stack, steel clamp
for s in [-1,1]:
 block(1,s*1.015,1.58,-.187,.114,1.732,.145)
 block(2,s*1.015,2.447,-.187,.186,.119,.19)
 block(9,s*1.015,2.224,-.187,.145,.061,.157)
write('Convoy')
v,uv,idx=models['wheel-front-left']
for face in idx:
 u=uv[face,0].mean()
 a=(v[face]-[.45,.30,1.01])*[1.205,1.236,1.236]
 tri(2 if u<.4 else 1 if u<.6 else 5,a)
for i in range(24):
 angle=i*math.pi/12
 block(2,0,.354*math.cos(angle),.354*math.sin(angle),.306,.053,.049,angle)
for i in range(6):
 angle=i*math.pi/3
 block(9,.188,.116*math.cos(angle),.116*math.sin(angle),.022,.024,.024,angle)
write('Tire')
