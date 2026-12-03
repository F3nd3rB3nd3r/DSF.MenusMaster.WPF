"""Independent read-only resource and composition inventory. No native calls."""
import argparse, collections, hashlib, json, math, os, pathlib, struct, zlib
p=argparse.ArgumentParser();p.add_argument('--resources',type=pathlib.Path,required=True);p.add_argument('--output',type=pathlib.Path,required=True);p.add_argument('--manifest',type=pathlib.Path,default=pathlib.Path(__file__).resolve().parents[1]/'evidence/np5-required-resources.json');a=p.parse_args()
os.environ['DSF_RESOURCES']=str(a.resources);os.environ['DSF_EVIDENCE']=str(a.output.parent)
from audit_graph import G,U
C=collections.Counter(); files=[]; deps={}; textures=set(); fonts=set(); blocks=[]; texture_payloads=collections.defaultdict(set); local_payloads=collections.defaultdict(lambda:collections.defaultdict(set)); font_records=[]
def entries(b,o=0):
 for i in range(U(b,o+8)):
  q=o+16+i*16;t=b[q:q+4];x=o+U(b,q+4);n=U(b,q+12);yield t,x,n,o
  if t!=b'SDFD' and b[x:x+4]==b'CHNK':yield from entries(b,x)
for row in json.loads(a.manifest.read_text())['files']:
 name=row['file']; f=a.resources/name
 if not f.exists():
  import re
  f=a.resources/re.sub(r'\(\d+\)','',name)
 b=f.read_bytes(); digest=hashlib.sha256(b).hexdigest();assert digest==row['sha'] and len(b)==row['bytes'],name
 files.append(dict(file=name,bytes=len(b),sha=digest)); es=list(entries(b)); groups=collections.defaultdict(list)
 for t,x,n,o in es:groups[o].append((t,x,n))
 for group in groups.values():
  ids=[x for t,x,n in group if t==b'UIDC' and n==8];dds=[(x,n) for t,x,n in group if t==b'DXTC' and n>=128 and b[x:x+4]==b'DDS ']
  if len(ids)==len(dds)==1:
   uid=b[ids[0]:ids[0]+8].hex(); x,n=dds[0]; digest=hashlib.sha256(b[x:x+n]).hexdigest();textures.add(uid);texture_payloads[uid].add(digest);local_payloads[name][uid].add(digest)
  for t,x,n in group:
   if t==b'FNTD':
    h=f'{U(b,x+12):08x}';fonts.add(h);font_records.append((h,U(b,x),b[x+32:x+40].hex(),hashlib.sha256(b[x:x+n]).hexdigest()))
 if name.startswith(('GUI_','menusmaster')):
  blocks.extend((name,b,x) for t,x,n,o in es if t==b'SDFD' and U(b,x+4) in (171,173))
issues=[]; inventory=[]; pairs=[]
for name,b,sdf in blocks:
 g=G(b,sdf); version=U(b,sdf+4); C['pages']+=len(g.pages); names=collections.Counter(g.name(g.ptr(pg)).lower() for pg in g.pages)
 objs={x:k for x,k in g.cls.items() if k.startswith('CObject') and '::' not in k and g.ptr(x+16) in g.pages}; sizes=collections.defaultdict(set); res_objects=collections.defaultdict(list)
 def label(x):return g.name(g.ptr(x+4))
 def resource(x):
  r=g.ptr(x);return g.ptr(r+0x1c) if g.cls.get(r)=='IResNode' else None
 def floats(x,n):return struct.unpack_from('<'+'f'*n,b,g.st+x)
 def tex(r):
  im=resource(r+0x2c);uid=g.ptr(im+0x10) if g.cls.get(im)=='CResStillImage' else None
  return b[g.st+uid:g.st+uid+8].hex() if uid is not None else None
 def issue(kind,x,**kw):
  pg=g.ptr(x+16);issues.append(dict(kind=kind,file=name,sdf=sdf,version=version,page=pg,pageName=g.name(g.ptr(pg)),object=x,name=label(x),**kw))
 for pg in g.pages:
  for field in (0x40,0x48):
   layer=g.name(g.ptr(pg+field));
   if layer:C['layerReferences']+=1;C['layerResolved']+=names[layer.lower()]==1
 for x,k in objs.items():
  C[k]+=1
  if k in ('CObjectSprite','CObjectSprite3D'):
   r=resource(x+(0xbc if k=='CObjectSprite' else 0x104));sz=g.ptr(x+0xc0) if k=='CObjectSprite' else None
   size=floats(sz+4,2) if g.cls.get(sz)=='CSizeBase2D<0>' else None
   if g.cls.get(r)!='CResSprite':C['unboundSprites']+=1;issue('unboundSprite',x,size=size,resource=r);continue
   uid=tex(r)
   if uid:
    C['texturedSpriteBindings']+=1;C['resolvedTextureBindings']+=uid in textures
    C['uniquePayloadBindings']+=len(local_payloads[name].get(uid,texture_payloads[uid]))==1
    uv=floats(r+0x30,8)
    if any(not math.isfinite(v) or not 0<=v<=1 for v in uv):C['outOfRangeUV']+=1;issue('outOfRangeUV',x,resource=r,uid=uid,uv=uv)
    if size and all(math.isfinite(v) and 0<v<=16384 for v in size):sizes[r].add(size);res_objects[r].append(x)
   else:
    C['texturelessOrUnresolvedSprites']+=1
    C['explicitTexturelessSprites']+=g.ptr(r+0x2c) is None and g.w(r+0x2c)==0
  if k in ('CObjectText','CObjectText3D'):
   node=g.ptr(x+(0xc0 if k=='CObjectText' else 0x108)); fn=g.name(g.ptr(node+4)) if g.cls.get(node)=='IResNode' else ''
   if f'{zlib.crc32(fn.encode(),0xffffffff):08x}' not in fonts:C['absentFontObjects']+=1;issue('absentFont',x,font=fn)
 # Physical serialized call atoms; count only AD, exact descriptor name and shape.
 calls=0
 if version==173:
  for slot in g.rel:
   if slot<4 or slot+12>g.n or g.w(slot-4)!=10 or g.w(slot+4)!=1 or g.w(slot+8) not in (3,4):continue
   desc=g.ptr(slot); np=g.ptr(desc) if desc is not None else None
   if np is not None and b[g.st+np:g.st+np+18]==b'SetObjectResource\0':calls+=1
  C['setObjectResourceAtoms']+=calls
  # Candidate test pair: leaf normal 2D sprite, different textured destination with unanimous stored dimensions.
  children={g.ptr(x+0x3c) for x in objs}; resource_names=collections.defaultdict(list)
  for q,k in g.cls.items():
   if k=='IResNode' and g.cls.get(g.ptr(q+0x1c))=='CResSprite':resource_names[g.ptr(q+0x1c)].append(label(q))
  for pg in g.pages:
   eligible=[x for x in objs if objs[x]=='CObjectSprite' and g.ptr(x+16)==pg and x not in children and g.w(x+0x20)>>24==0 and g.w(x+0xac)==0 and g.w(x+0x6c)<=5 and resource(x+0xbc) in sizes]
   if not eligible:continue
   for x in eligible:
    old=resource(x+0xbc)
    for r,ss in sizes.items():
     if r==old or len(ss)!=1 or tex(r)==tex(old) or len(set(resource_names[r]))!=1 or not all(0<=v<=1 for v in floats(r+0x30,8)):continue
     if len(sizes[old])!=1 or ss==sizes[old]:continue
     pairs.append(dict(file=name,sdf=sdf,page=pg,pageName=g.name(g.ptr(pg)),object=x,name=label(x),source=old,destination=r,destinationName=resource_names[r][0],sourceSize=list(next(iter(sizes[old]))),destinationSize=list(next(iter(ss))),texture=tex(r)));break
    if pairs and pairs[-1]['sdf']==sdf and pairs[-1]['page']==pg:break
 inventory.append(dict(file=name,sdf=sdf,version=version,pages=len(g.pages),objects=len(objs),setObjectResourceAtoms=calls,positiveSizeResources=len(sizes),unanimousSizeResources=sum(len(v)==1 for v in sizes.values())))
result=dict(files=files,counts=dict(sorted(C.items())),fontHashes=sorted(fonts),fontRecords=[dict(hash=h,textureCount=n,atlas=uid,atlasUnique=len(texture_payloads[uid])==1,payloadSha256=sha) for h,n,uid,sha in sorted(set(font_records))],distinctTextureUids=len(textures),conflictingTextureUids=sorted(uid for uid,v in texture_payloads.items() if len(v)>1),blocks=inventory,issues=issues,testCandidates=pairs)
a.output.parent.mkdir(parents=True,exist_ok=True);a.output.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result['counts'],indent=2));print('candidate pairs',len(pairs))
