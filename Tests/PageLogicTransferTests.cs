using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class PageLogicTransferTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.51.0: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    public static void Run(string resources,string root,bool replay=false){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.51.0-page-logic-reference.json")));var r=doc.RootElement;
        string file=S(r,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(r,"sourceSha"),"original digest");int sdf=I(r,"sdf"),source=I(r,"sourceOffset"),dest=I(r,"page");
        var rows=r.GetProperty("steps").EnumerateArray().Append(r.GetProperty("duplicateStep")).ToArray();Need(rows.Length<=Package.AtomicSequenceLimit,"fixture transaction limit");
        int block=original.Blocks.FindIndex(b=>b.Sdf==sdf);Need(block>=0&&rows.Where(x=>x.TryGetProperty("named",out _)).All(x=>I(x.GetProperty("named"),"block")==block),"fixture SDF identity");
        // One atomic sequence rather than repeatedly replaying the growing prefix.
        var result=original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=rows}));Need(result.Transactions==1&&result.Sha256==S(r,"duplicateSha"),"independent final digest (actual "+result.Sha256+")");var final=Package.Parse(result.Bytes);
        var sp=final.Pages.Single(p=>p.Sdf==sdf&&p.Offset==source&&p.Name==S(r,"sourcePage"));var dp=final.Pages.Single(p=>p.Sdf==sdf&&p.Offset==dest&&p.Name==S(r,"pageName"));Need(sp.Objects.Count==3&&dp.Objects.Count==3&&sp.Objects.Select(o=>o.Name).ToHashSet().SetEquals(dp.Objects.Select(o=>o.Name)),"visual inventory");var proof=r.GetProperty("proof");
        var oldCat=final.ReadManagedActions(sdf,source);var newCat=final.ReadManagedActions(sdf,dest);var oldActions=oldCat.Entries.Where(e=>e.Kind=="local").ToArray();var newActions=newCat.Entries.Where(e=>e.Kind=="local").ToArray();
        Need(oldActions.Select(e=>e.Offset).SequenceEqual(proof.GetProperty("sourceActions").EnumerateArray().Select(e=>e.GetInt32()))&&newActions.Select(e=>e.Offset).SequenceEqual(proof.GetProperty("actions").EnumerateArray().Select(e=>e.GetInt32()))&&oldActions.Select(e=>e.Name).SequenceEqual(newActions.Select(e=>e.Name)),"private action registration");
        Need(!oldActions.SelectMany(e=>e.Commands).Select(c=>c.Offset).Intersect(newActions.SelectMany(e=>e.Commands).Select(c=>c.Offset)).Any(),"independent command records");
        var oldLogic=final.ReadWorkspaceLogic(sdf,source);var newLogic=final.ReadWorkspaceLogic(sdf,dest);Need(oldLogic.Buttons.Count==2&&newLogic.Buttons.Count==2,"control inventory");
        int Entry(WorkspaceLogicData logic,int id)=>logic.Buttons.Single(b=>b.Name=="V491_Confirm_Control").Events.Single(e=>e.EventId==id).Offset;
        foreach(var pair in new[]{(oldCat,oldLogic,sp),(newCat,newLogic,dp)}){
            var (cat,logic,page)=pair;var nav=logic.Buttons.Single(b=>b.Name=="V491_Confirm_Control").Events.Single(e=>e.EventId==7).Expressions.Single();Need(nav.Atoms.Last().Function=="ChangePage"&&nav.Atoms.Any(a=>a.Text==page.Name),"self navigation string");
            Need(final.ReadNamedMenuVariables(sdf,page.Offset).Single(v=>v.Name=="V510_State").Offset==I(r,"variable"),"shared named integer identity");
            foreach(int state in new[]{0,1}){var fixture=new ManagedActionFixture();fixture.Variables.Add("V510_State",(double)state);var run=ManagedActionInterpreter.Run(cat,$"event:{Entry(logic,2)}",fixture);Need(run.Completed&&!run.Committed,"action execution: "+run.Error);var expected=state==0?new[]{"DoAction","DoAction","PlaySoundEvent","SetObjectVisible"}:new[]{"DoAction","PlaySoundEvent"};Need(run.Calls.Select(c=>c.Name).SequenceEqual(expected),"conditional callback sequence");if(state==0){Need(run.Effects!=null&&run.Effects.Visibility.Any(v=>v.Object==page.Objects.Single(o=>o.Name=="V491_Title").Offset&&!v.Visible),"local visibility effect");} }
        }
        int shell=final.Pages.Single(p=>p.Sdf==sdf&&p.Name=="PC_Reset").Offset;bool rejected=false;try{_=final.InspectPopulatedPageV502(sdf,source,shell);}catch(InvalidDataException){rejected=true;}Need(rejected,"legacy transfer must reject local action dependency");
        if(replay)Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay");
        Console.WriteLine("PASS local actions, private command graphs, conditional callback paths and self-navigation: "+result.Sha256+(replay?" (replay verified)":" (single atomic build)"));
    }
}
