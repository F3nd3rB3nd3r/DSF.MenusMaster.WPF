using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class WorkspaceAuthoringTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.41.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected workspace rejection");}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float[] V(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(v=>v.GetSingle()).ToArray();
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    public static void Run(string resources,string root){
        var o=new MenuObject(12,"CObjectEmpty2D","Root",null,0,42,0,new float[]{1,0,0,1,0,0,0,0},new float[]{1,1},true,true,24,null,null,null,null);
        var p=new Page(10,20,173,"Test","","","",new(){o});
        Need(WorkspaceAuthoring.CanAuthor(p,true)&&!WorkspaceAuthoring.CanAuthor(p,false)&&!WorkspaceAuthoring.CanAuthor(p with{Version=171},true)&&!WorkspaceAuthoring.CanAuthor(null,true),"authoring gate");
        Need(WorkspaceAuthoring.FindObject(p,o)==o,"selection identity");
        Need(WorkspaceAuthoring.FindObject(p with{Objects=new(){o with{Uid=43}}},o)==null&&WorkspaceAuthoring.FindObject(p with{Objects=new(){o with{Name="Other"}}},o)==null&&WorkspaceAuthoring.FindObject(p with{Objects=new(){o with{Class="CObjectSprite"}}},o)==null&&WorkspaceAuthoring.FindObject(p with{Objects=new(){o,o}},o)==null&&WorkspaceAuthoring.FindObject(p with{Objects=new()},o)==null,"stale/ambiguous/deleted identity");
        Need(WorkspaceAuthoring.Matches(o,"root")&&WorkspaceAuthoring.Matches(o,"empty2d")&&WorkspaceAuthoring.Matches(o,"0xc")&&WorkspaceAuthoring.Matches(o,"0000002a")&&!WorkspaceAuthoring.Matches(o,"no match"),"hierarchy search");
        Need(WorkspaceAuthoring.ReadNumber("-0.125")==-.125f,"invariant number");Reject(()=>WorkspaceAuthoring.ReadNumber("NaN"));Reject(()=>WorkspaceAuthoring.ReadNumber("1,2"));Reject(()=>WorkspaceAuthoring.ReadNumber("1e100"));
        Need(WorkspaceAuthoring.LayoutStep(p,o,new[]{0f,0f},new[]{1f,1f},false)==null,"no-op suppressed");
        Reject(()=>WorkspaceAuthoring.LayoutStep(p with{Version=171},o,new[]{1f,2f},null,false));
        Reject(()=>WorkspaceAuthoring.LayoutStep(p with{Objects=new(){o with{PrivatePosition=false}}},o,new[]{1f,2f},null,false));
        Reject(()=>WorkspaceAuthoring.LayoutStep(p,o,null,new[]{float.NaN,1f},false));
        Reject(()=>WorkspaceAuthoring.LayoutStep(p,o,new[]{1f},null,false));
        Need(WorkspaceAuthoring.DescribeStep("{\"structural\":{\"name\":\"Root\",\"options\":{\"op\":\"moveHierarchy\"}}}")=="moveHierarchy · Root","draft structural label");
        Need(WorkspaceAuthoring.DescribeStep("{\"layout\":[[]]}")=="Layout · 1 object(s)","draft layout label");
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.41.0-workspace-layout-reference.json")));int outputs=0;
        foreach(var c in oracle.RootElement.EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(c,"file")));Need(pkg.IsAuthenticatedOriginal&&pkg.Sha256==S(c,"sourceSha"),"source authentication");
            var page=pkg.Pages.Single(x=>x.Sdf==I(c,"sdf")&&x.Offset==I(c,"page"));var selected=page.Objects.Single(x=>x.Offset==I(c,"object"));
            var pos=V(c,"position");var scale=V(c,"scale");var oldPos=V(c,"oldPosition");var oldScale=V(c,"oldScale");
            Need(selected.Name==S(c,"name")&&selected.Uid==c.GetProperty("uid").GetUInt32()&&selected.PrivatePosition&&selected.PrivateScale,"source selection ownership");
            Need(selected.Pivot!.Skip(6).SequenceEqual(oldPos)&&selected.Scale!.SequenceEqual(oldScale),"old fields");
            foreach(string mode in new[]{"position","scale","combined"}){
                var proposedPosition=mode=="scale"?oldPos:pos;var proposedScale=mode=="position"?oldScale:scale;
                string step=WorkspaceAuthoring.LayoutStep(page,selected,proposedPosition,proposedScale,false)!;using var doc=JsonDocument.Parse(step);var values=doc.RootElement.GetProperty("layout")[0][1];
                Need(values.TryGetProperty("position",out _)==(mode!="scale")&&values.TryGetProperty("scale",out _)==(mode!="position"),"omit unchanged property pairs");
                var draft=new ManagedPendingEdits(pkg,null);var result=draft.StageAtomic(step);Need(result.Sha256==S(c.GetProperty("outputHashes"),mode)&&result.Transactions==1&&draft.Steps.Count==1,"exact independent layout output: "+mode);outputs++;
                var next=Package.Parse(result.Bytes);var nextPage=ManagedWorkspaceSelection.FindRevisionPage(pkg,next,page)!;var restored=WorkspaceAuthoring.FindObject(nextPage,selected)!;
                Need(restored!=null&&restored.Pivot!.Skip(6).SequenceEqual(proposedPosition)&&restored.Scale!.SequenceEqual(proposedScale),"revision selection and edited fields");
                Need(pkg.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay");
                draft.RemoveAt(0);Need(draft.Candidate==null&&draft.Steps.Count==0&&WorkspaceAuthoring.FindObject(page,restored!)==selected,"draft undo and original identity");
            }
        }
        Need(outputs==18,"reference output inventory");
        // A genuine relocating edit in an earlier SDF must preserve the later-page object identity.
        using var relocation=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.35.0-atomic-reference.json")));
        var rc=relocation.RootElement.EnumerateArray().Single(x=>S(x,"name")=="cross-block-relocation");var original=Package.Open(Locate(resources,S(rc,"file")));int oldSdf=I(rc,"oldSdf");var oldPage=original.Pages.Single(x=>x.Sdf==oldSdf&&x.Name==S(rc,"finalPage"));var oldObject=oldPage.Objects.First();
        var first=rc.GetProperty("rows")[0];var rebuilt=original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=new[]{first.GetProperty("step")}}));Need(rebuilt.Sha256==S(first,"outputSha"),"relocation reference");var after=Package.Parse(rebuilt.Bytes);var relocated=ManagedWorkspaceSelection.FindRevisionPage(original,after,oldPage)!;
        Need(relocated.Sdf==I(rc,"newSdf")&&relocated.Sdf!=oldSdf&&WorkspaceAuthoring.FindObject(relocated,oldObject)!=null,"cross-SDF selection retention");
        Console.WriteLine($"PASS workspace proposals, identity, draft/replay and {outputs} independent fixed-layout references");
    }
}
