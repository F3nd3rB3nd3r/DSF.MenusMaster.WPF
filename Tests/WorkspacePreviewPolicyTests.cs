using DSF.MenusMaster.Core;

public static class WorkspacePreviewPolicyTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Workspace preview policy: "+tag);}
    public static void Run(){
        var none=new WorkspaceCompositionSettings(false,false,false,false,false,false);
        int scopes=0;
        foreach(var preset in Enum.GetValues<WorkspaceComposition>())foreach(int version in new[]{171,173})foreach(bool scheduled in new[]{false,true})foreach(bool layers in new[]{false,true}){
            var actual=WorkspaceCompositionSettings.Resolve(preset,version,scheduled,layers);scopes++;
            var expected=version==171||!scheduled||preset==WorkspaceComposition.Standard?none:preset==WorkspaceComposition.BoundedCamera?new WorkspaceCompositionSettings(true,false,false,false,false,false):new WorkspaceCompositionSettings(true,true,true,true,true,layers);
            Need(actual==expected,$"scope {preset}/{version}/{scheduled}/{layers}");
        }
        Need(scopes==24,"scope count");
        var main=new AuthoredTimingPlan(new[]{new AuthoredTimingNode(1,"Main",2,3,"Main",5,75,60)},Array.Empty<AuthoredSelection>(),null,null);
        Need(WorkspacePageStatePlan.Resolve(WorkspacePageState.MainEnd,173,main).Timing!.SequenceEqual(new[]{new SceneRequest(3,75)}),"Main end frame");
        Need(WorkspacePageStatePlan.Resolve(WorkspacePageState.MainStart,173,main).Timing!.SequenceEqual(new[]{new SceneRequest(3,5)}),"Main start frame");
        Need(WorkspacePageStatePlan.Resolve(WorkspacePageState.StoredComposition,173,main).Timing==null,"raw composition retains unfiltered draw path");
        Need(WorkspacePageStatePlan.Resolve(WorkspacePageState.MainEnd,171,main).Timing==null&&!WorkspacePageStatePlan.NeedsTiming(WorkspacePageState.MainEnd,171),"AB does not decode AD timing");
        var rejectedMain=WorkspacePageStatePlan.Resolve(WorkspacePageState.MainEnd,173,main with{MainError="unsupported gate"});
        Need(rejectedMain.Timing==null&&rejectedMain.Label.Contains("unsupported gate"),"explicit unsupported fallback");
        Need(WorkspacePageStatePlan.Resolve(WorkspacePageState.MainEnd,173,main with{Main=Array.Empty<AuthoredTimingNode>()}).Timing==null,"empty main fallback");
        Need(WorkspacePageStatePlan.Resolve(WorkspacePageState.MainEnd,173,main with{ButtonError="unsupported button"}).Timing!=null,"Main independent of button catalog");
        MenuObject Obj(int id,string name)=>new(id,"CObjectSprite",name,null,0,0,0,null,null,false,false,null,null,null,null,null);
        var page=new Page(100,200,173,"Test","","","",new(){Obj(10,"drawn"),Obj(11,"omitted"),Obj(12,"empty"),Obj(13,"not drawn"),Obj(14,"ambiguous"),Obj(14,"duplicate")});
        PreparedDraw Draw(int id,int owner,bool nonempty)=>new(id,owner,null,0,0,0,nonempty?new[]{new PreparedVertex(1,2,0,0,0)}:Array.Empty<PreparedVertex>(),false);
        var audit=new StoredDrawAudit(100,200,"Test",new[]{Draw(10,200,true),Draw(12,200,false),Draw(13,201,true)},new[]{"10:partial","11:unsupported","11:unsupported","200:page diagnostic","14:ambiguous","88:other","unscoped"});
        var result=WorkspacePreviewEvidence.Build(page,audit);var by=result.Objects.ToDictionary(o=>o.Object);
        Need(by.Count==4&&by[10].State=="Prepared with diagnostics"&&by[10].Vertices==1,"drawn and diagnostic");
        Need(by[11].Diagnostics.SequenceEqual(new[]{"unsupported"})&&by[11].NonemptyPackets==0,"omitted and deduplicated reason");
        Need(by[12].State=="Empty packets"&&by[12].Packets==1,"empty packet");
        Need(by[13].State=="No prepared packet"&&by[13].Packets==0,"exclude layer packet");
        Need(result.OtherDiagnostics.Length==4,"page, ambiguous and unknown diagnostics remain unassigned");
        bool rejected=false;try{WorkspacePreviewEvidence.Build(page,audit with{Page=201});}catch(InvalidDataException){rejected=true;}Need(rejected,"wrong page rejected");
        Console.WriteLine($"PASS workspace preview policy ({scopes} scopes), object evidence and page identity");
    }
}
