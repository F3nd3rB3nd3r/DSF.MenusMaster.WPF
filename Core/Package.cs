using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace DSF.MenusMaster.Core;
public sealed record Entry(string Tag,int Offset,int Length,int Parent,string Path);
public sealed record Texture(string Uid,int Offset,int Length,int Width,int Height,string FourCC);
public sealed record Block(int Sdf,int Version,int Pages,int Classes,int Relocations,int Objects);
public sealed record MenuObject(int Offset,string Class,string Name,int? Parent,uint Flags,uint Uid,int MaskBits,float[]? Pivot,float[]? Scale,bool PrivatePosition,bool PrivateScale,int? PositionMatrix,string? StoredText,string? TextureUid,string? ResourceClass,float[]? NativeSize);
public sealed record Page(int Sdf,int Offset,int Version,string Name,string Background,string Foreground,string Cursor,List<MenuObject> Objects) { public override string ToString()=> $"{Name} ({Objects.Count}) [0x{Sdf:X}:0x{Offset:X}]"; }
public sealed partial class Package {
    public string Sha256 {get;}
    public int Bytes {get;}
    public List<Entry> Directory {get;} = new();
    public List<Texture> Textures {get;} = new();
    public List<Block> Blocks {get;} = new();
    public List<Page> Pages {get;} = new();
    private readonly byte[] data;
    public byte[] ReadTexture(Texture texture) {Need(Textures.Contains(texture),"Unknown texture identity");Extent(texture.Offset,texture.Length);return data.AsSpan(texture.Offset,texture.Length).ToArray();}
    private int chunks;
    private Package(byte[] bytes) { data=bytes; Bytes=bytes.Length; Sha256=Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(); }
    public static Package Open(string path, bool dependency=false) => ParseOwned(ReadPackageFile(path),dependency);
    // Only the file-reading path transfers ownership. Public Parse still clones caller-owned bytes.
    static byte[] ReadPackageFile(string path){var length=new FileInfo(path).Length;Need(length>=16&&length<=128*1024*1024,"File size outside supported bounds");return File.ReadAllBytes(path);}
    public static Package Parse(byte[] bytes,bool dependency=false){Need(bytes.Length>=16&&bytes.Length<=128*1024*1024,"File size outside supported bounds");return ParseOwned((byte[])bytes.Clone(),dependency);}
    static Package ParseOwned(byte[] bytes,bool dependency){Need(bytes.Length>=16&&bytes.Length<=128*1024*1024,"File size outside supported bounds");var p=new Package(bytes);p.Chunk(0,bytes.Length,"",0);Need(dependency||p.Blocks.Count>0||p.Textures.Count>0,"No supported menu/texture data");return p;}
    internal static Package ReadMatchingDependency(string path,Package? previous){var bytes=ReadPackageFile(path);return previous!=null&&bytes.AsSpan().SequenceEqual(previous.data)?previous:ParseOwned(bytes,true);}
    static void Need([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool ok,string message) { if(!ok) throw new InvalidDataException(message); }
    void Extent(int a,int n) => Need(a>=0&&n>=0&&a<=data.Length-n,"File extent");
    uint U(int a) {Extent(a,4);return BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(a,4));}
    int I(int a) {uint n=U(a);Need(n<=int.MaxValue,"Integer outside supported bounds");return (int)n;}
    string Tag(int a) {Extent(a,4);return Encoding.ASCII.GetString(data,a,4);}
    string Hex(int a,int n) {Extent(a,n);return Convert.ToHexString(data.AsSpan(a,n)).ToLowerInvariant();}
    void Chunk(int b,int len,string path,int depth) {
        Extent(b,len);Need(depth<=20&&++chunks<=100000&&len>=16&&Tag(b)=="CHNK"&&I(b+4)==len&&U(b+12)==3,"Invalid CHNK header");
        int n=I(b+8);Need(n<=10000&&16+16*n<=len,"Invalid directory count");
        var rows=new List<Entry>(n);for(int i=0;i<n;i++){int a=b+16+i*16,p=I(a+4),s=I(a+12);Need(p>=16+16*n&&p<=len&&s<=len-p,"Entry outside CHNK");string t=Tag(a);rows.Add(new(t,b+p,s,b,path.Length==0?t:path+"/"+t));}
        int end=b+16+16*n;foreach(var r in rows.OrderBy(x=>x.Offset)){Need(r.Offset>=end,"Overlapping CHNK entries");end=r.Offset+r.Length;}
        var ids=rows.Where(x=>x.Tag=="UIDC").ToArray();var dds=rows.Where(x=>x.Tag=="DXTC").ToArray();if(ids.Length==1&&dds.Length==1&&ids[0].Length==8&&dds[0].Length>=128&&Tag(dds[0].Offset)=="DDS "){var a=dds[0].Offset;Textures.Add(new(Hex(ids[0].Offset,8),a,dds[0].Length,I(a+16),I(a+12),Tag(a+84).Replace("\0","")));}
        foreach(var r in rows){Directory.Add(r);if(r.Tag=="SDFD") Sdf(r);else if(r.Length>=16&&Tag(r.Offset)=="CHNK")Chunk(r.Offset,r.Length,r.Path,depth+1);}
    }
    void Sdf(Entry entry) {
        int b=entry.Offset,len=entry.Length;Need(len>=48&&Tag(b)=="SDF4"&&(U(b+4)==171||U(b+4)==173)&&U(b+8)==0&&U(b+12)==0,"Unsupported SDF header");int ver=I(b+4),start=b+20,size=I(b+16);Need(size<=len-48,"Truncated SDF");int end=start+size,nr=I(end+4),nv=I(end+8),nc=I(end+12);Need(U(end)==0&&U(end+16)==1&&nr<=1000000&&nv<=500000&&nc<=1024,"Unsupported SDF footer");long tail64=(long)end+20+4L*(nr+nv)+64L*nc;Need(tail64+8==(long)b+len,"Invalid footer extent");int rt=end+20,ct=rt+4*nr,nt=ct+4*nv,tail=(int)tail64;Need(U(tail+4)==0,"Invalid footer sentinel");
        uint Word(int a){Need(a>=0&&a<=size-4,"Payload word outside extent");return U(start+a);}
        int Int(int a){uint v=Word(a);Need(v<=int.MaxValue,"Payload integer overflow");return (int)v;}
        string Name(int? a){Need(a is not null&&a.Value>=0&&a.Value<size,"Missing string reference");int p=a!.Value,e=p,limit=Math.Min(size,p+1024);while(e<limit&&data[start+e]!=0){Need(data[start+e]>=32&&data[start+e]<127,"Non-ASCII name");e++;}Need(e<limit,"Unterminated name");return Encoding.ASCII.GetString(data,start+p,e-p);}
        var names=new string[nc];for(int i=0;i<nc;i++){int a=nt+64*i,e=0;while(e<64&&data[a+e]!=0)e++;Need(e<64,"Unterminated class name");var name=Encoding.ASCII.GetString(data,a,e);names[i]=name.StartsWith("MmDk::",StringComparison.Ordinal)?name[6..]:name;}
        var rel=new HashSet<int>();var cls=new Dictionary<int,string>();var incoming=new Dictionary<uint,List<int>>();for(int i=0;i<nr;i++){int a=I(rt+4*i);Need(a%4==0&&a<=size-4&&rel.Add(a),"Invalid relocation slot");if(ver==173){var q=Word(a);if(!incoming.TryGetValue(q,out var list)) incoming[q]=list=new();list.Add(a);}}
        for(int i=0;i<nv;i++){int a=I(ct+4*i);Need(a%4==0&&a<=size-4&&!rel.Contains(a)&&!cls.ContainsKey(a),"Invalid class slot");int c=Int(a);Need(c<names.Length,"Invalid class index");cls.Add(a,names[c]);}
        int? Ptr(int a){if(!rel.Contains(a))return null;int q=Int(a);Need(q<size,"Relocation target outside payload");return q;}
        string? Kind(int? a)=>a.HasValue&&cls.TryGetValue(a.Value,out var c)?c:null;
        int? root=Ptr(I(tail));Need(Kind(root)=="CMenu","Invalid menu root");int count=Int(root!.Value+0x1b0);int? arr=Ptr(root.Value+0x1b4);Need(count<=10000&&(count==0||(arr.HasValue&&arr.Value<=size-4*count)),"Invalid page array");var pp=new Dictionary<int,Page>();
        for(int i=0;i<count;i++){int? q=Ptr(arr!.Value+i*4);Need(q.HasValue&&q.Value<=size-0x138&&!pp.ContainsKey(q.Value),"Invalid page record");int a=q!.Value;string Layer(int f)=>Ptr(a+f) is int r?Name(r):"";var p=new Page(b,a,ver,Name(Ptr(a)),Layer(0x40),Layer(0x48),Layer(0x50),new());pp.Add(a,p);Pages.Add(p);}
        float[]? Typed(int a,string type,int n){int? q=Ptr(a);if(Kind(q)!=type||q!.Value>size-4-n*4)return null;var v=new float[n];for(int i=0;i<n;i++)v[i]=BitConverter.Int32BitsToSingle(unchecked((int)Word(q.Value+4+i*4)));return v.All(float.IsFinite)?v:null;}
        bool Owned(int? a,int len,int owner){if(ver!=173||!a.HasValue||a.Value>size-len||rel.Contains(a.Value)||!incoming.TryGetValue((uint)a.Value,out var list)||list.Count!=1||list[0]!=owner)return false;for(int i=1;i<len;i++)if(incoming.ContainsKey((uint)(a.Value+i))||i%4==0&&(rel.Contains(a.Value+i)||cls.ContainsKey(a.Value+i)))return false;return true;}
        foreach(var (a,c) in cls){if(!c.StartsWith("CObject",StringComparison.Ordinal)||c.Contains("::"))continue;int? owner=Ptr(a+0x10);if(!owner.HasValue||!pp.TryGetValue(owner.Value,out var p))continue;float[]? pivot=null,scale=null;bool ep=false,es=false;int? matrix=null;string? text=null,texture=null,resourceClass=null;float[]? native=null;if(c is "CObjectSprite" or "CObjectText" or "CObjectMesh2D" or "CObjectEmpty2D"){pivot=Typed(a+0x7c,"CMatrix2D",8);scale=Typed(a+0x94,"CSizeBase2D<1>",2);matrix=Ptr(a+0x7c);ep=pivot!=null&&Owned(matrix,40,a+0x7c);es=scale!=null&&Owned(Ptr(a+0x94),12,a+0x94);if(c!="CObjectEmpty2D"){native=Typed(a+(c=="CObjectText"?0xd0:0xc0),"CSizeBase2D<0>",2);int? node=Ptr(a+0xbc),r=Kind(node)=="IResNode"?Ptr(node!.Value+0x1c):null;resourceClass=Kind(r);if(c=="CObjectSprite"&&resourceClass=="CResSprite"){int? n=Ptr(r!.Value+0x2c),im=Kind(n)=="IResNode"?Ptr(n!.Value+0x1c):null;if(Kind(im)=="CResStillImage"&&Ptr(im!.Value+0x10) is int uid&&uid<=size-8)texture=Hex(start+uid,8);}if(c=="CObjectText"&&resourceClass=="CResText"&&Ptr(r!.Value+0x34) is int txt){try{int enc=Int(r.Value+0x2c),cap=Int(r.Value+0x30);Need(cap>0&&(enc is 0 or 1),"Text capacity or encoding");int stride=enc==1?2:1,limit=Math.Min(Math.Min(cap,8192),(size-txt)/stride),n=0;while(n<limit&&(data[start+txt+n*stride]!=0||(enc==1&&data[start+txt+n*stride+1]!=0)))n++;Need(n<limit,"Unterminated text");if(enc==1)text=new UnicodeEncoding(false,false,true).GetString(data,start+txt,n*2);else{int[] c1={0x20ac,0x81,0x201a,0x192,0x201e,0x2026,0x2020,0x2021,0x2c6,0x2030,0x160,0x2039,0x152,0x8d,0x17d,0x8f,0x90,0x2018,0x2019,0x201c,0x201d,0x2022,0x2013,0x2014,0x2dc,0x2122,0x161,0x203a,0x153,0x9d,0x17e,0x178};text=new string(data.AsSpan(start+txt,n).ToArray().Select(v=>(char)(v>=128&&v<=159?c1[v-128]:v)).ToArray());}}catch(InvalidDataException){}catch(DecoderFallbackException){}}}}
            p.Objects.Add(new(a,c,Name(Ptr(a+4)),Ptr(a+0x3c),Word(a+0x14),Word(a+0x1c),(int)(Word(a+0x20)>>24),pivot,scale,ep,es,matrix,text,texture,resourceClass,native));}
        foreach(var p in pp.Values){int? container=Ptr(p.Offset+0xac);Need(container.HasValue&&Int(container.Value+8)==p.Objects.Count,"Page object count mismatch");int? ix=Ptr(container!.Value+0x14);Need(ix.HasValue&&Int(ix.Value+0x14)==p.Objects.Count&&Int(ix.Value+0x10)>=p.Objects.Count,"Page lookup count mismatch");int? ia=Ptr(ix!.Value+8);Need(p.Objects.Count==0||(ia.HasValue&&ia.Value<=size-8*p.Objects.Count),"Page index extent");var by=p.Objects.ToDictionary(x=>x.Offset);var found=new HashSet<int>();uint last=0;for(int i=0;i<p.Objects.Count;i++){int a=ia!.Value+i*8;uint key=Word(a);int? q=Ptr(a+4);Need((i==0||key>last)&&q.HasValue&&by.ContainsKey(q.Value)&&found.Add(q.Value),"Page index identity/order");last=key;}foreach(var o in p.Objects){var seen=new HashSet<int>{o.Offset};var parent=o.Parent;while(parent.HasValue){Need(seen.Add(parent.Value)&&by.TryGetValue(parent.Value,out _),"Unresolved/cyclic hierarchy");parent=by[parent.Value].Parent;}}}
        Blocks.Add(new(b,ver,count,nv,nr,pp.Values.Sum(x=>x.Objects.Count)));
    }
}
