using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class WorkspaceTransformsTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.44.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected visual proposal rejection");}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float[] V(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(v=>v.GetSingle()).ToArray();
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    public static void Run(string resources,string root){
        var a=new MenuObject(12,"CObjectMesh2D","A",null,0,1,0,new float[]{1,0,1,0,1,1,0,0},new float[]{1,1},true,true,24,null,null,null,null);
        var b=a with{Offset=100,Name="B",Uid=2};var c=a with{Offset=200,Name="C",Uid=3};var p=new Page(10,20,173,"Test","","","",new(){a,b,c});var selection=new[]{a,b,c};
        var bounds=new[]{new ManagedObjectBounds(12,10,10,30,30),new ManagedObjectBounds(100,45,20,75,60),new ManagedObjectBounds(200,100,100,140,130)};
        Need(WorkspaceTransforms.GroupBounds(p,selection,bounds)==new ManagedObjectBounds(-1,10,10,140,130),"group drag union");
        Need(WorkspaceTransforms.GroupTranslation(p,selection,bounds,12,-8).All(d=>d.X==12&&d.Y==-8),"common viewport delta");
        Reject(()=>WorkspaceTransforms.GroupTranslation(p,selection,bounds,double.NaN,0));Reject(()=>WorkspaceTransforms.GroupBounds(p,new[]{a},bounds));Reject(()=>WorkspaceTransforms.GroupBounds(p,selection,bounds.Skip(1).ToArray()));
        WorkspaceDelta[] Arrange(string op)=>WorkspaceTransforms.Arrange(p,selection,bounds,op,200,200);
        Need(Arrange("Align left").Select(x=>x.X).SequenceEqual(new[]{0d,-35,-90}),"left alignment");
        Need(Arrange("Align center X").Select(x=>x.X).SequenceEqual(new[]{55d,15,-45}),"center X alignment");
        Need(Arrange("Align right").Select(x=>x.X).SequenceEqual(new[]{110d,65,0}),"right alignment");
        Need(Arrange("Align top").Select(x=>x.Y).SequenceEqual(new[]{0d,-10,-90}),"top alignment");
        Need(Arrange("Align center Y").Select(x=>x.Y).SequenceEqual(new[]{50d,30,-45}),"center Y alignment");
        Need(Arrange("Align bottom").Select(x=>x.Y).SequenceEqual(new[]{100d,70,0}),"bottom alignment");
        Need(Arrange("Distribute X").Select(x=>x.X).SequenceEqual(new[]{0d,5,0}),"equal horizontal gap");
        Need(Arrange("Distribute Y").Select(x=>x.Y).SequenceEqual(new[]{0d,25,0}),"equal vertical gap");
        Need(Arrange("Viewport Center X").All(x=>x.X==25&&x.Y==0),"collective viewport alignment");
        Need(Arrange("Viewport Bottom").All(x=>x.Y==70&&x.X==0),"collective viewport bottom");
        Reject(()=>WorkspaceTransforms.Arrange(p,new[]{a},bounds,"Align left"));Reject(()=>WorkspaceTransforms.Arrange(p,new[]{a,b},bounds,"Distribute X"));
        Reject(()=>WorkspaceTransforms.Arrange(p,new[]{a,a},bounds,"Align left"));Reject(()=>WorkspaceTransforms.Arrange(p,selection,bounds.Skip(1).ToArray(),"Align left"));
        Reject(()=>WorkspaceTransforms.Arrange(p,selection,bounds.Append(bounds[0]).ToArray(),"Align left"));
        Reject(()=>WorkspaceTransforms.Arrange(p,selection,bounds.Select(x=>x with{Right=x.Left}).ToArray(),"Distribute X"));
        Reject(()=>WorkspaceTransforms.Arrange(p,selection,bounds.Select(x=>x.Object==100?x with{Left=15,Right=120}:x).ToArray(),"Distribute X"));
        Reject(()=>WorkspaceTransforms.ValidateSelection(p with{Objects=new(){a,b with{Parent=12},c}},selection));
        Reject(()=>WorkspaceTransforms.ValidateSelection(p with{Objects=new(){a,b with{Parent=999},c}},selection));
        Reject(()=>WorkspaceTransforms.ValidateSelection(p with{Version=171},selection));Reject(()=>WorkspaceTransforms.ValidateSelection(p with{Objects=new(){a,b with{Uid=9},c}},selection));
        Need(WorkspaceTransforms.LayoutBatch(p,new[]{new WorkspaceLayoutEdit(a,new[]{0f,0f},new[]{1f,1f})},false)==null,"batch no-op");
        var info=new EditableTransform2D(a.Offset,0,new[]{0f,0f},true,true);
        Need(WorkspaceTransforms.TransformStep(p,a,info,0,new[]{0f,0f},false)==null,"transform no-op");
        Reject(()=>WorkspaceTransforms.TransformStep(p,a,info with{RotationWritable=false},.25f,null,false));Reject(()=>WorkspaceTransforms.TransformStep(p,a,info,33,null,false));Reject(()=>WorkspaceTransforms.TransformStep(p,a,info with{Object=100},.25f,null,false));
        Reject(()=>WorkspaceTransforms.TransformStep(p,a,info with{AnchorWritable=false},null,new[]{.25f,0f},false));
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.44.0-batch-layout-reference.json")));int count=0;
        foreach(var row in oracle.RootElement.EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(row,"file")));Need(pkg.IsAuthenticatedOriginal&&pkg.Sha256==S(row,"sourceSha"),"batch source");
            var pg=pkg.Pages.Single(x=>x.Sdf==I(row,"sdf")&&x.Offset==I(row,"page"));var edits=row.GetProperty("edits").EnumerateArray().Select(e=>{var o=pg.Objects.Single(x=>x.Offset==I(e,"object"));Need(o.Name==S(e,"name")&&o.Uid==e.GetProperty("uid").GetUInt32()&&o.PrivatePosition&&o.PrivateScale,"batch source object");Need(o.Pivot!.Skip(6).SequenceEqual(V(e,"oldPosition"))&&o.Scale!.SequenceEqual(V(e,"oldScale")),"batch original fields");return new WorkspaceLayoutEdit(o,V(e,"position"),V(e,"scale"));}).ToArray();
            var step=WorkspaceTransforms.LayoutBatch(pg,edits,false)!;using var doc=JsonDocument.Parse(step);Need(doc.RootElement.GetProperty("layout").GetArrayLength()==3,"one fixed transaction, three rows");
            var draft=new ManagedPendingEdits(pkg,null);var result=draft.StageAtomic(step);Need(result.Sha256==S(row,"outputSha")&&draft.Steps.Count==1&&result.Transactions==1,"exact atomic layout reference");
            var after=Package.Parse(result.Bytes);var ap=ManagedWorkspaceSelection.FindRevisionPage(pkg,after,pg)!;foreach(var e in edits){var o=WorkspaceAuthoring.FindObject(ap,e.Object)!;Need(o.Pivot!.Skip(6).SequenceEqual(e.Position!)&&o.Scale!.SequenceEqual(e.Scale!),"combined fields");}
            Need(pkg.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"batch replay");
            var before=draft.Candidate;Reject(()=>draft.StageAtomic(WorkspaceTransforms.LayoutBatch(ap,new[]{new WorkspaceLayoutEdit(ap.Objects.Single(o=>o.Offset==edits[0].Object.Offset),new[]{33f,0f},null)},false)!));Need(ReferenceEquals(before,draft.Candidate)&&draft.Steps.Count==1,"failed batch leaves draft intact");draft.RemoveAt(0);Need(draft.Candidate==null,"batch undo");count++;
        }
        Need(count==6,"batch reference coverage");
        using var old=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","managed-transform-authoring-oracle.json")));int transformCount=0;string? file=null;Package? current=null;
        foreach(var row in old.RootElement.GetProperty("cases").EnumerateArray()){
            string n=S(row,"file");if(n!=file){current=Package.Open(Locate(resources,n));file=n;}var pkg=current!;var e=row.GetProperty("edit");var pg=pkg.Pages.Single(x=>x.Sdf==I(e,"sdf")&&x.Offset==I(e,"page"));var o=pg.Objects.Single(x=>x.Offset==I(e,"object"));var t=pkg.ReadEditableTransform2D(pg.Sdf,pg.Offset,o.Offset)!;
            var step=WorkspaceTransforms.TransformStep(pg,o,t,e.TryGetProperty("rotation",out var r)?r.GetSingle():null,e.TryGetProperty("anchor",out _)?V(e,"anchor"):null,e.GetProperty("propagate").GetBoolean());Need(step!=null,"historical transform proposal");Need(pkg.AppendManagedJournal(step!).Sha256==S(row,"outputSha"),"transform pane reference");transformCount++;
        }
        Need(transformCount==24,"transform fixture coverage");Console.WriteLine($"PASS arrangement math, guards, {count} three-object batch hashes, rollback/replay, {transformCount} authored transform hashes");
    }
}
