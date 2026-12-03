using System.Buffers.Binary;
using System.Text;

namespace DSF.MenusMaster.Core;

public sealed record DirectPageLink(int Sdf,int Page,int Button,int List,int Index,string Name,string Destination,int Reference,bool Writable);

public sealed partial class Package {
    // Independent reader for AD relocation metadata. Addresses are payload-relative.
    // AB is explicit opt-in; its incoming graph is used only by the dedicated
    // bounded SplitScreen authoring path. AD compiler gates remain unchanged.
    private sealed class AdGraph {
        readonly Package p;
        public int Start {get;}
        public int Size {get;}
        public int RootReferenceSlot {get;}
        readonly int relocationTable;
        readonly int relocationCount;
        public bool ReadLegacy {get;}
        public readonly HashSet<int> Relocations=new();
        public readonly Dictionary<int,string> Classes=new();
        public readonly Dictionary<int,List<int>> Incoming=new();
        public AdGraph(Package p,int sdf,bool readLegacy=false,bool legacyOwnership=false) {
            this.p=p;Need(p.Blocks.Any(b=>b.Sdf==sdf&&(b.Version==173||readLegacy&&b.Version==171)),"AD SDF required (AB permitted only for explicit legacy profile)");
            ReadLegacy=readLegacy;
            Start=checked(sdf+20);Size=p.I(sdf+16);int end=checked(Start+Size),nr=p.I(end+4),nv=p.I(end+8),nc=p.I(end+12),rt=end+20,ct=checked(rt+4*nr),nt=checked(ct+4*nv);
            Need(nr<=1000000&&nv<=500000&&nc<=1024,"AD table bounds");
            relocationTable=rt;relocationCount=nr;RootReferenceSlot=p.I(checked(nt+64*nc));
            string[] names=new string[nc];for(int i=0;i<nc;i++){int a=nt+64*i,n=0;while(n<64&&p.data[a+n]!=0)n++;Need(n<64,"Unterminated class name");var name=Encoding.ASCII.GetString(p.data,a,n);names[i]=name.StartsWith("MmDk::",StringComparison.Ordinal)?name[6..]:name;}
            for(int i=0;i<nr;i++){int a=p.I(rt+4*i);Need((a&3)==0&&Relocations.Add(a),"Duplicate/unaligned relocation");uint raw=Word(a);if((readLegacy&&!legacyOwnership)||raw>=Size)continue;int q=(int)raw;if(!Incoming.TryGetValue(q,out var list))Incoming[q]=list=new();list.Add(a);}
            for(int i=0;i<nv;i++){int a=p.I(ct+4*i),k=Int(a);Need((a&3)==0&&!Relocations.Contains(a)&&k<names.Length&&!Classes.ContainsKey(a),"Invalid class slot");Classes.Add(a,names[k]);}
        }
        public uint Word(int a){Need(a>=0&&a<=Size-4,"Payload word outside extent");return p.U(Start+a);}
        public int Int(int a){uint v=Word(a);Need(v<=int.MaxValue,"Payload integer overflow");return (int)v;}
        public int? Ptr(int a){if(!Relocations.Contains(a))return null;int q=Int(a);Need(q<Size,"Dereferenced target outside payload");return q;}
        public int? InPayloadPointer(int slot)=>Relocations.Contains(slot)&&Word(slot)<Size?(int)Word(slot):null;
        public string Name(int a){Need(a>=0&&a<Size,"String extent");int n=0;while(n<1024&&a+n<Size&&p.data[Start+a+n]!=0){byte b=p.data[Start+a+n];Need(b>=32&&b<127,"Non-ASCII page or button name");n++;}Need(n<1024&&a+n<Size,"Unterminated name");return Encoding.ASCII.GetString(p.data,Start+a,n);}
        public bool PrivateWord(int a)=>!ReadLegacy&&Relocations.Contains(a)&&!Classes.ContainsKey(a)&&!Incoming.ContainsKey(a)&&Enumerable.Range(1,3).All(i=>!Incoming.ContainsKey(a+i)&&!Relocations.Contains(a+i)&&!Classes.ContainsKey(a+i));
        public bool ArrayOk(int? a,int count,int stride)=>count>=0&&(count==0||a.HasValue&&a.Value>=0&&a.Value<=Size-checked(count*stride));
        public Dictionary<int,int> RelocationEntries(IEnumerable<int> slots){
            var pending=slots.Where(Relocations.Contains).ToHashSet();
            var entries=new Dictionary<int,int>(pending.Count);
            for(int i=0;i<relocationCount&&pending.Count>0;i++){
                int fileOffset=relocationTable+4*i, slot=p.I(fileOffset);
                if(pending.Remove(slot))entries.Add(slot,fileOffset);
            }
            return entries;
        }
    }
    private List<DirectPageLink> DirectLinks(Page page,AdGraph g) {
        var links=new List<DirectPageLink>();var seenLists=new HashSet<int>();var seenButtons=new HashSet<int>();int a=page.Offset,n=g.Int(a+0x1c);int? q=g.Ptr(a+0x24);
        Need(n<=100&&g.ArrayOk(q,n,24),"Input zone extent");
        for(int i=0;i<n;i++) {
            int t=q!.Value+24*i;Need(g.Ptr(t+8)==a,"Input zone owner");if(g.Ptr(t+16) is not int z)continue;
            Need(z<=g.Size-80,"Button zone extent");
            for(int j=0;j<4;j++) {
                int l=z+20*j,c=g.Int(l+4);int? arr=g.Ptr(l+8);Need(g.Ptr(l+16)==a&&c<=100&&g.ArrayOk(arr,c,4),"Button zone owner/extent");
                for(int k=0;k<c;k++) {
                    int li=g.Ptr(arr!.Value+4*k)??throw new InvalidDataException("Missing button list");Need(g.Ptr(li+0xa8)==l&&seenLists.Add(li),"Button list owner/identity");int m=(int)(g.Word(li+0x58)&65535);int? ba=g.Ptr(li+0x48);Need(m<=1000&&g.ArrayOk(ba,m,4),"Button array extent");
                    for(int index=0;index<m;index++) {
                        int v=g.Ptr(ba!.Value+4*index)??throw new InvalidDataException("Missing button record");Need(g.Ptr(v+0xc0)==li&&g.Classes.TryGetValue(v,out var type)&&type.Contains("button",StringComparison.OrdinalIgnoreCase)&&seenButtons.Add(v),"Button owner/index/class");
                        if(g.Classes[v]!="CbuttonPage")continue;
                        int? reference=g.Ptr(v+0xc4);int name=g.Ptr(v+4)??throw new InvalidDataException("Missing button name");
                        string destination=reference.HasValue?g.Name(reference.Value):"";bool writable=reference.HasValue&&!g.Classes.ContainsKey(reference.Value)&&g.PrivateWord(v+0xc4)&&g.Incoming.TryGetValue(v,out var owners)&&owners.Contains(ba.Value+4*index);
                        links.Add(new(page.Sdf,page.Offset,v,li,index,g.Name(name),destination,reference??-1,writable));
                    }
                }
            }
        }
        return links;
    }
    public IReadOnlyList<DirectPageLink> ReadAllDirectPageLinks() {
        var all=new List<DirectPageLink>();foreach(var group in Pages.Where(p=>p.Version==173).GroupBy(p=>p.Sdf)){var g=new AdGraph(this,group.Key);foreach(var p in group)all.AddRange(DirectLinks(p,g));}return all;
    }
    public IReadOnlyList<DirectPageLink> ReadDirectPageLinks(int sdf,int page) {
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);return DirectLinks(p,new AdGraph(this,sdf));
    }
    private byte[] CompileLegacyDirectPageLink(int sdf,int page,int button,string name,int destination) {
        Need(CanCompile,"Authenticated original or replay-verified session required");
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);
        var link=DirectLinks(p,g).Single(b=>b.Button==button&&b.Name==name);Need(link.Writable,"Protected button destination");
        var destinations=Pages.Where(t=>t.Sdf==sdf&&t.Offset==destination&&t.Version==173).Take(2).ToArray();Need(destinations.Length==1,"Destination page is missing or ambiguous");var dst=destinations[0];Need(Pages.Count(t=>t.Sdf==sdf&&string.Equals(t.Name,dst.Name,StringComparison.OrdinalIgnoreCase))==1,"Destination name is ambiguous");
        int reference=g.Ptr(dst.Offset)??throw new InvalidDataException("Missing destination name relocation");Need(!g.Classes.ContainsKey(reference)&&g.Name(reference)==dst.Name,"Invalid destination name reference");Need(g.Int(button+0xc4)==link.Reference,"Stale destination reference");
        var copy=(byte[])data.Clone();BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(g.Start+button+0xc4,4),reference);
        var check=Parse(copy);var after=check.ReadDirectPageLinks(sdf,page).Single(b=>b.Button==button&&b.Name==name);Need(check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count&&after.Reference==reference&&after.Destination==dst.Name,"Destination reparse mismatch");return copy;
    }
    /// <summary>Corrected public direct-link authoring. Historical pointer-only
    /// behavior is private and used exclusively for legacy journal replay.</summary>
    public byte[] CompileDirectPageLink(int sdf,int page,int button,string name,int destination){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(ReadDirectPageLinks(sdf,page).Any(b=>b.Button==button&&b.Name==name),"Direct navigation identity mismatch");return CompileSafeDirectPageLink(sdf,page,button,destination);
    }
    /// <summary>Corrected retargeting profile for new journals.</summary>
    public byte[] CompileSafeDirectPageLink(int sdf,int page,int button,int destination){
        Need(CanCompile,"Authenticated original or replay-verified session required");
        var link=ReadDirectPageLinks(sdf,page).Single(b=>b.Button==button);var g=new AdGraph(this,sdf);
        int slot=button+0xc8;
        Need(HasWritableDestinationSize(g,button),"Unsupported destination length field");
        var dst=Pages.Single(t=>t.Sdf==sdf&&t.Offset==destination&&t.Version==173);Need(dst.Name.Length is >0 and <=510&&dst.Name.All(c=>c>=32&&c<=126),"Unsupported destination string");
        // The old method validates pointer identity, scope and destination uniqueness.
        var copy=CompileLegacyDirectPageLink(sdf,page,button,link.Name,destination);
        uint length=((uint)(dst.Name.Length+1)<<16)|1u;BinaryPrimitives.WriteUInt32LittleEndian(copy.AsSpan(g.Start+slot,4),length);
        var check=Parse(copy);var cg=new AdGraph(check,sdf);var after=check.ReadDirectPageLinks(sdf,page).Single(b=>b.Button==button&&b.Name==link.Name);
        Need(cg.Word(slot)==length&&after.Destination==dst.Name&&after.Reference==cg.Ptr(dst.Offset),"Safe navigation reparse mismatch");return copy;
    }
    public byte[] CompileBaseScale(int sdf,int page,int obj,string name,float x,float y) {
        Need(CanCompile,"Authenticated original or replay-verified session required");
        Need(float.IsFinite(x)&&float.IsFinite(y)&&Math.Abs(x)<=32&&Math.Abs(y)<=32&&Math.Abs(x)>=.0001&&Math.Abs(y)>=.0001,"Scale bounds");
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var o=p.Objects.Single(t=>t.Offset==obj&&t.Name==name);Need(o.PrivateScale&&o.Scale is {Length:2}&&o.Scale.All(v=>float.IsFinite(v)&&Math.Abs(v)<=32),"Private AD scale required");
        var g=new AdGraph(this,sdf);Need(o.Class=="CObjectEmpty2D"||g.Word(obj+0xac)==0,"Constrained or unresolved scale is protected");
        int q=g.Ptr(obj+0x94)??throw new InvalidDataException("Missing scale relocation");Need(g.Classes.GetValueOrDefault(q)=="CSizeBase2D<1>","Scale class mismatch");
        Need(g.Word(q+4)==unchecked((uint)BitConverter.SingleToInt32Bits(o.Scale![0]))&&g.Word(q+8)==unchecked((uint)BitConverter.SingleToInt32Bits(o.Scale[1])),"Stale source scale");
        var copy=(byte[])data.Clone();BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(g.Start+q+4,4),BitConverter.SingleToInt32Bits(x));BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(g.Start+q+8,4),BitConverter.SingleToInt32Bits(y));
        var check=Parse(copy);var after=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page).Objects.Single(t=>t.Offset==obj&&t.Name==name);
        Need(check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count&&after.Scale is {Length:2}&&BitConverter.SingleToInt32Bits(after.Scale[0])==BitConverter.SingleToInt32Bits(x)&&BitConverter.SingleToInt32Bits(after.Scale[1])==BitConverter.SingleToInt32Bits(y),"Scale reparse mismatch");return copy;
    }
}
