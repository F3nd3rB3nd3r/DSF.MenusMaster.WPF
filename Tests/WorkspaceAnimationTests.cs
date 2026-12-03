using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class WorkspaceAnimationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.42.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected timeline rejection");}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float F(JsonElement e,string k)=>e.GetProperty(k).GetSingle();
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static Package Open(string resources,JsonElement r,string sha="sourceSha"){var p=Package.Open(Locate(resources,S(r,"file")));Need(p.Sha256==S(r,sha)&&p.IsAuthenticatedOriginal,"source identity");return p;}
    static (Page Page,TimelineTrack Row) Find(Package p,JsonElement r){var page=p.Pages.Single(x=>x.Sdf==I(r,"sdf")&&x.Offset==I(r,"page"));var row=WorkspaceAnimation.Read(p,page).SelectMany(s=>s.Tracks).Single(t=>t.Editable?.Id==S(r,"id"));return(page,row);}
    public static void Run(string resources,string root){
        var o=new MenuObject(12,"CObjectEmpty2D","Root",null,0,42,0,new float[]{1,0,0,1,0,0,0,0},new float[]{1,1},true,true,24,null,null,null,null);
        var p=new Page(10,20,173,"Test","","","",new(){o});var c=new AnimationCurve(10,20,30,"Main",12,"Root",40,0,0,10,new[]{new AnimationKey(0,100,0,0,0),new AnimationKey(1,144,10,1,2)});
        var t=new RenderTrack(12,40,0,null,1,1,new[]{new RenderKey(0,0,0,new double[4]),new RenderKey(10,1,2,new double[4])});var constant=t with{Offset=44,Constant=3,Keys=Array.Empty<RenderKey>()};var s=new RenderScene(30,"Main",0,10,0,0,new[]{12},new[]{t,constant},0);
        var projected=WorkspaceAnimation.Project(p,new[]{s,s with{First=double.NaN}},new[]{c});Need(projected.Count==1&&projected[0].Tracks[0].Editable==c&&projected[0].Tracks[1].Editable==null,"read-only track and invalid range");var row=projected[0].Tracks[0];
        Need(WorkspaceAnimation.ClampFrame(s,-1)==0&&WorkspaceAnimation.ClampFrame(s,12)==10&&WorkspaceAnimation.ClampFrame(s,3.5)==3.5,"frame clamping");Reject(()=>WorkspaceAnimation.ClampFrame(s,double.NaN));Need(RenderEnvelope.ValueAt(t,5)==.5,"linear sample");
        Need(WorkspaceAnimation.KeyStep(p,row,100,0,0,true)==null&&WorkspaceAnimation.TcbStep(p,row,100,new float[3],true)==null,"no-op suppressed");Reject(()=>WorkspaceAnimation.KeyStep(p,row,100,10,1,true));Reject(()=>WorkspaceAnimation.KeyStep(p,row,100,0,float.NaN,true));Reject(()=>WorkspaceAnimation.KeyStep(p,row,100,0,1,false));Reject(()=>WorkspaceAnimation.KeyStep(p,row,999,0,1,true));Reject(()=>WorkspaceAnimation.KeyStep(p with{Version=171},row,100,0,1,true));Reject(()=>WorkspaceAnimation.KeyStep(p,projected[0].Tracks[1],100,0,1,true));Reject(()=>WorkspaceAnimation.StructureStep(p,row,100,false,0,0,true));Reject(()=>WorkspaceAnimation.StructureStep(p,row,144,true,10,1,true));Reject(()=>WorkspaceAnimation.TcbStep(p,row,144,new float[3],true));Reject(()=>WorkspaceAnimation.TcbStep(p,row,100,new[]{0f,2f,0f},true));
        Need(WorkspaceAnimation.Project(p,new[]{s},new[]{c,c})[0].Tracks[0].Editable==null,"ambiguous curve rejected");Need(WorkspaceAnimation.Project(p,new[]{s},new[]{c with{Keys=new[]{c.Keys[0] with{Value=2},c.Keys[1]}}})[0].Tracks[0].Editable==null,"mismatched render/editor data rejected");
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.42.0-timeline-reference.json")));int hashes=0;
        foreach(var r in oracle.RootElement.EnumerateArray()){
            var pkg=Open(resources,r);var (page,track)=Find(pkg,r);var key=track.Editable!.Keys.Single(k=>k.Offset==I(r,"key"));Need(key.Frame==F(r,"oldFrame")&&key.Value==F(r,"oldValue")&&key.Shape==I(r,"shape")&&track.Track.Keys.Count==I(r,"keyCount"),"original curve identity");
            foreach(var (frame,sha) in new[]{(F(r,"oldFrame"),S(r,"legacySha")),(F(r,"frame"),S(r,"combinedSha"))}){
                var step=WorkspaceAnimation.KeyStep(page,track,key.Offset,frame,F(r,"value"),true)!;var draft=new ManagedPendingEdits(pkg,null);var result=draft.StageAtomic(step);Need(result.Sha256==sha&&pkg.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"timeline key proposal/reference/replay");var (next,edited)=Find(Package.Parse(result.Bytes),r);var changed=edited.Editable!.Keys.Single(k=>k.Offset==key.Offset);Need(changed.Frame==frame&&changed.Value==F(r,"value")&&next.Name==page.Name,"edited timeline reload");draft.RemoveAt(0);Need(draft.Candidate==null,"draft rollback");hashes++;
            }
        }
        using var tcbDoc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","tcb-update.json")));foreach(var r in tcbDoc.RootElement.GetProperty("oracle").EnumerateArray()){var pkg=Open(resources,r);var (page,track)=Find(pkg,r);var vals=r.GetProperty("tcb").EnumerateArray().Select(x=>x.GetSingle()).ToArray();var step=WorkspaceAnimation.TcbStep(page,track,I(r,"key"),vals,true)!;var res=pkg.AppendManagedJournal(step);Need(res.Sha256==S(r,"expectedSha"),"TCB historical hash");hashes++;}
        using var structure=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","key-structure-update.json")));foreach(var r in structure.RootElement.GetProperty("cases").EnumerateArray().Where(x=>x.TryGetProperty("file",out _))){var pkg=Open(resources,r,"source");var spec=r.GetProperty("insert");var (page,track)=Find(pkg,spec);var step=WorkspaceAnimation.StructureStep(page,track,track.Editable!.Keys[I(spec,"index")].Offset,true,F(spec,"frame"),F(spec,"value"),true);var a=pkg.AppendManagedJournal(step);Need(a.Sha256==S(r,"inserted"),"insert historical hash");var (next,after)=Find(Package.Parse(a.Bytes),spec);var remove=WorkspaceAnimation.StructureStep(next,after,I(spec,"newOffset"),false,0,0,true);var b=pkg.AppendManagedJournal(remove,a.Journal);Need(b.Sha256==S(r,"removed")&&pkg.ReplayProjectJournal(b.Journal).Bytes.AsSpan().SequenceEqual(b.Bytes),"remove historical hash and replay");hashes+=2;}
        Need(hashes==23,"reference hash inventory");Console.WriteLine($"PASS timeline projection, proposal gating, sampling and {hashes} key-edit references");
    }
}
