"""Run from the project root with Python, NumPy and Pillow, then use MNKISWAN > Rebuild Meshy heroes."""
from collections import Counter
from pathlib import Path
import numpy as np,struct,json,io
from PIL import Image
Path('Logs').mkdir(exist_ok=True)
paths=[Path('ArtSource',role+'.glb') for role in ['MNKI','SWAN']]
for name,path in zip(['MNKI','SWAN'],paths):
 data=path.read_bytes()
 size=struct.unpack_from('<I',data,12)[0]
 d=json.loads(data[20:20+size])
 buf=data[28+size:]
 def view(i):
  v=d['bufferViews'][i];off=v.get('byteOffset',0)
  return buf[off:off+v['byteLength']]
 def acc(i):
  a=d['accessors'][i]
  return np.frombuffer(view(a['bufferView']),dtype={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']],offset=a.get('byteOffset',0)).reshape(a['count'],-1)
 prim=d['meshes'][0]['primitives'][0]
 attr={k:acc(v) for k,v in prim['attributes'].items()}
 nodes=d['nodes'];skin=d['skins'][0];joints=skin['joints'];bones=[nodes[j]['name'] for j in joints]
 pos=attr['POSITION']
 bind=acc(skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
 rest=np.linalg.inv(bind)
 x,y,z=pos.T
 if name=='MNKI':mask=(z<-.072)&(y<.816)&(y>.43)&(x>.045)
 else:mask=(z<-.077)&(y<1.42)&(y>.72)&(abs(x)>.115)
 labels=np.arange(len(pos))
 def find(i):
  while labels[i]!=i:i=labels[i]
  return i
 def union(i,j):
  if not mask[i] or not mask[j]:return
  i,j=find(i),find(j); labels[max(i,j)]=min(i,j)
 keys={}
 for i,p in enumerate(pos.round(5)):union(i,keys.setdefault(tuple(p),i))
 for a,b,c in acc(prim['indices']).reshape(-1,3):union(a,b);union(b,c)
 roots=np.array([find(i) for i in range(len(pos))])

 # Separate the folded wings and curled tail by connected surfaces behind the torso.
 indices=attr['JOINTS_0'].astype('<i4')
 weights=attr['WEIGHTS_0'].copy()
 extras=[]
 # Group duplicated UV seams so coincident points always deform together.
 _,weld=np.unique(pos.round(5),axis=0,return_inverse=True)
 weld=weld.ravel()
 tex=d['images'][d['textures'][1]['source']]
 image=np.asarray(Image.open(io.BytesIO(view(tex['bufferView']))).convert('RGB'))
 h,w=image.shape[:2]
 u,v=(attr['TEXCOORD_0']*[w,h]).astype(int).T
 light=image[v%h,u%w].mean(1)
 light=(np.bincount(weld,light)/np.bincount(weld))[weld]
 def ramp(value,lo,hi):
  t=np.clip((value-lo)/(hi-lo),0,1)
  return t*t*(3-2*t)
 def trunk(selection,levels):
  # Piecewise interpolation between joints along the spine, independent of sleeves.
  for (lo,parent),(hi,child) in zip(levels,levels[1:]):
   f=selection&(y>=lo)&(y<hi)
   t=ramp(y[f],lo,hi)
   indices[f]=[bones.index(parent),bones.index(child),0,0]
   weights[f]=np.stack([1-t,t,t*0,t*0],1)
 wing=np.zeros(len(y),bool)
 for root,count in Counter(roots).most_common(1 if name=='MNKI' else 2):
  chosen=roots==root
  assert count>600
  if name=='MNKI':
   attachment='Hips'
   a=[.094,.817,-.122];b=[.156,.592,-.128]
   blend=np.clip((.816-y)/.073,0,1)
   tip=np.clip((x-.13)/.13,0,1)
   label='Tail'
  else:
   side=np.sign(x[chosen].mean())
   attachment='UpperChest'
   a=[side*.116,1.233,-.124];b=[side*.345,1.22,-.139]
   # The brown locks and white feathers share triangles in the source.
   # Keep the welded roots on the chest and flex only the outer feathers.
   chosen=chosen&(light>110)
   wing|=chosen
   blend=ramp(abs(x),.215,.337)*ramp(light,110,174)
   tip=np.clip((abs(x)-.28)/.14,0,1)
   label=('Left' if side>0 else 'Right')+'Wing'
  first=len(bones)+len(extras)
  extras.extend([(label,bones.index(attachment),a),(label+'Tip',first,b)])
  indices[chosen]=[first,first+1,bones.index(attachment),0]
  weights[chosen]=np.stack((blend*(1-tip),blend*tip,1-blend,np.zeros_like(x)),1)[chosen]
  print(name,label,count)
 if name=='SWAN':
  # Split the lower body from the hands by welded surface connectivity below
  # the elbows. A box selection would grab the fingers resting on the skirt.
  mask=(y>.59)&(y<1.04)
  labels=np.arange(len(pos))
  keys={}
  for i,p in enumerate(pos.round(5)):union(i,keys.setdefault(tuple(p),i))
  for a,b,c in acc(prim['indices']).reshape(-1,3):union(a,b);union(b,c)
  roots=np.array([find(i) for i in range(len(pos))])
  body,count=Counter(roots).most_common(1)[0]
  assert count==5072 and abs(x[roots==body]).max()<.2
  cloth=(roots==body)
  forbidden=np.isin(indices,[i for i,n in enumerate(bones) if 'Arm' in n or 'Hand' in n or 'Shoulder' in n or n.startswith('Bone_')])
  print("SWAN lower body vertices with arm influence",np.sum(cloth & ((weights*forbidden).sum(1)>0)))
  indices[cloth[:,None]&forbidden]=bones.index('Hips')
  # Consolidate repeated hip entries after reassignment.
  for j in range(1,4):
   for k in range(j):
    same=cloth&(indices[:,k]==indices[:,j])
    weights[same,k]+=weights[same,j]
    weights[same,j]=0
  assert not np.any(weights[cloth]*np.isin(indices[cloth],np.arange(8,22)))
  # Below the shoulders the rear surface is hair and feathers only.
  mask=(y>.83)&(y<1.167)
  labels=np.arange(len(pos))
  keys={}
  for i,p in enumerate(pos.round(5)):union(i,keys.setdefault(tuple(p),i))
  for a,b,c in acc(prim['indices']).reshape(-1,3):union(a,b);union(b,c)
  roots=np.array([find(i) for i in range(len(pos))])
  rear=roots==roots[np.argmin(np.linalg.norm(pos-[0,1.04,-.205],axis=1))]
  assert rear.sum()>4000 and z[rear].max()<.05
  hair=(~wing)&(y>.865)&(y<1.45)&(abs(x)<.33)&(z<-.022)&(light<115)
  back=(~wing)&(y>.88)&(y<1.36)&(z<-.076)
  hair=(hair&(y>=1.15))|(rear&~wing)|((y>1.13)&(y<1.4)&(z<.055)&(light<94)&~wing)
  trunk(hair|back,[(.8,'Chest'),(1.02,'Chest'),(1.16,'UpperChest'),(1.31,'Head'),(1.5,'Head')])
  # Keep shoulder and hand weights out of the front of the blouse.
  blouse=(y>=1.04)&(y<1.24)&(abs(x)<.095)&(z>-.04)
  trunk(blouse,[(1.01,'Spine'),(1.11,'Chest'),(1.24,'UpperChest')])
  assert not np.any(weights[hair]*np.isin(indices[hair],np.arange(8,22)))
  assert not np.any(weights[hair]*(indices[hair]>=len(bones)))
  print('Independent locks / feathers',hair.sum(),wing.sum())
 else:
  # Below the armpits, isolate the middle surface from the two hanging sleeves.
  mask=(y>.815)&(y<1.074)
  labels=np.arange(len(pos))
  keys={}
  for i,p in enumerate(pos.round(5)):union(i,keys.setdefault(tuple(p),i))
  for a,b,c in acc(prim['indices']).reshape(-1,3):union(a,b);union(b,c)
  roots=np.array([find(i) for i in range(len(pos))])
  body=roots[np.argmin(np.linalg.norm(pos-[0,1,.12],axis=1))]
  torso=(roots==body)
  assert torso.sum()>1000 and abs(x[torso]).max()<.2
  # Sleeves converge at the shoulders. Blend across the underarm, keeping
  # the collar, hood and chest independent of elbow and wrist movement.
  center=abs(x+.018)
  hood=(y>=1.074)&(y<1.358)&((center<.102)|(z<-.074)|(y>1.255))
  trunk(torso|hood,[(.81,'Hips'),(.97,'Spine'),(1.09,'Chest'),(1.22,'UpperChest'),(1.30,'UpperChest'),(1.39,'Head')])
  cuff=np.isin(indices,[i for i,n in enumerate(bones) if 'LowerArm' in n or 'Hand' in n or n.startswith('Bone_')])
  for side,sign in [('Left',1),('Right',-1)]:
   outer=(y>1.13)&(y<1.26)&(sign*(x+.018)>.1)&~hood
   indices[outer[:,None]&cuff]=bones.index(side+'UpperArm')
  print('Independent hoodie',torso.sum(),hood.sum())
 # Smooth the shoulder joins along actual triangle edges. Weld UV splits
 # first, so adjacent panels do not tear when their bone assignments blend.
 tri=weld[acc(prim['indices']).reshape(-1,3)]
 src,dst=tri.ravel(),np.roll(tri,-1,axis=1).ravel()
 count=weld.max()+1
 degree=np.bincount(src,minlength=count)
 skinmap=np.zeros((count,len(bones)+len(extras)))
 np.add.at(skinmap,(weld[:,None],indices),weights)
 skinmap/=np.bincount(weld)[:,None]
 region=(y>.79)&(y<1.425)
 if name=='SWAN':
  # Keep the skirt, hanging hair and wing tips disconnected from wrist motion.
  fixed=cloth|((rear|wing)&(y<1.095))|((abs(x)>.35)&wing)
 else:
  fixed=(torso&(y>.895)&(y<1.01))|(hood&(y>1.28)&(y<1.31))|(y<.755)
  region=(y>.755)&(y<1.416)
 movable=np.unique(weld[region&~fixed])
 active=np.where(skinmap[movable].max(0)>0)[0]
 for _ in range(28 if name=='SWAN' else 14):
  for k in active:
   avg=np.bincount(src,skinmap[dst,k],minlength=count)/np.maximum(1,degree)
   skinmap[movable,k]=.3*skinmap[movable,k]+.7*avg[movable]
 if name=='SWAN':
  locks=hair|(back&(abs(x)<.19))
  armIds=[i for i,bone in enumerate(bones) if 'Arm' in bone or 'Hand' in bone or 'Shoulder' in bone or bone.startswith('Bone_')]
  skinmap[np.ix_(weld[locks],armIds)]=0
  skinmap[weld[locks],len(bones):]=0
  skinmap[np.ix_(weld[wing],armIds)]=0
 else:
  for k,bone in enumerate(bones):
   if 'LowerArm' in bone or 'Hand' in bone:
    skinmap[weld[torso|hood],k]=0
 best=np.argsort(-skinmap,axis=1)[:,:4]
 indices[region]=best[weld[region]]
 weights[region]=np.take_along_axis(skinmap,best,axis=1)[weld[region]]
 order=np.argsort(-weights,axis=1)
 indices=np.take_along_axis(indices,order,1)
 weights=np.take_along_axis(weights,order,1)
 weights/=weights.sum(1,keepdims=True)
 assert np.isfinite(weights).all() and np.all(weights>=0)
 folder=Path('Assets/MNKISWAN/Heroes')
 for suffix,texture in [('Color',1),('Normal',0)]:
  img=d['images'][d['textures'][texture]['source']]
  (folder/(name+suffix+'.png')).write_bytes(view(img['bufferView']))
 parents={c:i for i,node in enumerate(nodes) for c in node.get('children',[])}
 with Path('Logs',name+'.rig').open('wb') as f:
  def integer(n): f.write(struct.pack('<i',n))
  def floats(a):f.write(np.asarray(a,dtype='<f4').tobytes())
  def string(s):integer(len(s));f.write(s.encode('ascii'))
  def point(p):return np.array(p)*[-1,1,1]
  def quat(q):return np.array(q)*[1,-1,-1,1]
  integer(len(bones));integer(len(extras))
  for i,j in enumerate(joints):
   parent=parents[j]
   parent=joints.index(parent) if parent in joints else -1
   assert parent<i
   string(bones[i]);integer(parent)
   floats(point(nodes[j].get('translation',[0]*3)))
   floats(quat(nodes[j].get('rotation',[0,0,0,1])))
  for label,parent,at in extras:
   string(label);integer(parent);floats(point(at))
  integer(len(pos))
  floats(point(pos));floats(point(attr['NORMAL']))
  floats(attr['TEXCOORD_0']*[1,-1]+[0,1])
  f.write(indices.tobytes());floats(weights)
  tri=acc(prim['indices']).reshape(-1,3)[:,::-1]
  integer(tri.size);f.write(tri.astype('<i4').tobytes())
  integer(len(d['animations']))
  for clip in d['animations']:
   string(clip['name'])
   # Preserve the hip bounce but remove horizontal travel. NGO owns world movement.
   channels=[t for t in clip['channels'] if t['target']['path']=='rotation' or t['target']['node']==joints[0]]
   integer(len(channels))
   for t in channels:
    target=t['target'];j=target['node'];idx=joints.index(j)
    sampler=clip['samplers'][t['sampler']]
    times=acc(sampler['input']);vals=acc(sampler['output'])
    integer(idx);integer(vals.shape[1]);integer(len(times));floats(times)
    if target['path']=='rotation':floats(quat(vals))
    else:
     v=point(vals);v[:,[0,2]]=point(nodes[j]['translation'])[[0,2]]
     floats(v)
