using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class SceneCreationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.48.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected scene/channel rejection");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static float F(JsonElement x,string k)=>x.GetProperty(k).GetSingle();
    static JsonElement Read(string root,string name){using var d=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence",name+".json")));return d.RootElement.Clone();}
    static Package Open(string dir,JsonElement row){string name=S(row,"file"),path=Path.Combine(dir,name);var p=Package.Open(File.Exists(path)?path:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)","")));Need(p.Sha256==S(row,"sourceSha")&&p.IsAuthenticatedOriginal,"original identity");return p;}
    static void CheckScene(Package p,JsonElement op,int scene){int sdf=I(op,"sdf"),page=I(op,"page");var created=p.ReadRenderScenes(sdf,page).Single(s=>s.Offset==scene);Need(created.Name==S(op,"name")&&created.First==F(op,"first")&&created.Last==F(op,"last")&&created.Members.Count==0&&created.Tracks.Count==0,"scene data");}
    public static void RunScenes(string resources,string root){int count=0;
        foreach(var row in Read(root,"v0.48.0-scene-reference").EnumerateArray()){
            var original=Open(resources,row);var draft=new ManagedPendingEdits(original,null);var steps=row.GetProperty("steps").EnumerateArray().ToArray();int sdf=I(steps[0].GetProperty("createSceneV480"),"sdf"),page=I(steps[0].GetProperty("createSceneV480"),"page");var before=original.ReadRenderScenes(sdf,page);var p=original.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);
            for(int i=0;i<steps.Length;i++){var op=steps[i].GetProperty("createSceneV480");var proposal=WorkspaceAnimation.CreateSceneStep(p,S(op,"name"),F(op,"first"),F(op,"last"),true);var r=draft.StageAtomic(proposal);Need(r.Sha256==row.GetProperty("hashes")[i].GetString(),"scene reference hash");var next=Package.Parse(r.Bytes);CheckScene(next,op,row.GetProperty("scenes")[i].GetInt32());var scenes=next.ReadRenderScenes(sdf,page);Need(scenes.Count==before.Count+i+1&&scenes.Take(before.Count).Select(x=>(x.Offset,x.Name,x.First,x.Last,x.Members.Count,x.Tracks.Count)).SequenceEqual(before.Select(x=>(x.Offset,x.Name,x.First,x.Last,x.Members.Count,x.Tracks.Count))),"original scene inventory");Need(original.ReplayProjectJournal(r.Journal).Bytes.AsSpan().SequenceEqual(r.Bytes),"scene journal replay");Reject(()=>draft.StageAtomic(proposal));Need(draft.Candidate!.Sha256==r.Sha256,"duplicate scene rollback");count++;}
            Reject(()=>WorkspaceAnimation.CreateSceneStep(p,"bad name",0,10,true));Reject(()=>WorkspaceAnimation.CreateSceneStep(p,"Good",10,0,true));Reject(()=>WorkspaceAnimation.CreateSceneStep(p,"Good",0,10,false));
            int block=original.Blocks.ToList().FindIndex(x=>x.Sdf==sdf);var named=JsonSerializer.Serialize(new{sequence=steps.Select(x=>{var op=x.GetProperty("createSceneV480");return new{named=new{block,page=p.Name,op="createSceneV480",name=S(op,"name"),first=F(op,"first"),last=F(op,"last")}};}).ToArray()});Need(original.AppendManagedJournal(named).Sha256==row.GetProperty("hashes")[steps.Length-1].GetString(),"named scene sequence");
        }Need(count==10,"scene reference count");Console.WriteLine($"PASS {count} independent scene references and replay/rejection");
    }
    public static void RunChannels(string resources,string root){int count=0;
        foreach(var row in Read(root,"v0.48.0-channel-reference").EnumerateArray()){
            var original=Open(resources,row);var draft=new ManagedPendingEdits(original,null);var steps=row.GetProperty("steps").EnumerateArray().ToArray();var r=draft.StageAtomic(steps[0].GetRawText());Need(r.Sha256==row.GetProperty("hashes")[0].GetString(),"scene setup hash");int scene=I(row,"scene");
            for(int i=1;i<steps.Length;i++){var op=steps[i].GetProperty("createFloatChannelV480");int sdf=I(op,"sdf"),page=I(op,"page"),obj=I(op,"object"),ch=I(op,"channel");var p=Package.Parse(r.Bytes).Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var proposal=WorkspaceAnimation.CreateFloatChannelStep(p,S(op,"sceneName"),obj,ch,F(op,"firstValue"),F(op,"lastValue"),true);r=draft.StageAtomic(proposal);Need(r.Sha256==row.GetProperty("hashes")[i].GetString(),"channel reference hash");var next=Package.Parse(r.Bytes);var sc=next.ReadRenderScenes(sdf,page).Single(x=>x.Offset==scene);var t=sc.Tracks.Single(x=>x.Offset==row.GetProperty("tracks")[i-1].GetInt32());Need(t.Object==obj&&t.Channel==ch&&t.Keys.Count==2&&t.Keys[0].Value==F(op,"firstValue")&&t.Keys[1].Value==F(op,"lastValue")&&sc.Tracks.Count==i,"independent channel registration");Need(RenderEnvelope.ValueAt(t,(sc.First+sc.Last)/2)==(F(op,"firstValue")+F(op,"lastValue"))/2,"linear midpoint");Reject(()=>draft.StageAtomic(proposal));Need(draft.Candidate!.Sha256==r.Sha256,"duplicate channel rollback");count++;}
            Need(original.ReplayProjectJournal(r.Journal).Bytes.AsSpan().SequenceEqual(r.Bytes),"channel replay");
        }Need(count==7,"channel reference count");Console.WriteLine($"PASS {count} new private float channel references, sampling and rollback");
    }
}
