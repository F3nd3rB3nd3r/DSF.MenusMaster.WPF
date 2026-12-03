using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class SubtreeDuplicationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.32.0: "+tag);}
    static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static int? N(JsonElement e,string k)=>e.GetProperty(k).ValueKind==JsonValueKind.Null?null:I(e,k);
    static int[] A(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(v=>v.GetInt32()).ToArray();
    static string Locate(string resources,string name){string path=Path.Combine(resources,name);return File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action action,string tag){try{action();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Accepted "+tag);}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.32.0-subtree-reference.json")));
        foreach(var group in doc.RootElement.EnumerateArray().GroupBy(e=>S(e,"file"))){
            string path=Locate(resources,group.Key);var pkg=Package.Open(path);
            foreach(var e in group){
                Need(pkg.Sha256==S(e,"sourceSha"),"source authentication");int sdf=I(e,"sdf"),page=I(e,"page"),obj=I(e,"root");string name=S(e,"name"),newName=S(e,"newName");float x=e.GetProperty("x").GetSingle(),y=e.GetProperty("y").GetSingle();
                var rows=e.GetProperty("members").EnumerateArray().ToArray();var original=pkg.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var originalHierarchy=pkg.ReadStructuralHierarchy(sdf,page).ToDictionary(h=>h.Object);
                var plan=pkg.InspectGroupDuplication(sdf,page,obj,name);Need(plan.Members.SequenceEqual(rows.Select(r=>I(r,"source")))&&plan.MaxDepth==I(e,"depth")&&plan.Parent==N(e,"parent")&&plan.PrivateAllocations==I(e,"privateAllocations")&&plan.SceneMemberships==I(e,"sceneMemberships")&&plan.RenderMemberships==I(e,"renderMemberships"),"subtree plan");
                Need(plan.Animation==new GroupAnimationSummary(I(e,"constantTracks"),I(e,"floatTracks"),I(e,"keyframes"),I(e,"sharedSourceHolders")),"animation plan counts");
                string Step(string nn,int id,string source,float xx,float yy)=>JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=id,name=source,options=new{op="cloneGroup",name=nn,x=xx,y=yy}}});
                var built=pkg.AppendManagedJournal(Step(newName,obj,name,x,y));Need(built.Sha256==S(e,"outputSha")&&built.Bytes.Length==I(e,"outputBytes"),"reference output byte parity "+name);
                Need(pkg.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"journal replay");var clone=Package.Parse(built.Bytes);int newRoot=I(rows[0],"clone");var cp=clone.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var h=clone.ReadStructuralHierarchy(sdf,page).ToDictionary(v=>v.Object);
                Need(cp.Objects.Count==original.Objects.Count+rows.Length&&cp.Objects.Count(o=>o.Parent==null)==original.Objects.Count(o=>o.Parent==null)+(plan.Parent.HasValue?0:1),"root/object counts");
                foreach(var old in originalHierarchy.Values){var kids=old.Children.ToList();if(old.Object==plan.Parent)kids.Insert(kids.IndexOf(obj)+1,newRoot);Need(h[old.Object].Children.SequenceEqual(kids)&&h[old.Object].NextSibling==(old.Object==obj&&plan.Parent.HasValue?newRoot:old.NextSibling),"original hierarchy preservation");}
                foreach(var r in e.GetProperty("hierarchy").EnumerateArray()){
                    int a=I(r,"source"),b=I(r,"clone");var old=original.Objects.Single(o=>o.Offset==a);var v=cp.Objects.Single(o=>o.Offset==b);Need(old.Parent==N(r,"sourceParent")&&v.Parent==N(r,"cloneParent")&&h[b].Children.SequenceEqual(A(r,"cloneChildren"))&&h[b].NextSibling==N(r,"cloneNext"),"fixture hierarchy remap");
                    Need(v.Class==old.Class&&v.Flags==old.Flags&&v.TextureUid==old.TextureUid&&v.PositionMatrix!=old.PositionMatrix,"clone class/flags/resource/private pose");Need(v.Pivot is {Length:8}&&(a==obj?v.Pivot[6]==x&&v.Pivot[7]==y:v.Pivot.SequenceEqual(old.Pivot!)),"root position and descendant local pose");
                    Need(!h[b].Node.HasValue||!originalHierarchy.Values.Any(t=>t.Node==h[b].Node),"private hierarchy pair");
                }
                var clonedPlan=clone.InspectGroupDuplication(sdf,page,newRoot,newName);Need(clonedPlan.Members.SequenceEqual(rows.Select(r=>I(r,"clone")))&&clonedPlan.MaxDepth==plan.MaxDepth&&clonedPlan.Parent==plan.Parent&&clonedPlan.Animation==(plan.Animation! with {SharedSourceHolders=0}),"cloned ownership");
                if(e.TryGetProperty("secondGeneration",out var second)){
                    string nn=S(second,"newName");var twice=pkg.AppendManagedJournal(Step(nn,newRoot,newName,second.GetProperty("x").GetSingle(),second.GetProperty("y").GetSingle()),built.Journal);
                    Need(twice.Transactions==2&&twice.Sha256==S(second,"outputSha")&&twice.Bytes.Length==I(second,"outputBytes")&&pkg.ReplayProjectJournal(twice.Journal).Bytes.AsSpan().SequenceEqual(twice.Bytes),"second-generation reference/replay");
                    var twicePkg=Package.Parse(twice.Bytes);var twiceRows=second.GetProperty("members").EnumerateArray().ToArray();var twicePlan=twicePkg.InspectGroupDuplication(sdf,page,I(twiceRows[0],"clone"),nn);Need(twicePlan.Members.SequenceEqual(twiceRows.Select(r=>I(r,"clone")))&&twicePlan.MaxDepth==plan.MaxDepth&&twicePlan.Parent==plan.Parent&&twicePlan.Animation==clonedPlan.Animation,"second-generation independent subtree");
                }
                Reject(()=>pkg.AppendManagedJournal(Step(name,obj,name,x,y)),"duplicate name");Reject(()=>pkg.AppendManagedJournal(Step("V032_InvalidName",obj,name+"_not_original",x,y)),"wrong donor identity");Reject(()=>pkg.AppendManagedJournal(Step("V032_OutOfBounds",obj,name,33,y)),"invalid position");
                Reject(()=>clone.CompileGroupDuplicate(sdf,page,obj,name,"V032_Unverified",x,y),"unauthenticated clone");Console.WriteLine("PASS v0.32.0 subtree fixture "+name+" "+built.Sha256);
            }
            Need(Hash(File.ReadAllBytes(path))==pkg.Sha256,"original source unchanged");
        }
        // Negative fixtures from original packages, not fabricated hierarchy layouts.
        var film=Package.Open(Locate(resources,"GUI_FilmDirector(2).fchunk"));
        var online=Package.Open(Locate(resources,"GUI_Online(3).fchunk"));
        Reject(()=>film.InspectGroupDuplication(5906464,4105020,3524788,"helicopter_scan_null"),"unsupported mixed-class reset profile");
        Reject(()=>online.InspectGroupDuplication(20705312,3657856,3089456,"Null_multi_rewards_lvl_up"),"unsupported reset profile");
        Reject(()=>online.InspectGroupDuplication(20705312,3657856,3102356,"null_ability_tutorial_shake"),"incomplete render membership");
    }
}
