using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class MultiScenePlacementTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.49.2: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected multi-scene or group rejection");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static float F(JsonElement x,string k)=>x.GetProperty(k).GetSingle();
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.49.2-multi-scene-reference.json")));var r=doc.RootElement;
        string file=S(r,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(r,"sourceSha"),"original digest");int sdf=I(r,"sdf"),block=original.Blocks.FindIndex(b=>b.Sdf==sdf),page=I(r,"page");string name=S(r,"pageName");
        var draft=new ManagedPendingEdits(original,null);var result=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page="PC_Reset",op="blankPage",name}}));Need(result.Sha256==S(r,"blankSha"),"blank reference");int n=0,controls=0;
        foreach(var row in r.GetProperty("placements").EnumerateArray()){
            var before=Package.Parse(result.Bytes);var pg=before.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var style=before.Pages.Single(p=>p.Sdf==sdf&&p.Name=="BonusContent");var existingScenes=before.ReadRenderScenes(sdf,page);var kind=S(row,"kind");
            Need(existingScenes.Count==I(row,"priorScenes")&&before.ReadVisualToolboxStyles(sdf,page,style.Offset,kind,true,true).Any(o=>o.Name=="Text.BonusContent_Title"),"multi-scene style discovery");
            if(n>0)Need(before.ReadVisualToolboxStyles(sdf,page,style.Offset,kind,true).Length==0,"historical profile remains restricted");
            var fields=new Dictionary<string,object>{{"block",block},{"page",name},{"op","placeVisualV492"},{"kind",kind},{"sourcePage","BonusContent"},{"sourceObject","Text.BonusContent_Title"},{"name",S(row,"name")},{"text",S(row,"text")},{"x",F(row,"x")},{"y",F(row,"y")},{"feedbackOffset",F(row,"feedbackOffset")}};
            if(kind=="page")fields.Add("destination",original.Pages.Single(p=>p.Sdf==sdf&&p.Offset==I(row,"destination")).Name);
            result=draft.StageAtomic(JsonSerializer.Serialize(new{named=fields}));Need(result.Sha256==S(row,"outputSha"),"placement reference "+kind);
            var after=Package.Parse(result.Bytes);var ap=after.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var scenes=after.ReadRenderScenes(sdf,page);var added=ap.Objects.Single(o=>o.Name==S(row,"name"));Need(added.Offset==I(row,"object")&&added.Pivot!.Skip(6).SequenceEqual(new[]{F(row,"x"),F(row,"y")})&&added.StoredText==S(row,"text")&&ap.Objects.Count==++n,"placed identity");
            Need(scenes.Count==I(row,"sceneCount")&&existingScenes.Skip(1).All(s=>JsonSerializer.Serialize(s)==JsonSerializer.Serialize(scenes.Single(v=>v.Offset==s.Offset))),"existing secondary scenes unchanged");
            var logic=after.ReadWorkspaceLogic(sdf,page);if(kind!="text"){
                var b=logic.Buttons.Single(b=>b.Name==WorkspaceVisualToolbox.ControlName(added.Name));Need(b.Offset==I(row,"button")&&b.Visual==added.Offset&&b.Class== (kind=="page"?"CbuttonPage":kind=="back"?"CbuttonBackPage":"CButton"),"native identity");controls++;
                if(F(row,"feedbackOffset")!=0)Need(scenes.Count(s=>s.Name==added.Name+"_Select"||s.Name==added.Name+"_Deselect")==2,"independent feedback pair");
            }
            Need(logic.Buttons.Count==controls,"control count");
        }
        Need(n==4&&controls==3,"dependent workflow coverage");var start=Package.Parse(result.Bytes);var target=start.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var group=r.GetProperty("groupMove");var edits=group.GetProperty("edits").EnumerateArray().Select(e=>new WorkspaceLayoutEdit(target.Objects.Single(o=>o.Offset==I(e,"object")&&o.Name==S(e,"name")),new[]{F(e,"x"),F(e,"y")},null)).ToArray();var step=WorkspaceTransforms.RootTranslationStep(target,edits)!;
        var moved=draft.StageAtomic(step);Need(moved.Sha256==S(group,"outputSha")&&moved.Bytes.Length==result.Bytes.Length,"animation-aware group reference");var final=Package.Parse(moved.Bytes);var fp=final.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);Need(edits.All(e=>fp.Objects.Single(o=>o.Offset==e.Object.Offset).Pivot!.Skip(6).SequenceEqual(e.Position!)),"group positions");
        var oldCurves=start.ReadPageAnimationCurves(sdf,page);var newCurves=final.ReadPageAnimationCurves(sdf,page);int keys=0;foreach(var c in oldCurves.Where(c=>edits.Any(e=>e.Object.Offset==c.Object)&&c.Channel is 0 or 1)){var e=edits.Single(e=>e.Object.Offset==c.Object);var changed=newCurves.Single(q=>q.Id==c.Id);double delta=(double)e.Position![c.Channel]-e.Object.Pivot![6+c.Channel];Need(changed.Keys.Select(k=>k.Frame).SequenceEqual(c.Keys.Select(k=>k.Frame))&&changed.Keys.Select(k=>k.Value).SequenceEqual(c.Keys.Select(k=>(float)(k.Value+delta))),"translated curve preserves timing");keys+=c.Keys.Count;}Need(keys==I(group,"keyValues"),"key coverage");
        Need(original.ReplayProjectJournal(moved.Journal).Bytes.AsSpan().SequenceEqual(moved.Bytes),"journal replay");Reject(()=>draft.StageAtomic(JsonSerializer.Serialize(new{groupMoveV492=new{sdf,page,edits=new[]{new{@object=edits[0].Object.Offset,name=edits[0].Object.Name,x=33,y=0}}}})));Need(ReferenceEquals(moved,draft.Candidate)&&draft.Steps.Count==6,"out-of-range rollback");
        Console.WriteLine("PASS multi-scene placement, dependent feedback and animation-aware group reference (managed)");
    }
}
