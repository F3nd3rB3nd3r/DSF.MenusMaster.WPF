using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class GeneralFloatChannelTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.48.1: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected channel rejection");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static AuthoredFloatKey[] Keys(JsonElement op)=>op.GetProperty("keys").EnumerateArray().Select(k=>new AuthoredFloatKey(k.GetProperty("frame").GetSingle(),k.GetProperty("value").GetSingle())).ToArray();
    public static void Run(string resources,string root,bool conversion){
        string reference=conversion?"v0.48.1-conversion-reference":"v0.48.1-general-channel-reference";using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence",reference+".json")));int count=0;
        foreach(var row in doc.RootElement.EnumerateArray()){
            string name=S(row,"file"),path=Path.Combine(resources,name);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(row,"sourceSha"),"original identity");
            var draft=new ManagedPendingEdits(original,null);var steps=row.GetProperty("steps").EnumerateArray().ToArray();int offset=conversion?0:1;var hashes=row.GetProperty("hashes");int scene=I(row,"scene");
            if(!conversion){var r=draft.StageAtomic(steps[0].GetRawText());Need(r.Sha256==hashes[0].GetString(),"historical scene hash");}
            var namedSteps=new List<object>();if(!conversion){var s=steps[0].GetProperty("createSceneV480");var p=original.Pages.Single(x=>x.Sdf==I(s,"sdf")&&x.Offset==I(s,"page"));int block=original.Blocks.ToList().FindIndex(x=>x.Sdf==p.Sdf);namedSteps.Add(new{named=new{block,page=p.Name,op="createSceneV480",name=S(s,"name"),first=s.GetProperty("first"),last=s.GetProperty("last")}});}
            for(int i=offset;i<steps.Length;i++){
                var op=steps[i].GetProperty("authorFloatChannelV481");int sdf=I(op,"sdf"),page=I(op,"page"),obj=I(op,"object"),ch=I(op,"channel");var prev=draft.Candidate==null?original:Package.Parse(draft.Candidate.Bytes);var p=prev.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var before=prev.ReadRenderScenes(sdf,page).Single(x=>x.Offset==scene);var keys=Keys(op);bool convert=op.GetProperty("convertConstant").GetBoolean();Need(convert==conversion,"fixture operation mode");
                var proposal=WorkspaceAnimation.AuthorFloatChannelStep(p,S(op,"sceneName"),obj,ch,keys,convert,true);var r=draft.StageAtomic(proposal);Need(r.Sha256==hashes[i].GetString(),"independent reference hash");var next=Package.Parse(r.Bytes);var sc=next.ReadRenderScenes(sdf,page).Single(x=>x.Offset==scene);int id=row.GetProperty("tracks")[i-offset].GetInt32();var t=sc.Tracks.Single(x=>x.Offset==id);Need(t.Channel==ch&&t.Object==obj&&t.Constant==null&&t.Keys.Count==keys.Length&&t.Keys.Zip(keys,(a,b)=>a.Frame==b.Frame&&a.Value==b.Value&&a.Shape==2).All(x=>x),"key reconstruction");
                Need(sc.Tracks.Count==before.Tracks.Count+(conversion?0:1),"track inventory");Need(next.ReadPageAnimationCurves(sdf,page).Any(c=>c.Track==id&&c.Keys.Count==keys.Length),"new curve available to editor");if(conversion){int retired=I(row,"retiredTrack");Need(before.Tracks.Single(x=>x.Offset==retired).Constant.HasValue&&sc.Tracks.All(x=>x.Offset!=retired),"constant replacement");}
                for(int k=1;k<keys.Length;k++){double f=((double)keys[k-1].Frame+keys[k].Frame)/2,v=((double)keys[k-1].Value+keys[k].Value)/2;Need(Math.Abs(RenderEnvelope.ValueAt(t,f)!.Value-v)<1e-6,"linear segment midpoint");}
                if(keys[0].Frame>sc.First)Need(RenderEnvelope.ValueAt(t,sc.First)==keys[0].Value,"pre-key hold");if(keys[^1].Frame<sc.Last)Need(RenderEnvelope.ValueAt(t,sc.Last)==keys[^1].Value,"post-key hold");
                Reject(()=>draft.StageAtomic(proposal));Need(draft.Candidate!.Sha256==r.Sha256,"duplicate/conversion rollback");Reject(()=>WorkspaceAnimation.AuthorFloatChannelStep(p,S(op,"sceneName"),obj,ch,keys.Reverse().ToArray(),false,true));Reject(()=>WorkspaceAnimation.AuthorFloatChannelStep(p,S(op,"sceneName"),obj,ch,new[]{keys[0],keys[0]},false,true));Reject(()=>WorkspaceAnimation.AuthorFloatChannelStep(p,S(op,"sceneName"),obj,ch,keys,false,false));Reject(()=>WorkspaceAnimation.AuthorFloatChannelStep(p,S(op,"sceneName"),obj,ch,Enumerable.Range(0,129).Select(i=>new AuthoredFloatKey(i,0)).ToArray(),false,true));
                var outside=keys.ToArray();outside[0]=outside[0] with{Frame=(float)sc.First-1};var outsideStep=WorkspaceAnimation.AuthorFloatChannelStep(p,S(op,"sceneName"),obj,ch,outside,false,true);Reject(()=>draft.StageAtomic(outsideStep));Need(draft.Candidate!.Sha256==r.Sha256,"out-of-scene rollback");
                int bi=original.Blocks.ToList().FindIndex(x=>x.Sdf==sdf);namedSteps.Add(new{named=new{block=bi,page=p.Name,op="authorFloatChannelV481",sceneName=S(op,"sceneName"),@object=S(op,"objectName"),channel=ch,keys=op.GetProperty("keys"),convertConstant=convert}});count++;
            }
            var final=draft.Candidate!;Need(original.ReplayProjectJournal(final.Journal).Bytes.AsSpan().SequenceEqual(final.Bytes),"journal replay");
            // Some pages have duplicate names/objects; only use named replay when
            // the fixture identities are unique, matching the named resolver contract.
            var last=steps[^1].GetProperty("authorFloatChannelV481");var pageRef=original.Pages.Single(x=>x.Sdf==I(last,"sdf")&&x.Offset==I(last,"page"));if(original.Pages.Count(x=>x.Sdf==pageRef.Sdf&&string.Equals(x.Name,pageRef.Name,StringComparison.OrdinalIgnoreCase))==1&&steps.Skip(offset).All(s=>pageRef.Objects.Count(x=>string.Equals(x.Name,S(s.GetProperty("authorFloatChannelV481"),"objectName"),StringComparison.OrdinalIgnoreCase))==1))Need(original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=namedSteps})).Sha256==final.Sha256,"named journal replay");
        }
        Need(count==(conversion?5:11),"reference count");Console.WriteLine($"PASS {count} {(conversion?"constant conversion":"general float channel")} references and regression checks");
    }
}
