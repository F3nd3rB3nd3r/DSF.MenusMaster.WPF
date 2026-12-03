import struct, pathlib, hashlib, collections,json
u=lambda b,o:struct.unpack_from('<I',b,o)[0]
def chunks(b,base=0,size=None):
 size=len(b) if size is None else size
 assert b[base:base+4]==b'CHNK' and u(b,base+4)==size
 for i in range(u(b,base+8)):
  a=base+16+16*i;t=b[a:a+4].decode('ascii');off=base+u(b,a+4);n=u(b,a+12)
  assert base<=off and off+n<=base+size
  if t=='SDFD': yield off,n
  elif b[off:off+4]==b'CHNK':yield from chunks(b,off,n)
class Sdf:
 def __init__(self,b,o,n):
  self.base=o; self.start=o+20; self.b=b; self.v=u(b,o+4);sz=u(b,o+16);e=self.start+sz;nr,nv,nc=struct.unpack_from('<III',b,e+4);rt=e+20;ct=rt+4*nr;nt=ct+4*nv;tail=nt+64*nc
  assert tail+8==o+n
  self.r=set(struct.unpack_from('<%dI'%nr,b,rt));cs=struct.unpack_from('<%dI'%nv,b,ct);names=[b[nt+i*64:nt+i*64+64].split(b'\0')[0].decode().removeprefix('MmDk::') for i in range(nc)];self.c={a:names[self.w(a)] for a in cs};self.inbound=collections.defaultdict(list)
  for a in self.r:self.inbound[self.w(a)].append(a)
  root=self.p(u(b,tail));assert self.c[root]=='CMenu';ar=self.p(root+0x1b4);self.pages={self.p(ar+i*4):self.name(self.p(self.p(ar+i*4))) for i in range(self.w(root+0x1b0))}
 def w(self,a):return u(self.b,self.start+a)
 def p(self,a):return self.w(a) if a in self.r else None
 def name(self,a):return self.b[self.start+a:self.start+a+1024].split(b'\0')[0].decode('ascii',errors='replace') if a is not None else ''
 def f(self,a):return struct.unpack_from('<f',self.b,self.start+a)[0]
 def objects(self,page):return {a:(c,self.name(self.p(a+4))) for a,c in self.c.items() if c.startswith('CObject') and '::' not in c and self.p(a+0x10)==page}
 def buttons(self,page):
  for a,c in self.c.items():
   if c not in ('CbuttonPage','CButtonPage'):continue
   li=self.p(a+0xc0)
   if li is None:continue
   z=self.p(li+0xa8)
   if z is None or self.p(z+0x10)!=page:continue
   yield a,self.name(self.p(a+4)),self.name(self.p(a+0xc4)),self.w(a+0xc8),self.p(a+12),li
 def objinfo(self,a):
  q=self.p(a+0x7c);s=self.p(a+0x94);r=self.p(a+0xbc);rr=self.p(r+0x1c) if r is not None else None
  return dict(object=hex(a),cls=self.c[a],name=self.name(self.p(a+4)),parent=hex(self.p(a+0x3c)) if self.p(a+0x3c)!=None else None,position_matrix=hex(q) if q!=None else None,position=[self.f(q+28),self.f(q+32)] if q!=None and self.c.get(q)=='CMatrix2D' else None,scale_record=hex(s) if s!=None else None,scale=[self.f(s+4),self.f(s+8)] if s!=None and self.c.get(s)=='CSizeBase2D<1>' else None,resource_node=hex(r) if r!=None else None,resource_name=self.name(self.p(r+4)) if r!=None else None,resource_class=self.c.get(rr),resource_record=hex(rr) if rr!=None else None,stored_text=self.name(self.p(rr+0x34)) if self.c.get(rr)=='CResText' else None)
def read(path):
 b=path.read_bytes();return b,[Sdf(b,o,n) for o,n in chunks(b)]
def chain(s,head,nextoff):
 seen=set()
 while head is not None:
  assert head not in seen;seen.add(head);yield head;head=s.p(head+nextoff)
def info(path):
 b,ss=read(path);s=next(s for s in ss if 'Main Menu' in s.pages.values());p=next(a for a,n in s.pages.items() if n=='Main Menu');assert s.v==173
 objs=s.objects(p);buttons=list(s.buttons(p));base=dict(file=path.name,sha256=hashlib.sha256(b).hexdigest(),bytes=len(b),sdf=hex(s.base),payload_start=hex(s.start),main_page=hex(p),page_count=len(s.pages),object_count=len(objs),class_count=len(s.c),relocation_count=len(s.r),buttons=[dict(offset=hex(a),name=n,destination=d,destination_metadata=hex(meta),visual=hex(o) if o is not None else None,button_list=hex(li)) for a,n,d,meta,o,li in buttons]);return b,s,p,base
def run(folder):
 names=['GUI_FrontEnd(10).fchunk','GUI_FrontEnd_ChapterSelect_Control.fchunk','GUI_FrontEnd_ChapterSelect_NewButton.fchunk'];(b0,s0,p0,o0),(bc,sc,pc,oc),(b,s,p,out)=[info(folder/n) for n in names]
 assert o0['sha256']=='f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28'
 assert oc['sha256']=='92f1ad7872af6d2dfc2ec7f3ee54a243c06b9c61837398dee6fdce613df66f41'
 assert out['sha256']=='c294d5be2677fcf84779eccb9d52df04a1fc9d65d53a0ddedae005e84713b8bd'
 assert len(b0)==len(bc);diff=[dict(file_offset=hex(i),before=f'{x:02X}',after=f'{y:02X}') for i,(x,y) in enumerate(zip(b0,bc)) if x!=y]
 a,n,d,meta,obj,li=next(x for x in s.buttons(p) if x[1]=='buttonChapterSelect');assert d=='ChapterSelect' and s.c[a]=='CbuttonPage'
 array=s.p(li+0x48);count=s.w(li+0x58)&65535;index=s.w(a+0xbc);assert s.p(array+index*4)==a and index<count
 new_objects=[s.objinfo(q) for q in s.objects(p) if q not in s0.objects(p0)];assert len(new_objects)==6 and len(s.objects(p))-len(s0.objects(p0))==6
 assert s.c[obj]=='CObjectText' and s.objinfo(obj)['stored_text']=='CHAPTER SELECT'
 events=[]
 for e in chain(s,s.p(a+16),16):
  assert s.p(e+12)==a
  events.append(dict(offset=hex(e),cls=s.c[e],family=s.w(e+4),subtype=s.w(e+8),command_chain=hex(s.p(e+20)) if s.c[e]=='CbuttonParamCommand' and s.p(e+20) is not None else None))
 scenes=[]
 for scene in chain(s,s.p(s.p(p+0xc4)+0xc),0x28):
  for item in chain(s,s.p(scene+0x40),12):
   if s.p(item+4)!=obj:continue
   tracks=[]
   for tr in chain(s,s.p(item+8),20):
    ch=s.w(tr+12);v=s.p(tr+8);anim=s.p(tr+4);typ=s.w(tr+16)
    tracks.append(dict(offset=hex(tr),id=ch,format=typ,value_slot=hex(v) if v is not None else None,constant=s.f(v) if v is not None and typ==6 else s.w(v) if v is not None and typ==5 else None,animator=hex(anim) if anim is not None else None))
   scenes.append(dict(scene=s.name(s.p(scene)),offset=hex(scene),member=hex(item),tracks=tracks))
 q=s.p(obj+0x7c);scale=s.p(obj+0x94);res=s.p(obj+0xbc);text=s.p(res+0x1c);buf=s.p(text+0x34)
 field_specs=[('native button record',a),('button visual ref',a+12),('button event list ref',a+16),('button list ref',a+0xc0),('destination ref',a+0xc4),('destination length/metadata',a+0xc8),('destination string',s.p(a+0xc4)),('button array member ref',array+index*4),('visual object',obj),('visual parent ref',obj+0x3c),('position matrix ref',obj+0x7c),('position X float',q+28),('position Y float',q+32),('scale X float',scale+4),('scale Y float',scale+8),('rotation float',obj+0x98),('resource node ref',obj+0xbc),('resource node',res),('text resource',text),('text buffer ref',text+0x34),('text buffer',buf)]
 addresses=[dict(field=n,payload_offset=hex(v),file_offset=hex(s.start+v),raw4=b[s.start+v:s.start+v+4].hex(),is_relocation=v in s.r) for n,v in field_specs]
 return dict(original=o0,control=oc,generated=out,control_changed_bytes=diff,new_objects=new_objects,new_button=dict(offset=hex(a),visual=hex(obj),destination=d,destination_metadata=hex(meta),expected_metadata=hex((len(d)+1)<<16|1),metadata_matches=(meta>>16)==len(d)+1,button_index=index,list_count=count,events=events),root_visual_scene_members=scenes,field_addresses=addresses)
if __name__=='__main__':
 import argparse
 ap=argparse.ArgumentParser(description='Read-only provenance trace of three exact historical retail AD fixtures');ap.add_argument('folder',type=pathlib.Path);ap.add_argument('--out',type=pathlib.Path,default=pathlib.Path('ad_trace.json'));args=ap.parse_args();r=run(args.folder);args.out.write_text(json.dumps(r,indent=2)+'\n');print('PASS: authenticated fixture hashes; six added objects, button registration, resource text, event ownership and scene tracks verified')
