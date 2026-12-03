import struct as s, pathlib, collections as c,json,os
RESOURCES=pathlib.Path(os.environ["DSF_RESOURCES"])
EVIDENCE=pathlib.Path(os.environ["DSF_EVIDENCE"])
EVIDENCE.mkdir(parents=True,exist_ok=True)
U=lambda b,a:s.unpack_from('<I',b,a)[0]
def chunks(b,o=0):
 for i in range(U(b,o+8)):
  a=o+16+i*16;t=b[a:a+4];p=o+U(b,a+4);n=U(b,a+12)
  if t==b'SDFD' and U(b,p+4)==173:yield p,n
  elif b[p:p+4]==b'CHNK':yield from chunks(b,p)
class G:
 def __init__(self,b,o):
  self.b=b;self.o=o;self.st=o+20;self.n=U(b,o+16);e=self.st+self.n;nr,nv,nc=s.unpack_from('<III',b,e+4);r=e+20;ct=r+4*nr;nt=ct+4*nv
  self.rel=list(s.unpack_from('<%dI'%nr,b,r));self.rs=set(self.rel);self.cls={a:b[nt+64*self.w(a):nt+64*(self.w(a)+1)].split(b'\0')[0].decode().removeprefix('MmDk::') for a in s.unpack_from('<%dI'%nv,b,ct)};self.inc=c.defaultdict(list)
  for a in self.rel:self.inc[self.w(a)].append(a)
  self.menu=next(a for a,k in self.cls.items() if k=='CMenu'); self.pages=[self.ptr(self.ptr(self.menu+0x1b4)+4*i) for i in range(self.w(self.menu+0x1b0))]
 def w(self,a):return U(self.b,self.st+a)
 def ptr(self,a):return self.w(a) if a in self.rs else None
 def name(self,a):return self.b[self.st+a:self.b.index(0,self.st+a)].decode('ascii','replace') if a is not None else ''
 def chain(self,a,link):
  seen=set()
  while a is not None:
   assert a not in seen;seen.add(a);yield a;a=self.ptr(a+link)
 def words(self,a,n):return [self.w(a+4*i) for i in range(n)]
 def slots(self,a,n):return [i for i in range(0,n,4) if a+i in self.rs]
if __name__=='__main__':
 hist=c.Counter(); examples={}; branches=c.Counter(); exb={}; rows=[]
 for p in RESOURCES.glob('*'):
  if not p.name.startswith(('GUI_','menusmaster')):continue
  b=p.read_bytes()
  for o,n in chunks(b):
   g=G(b,o)
   for pg in g.pages:
    for a in g.chain(g.ptr(g.ptr(pg+0xb0)+8),60):
     d=g.ptr(a+8);trigger=g.name(g.ptr(d+4)) if d is not None else "";e=g.ptr(a+12);at=g.ptr(e) if e is not None else None;cnt=g.w(e+12) if e is not None else 0;atoms=[g.words(at+16*i,4) for i in range(cnt)];sig=tuple((x[0],x[2],x[3]) for x in atoms)
     if trigger=='Manual':
      hist[sig]+=1; examples.setdefault(sig,dict(file=p.name,sdf=o,page=pg,pageName=g.name(g.ptr(pg)),action=a,name=g.name(g.ptr(a)),expr=e,header=g.words(e,7),atoms=atoms,slots=g.slots(at,16*cnt),exprSlots=g.slots(e,28)))
      rows.append((p.name,o,pg,a,e,at,atoms))
     h=g.ptr(a+52)
     if h is None:continue
     items=list(g.chain(g.ptr(h),4));k=tuple(g.cls.get(q) for q in items)
     if any(x in ('CExpressionItemIf','CExpressionItemGoto') for x in k):
      branches[k]+=1;exb.setdefault(k,dict(file=p.name,sdf=o,page=pg,action=a,name=g.name(g.ptr(a)),items=[dict(offset=q,kind=g.cls[q],words=g.words(q,5 if g.cls[q]=='CExpressionItemIf' else 4)) for q in items]))
 print('manual',sum(hist.values()),'shapes',len(hist),'branches',sum(branches.values()))
 for k,v in hist.most_common(25):print(v,k,examples[k])
 print('branch examples',[(v,k) for k,v in branches.most_common(10)])
 (EVIDENCE/'audit-raw.json').write_text(json.dumps({'manualShapes':[dict(count=v,**examples[k]) for k,v in hist.most_common()],'branchShapes':[dict(count=v,**exb[k]) for k,v in branches.most_common()]},indent=2))
