using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class StructuralOwnershipTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("SC1: "+tag);}
    static string Hash(StructuralPage p){
        var lines=p.Objects.OrderBy(o=>o.Offset).Select(o=>FormattableString.Invariant($"{o.Offset}|{o.Uid}|{o.Parent??-1}|{o.KnownExtent}|")+string.Join(",",o.Incoming.Select(r=>FormattableString.Invariant($"{r.Slot}:{r.Target}")))+"|"+string.Join(",",o.Memberships.Select(m=>FormattableString.Invariant($"{m.Slot}:{m.Kind}")))+"|"+string.Join(",",o.PrivateCandidates.Select(s=>FormattableString.Invariant($"{s.OwnerSlot}:{s.Start}:{s.Length}:{s.Kind}:{s.Ownership}:{s.IncomingCount}:{s.InteriorTypeCount}:{s.RelocationCount}"))));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n",lines)))).ToLowerInvariant();
    }
    static void BoundaryCases(){
        StructuralReference R(int slot,uint target,string role,bool valid=true)=>new(slot,target,role,null,valid);
        var a=new StructuralObject(100,1,"Parent","CObjectSprite",null,new[]{400},196,true,
            new[]{R(104,800,"name"),R(112,900,"menu"),R(160,400,"unclassified"),R(164,9999,"unclassified",false)},
            new[]{R(440,100,"child-parent"),R(700,100,"name-index"),R(740,100,"unclassified")},
            new[]{new StructuralPrivateSpan(104,800,7,"name","exclusive",1,0,0)},Array.Empty<StructuralMembership>());
        var b=new StructuralObject(400,2,"Child","CObjectText",100,Array.Empty<int>(),64,false,
            new[]{R(440,100,"parent")},new[]{R(160,400,"unclassified")},Array.Empty<StructuralPrivateSpan>(),Array.Empty<StructuralMembership>());
        var p=new StructuralPage("test",0,0,"Fixture",173,1024,new[]{a,b},Array.Empty<string>());
        var t=p.InspectSubtree(100);Need(t.Objects.SequenceEqual(new[]{100,400})&&t.IncompleteExtents.SequenceEqual(new[]{400}),"synthetic subtree topology");
        Need(t.Incoming.Count(r=>r.Boundary=="internal")==2&&t.Incoming.Count(r=>r.Boundary=="registration")==1&&t.Incoming.Count(r=>r.Boundary=="external")==1,"synthetic inbound roles");
        Need(t.Outgoing.Count(r=>r.Boundary=="internal")==3&&t.Outgoing.Count(r=>r.Boundary=="known-external")==1&&t.Outgoing.Count(r=>r.Boundary=="invalid")==1,"synthetic outbound roles");
        Need(t.Blockers.Length==3,"synthetic incomplete, external and invalid blockers");
        bool rejected=false;try{p.Subtree(999);}catch(InvalidDataException){rejected=true;}Need(rejected,"unknown root rejection");
        rejected=false;try{(p with{Objects=new[]{a,b with{Children=new[]{100}}}}).Subtree(100);}catch(InvalidDataException){rejected=true;}Need(rejected,"cyclic subtree rejection");
    }
    public static void Run(string resources,string root,bool adOnly=false){
        BoundaryCases();
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","sc1-ownership-reference.json")));
        int pages=0,objects=0;long inbound=0,exclusive=0;int protectedBlocks=0;
        foreach(var f in doc.RootElement.GetProperty("files").EnumerateArray()){
            string name=f.GetProperty("file").GetString()!,path=Path.Combine(resources,name);if(!File.Exists(path))path=Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));
            if(adOnly&&name=="GUI_SplitScreen(4).fchunk")continue;
            var package=Package.Open(path);Need(package.Sha256==f.GetProperty("sha").GetString(),"source hash "+name);
            var expected=f.GetProperty("blocks").EnumerateArray().SelectMany(b=>b.GetProperty("pages").EnumerateArray().Select(p=>(Sdf:b.GetProperty("sdf").GetInt32(),Page:p))).ToDictionary(t=>(t.Sdf,t.Page.GetProperty("page").GetInt32()),t=>t.Page);
            int actual=0;
            foreach(var p in package.ReadAllStructuralOwnership()){
                var e=expected[(p.Sdf,p.Page)];string tag=$"{name}/{p.Name}";
                Need(p.PackageSha==package.Sha256&&p.Version==173&&p.Name==e.GetProperty("name").GetString(),tag+" identity");
                Need(Hash(p)==e.GetProperty("sha").GetString(),tag+" exact ownership and registration hash");
                var counts=e.GetProperty("counts");int Count(string key)=>counts.TryGetProperty(key,out var v)?v.GetInt32():0;
                Need(p.Objects.Length==Count("objects")&&p.Objects.Count(o=>o.Parent==null)==Count("roots")&&p.Objects.Count(o=>o.Parent.HasValue)==Count("children")&&p.Objects.Count(o=>o.CompleteExtent)==Count("completeExtents"),tag+" object count breakdown");
                foreach(string kind in new[]{"root-list","name-index","scene","render","saved-state"})Need(p.Objects.Sum(o=>o.Memberships.Count(m=>m.Kind==kind))==Count(kind),tag+" "+kind+" count");
                Need(p.Issues.Length==0,tag+" registration integrity: "+string.Join("; ",p.Issues));
                var roots=p.Objects.Where(o=>o.Parent==null).SelectMany(o=>p.Subtree(o.Offset)).ToArray();Need(roots.Length==p.Objects.Length&&roots.Distinct().Count()==roots.Length,tag+" disjoint subtree coverage");
                foreach(var o in p.Objects){Need(o.Memberships.Count(m=>m.Kind=="name-index")==1&&o.Memberships.Count(m=>m.Kind=="saved-state")==1,tag+" registration completeness");Need(o.Incoming.All(r=>r.InPayload&&r.Target>=o.Offset&&r.Target<o.Offset+o.KnownExtent),tag+" inbound range");}
                actual++;pages++;objects+=p.Objects.Length;inbound+=p.Objects.Sum(o=>o.Incoming.Length);exclusive+=p.Objects.Sum(o=>o.PrivateCandidates.Count(s=>s.Ownership=="exclusive"));
                var sample=p.Objects.FirstOrDefault(o=>o.Children.Length>0)??p.Objects.FirstOrDefault();if(sample!=null){var plan=p.InspectSubtree(sample.Offset);Need(plan.Objects.SequenceEqual(p.Subtree(sample.Offset))&&plan.Incoming.Length==p.Objects.Where(o=>plan.Objects.Contains(o.Offset)).Sum(o=>o.Incoming.Length),tag+" subtree boundary accounting");}
            }
            Need(actual==expected.Count,name+" page count");
            foreach(var b in package.Blocks.Where(b=>b.Version==171)){protectedBlocks++;var p=package.Pages.First(x=>x.Sdf==b.Sdf);bool rejected=false;try{package.ReadStructuralOwnership(p.Sdf,p.Offset);}catch(InvalidOperationException){rejected=true;}Need(rejected,"AB ownership protected");}
        }
        Need(pages==297&&objects==20372&&inbound==155576&&exclusive==137668&&protectedBlocks==(adOnly?0:2),"aggregate totals");
        Console.WriteLine($"PASS structural ownership: {pages} pages, {objects} objects, {inbound} incoming edges, {exclusive} exclusive spans; {protectedBlocks} AB blocks protected");
    }
}
