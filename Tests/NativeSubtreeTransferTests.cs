using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class NativeSubtreeTransferTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.50.1: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Unexpected transfer success");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static float F(JsonElement x,string k)=>x.GetProperty(k).GetSingle();
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.50.1-native-transfer-reference.json")));var r=doc.RootElement;
        using var history=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.49.1-canvas-reference.json")));var historical=history.RootElement;
        string file=S(r,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(r,"sourceSha"),"original digest");int sdf=I(r,"sdf"),block=original.Blocks.FindIndex(b=>b.Sdf==sdf);string source=S(r,"sourcePage"),name=S(r,"pageName");var draft=new ManagedPendingEdits(original,null);
        var result=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page=S(r,"shell"),op="blankPage",name=source}}));Need(result.Sha256==S(historical,"blankSha"),"historical blank hash");
        foreach(var row in historical.GetProperty("placements").EnumerateArray()){
            result=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page=source,op="placeVisualV491",kind=S(row,"kind"),sourcePage="BonusContent",sourceObject="Text.BonusContent_Title",name=S(row,"name"),x=F(row,"x"),y=F(row,"y"),text=S(row,"text")}}));Need(result.Sha256==S(row,"outputSha"),"historical placement hash");
        }
        result=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page=source,op="placeVisualV491",kind="page",sourcePage="BonusContent",sourceObject="Text.BonusContent_Title",name="V501_Link",x=.5f,y=.5f,text="REOPEN",destination=source,sound=true}}));Need(result.Sha256==S(r,"sourcePageSha"),"source page setup hash");
        var src=Package.Parse(result.Bytes);var sp=src.Pages.Single(p=>p.Sdf==sdf&&p.Name==source);int shell=src.Pages.Single(p=>p.Sdf==sdf&&p.Name==S(r,"shell")).Offset;var plan=src.InspectPopulatedPageV501(sdf,sp.Offset,shell);Need(plan.Roots==4&&plan.Objects==4&&plan.Controls==3,"source profile");
        var step=JsonSerializer.Serialize(new{named=new{block,page=source,op="duplicatePageV501",shell=S(r,"shell"),name}});result=draft.StageAtomic(step);Need(result.Sha256==S(r,"duplicateSha"),"duplicate reference hash");var duplicated=Package.Parse(result.Bytes);int page=I(r,"page");var dp=duplicated.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page&&p.Name==name);var logic=duplicated.ReadWorkspaceLogic(sdf,page);Need(dp.Objects.Count==4&&logic.Buttons.Count==3,"duplicate inventory");
        foreach(var row in r.GetProperty("placements").EnumerateArray()){
            var old=sp.Objects.Single(o=>o.Name==S(row,"sourceObject"));var copy=dp.Objects.Single(o=>o.Name==S(row,"name"));Need(copy.Offset==I(row,"object")&&copy.Offset!=old.Offset&&copy.Uid!=old.Uid&&copy.StoredText==old.StoredText&&copy.Pivot!.SequenceEqual(old.Pivot!)&&copy.Parent==null,"copied visual identity and position");
            if(row.TryGetProperty("button",out var v)){var b=logic.Buttons.Single(b=>b.Offset==v.GetInt32());Need(b.Visual==copy.Offset&&b.Events.Count==14&&b.Events.Count(e=>e.EmptyWritable)==(S(row,"kind")=="page"?13:14),"private control and event registration");if(S(row,"kind")=="page"){Need(logic.Edges.Single(e=>e.Source==page&&e.Button==b.Offset).Destination==page,"self link remapped");Need(b.Events.Single(e=>e.EventId==2).Expressions.Single().Atoms.Any(a=>a.Text=="Menu_select"),"literal activation sound preserved");}}
        }
        Need(duplicated.ReadWorkspaceLogic(sdf,sp.Offset).Edges.Single(e=>e.Source==sp.Offset&&e.ButtonName=="V501_Link_Control").Destination==sp.Offset,"source self link preserved");var extra=r.GetProperty("extra");var transfer=JsonSerializer.Serialize(new{named=new{block,page=source,op="nativeSubtreeTransferV501",@object=S(extra,"sourceObject"),destination=name,name=S(extra,"name")}});result=draft.StageAtomic(transfer);Need(result.Sha256==S(extra,"outputSha"),"native root transfer reference");var final=Package.Parse(result.Bytes);var after=final.ReadWorkspaceLogic(sdf,page);Need(after.Buttons.Count==4&&after.Edges.Single(e=>e.Source==page&&e.ButtonName==S(extra,"name")+"_Control").Destination==sp.Offset,"root transfer preserves external destination");Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay");Reject(()=>draft.StageAtomic(step));Need(ReferenceEquals(result,draft.Candidate)&&draft.Steps.Count==7,"duplicate name rollback");
        // Negative fixture: a native feedback preset must not be silently lost.
        var animated=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page=name,op="placeVisualV492",kind="page",sourcePage="BonusContent",sourceObject="Text.BonusContent_Title",name="V501_ProtectedAnimated",x=.5f,y=.25f,text="ANIMATED",destination=source,feedbackOffset=.125f}}));var ap=Package.Parse(animated.Bytes);var a=ap.Pages.Single(p=>p.Sdf==sdf&&p.Name==name);Reject(()=>ap.InspectPopulatedPageV501(sdf,a.Offset,shell));var animatedRoot=a.Objects.Single(o=>o.Name=="V501_ProtectedAnimated");Reject(()=>ap.InspectNativeSubtreeTransferV501(sdf,a.Offset,animatedRoot.Offset,animatedRoot.Name,sp.Offset));
        Console.WriteLine("PASS native controlled root transfer and bounded populated-page duplication (managed)");
    }
}
