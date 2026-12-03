using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class GroupDuplicationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("SC2B: "+tag);}
    static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string Locate(string resources,string name){string path=Path.Combine(resources,name);return File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action action,string tag){try{action();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("SC2B accepted "+tag);}
    public static void Extents(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","sc2b-empty2d-extents.json")));int objects=0,blocks=0;
        foreach(var group in doc.RootElement.GetProperty("blocks").EnumerateArray().GroupBy(e=>S(e,"file"))){var pkg=Package.Open(Locate(resources,group.Key));foreach(var e in group){Need(pkg.Sha256==S(e,"sha"),"extent source hash");int sdf=I(e,"sdf");var rows=pkg.ReadEmpty2DAllocationEvidence(sdf);var lines=rows.Select(o=>FormattableString.Invariant($"{o.Object}|{o.NextKnownBoundary}|{o.Extent}|")+string.Join(",",o.ReferenceFields));Need(rows.Length==I(e,"objects")&&rows.All(o=>o.Extent==172)&&Hash(Encoding.UTF8.GetBytes(string.Join("\n",lines)))==S(e,"referenceSha"),"allocation boundary reference");objects+=rows.Length;blocks++;}}
        Need(objects==I(doc.RootElement,"objects")&&blocks==12,"allocation boundary totals");Console.WriteLine($"PASS Empty2D: {objects} original 172-byte allocation boundary profiles");
    }
    public static void Duplicate(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","sc2b-group-duplication-reference.json")));var e=doc.RootElement;var path=Locate(resources,S(e,"file"));var pkg=Package.Open(path);Need(pkg.Sha256==S(e,"sourceSha"),"source hash");int sdf=I(e,"sdf"),page=I(e,"page"),obj=I(e,"root");string name=S(e,"name"),newName=S(e,"newName");float x=e.GetProperty("x").GetSingle(),y=e.GetProperty("y").GetSingle();var rows=e.GetProperty("members").EnumerateArray().ToArray();var original=pkg.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);
        var plan=pkg.InspectGroupDuplication(sdf,page,obj,name);Need(plan.Members.SequenceEqual(rows.Select(r=>I(r,"source")))&&plan.PrivateAllocations==I(e,"privateAllocations")&&plan.SceneMemberships==I(e,"sceneMemberships")&&plan.RenderMemberships==I(e,"renderMemberships"),"group plan");
        string Step(string nn,float xx,float yy,int id,string source)=>JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=id,name=source,options=new{op="cloneGroup",name=nn,x=xx,y=yy}}});
        var built=pkg.AppendManagedJournal(Step(newName,x,y,obj,name));Need(built.Sha256==S(e,"outputSha")&&built.Bytes.Length==I(e,"outputBytes"),"independent binary reference");var replay=pkg.ReplayProjectJournal(built.Journal);Need(replay.Sha256==built.Sha256&&replay.Bytes.AsSpan().SequenceEqual(built.Bytes),"journal replay");var clone=Package.Parse(built.Bytes);var cp=clone.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);Need(cp.Objects.Count==original.Objects.Count+rows.Length,"group object count");
        int newRoot=I(rows[0],"clone");var h=clone.ReadStructuralHierarchy(sdf,page).ToDictionary(o=>o.Object);Need(h[obj].Children.SequenceEqual(rows.Skip(1).Select(r=>I(r,"source")))&&h[newRoot].Children.SequenceEqual(rows.Skip(1).Select(r=>I(r,"clone"))),"independent sibling chains");
        foreach(var r in rows){int a=I(r,"source"),b=I(r,"clone");var old=original.Objects.Single(o=>o.Offset==a);var v=cp.Objects.Single(o=>o.Offset==b);Need(v.Name==S(r,"name")&&v.Uid==(uint)I(r,"uid")&&v.Class==old.Class&&v.Parent==(a==obj?(int?)null:newRoot)&&v.TextureUid==old.TextureUid&&v.PositionMatrix!=old.PositionMatrix,"clone identity and position allocation");Need(v.Pivot is {Length:8}&&(a==obj?v.Pivot[6]==x&&v.Pivot[7]==y:v.Pivot.SequenceEqual(old.Pivot!)),"root position and child local pose");}
        Reject(()=>pkg.AppendManagedJournal(Step(name,x,y,obj,name)),"duplicate group name");Reject(()=>pkg.AppendManagedJournal(Step("bad name",x,y,obj,name)),"invalid name");Reject(()=>pkg.AppendManagedJournal(Step("SC2B_too_far",33,y,obj,name)),"position bounds");var child=original.Objects.Single(o=>o.Offset==I(rows[1],"source"));Reject(()=>pkg.AppendManagedJournal(Step("SC2B_child",x,y,child.Offset,child.Name)),"child as root");var empty=original.Objects.Single(o=>o.Name=="Null"&&o.Class=="CObjectEmpty2D");Reject(()=>pkg.AppendManagedJournal(Step("SC2B_empty",x,y,empty.Offset,empty.Name)),"empty group");
        var second=pkg.AppendManagedJournal(Step("SC2B_Second",0,0,newRoot,newName),built.Journal);Need(second.Transactions==2&&pkg.ReplayProjectJournal(second.Journal).Sha256==second.Sha256,"second clone journal replay");var twice=Package.Parse(second.Bytes);var twicePage=twice.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var secondRoot=twicePage.Objects.Single(o=>o.Name=="SC2B_Second");Need(twicePage.Objects.Count==original.Objects.Count+2*rows.Length&&secondRoot.Pivot is {Length:8}&&secondRoot.Pivot[6]==0&&secondRoot.Pivot[7]==0&&twice.ReadStructuralHierarchy(sdf,page).Single(o=>o.Object==secondRoot.Offset).Children.Length==rows.Length-1,"duplicate of replayed group");
        Reject(()=>clone.CompileGroupDuplicate(sdf,page,obj,name,"SC2B_unverified",x,y),"unverified intermediate");Need(Hash(File.ReadAllBytes(path))==pkg.Sha256,"original unchanged");Console.WriteLine("PASS group duplication: reference output, 12 identities, ownership, replay and rejection checks");
    }
}
