using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class AnimatedPageTransferTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.50.2: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Unexpected duplicate success");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static float F(JsonElement x,string k)=>x.GetProperty(k).GetSingle();
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.50.2-animated-page-reference.json")));var r=doc.RootElement;
        using var history=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.49.2-multi-scene-reference.json")));var h=history.RootElement;
        string file=S(r,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(r,"sourceSha"),"original digest");int sdf=I(r,"sdf"),block=original.Blocks.FindIndex(b=>b.Sdf==sdf),source=I(r,"sourceOffset"),dest=I(r,"page");string name=S(r,"sourcePage"),copy=S(r,"pageName");var draft=new ManagedPendingEdits(original,null);
        var result=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page="PC_Reset",op="blankPage",name}}));Need(result.Sha256==S(h,"blankSha"),"historical blank hash");
        foreach(var row in h.GetProperty("placements").EnumerateArray()){
            string kind=S(row,"kind");var fields=new Dictionary<string,object>{{"block",block},{"page",name},{"op","placeVisualV492"},{"kind",kind},{"sourcePage","BonusContent"},{"sourceObject","Text.BonusContent_Title"},{"name",S(row,"name")},{"text",S(row,"text")},{"x",F(row,"x")},{"y",F(row,"y")},{"feedbackOffset",F(row,"feedbackOffset")}};
            if(kind=="page")fields.Add("destination",original.Pages.Single(p=>p.Sdf==sdf&&p.Offset==I(row,"destination")).Name);
            result=draft.StageAtomic(JsonSerializer.Serialize(new{named=fields}));Need(result.Sha256==S(row,"outputSha"),"historical placement reference");
        }
        Need(result.Sha256==S(r,"sourcePageSha"),"source setup hash");var src=Package.Parse(result.Bytes);var sp=src.Pages.Single(p=>p.Sdf==sdf&&p.Offset==source);int shell=src.Pages.Single(p=>p.Sdf==sdf&&p.Name=="PC_Reset").Offset;Reject(()=>src.InspectPopulatedPageV501(sdf,source,shell));var plan=src.InspectPopulatedPageV502(sdf,source,shell);Need(plan.Roots==4&&plan.Objects==4&&plan.Controls==3,"source profile");
        var step=JsonSerializer.Serialize(new{named=new{block,page=name,op="duplicatePageV502",shell="PC_Reset",name=copy}});var done=draft.StageAtomic(step);Need(done.Sha256==S(r,"duplicateSha"),"animated duplicate digest");var final=Package.Parse(done.Bytes);var dp=final.Pages.Single(p=>p.Sdf==sdf&&p.Offset==dest&&p.Name==copy);Need(dp.Objects.Count==4&&final.ReadWorkspaceLogic(sdf,dest).Buttons.Count==3,"duplicate inventory");var os=src.ReadRenderScenes(sdf,source);var ns=final.ReadRenderScenes(sdf,dest);Need(os.Count==5&&ns.Count==os.Count&&os.Select(s=>s.Name).SequenceEqual(ns.Select(s=>s.Name)),"scene order");
        var map=sp.Objects.ToDictionary(o=>o.Offset,o=>dp.Objects.Single(v=>v.Name==o.Name&&v.Class==o.Class).Offset);int keycount=0;
        for(int i=1;i<os.Count;i++){var a=os[i];var b=ns[i];Need(a.Offset!=b.Offset&&a.First==b.First&&a.Last==b.Last&&a.Flags==b.Flags&&a.Gate==b.Gate&&a.Members.Select(o=>map[o]).SequenceEqual(b.Members)&&a.Tracks.Count==b.Tracks.Count,"scene metadata");foreach(var pair in a.Tracks.Zip(b.Tracks)){var t=pair.First;var v=pair.Second;Need(t.Offset!=v.Offset&&map[t.Object]==v.Object&&t.Channel==v.Channel&&t.Constant==v.Constant&&t.Pre==v.Pre&&t.Post==v.Post&&JsonSerializer.Serialize(t.Keys)==JsonSerializer.Serialize(v.Keys),"private curve values and timing");keycount+=t.Keys.Count;}}
        Need(keycount==8,"key coverage");Need(JsonSerializer.Serialize(src.ReadRenderScenes(sdf,source))==JsonSerializer.Serialize(final.ReadRenderScenes(sdf,source)),"source animation preserved");var timing=final.ReadAuthoredTiming(sdf,dest);Need(timing.Selections.Count==4,"native animation bindings");foreach(var row in r.GetProperty("bindings").EnumerateArray()){var sel=timing.Selections.Single(s=>s.Button==I(row,"button")&&s.Action==I(row,"action"));Need(ns.Single(s=>s.Name==S(row,"scene")).Offset==sel.Scene,"binding points to new scene");}
        Need(original.ReplayProjectJournal(done.Journal).Bytes.AsSpan().SequenceEqual(done.Bytes),"journal replay");Reject(()=>draft.StageAtomic(step));Need(ReferenceEquals(done,draft.Candidate)&&draft.Steps.Count==6,"rollback");Console.WriteLine("PASS animated page duplication, private secondary tracks and native feedback (managed)");
    }
}
