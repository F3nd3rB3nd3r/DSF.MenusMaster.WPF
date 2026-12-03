using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ChildSpriteDuplicationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("SC2: "+tag);}
    static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string Locate(string resources,string name){string path=Path.Combine(resources,name);return File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action action,string tag){try{action();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("SC2 accepted "+tag);}
    public static void Hierarchy(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","sc2-hierarchy-reference.json")));int objects=0,nodes=0,blocks=0;
        foreach(var group in doc.RootElement.GetProperty("blocks").EnumerateArray().GroupBy(e=>S(e,"file"))){var pkg=Package.Open(Locate(resources,group.Key));foreach(var e in group){Need(pkg.Sha256==S(e,"sha"),"hierarchy source hash");int sdf=I(e,"sdf");var rows=pkg.ReadBlockStructuralHierarchy(sdf).OrderBy(o=>o.Object).ToArray();var lines=rows.Select(o=>FormattableString.Invariant($"{o.Object}|{o.Node??-1}|{o.FirstChild??-1}|{o.NextSibling??-1}|")+string.Join(",",o.Children));Need(rows.Length==I(e,"objects")&&rows.Count(o=>o.Node.HasValue)==I(e,"nodes")&&Hash(Encoding.UTF8.GetBytes(string.Join("\n",lines)))==S(e,"orderedHierarchySha"),"ordered hierarchy reference");objects+=rows.Length;nodes+=rows.Count(o=>o.Node.HasValue);blocks++;}}
        Need(objects==20372&&nodes==11369&&blocks==12,"hierarchy totals");Console.WriteLine($"PASS hierarchy: {objects} objects and {nodes} owned pairs");
    }
    public static void Duplication(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","sc2-child-duplication-reference.json")));int count=0;
        foreach(var e in doc.RootElement.GetProperty("cases").EnumerateArray()){
            string path=Locate(resources,S(e,"file"));var pkg=Package.Open(path);Need(pkg.Sha256==S(e,"sourceSha"),"source hash");int sdf=I(e,"sdf"),page=I(e,"page"),obj=I(e,"object"),parent=I(e,"parent"),newOffset=I(e,"newOffset");string name=S(e,"name"),newName=S(e,"newName");float x=e.GetProperty("x").GetSingle(),y=e.GetProperty("y").GetSingle();
            var plan=pkg.InspectChildSpriteDuplication(sdf,page,obj,name);Need(plan.Parent==parent&&plan.PrivateAllocations==I(e,"privateAllocations")&&plan.SceneMemberships==I(e,"scenes")&&plan.RenderMemberships==2,"duplication plan");
            string Step(string nn,float xx,float yy)=>JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=obj,name,options=new{op="cloneChild",name=nn,x=xx,y=yy}}});
            var built=pkg.AppendManagedJournal(Step(newName,x,y));Need(built.Sha256==S(e,"outputSha")&&built.Bytes.Length==I(e,"outputBytes"),"independent binary reference");var replay=pkg.ReplayProjectJournal(built.Journal);Need(replay.Sha256==built.Sha256&&replay.Bytes.AsSpan().SequenceEqual(built.Bytes),"journal replay");var clone=Package.Parse(built.Bytes);var cp=clone.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var co=cp.Objects.Single(o=>o.Offset==newOffset);Need(co.Name==newName&&co.Parent==parent&&co.Uid==(uint)I(e,"uid")&&co.Pivot is {Length:8}&&co.Pivot[6]==x&&co.Pivot[7]==y,"clone identity");var h=clone.ReadStructuralHierarchy(sdf,page).ToDictionary(o=>o.Object);Need(h[obj].NextSibling==newOffset&&h[newOffset].NextSibling==plan.NextSibling,"sibling insertion");
            Reject(()=>pkg.AppendManagedJournal(Step(name,x,y)),"duplicate name");Reject(()=>pkg.AppendManagedJournal(Step("bad name",x,y)),"invalid name");Reject(()=>pkg.AppendManagedJournal(Step("SC2_too_far",33,y)),"out of bounds");Reject(()=>clone.CompileChildSpriteDuplicate(sdf,page,obj,name,"SC2_unverified",x,y),"unverified intermediate");Need(Hash(File.ReadAllBytes(path))==pkg.Sha256,"original unchanged");count++;
        }
        Need(count==4,"fixture count");Console.WriteLine("PASS child duplication: four reference cases, deterministic replay and rejection checks");
    }
}
