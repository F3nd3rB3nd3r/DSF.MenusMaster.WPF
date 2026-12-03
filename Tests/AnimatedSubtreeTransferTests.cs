using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class AnimatedSubtreeTransferTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.56.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Unexpected animated transfer success");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static float F(JsonElement x,string k)=>x.GetProperty(k).GetSingle();
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.56.0-animated-subtree-reference.json")));var r=doc.RootElement;
        using var history=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.49.2-multi-scene-reference.json")));var h=history.RootElement;
        string file=S(r,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(r,"sourceSha"),"original digest");int sdf=I(r,"sdf"),block=original.Blocks.FindIndex(b=>b.Sdf==sdf),source=I(r,"sourceOffset"),dest=I(r,"destinationPage");string name=S(r,"sourcePage"),copy=S(r,"destinationName");
        var rows=new List<object>{new{named=new{block,page="PC_Reset",op="blankPage",name}}};
        foreach(var row in h.GetProperty("placements").EnumerateArray().Take(3)){
            string kind=S(row,"kind");var fields=new Dictionary<string,object>{{"block",block},{"page",name},{"op","placeVisualV492"},{"kind",kind},{"sourcePage","BonusContent"},{"sourceObject","Text.BonusContent_Title"},{"name",S(row,"name")},{"text",S(row,"text")},{"x",F(row,"x")},{"y",F(row,"y")},{"feedbackOffset",F(row,"feedbackOffset")}};
            if(kind=="page")fields.Add("destination",original.Pages.Single(p=>p.Sdf==sdf&&p.Offset==I(row,"destination")).Name);rows.Add(new{named=fields});
        }
        rows.Add(new{named=new{block,page="PC_Reset",op="blankPage",name=copy}});
        var fixtures=r.GetProperty("fixtures").EnumerateArray().ToArray();foreach(var f in fixtures)rows.Add(new{named=new{block,page=name,op="animatedSubtreeV560",@object=S(f,"sourceName"),destination=copy,name=S(f,"newName")}});
        var done=original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=rows}));Need(done.Sha256==S(r,"outputSha"),"independent final digest: "+done.Sha256);var current=Package.Parse(done.Bytes);var sourceScenes=current.ReadRenderScenes(sdf,source);int totalKeys=0;
        var target=current.Pages.Single(p=>p.Sdf==sdf&&p.Offset==dest);var scenes=current.ReadRenderScenes(sdf,dest);
        foreach(var f in fixtures){int obj=I(f,"sourceObject"),newObj=I(f,"newObject");string oldName=S(f,"sourceName"),newName=S(f,"newName");Need(target.Objects.Any(o=>o.Offset==newObj&&o.Name==newName),"renamed object identity");
            foreach(var row in f.GetProperty("scenes").EnumerateArray()){var a=sourceScenes.Single(s=>s.Offset==I(row,"source"));var b=scenes.Single(s=>s.Offset==I(row,"target"));Need(a.Offset!=b.Offset&&a.Name==b.Name&&a.First==b.First&&a.Last==b.Last&&a.Flags==b.Flags&&a.Gate==b.Gate&&b.Members.SequenceEqual(new[]{newObj})&&a.Tracks.Count==b.Tracks.Count,"private scene membership");foreach(var pair in a.Tracks.Zip(b.Tracks)){var t=pair.First;var v=pair.Second;Need(t.Object==obj&&v.Object==newObj&&t.Offset!=v.Offset&&t.Channel==v.Channel&&t.Constant==v.Constant&&t.Pre==v.Pre&&t.Post==v.Post&&JsonSerializer.Serialize(t.Keys)==JsonSerializer.Serialize(v.Keys),"private animation parity");totalKeys+=v.Keys.Count;}}
            var timing=current.ReadAuthoredTiming(sdf,dest);foreach(var row in f.GetProperty("bindings").EnumerateArray()){var sel=timing.Selections.Single(s=>s.Button==I(row,"button")&&s.Action==I(row,"action"));Need(scenes.Single(s=>s.Name==S(row,"scene")).Offset==sel.Scene,"native binding remapped");}
            Reject(()=>current.InspectAnimatedSubtreeV560(sdf,source,obj,oldName,dest));
        }
        Need(sourceScenes.Count==5&&current.Pages.Single(p=>p.Sdf==sdf&&p.Offset==source).Objects.Count==3&&totalKeys==8&&current.Pages.Single(p=>p.Sdf==sdf&&p.Offset==dest).Objects.Count==2&&current.ReadRenderScenes(sdf,dest).Count==5&&current.ReadWorkspaceLogic(sdf,dest).Buttons.Count==2,"final inventory");Reject(()=>current.InspectAnimatedSubtreeV560(sdf,source,current.Pages.Single(p=>p.Sdf==sdf&&p.Offset==source).Objects.Single(o=>o.Name=="V492_Title").Offset,"V492_Title",dest));Console.WriteLine("PASS two independent animated root transfers, four secondary scenes, eight keys, four native bindings and collision guards");
    }
}
