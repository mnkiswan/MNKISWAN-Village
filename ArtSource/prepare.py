"""Run from the project root with Python and NumPy, then use MNKISWAN > Rebuild Meshy heroes."""
from collections import Counter
from pathlib import Path
import numpy as np,struct,json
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
   blend=np.clip((abs(x)-.115)/.088,0,1)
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
