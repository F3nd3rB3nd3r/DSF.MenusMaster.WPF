using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class AnimationBindingTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.48.2: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected animation authoring rejection");}
    public static void Run(string resources,string root,bool timing){
        var names=timing?new[]{"timed-key"}:new[]{"button-animation","generated-feedback"};int checkedEdits=0;
        foreach(string name in names){using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.48.2-"+name+"-reference.json")));
            foreach(var row in doc.RootElement.EnumerateArray()){
                string file=S(row,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(row,"sourceSha"),"original identity");
                var draft=new ManagedPendingEdits(original,null);var steps=row.GetProperty("steps").EnumerateArray().ToArray();var hashes=row.GetProperty("hashes");
                for(int i=0;i<steps.Length;i++){
                    var previous=draft.Candidate==null?original:Package.Parse(draft.Candidate.Bytes);string proposal=steps[i].GetRawText();
                    if(steps[i].TryGetProperty("bindButtonAnimationV482",out var bind)){
                        int sdf=I(bind,"sdf"),page=I(bind,"page"),button=I(bind,"button"),action=I(bind,"action");var logic=previous.ReadWorkspaceLogic(sdf,page);proposal=WorkspaceLogic.BindButtonAnimationStep(previous,logic,button,action,S(bind,"sceneName"),true);
                    }else if(steps[i].TryGetProperty("timedAnimationKeyV482",out var key)){
                        int sdf=I(key,"sdf"),page=I(key,"page");var p=previous.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var track=WorkspaceAnimation.Read(previous,p).SelectMany(x=>x.Tracks).Single(x=>x.Editable?.Id==S(key,"id"));var old=track.Editable!.Keys[I(key,"index")];proposal=WorkspaceAnimation.TimedKeyStep(p,track,old.Offset,key.GetProperty("frame").GetSingle(),key.GetProperty("value").GetSingle(),true)!;
                    }
                    var result=draft.StageAtomic(proposal);Need(result.Sha256==hashes[i].GetString(),"independent reference hash");var next=Package.Parse(result.Bytes);
                    if(steps[i].TryGetProperty("bindButtonAnimationV482",out var b)){
                        int sdf=I(b,"sdf"),page=I(b,"page"),button=I(b,"button"),action=I(b,"action");var sc=next.ReadRenderScenes(sdf,page).Single(x=>x.Name==S(b,"sceneName"));var selected=next.ReadAuthoredTiming(sdf,page).Selections.Single(x=>x.Button==button&&x.Action==action);Need(selected.Scene==sc.Offset&&selected.First==sc.First&&selected.Last==sc.Last,"new timing binding");
                        var old=previous.ReadWorkspaceLogic(sdf,page).Buttons.Single(x=>x.Offset==button);var now=next.ReadWorkspaceLogic(sdf,page).Buttons.Single(x=>x.Offset==button);Need(old.Events.Select(x=>(x.Offset,x.EventId,x.Expressions.Count)).SequenceEqual(now.Events.Select(x=>(x.Offset,x.EventId,x.Expressions.Count))),"command events preserved");Reject(()=>draft.StageAtomic(proposal));Need(draft.Candidate!.Sha256==result.Sha256,"duplicate animation rollback");checkedEdits++;
                    }else if(steps[i].TryGetProperty("timedAnimationKeyV482",out var k)){
                        var curve=next.ReadPageAnimationCurves(I(k,"sdf"),I(k,"page")).Single(x=>x.Id==S(k,"id"));var key=curve.Keys[I(k,"index")];Need(key.Frame==k.GetProperty("frame").GetSingle()&&key.Value==k.GetProperty("value").GetSingle(),"edited key reparse");checkedEdits++;
                    }
                }
                var final=draft.Candidate!;Need(original.ReplayProjectJournal(final.Journal).Bytes.AsSpan().SequenceEqual(final.Bytes),"journal replay");
                Need(original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=steps})).Sha256==final.Sha256,"atomic sequence replay");
            }
        }Need(checkedEdits==(timing?10:9),"reference count");Console.WriteLine($"PASS {checkedEdits} {(timing?"timed endpoint":"native scene binding")} references and regression checks");
    }
}
