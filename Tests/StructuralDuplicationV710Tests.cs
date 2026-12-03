using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class StructuralDuplicationV710Tests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.71.0: "+tag);}
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action a,string tag){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Accepted "+tag);}
    static string Step(int block,string page,string source,string name,float x,float y)=>JsonSerializer.Serialize(new{named=new{block,page,op="cloneGroupV710",@object=source,name,x,y}});
    static string SingleStep(int block,string page,string source,string name,float x,float y){using var d=JsonDocument.Parse(Step(block,page,source,name,x,y));return JsonSerializer.Serialize(new{sequence=new[]{d.RootElement.Clone()}});}
    public static void Run(string resources,string root){
        var original=Package.Open(Locate(resources,"GUI_FrontEnd(10).fchunk"));Need(original.IsAuthenticatedOriginal,"authenticated AD source");
        // Existing independent SC2B proof covers this child as part of a group.
        var p=original.Pages.Single(x=>x.Sdf==28655648&&x.Offset==459696);var donor=p.Objects.Single(x=>x.Offset==409060&&x.Name=="19_screenshot");
        var h=original.ReadStructuralHierarchy(p.Sdf,p.Offset).Single(x=>x.Object==donor.Offset);Need(h.Node==null&&h.NextSibling==null&&donor.Parent.HasValue,"terminal child fixture");
        var plan=original.InspectStructuralDuplicationV710(p.Sdf,p.Offset,donor.Offset,donor.Name);Need(plan.Members.SequenceEqual(new[]{donor.Offset}),"expanded leaf plan");Reject(()=>original.InspectGroupDuplication(p.Sdf,p.Offset,donor.Offset,donor.Name),"old group-only entry");
        var built=original.AppendManagedJournal(SingleStep(1,p.Name,donor.Name,"V071_TerminalChild",.125f,.25f));var after=Package.Parse(built.Bytes);var cp=after.Pages.Single(x=>x.Sdf==p.Sdf&&x.Offset==p.Offset);var clone=cp.Objects.Single(x=>x.Name=="V071_TerminalChild");
        Need(cp.Objects.Count==p.Objects.Count+1&&clone.Parent==donor.Parent&&clone.TextureUid==donor.TextureUid&&clone.Pivot![6]==.125f&&clone.Pivot[7]==.25f&&clone.PositionMatrix!=donor.PositionMatrix,"terminal child identity and private pose");var hs=after.ReadStructuralHierarchy(cp.Sdf,cp.Offset).ToDictionary(x=>x.Object);Need(hs[donor.Offset].Node.HasValue&&hs[donor.Offset].NextSibling==clone.Offset&&hs[clone.Offset].NextSibling==null&&hs[donor.Parent!.Value].Children[^1]==clone.Offset,"new sibling pair and order");
        Need(original.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"journal replay");Reject(()=>after.CompileStructuralDuplicationV710(cp.Sdf,cp.Offset,clone.Offset,clone.Name,"V071_Unauthenticated",0,0),"unverified intermediate");
        // Build a one-object page from the independently proved blank-page + logo
        // copy workflow. This exercises root terminal, singleton indexes and both
        // render tails together, and repeats cloning the newly inserted tail.
        var draft=new ManagedPendingEdits(original,null);
        draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block=0,page="PC_Reset",op="blankPage",name="V071_Singleton"}}));
        draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block=0,page="360StartScreen",op="copyToPage",@object="logo",destination="V071_Singleton",name="V071_Logo"}}));
        var one=Package.Parse(draft.Candidate!.Bytes);var single=one.Pages.Single(x=>x.Name=="V071_Singleton");Need(single.Objects.Count==1,"singleton setup");var logo=single.Objects.Single();
        var eligibility=one.ReadStructuralDuplicationEligibilityV710(single.Sdf,single.Offset,true).Single();Need(eligibility.Eligible&&eligibility.HistoricalEligible==false,"singleton eligibility");
        draft.StageAtomic(Step(0,single.Name,logo.Name,"V071_Logo2",.125f,.25f));draft.StageAtomic(Step(0,single.Name,"V071_Logo2","V071_Logo3",.25f,.125f));
        var three=Package.Parse(draft.Candidate!.Bytes);var page3=three.Pages.Single(x=>x.Name==single.Name);var order=three.ReadStructuralObjectOrder(page3.Sdf,page3.Offset).Select(q=>page3.Objects.Single(o=>o.Offset==q).Name).ToArray();Need(order.SequenceEqual(new[]{"V071_Logo","V071_Logo2","V071_Logo3"}),"repeated terminal root insertion");Need(three.ReadStructuralDuplicationEligibilityV710(page3.Sdf,page3.Offset).All(x=>x.Eligible),"replan all new terminal/nonterminal donors");
        Need(original.ReplayProjectJournal(draft.Candidate.Journal).Bytes.AsSpan().SequenceEqual(draft.Candidate.Bytes),"repeated root replay");
        var prior=draft.Candidate;Reject(()=>draft.StageAtomic(Step(0,single.Name,"V071_Logo3","V071_Logo2",0,0)),"duplicate name");Need(ReferenceEquals(prior,draft.Candidate),"failed suffix changed draft");
        // Historical mixed-group eligibility and raw reset inventory identify a
        // text child with Y but no X reset. Reject moving X, permit moving Y.
        var textPage=original.Pages.Single(x=>x.Sdf==20029472&&x.Offset==5741280);var text=textPage.Objects.Single(x=>x.Offset==5343956&&x.Name=="Text.AchievementsUnlockedLabelNumber");
        Need(original.InspectStructuralDuplicationV710(textPage.Sdf,textPage.Offset,text.Offset,text.Name).Members.Length==1,"missing-axis donor profile");
        Reject(()=>original.AppendManagedJournal(SingleStep(0,textPage.Name,text.Name,"V071_BadAxis",.125f,.25f)),"missing X reset");
        var textEdit=original.AppendManagedJournal(SingleStep(0,textPage.Name,text.Name,"V071_Text",text.Pivot![6],.25f));var t=Package.Parse(textEdit.Bytes).Pages.Single(x=>x.Sdf==textPage.Sdf&&x.Offset==textPage.Offset).Objects.Single(x=>x.Name=="V071_Text");Need(t.Pivot![6]==text.Pivot[6]&&t.Pivot[7]==.25f&&t.StoredText==text.StoredText,"preserved absent axis and text");
        Console.WriteLine("PASS expanded AD duplication: terminal child, repeated singleton roots, reset axes, authentication, journal replay, rollback");
    }
    public static void Audit(string resources,string root,string output){
        using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","np5-required-resources.json")));
        var rows=new List<object>();int pages=0,objects=0,eligible=0,historical=0;
        foreach(var f in manifest.RootElement.GetProperty("files").EnumerateArray()){
            string name=f.GetProperty("file").GetString()!;if(name=="GUI_SplitScreen(4).fchunk"||!(name.StartsWith("GUI_",StringComparison.Ordinal)||name.StartsWith("menusmaster",StringComparison.Ordinal)))continue;
            var p=Package.Open(Locate(resources,name));Need(p.Sha256==f.GetProperty("sha").GetString(),"source hash");
            foreach(var page in p.Pages.Where(x=>x.Version==173)){var plans=p.ReadStructuralDuplicationEligibilityV710(page.Sdf,page.Offset,true);int e=plans.Count(x=>x.Eligible),h=plans.Count(x=>x.HistoricalEligible==true);pages++;objects+=plans.Length;eligible+=e;historical+=h;rows.Add(new{File=name,p.Sha256,page.Sdf,Page=page.Offset,page.Name,Eligible=e,Historical=h,Rows=plans});Console.WriteLine($"{name} / {page.Name}: {e}/{plans.Length}; historical {h}");}
        }
        Need(pages==297&&objects==20372,"AD inventory totals");File.WriteAllText(output,JsonSerializer.Serialize(new{Scope="Managed source planning only; no compile or native certification",Pages=pages,Objects=objects,Eligible=eligible,Historical=historical,Rows=rows},new JsonSerializerOptions{WriteIndented=true}));
    }
}
