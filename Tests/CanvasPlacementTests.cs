using System.Buffers.Binary;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class CanvasPlacementTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.49.1: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected canvas rejection");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static uint Word(byte[] b,int sdf,int a)=>BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(sdf+20+a,4));
    public static void Run(string resources,string root){
        Need(WorkspaceCanvasPlacement.FromPixels(0,0)==new CanvasPlacementPoint(0,0),"origin");
        Need(WorkspaceCanvasPlacement.FromPixels(1280,720)==new CanvasPlacementPoint(1,1),"corner");
        Need(WorkspaceCanvasPlacement.FromPixels(640,360)==new CanvasPlacementPoint(.5f,.5f),"center");
        Need(WorkspaceCanvasPlacement.FromPixels(320,180,640,360)==new CanvasPlacementPoint(.5f,.5f),"alternative extent");
        Need(WorkspaceCanvasPlacement.FromPixels(322,90,snap:8)==new CanvasPlacementPoint(.25f,88f/720),"snapped root pivot");
        Need(WorkspaceCanvasPlacement.FromPixels(639,359,639,359,16)==new CanvasPlacementPoint(1,1),"exact viewport edge with snapping");
        Need(WorkspaceCanvasPlacement.FromPixels(638,364,639,365,16)==new CanvasPlacementPoint(1,1),"clamp after snapping");
        Need(WorkspaceCanvasPlacement.FromPixels(638,358,639,359,16)==new CanvasPlacementPoint(1,352f/359),"interior snap remains on grid");
        Reject(()=>WorkspaceCanvasPlacement.FromPixels(-1,0));Reject(()=>WorkspaceCanvasPlacement.FromPixels(0,double.NaN));Reject(()=>WorkspaceCanvasPlacement.FromPixels(1,1,0));Reject(()=>WorkspaceCanvasPlacement.FromPixels(1,1,snap:3));
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.49.1-canvas-reference.json")));var r=doc.RootElement;
        string file=S(r,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(r,"sourceSha"),"original digest");int sdf=I(r,"sdf"),block=original.Blocks.FindIndex(b=>b.Sdf==sdf);string pageName=S(r,"pageName");int page=I(r,"page");
        var draft=new ManagedPendingEdits(original,null);var result=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page=S(r,"donor"),op="blankPage",name=pageName}}));Need(result.Sha256==S(r,"blankSha"),"blank independent reference");var created=Package.Parse(result.Bytes).Pages.Single(p=>p.Sdf==sdf&&p.Offset==page&&p.Name==pageName);Need(created.Objects.Count==0,"blank page");
        Need(WorkspaceCanvasPlacement.NextName(created,"back",new[]{"CustomBack","customback2"})=="CustomBack3","case insensitive name reservation");
        var group=new List<MenuObject>();int controlCount=0,count=0;string? last=null;
        foreach(var row in r.GetProperty("placements").EnumerateArray()){
            string kind=S(row,"kind"),name=S(row,"name"),text=S(row,"text");float x=row.GetProperty("x").GetSingle(),y=row.GetProperty("y").GetSingle();
            if(count==1){var before=Package.Parse(result.Bytes);var style=before.Pages.Single(p=>p.Sdf==sdf&&p.Name=="BonusContent");Need(before.ReadVisualToolboxStyles(sdf,page,style.Offset,kind,true).Any(o=>o.Name=="Text.BonusContent_Title"),"expanded style discovery after Back");Need(before.ReadVisualToolboxStyles(sdf,page,style.Offset,kind).Length==0,"historical profile remains protected");}
            last=JsonSerializer.Serialize(new{named=new{block,page=pageName,op="placeVisualV491",kind,sourcePage="BonusContent",sourceObject="Text.BonusContent_Title",name,x,y,text}});
            result=draft.StageAtomic(last);Need(result.Sha256==S(row,"outputSha"),"independent dependent placement hash: "+kind);
            var final=Package.Parse(result.Bytes);created=final.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page&&p.Name==pageName);var added=created.Objects.Single(o=>o.Name==name);Need(added.Offset==I(row,"object")&&added.StoredText==text&&added.Parent==null&&added.Pivot!.Skip(6).SequenceEqual(new[]{x,y})&&created.Objects.Count==++count,"placed root");
            var resource=final.InspectResourceFork(sdf,page,added.Offset,added.Name);Need(resource.Resource==I(row,"resource")&&resource.ResourceName==WorkspaceVisualToolbox.ResourceName(name)&&resource.AuthoredConsumers==1,"private resource");
            Need(WorkspaceCanvasPlacement.RetainGroup(created,group).Length==group.Count,"group identity survives append");group.Add(added);
            var after=final.ReadWorkspaceLogic(sdf,page);if(kind!="text"){
                var b=after.Buttons.Single(b=>b.Name==WorkspaceVisualToolbox.ControlName(name));Need(b.Offset==I(row,"button")&&b.Visual==added.Offset&&b.Class==(kind=="back"?"CbuttonBackPage":"CButton")&&Word(result.Bytes,sdf,b.Offset+0xbc)==(uint)I(row,"index"),"native class and index");Need(b.Events.Select(e=>e.EventId).Order().SequenceEqual(Enumerable.Range(0,14))&&b.Events.All(e=>e.Expressions.Count==0),"fresh events");controlCount++;
            }
            Need(after.Buttons.Count==controlCount,"input preserved across placements");
        }
        Need(count==3&&controlCount==2,"complete reference workflow");Need(WorkspaceCanvasPlacement.RetainGroup(created,group.Concat(group)).Length==3,"group deduplication");Need(WorkspaceCanvasPlacement.RetainGroup(created,new[]{group[0] with{Name="stale"}}).Length==0,"stale group identity rejected");
        Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"named sequence replay");Reject(()=>draft.StageAtomic(last!));Need(ReferenceEquals(draft.Candidate,result)&&draft.Steps.Count==4,"duplicate rollback");
        Console.WriteLine("PASS canvas mapping, group retention and dependent blank-page placement (managed)");
    }
}
