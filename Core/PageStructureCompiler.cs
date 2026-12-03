using System.Text;

namespace DSF.MenusMaster.Core;

public sealed record BlankPagePlan(int Sdf,int Page,string Name,int Allocations,int Bytes,string Background,string Foreground,string Cursor);
public sealed partial class Package {
    private sealed record PageSpanProfile(string Role,int Size,(int Field,string Target)[] References);
    // All eleven audited empty, action-free pages share this exact role graph.
    // Size 0 denotes an aligned, null-terminated string, not an unknown extent.
    private static readonly PageSpanProfile[] EmptyPageProfile={
        new("p",316,new (int,string)[]{(0x0,"p.0"),(0x20,"p.20"),(0x24,"p.24"),(0x28,"p.28"),(0x30,"p.30"),(0x38,"p.38"),(0x40,"p.40"),(0x48,"p.48"),(0x50,"p.50"),(0xac,"p.ac"),(0xb0,"p.b0"),(0xb4,"p.b4"),(0xb8,"menu"),(0xbc,"p.bc"),(0xc0,"p.c0"),(0xc4,"p.c4"),(0x11c,"p.11c")}),
        new("p.0",0,new (int,string)[]{}),
        new("p.20",416,new (int,string)[]{}),
        new("p.24",24,new (int,string)[]{(0x0,"p.24.0"),(0x8,"p"),(0x10,"p.24.10")}),
        new("p.28",16,new (int,string)[]{(0x4,"p"),(0xc,"menu8")}),
        new("p.30",0,new (int,string)[]{}),
        new("p.38",0,new (int,string)[]{}),
        new("p.40",0,new (int,string)[]{}),
        new("p.48",0,new (int,string)[]{}),
        new("p.50",0,new (int,string)[]{}),
        new("p.ac",40,new (int,string)[]{(0x4,"p.ac.4"),(0x14,"p.ac.14"),(0x1c,"p.ac.1c")}),
        new("p.b0",20,new (int,string)[]{(0x0,"menu"),(0x4,"p"),(0xc,"p.28")}),
        new("p.b4",4,new (int,string)[]{(0x0,"p.b4.0")}),
        new("p.bc",12,new (int,string)[]{(0x0,"menu"),(0x4,"p")}),
        new("p.c0",12,new (int,string)[]{(0x0,"manager")}),
        new("p.c4",48,new (int,string)[]{(0x0,"p.c4.0"),(0x8,"p"),(0xc,"p.c4.c")}),
        new("p.11c",8,new (int,string)[]{(0x4,"p")}),
        new("p.24.0",16,new (int,string)[]{}),
        new("p.24.10",80,new (int,string)[]{(0x10,"p"),(0x24,"p"),(0x38,"p"),(0x4c,"p")}),
        new("p.ac.4",16,new (int,string)[]{(0x0,"p.ac.4.0"),(0x8,"p.ac.4.8"),(0xc,"p.ac.4.c")}),
        new("p.ac.14",32,new (int,string)[]{}),
        new("p.ac.1c",4,new (int,string)[]{}),
        new("p.b4.0",28,new (int,string)[]{(0x0,"p.b4.0.0"),(0x8,"p"),(0x10,"p.b4.0.10")}),
        new("p.c4.0",0,new (int,string)[]{}),
        new("p.c4.c",304,new (int,string)[]{(0x0,"p.c4.c.0"),(0xc,"p.c4"),(0x14,"p.ac"),(0x18,"p.c0")}),
        new("p.ac.4.0",4,new (int,string)[]{}),
        new("p.ac.4.8",28,new (int,string)[]{(0x10,"p.ac.4.8.10"),(0x18,"p.ac.4.8.18")}),
        new("p.ac.4.c",16,new (int,string)[]{(0x0,"p.ac.4.c.0"),(0x8,"p.ac.4.c.8")}),
        new("p.b4.0.0",8,new (int,string)[]{}),
        new("p.b4.0.10",36,new (int,string)[]{(0x18,"p.c4.c"),(0x1c,"p")}),
        new("p.c4.c.0",8,new (int,string)[]{}),
        new("p.ac.4.8.10",32,new (int,string)[]{}),
        new("p.ac.4.8.18",28,new (int,string)[]{(0x10,"p.ac.4.8.18.10"),(0x18,"p.ac.4.8.18.18")}),
        new("p.ac.4.c.0",4,new (int,string)[]{}),
        new("p.ac.4.c.8",28,new (int,string)[]{(0x10,"p.ac.4.c.8.10")}),
        new("p.ac.4.8.18.10",32,new (int,string)[]{}),
        new("p.ac.4.8.18.18",28,new (int,string)[]{(0x10,"p.ac.4.8.18.18.10"),(0x18,"p.ac.4.8.18.18.18")}),
        new("p.ac.4.c.8.10",32,new (int,string)[]{}),
        new("p.ac.4.8.18.18.10",32,new (int,string)[]{}),
        new("p.ac.4.8.18.18.18",28,new (int,string)[]{(0x10,"p.ac.4.8.18.18.18.10")}),
        new("p.ac.4.8.18.18.18.10",32,new (int,string)[]{}),
    };
    private sealed record PageSpan(int Offset,int Size,PageSpanProfile Profile);
    private sealed record EmptyPageGraph(int Menu,int Array,int[] Pages,Dictionary<string,int> Roles,PageSpan[] Spans);
    private static uint PagePacked(string s)=>checked((uint)(s.Length+1)<<16)|1u;
    private static string PagePath(string name)=>"Pages\\"+name+"\\"+name+".xml";
    private (int Menu,int Array,int[] Pages) ReadPageRegistration(AdGraph g,Page p){
        int menu=RequiredPtr(g,p.Offset+0xb8),ar=RequiredPtr(g,menu+0x1b4),count=g.Int(menu+0x1b0);
        Need(GraphKind(g,menu)=="CMenu"&&count is >0 and <10000&&SingleOwner(g,ar,checked(count*4),menu+0x1b4)&&RefSlots(g,ar,count*4).SequenceEqual(Enumerable.Range(0,count).Select(i=>ar+4*i)),"Menu page array shape/owner");
        var pages=Enumerable.Range(0,count).Select(i=>RequiredPtr(g,ar+4*i)).ToArray();Need(pages.SequenceEqual(Pages.Where(q=>q.Sdf==p.Sdf).Select(q=>q.Offset))&&pages.Distinct().Count()==count,"Menu page registration mismatch");
        return (menu,ar,pages);
    }
    private EmptyPageGraph PlanEmptyPage(AdGraph g,Page p){
        Need(p.Version==173&&p.Objects.Count==0,"Requires empty SDF 173 page");
        var (menu,ar,pages)=ReadPageRegistration(g,p);
        int count=pages.Length;
        var roles=new Dictionary<string,int>{{"p",p.Offset},{"menu",menu},{"menu8",RequiredPtr(g,menu+8)},{"manager",RequiredPtr(g,menu+0x4c)}};
        var spans=new List<PageSpan>();var boundaries=g.Classes.Keys.Concat(g.Incoming.Keys).Distinct().Order().ToArray();
        foreach(var profile in EmptyPageProfile){
            int a=roles[profile.Role],n=profile.Size==0?AlignTo(g.Name(a).Length+1,4):profile.Size;
            int i=Array.BinarySearch(boundaries,a);Need(i>=0&&i+1<boundaries.Length&&a%4==0&&a<=g.Size-n,"Unconfirmed empty-page allocation extent: "+profile.Role);
            // A generated shell's final 32-byte index precedes its original page
            // array. On later page creation the array's relocations are retired,
            // so the next live boundary moves. Accept only the exact old page
            // array prefix (including this page), not arbitrary trailing bytes.
            int next=boundaries[i+1];int oldCount=Array.IndexOf(pages,p.Offset)+1;
            bool retiredArray=profile.Role=="p.ac.4.8.18.18.18.10"&&oldCount>0&&oldCount<count&&next==a+n+4*oldCount&&RefSlots(g,a+n,4*oldCount).Length==0&&Enumerable.Range(0,oldCount).All(j=>g.Word(a+n+4*j)==pages[j]);
            Need(next==a+n||retiredArray,"Unconfirmed empty-page allocation extent: "+profile.Role);
            Need(Enumerable.Range(a,n).All(q=>!g.Classes.ContainsKey(q))&&RefSlots(g,a,n).Select(q=>q-a).SequenceEqual(profile.References.Select(r=>r.Field)),"Unexpected empty-page relocation/class profile: "+profile.Role);
            foreach(var r in profile.References){int target=RequiredPtr(g,a+r.Field);if(roles.TryGetValue(r.Target,out int expected))Need(target==expected,"Empty-page reference identity: "+r.Target);else roles.Add(r.Target,target);}
            spans.Add(new(a,n,profile));
        }
        Need(roles.Values.Distinct().Count()==roles.Count,"Empty-page role alias");
        // Every private span may be referenced only by the explicitly enumerated
        // private graph edges. The page itself has one extra menu-array owner.
        foreach(var span in spans){var wanted=spans.SelectMany(s=>s.Profile.References.Where(r=>r.Target==span.Profile.Role).Select(r=>s.Offset+r.Field));if(span.Profile.Role=="p")wanted=wanted.Append(ar+4*Array.IndexOf(pages,p.Offset));var actual=Inbound(g,span.Offset,span.Size);Need(actual.All(r=>r.Target==span.Offset)&&actual.Select(r=>r.Slot).Order().SequenceEqual(wanted.Order()),"Unexpected external empty-page owner: "+span.Profile.Role);}
        int A(string role)=>roles[role];uint W(string role,int d)=>g.Word(A(role)+d);string S(string role)=>g.Name(A(role));
        void Zero(string role,params int[] offsets){Need(offsets.All(d=>W(role,d)==0),"Nonempty page state: "+role);}
        Need(S("p.0")==p.Name&&S("p.c4.0")==p.Name&&S("p.30")==PagePath(p.Name)&&W("p",4)==PagePacked(p.Name)&&W("p",0x34)==PagePacked(S("p.30"))&&W("p.c4",4)==PagePacked(p.Name),"Page name/path profile");
        foreach(var (f,r) in new[]{(0x38,"p.38"),(0x40,"p.40"),(0x48,"p.48"),(0x50,"p.50")})Need(W("p",f+4)==PagePacked(S(r)),"Layer name length profile");
        Need(S("p.24.0")=="Input Zone 1"&&S("p.b4.0.0")=="Main"&&S("p.c4.c.0")=="Main"&&S("p.ac.4.0")=="M"&&S("p.ac.4.c.0")=="D","Blank page container names");
        Need(W("p",0x1c)==1&&W("p",0x5c)==1&&W("p.24",0xc)==1&&W("p.ac",0x18)==0x101&&W("p.ac",0x20)==1,"Blank page container counts");
        Zero("p",8,0xc,0x2c,0x58,0x60,0x64,0x68,0x6c,0x70,0x74,0xc8,0x114,0x118);Zero("p.ac",0,8,0xc,0x10);Zero("p.ac.1c",0);Zero("p.11c",0);Zero("p.c0",4,8);Zero("p.c4.c",0x28,0x3c,0x40);Zero("p.b0",8,0x10);Zero("p.28",0,8);
        foreach(string role in new[]{"p.ac.14","p.ac.4.8.10","p.ac.4.8.18.10","p.ac.4.8.18.18.10","p.ac.4.8.18.18.18.10","p.ac.4.c.8.10"})Need(Enumerable.Range(0,8).Select(i=>W(role,4*i)).SequenceEqual(new uint[]{3,0xffffffff,0,0,0,0,1,1}),"Nonempty page index");
        foreach(var (role,key) in new[]{("p.ac.4.8",0x10000061u),("p.ac.4.8.18",0x20000271u),("p.ac.4.8.18.18",0x20000371u),("p.ac.4.8.18.18.18",0x10000071u),("p.ac.4.c.8",0x10000061u)}){Need(W(role,0)==key&&W(role,20)==1,"Render subgroup profile");Zero(role,4,8,12);}
        Need(PageScenes(g,p).SequenceEqual(new[]{A("p.c4.c")})&&RegisteredButtons(p,g).Count==0,"Nonempty scene/button registrations");
        return new(menu,ar,pages,roles,spans.ToArray());
    }
    public BlankPagePlan InspectBlankPageCreation(int sdf,int page){var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var plan=PlanEmptyPage(new AdGraph(this,sdf),p);return new(sdf,page,p.Name,plan.Spans.Length,plan.Spans.Sum(s=>s.Size),p.Background,p.Foreground,p.Cursor);}
    private static void ValidateNewPageName(string name){Need(name.Length is >=1 and <=80&&name.All(c=>c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_'),"Page name requires 1–80 ASCII letters, digits or underscores");}
    // Append-only SDF builder for new page operations; legacy compilers are not
    // changed so historical journal bytes and allocation ordering remain stable.
    private sealed class PageRebuild {
        readonly Package p;readonly AdGraph g;readonly int sdf;readonly List<int> rel,cls;readonly HashSet<int> rs,cs,writes=new();readonly byte[] payload;int end;
        public PageRebuild(Package p,AdGraph g,int sdf){this.p=p;this.g=g;this.sdf=sdf;int footer=g.Start+g.Size,nr=p.I(footer+4),nv=p.I(footer+8),rt=footer+20,ct=rt+4*nr;rel=Enumerable.Range(0,nr).Select(i=>p.I(rt+4*i)).ToList();cls=Enumerable.Range(0,nv).Select(i=>p.I(ct+4*i)).ToList();rs=rel.ToHashSet();cs=cls.ToHashSet();payload=new byte[checked(g.Size+1048576)];p.data.AsSpan(g.Start,g.Size).CopyTo(payload);end=g.Size;}
        public byte[] Raw(int a,int n)=>p.data.AsSpan(g.Start+a,n).ToArray();
        public int Allocate(byte[] bytes){int a=AlignTo(end,4);end=AlignTo(checked(a+bytes.Length),4);Need(end<=payload.Length,"Page structural allocation budget");bytes.CopyTo(payload,a);return a;}
        void Write(int a,uint v){Need(a>=0&&a%4==0&&a<=end-4,"Invalid page write");PutWord(payload,a,v);if(a<g.Size)writes.Add(a);}
        public void Pointer(int a,int q){Need(!cs.Contains(a)&&q>=0&&q<end,"Invalid page relocation");if(rs.Add(a))rel.Add(a);Write(a,(uint)q);}
        public void Scalar(int a,uint v){Need(!rs.Contains(a)&&!cs.Contains(a),"Page scalar overlaps metadata");Write(a,v);}
        public void Type(int a){Need(cs.Add(a)&&!rs.Contains(a),"Page class collision");cls.Add(a);}
        public void Retire(int a,int n){foreach(int q in RefSlots(g,a,n))Need(rs.Remove(q)&&rel.Remove(q),"Retired page relocation missing");}
        public void RetireTyped(int a,int n){Retire(a,n);Need(cs.Remove(a)&&cls.Remove(a),"Retired class missing");}
        public void ClearPointer(int a){Need(!cs.Contains(a),"Cannot clear a class slot");if(rs.Remove(a))Need(rel.Remove(a),"Missing cleared relocation");Write(a,0);}
        public void CheckRetired(IEnumerable<SpriteAlloc> spans){var v=spans.OrderBy(x=>x.A).ToArray();Need(v.Zip(v.Skip(1),(a,b)=>a.A+a.N<=b.A).All(x=>x),"Overlapping retired spans");var starts=v.Select(x=>x.A).ToArray();foreach(int slot in rel.Concat(cls)){uint target=rs.Contains(slot)?ReadWord(payload,slot):(uint)slot;foreach(uint q in new[]{(uint)slot,target}){if(q>int.MaxValue)continue;int i=Array.BinarySearch(starts,(int)q);if(i<0)i=~i-1;Need(i<0||q>=v[i].A+v[i].N,"Live metadata or reference inside retired allocation");}}}
        public byte[] Build(){
            for(int i=0;i<g.Size;i+=4)if(!writes.Contains(i))Need(ReadWord(payload,i)==g.Word(i),"Unintended original page word change");Need(!g.Relocations.Any(s=>g.Word(s)>=g.Size&&g.Word(s)<end)&&rel.All(a=>a%4==0&&a<=end-4&&!cs.Contains(a))&&cls.All(a=>a%4==0&&a<=end-4),"Invalid page metadata/growth");
            var (outerRows,outerTail)=ReadRepackChunk(p.data,true);int oi=outerRows.FindIndex(r=>r.Tag=="SDFF"&&r.Offset+32==sdf);Need(oi>=1&&PackRepackChunk(outerRows,outerTail,true).AsSpan().SequenceEqual(p.data),"Original ordinary CHNK required");var innerRaw=outerRows[oi].Body;var (innerRows,innerTail)=ReadRepackChunk(innerRaw,false);Need(innerRows[0].Offset==32&&PackRepackChunk(innerRows,innerTail,false).AsSpan().SequenceEqual(innerRaw),"Original inner profile");
            int footer=g.Start+g.Size,nr=p.I(footer+4),nv=p.I(footer+8),nc=p.I(footer+12),nt=footer+20+4*(nr+nv);var body=new byte[checked(20+end+20+4*(rel.Count+cls.Count)+64*nc+8)];p.data.AsSpan(sdf,20).CopyTo(body);PutWord(body,16,(uint)end);payload.AsSpan(0,end).CopyTo(body.AsSpan(20));int table=20+end;PutWord(body,table+4,(uint)rel.Count);PutWord(body,table+8,(uint)cls.Count);PutWord(body,table+12,(uint)nc);PutWord(body,table+16,1);int slot=table+20;foreach(int a in rel.Concat(cls)){PutWord(body,slot,(uint)a);slot+=4;}p.data.AsSpan(nt,64*nc+8).CopyTo(body.AsSpan(slot));var result=PackRepackChunk(outerRows,outerTail,true,oi,PackRepackChunk(innerRows,innerTail,false,0,body));var check=Parse(result);var cg=new AdGraph(check,sdf);Need(cg.Relocations.SetEquals(rel)&&cg.Classes.Keys.ToHashSet().SetEquals(cls),"Page metadata reparse mismatch");return result;
        }
    }
    public byte[] CompileBlankPage(int sdf,int page,string newName){
        Need(CanCompile,"Authenticated original or replay-verified session required");ValidateNewPageName(newName);Need(!Pages.Any(t=>t.Sdf==sdf&&string.Equals(t.Name,newName,StringComparison.OrdinalIgnoreCase)),"Duplicate page name");var donor=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var plan=PlanEmptyPage(g,donor);var b=new PageRebuild(this,g,sdf);var map=new Dictionary<string,int>();
        foreach(var span in plan.Spans){string r=span.Profile.Role;byte[] bytes=r is "p.0" or "p.c4.0"?Encoding.ASCII.GetBytes(newName+"\0"):r=="p.30"?Encoding.ASCII.GetBytes(PagePath(newName)+"\0"):b.Raw(span.Offset,span.Size);map.Add(r,b.Allocate(bytes));}
        foreach(var span in plan.Spans)foreach(var r in span.Profile.References)b.Pointer(map[span.Profile.Role]+r.Field,map.GetValueOrDefault(r.Target,plan.Roles[r.Target]));
        b.Scalar(map["p"]+4,PagePacked(newName));b.Scalar(map["p"]+0x34,PagePacked(PagePath(newName)));b.Scalar(map["p.c4"]+4,PagePacked(newName));
        b.Retire(plan.Array,4*plan.Pages.Length);int ar=b.Allocate(new byte[checked(4*(plan.Pages.Length+1))]);for(int i=0;i<plan.Pages.Length;i++)b.Pointer(ar+4*i,plan.Pages[i]);b.Pointer(ar+4*plan.Pages.Length,map["p"]);b.Pointer(plan.Menu+0x1b4,ar);b.Scalar(plan.Menu+0x1b0,(uint)(plan.Pages.Length+1));
        var result=b.Build();var check=Parse(result);Need(check.Blocks.Count==Blocks.Count&&check.Pages.Count==Pages.Count+1,"Unexpected new page inventory");var cp=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==map["p"]&&t.Name==newName);var cg=new AdGraph(check,sdf);var after=check.PlanEmptyPage(cg,cp);Need(after.Pages.SequenceEqual(plan.Pages.Append(cp.Offset))&&after.Spans.All(s=>s.Offset>=g.Size)&&after.Roles.Where(r=>map.ContainsKey(r.Key)).All(r=>r.Value==map[r.Key]),"New page ownership/order mismatch");
        Need(cp.Background==donor.Background&&cp.Foreground==donor.Foreground&&cp.Cursor==donor.Cursor,"Page layer mismatch");ValidateOriginalPageInventory(check);return result;
    }
    private void ValidateOriginalPageInventory(Package check,int copiedPage=-1,int copiedSdf=-1,int addedObjects=0,int removedPage=-1,int removedSdf=-1){
        Need(check.Blocks.Count==Blocks.Count,"Changed SDF count");foreach(var old in Pages){if(old.Offset==removedPage&&old.Sdf==removedSdf)continue;int bi=Blocks.FindIndex(b=>b.Sdf==old.Sdf);var np=check.Pages.Single(t=>t.Sdf==check.Blocks[bi].Sdf&&t.Offset==old.Offset);Need(np.Name==old.Name&&np.Version==old.Version&&np.Background==old.Background&&np.Foreground==old.Foreground&&np.Cursor==old.Cursor&&np.Objects.Count==old.Objects.Count+(old.Offset==copiedPage&&old.Sdf==copiedSdf?addedObjects:0)&&np.Objects.Take(old.Objects.Count).Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.TextureUid,o.StoredText)).SequenceEqual(old.Objects.Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.TextureUid,o.StoredText))),"Original page/object identity changed");}
    }
}
