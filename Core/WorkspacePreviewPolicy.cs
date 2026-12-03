namespace DSF.MenusMaster.Core;

// Composition is independent of the shader/target profile. Stored-pose authoring
// must remain unscheduled, regardless of the diagnostic preset selected by the user.
public enum WorkspaceComposition { Standard, BoundedCamera, ExperimentalRecovery }
// Independent of draw ordering, materials, editing pose and timeline selection.
public enum WorkspacePageState { MainEnd, MainStart, StoredComposition }
public sealed record WorkspacePageStatePlan(IReadOnlyList<SceneRequest>? Timing,string Label){
    public static bool NeedsTiming(WorkspacePageState state,int version)=>version==173&&state!=WorkspacePageState.StoredComposition;
    public static WorkspacePageStatePlan Resolve(WorkspacePageState state,int version,AuthoredTimingPlan? plan){
        if(version is not (171 or 173)||!Enum.IsDefined(state))throw new InvalidDataException("Invalid page preview state");
        if(state==WorkspacePageState.StoredComposition)return new(null,"Stored composition (all authored draw states)");
        if(version==171)return new(null,"AB stored composition (authored Main state unavailable)");
        if(plan==null||plan.MainError!=null||plan.Main.Count==0)return new(null,"Stored composition fallback: "+(plan?.MainError??"No supported Main timing"));
        double phase=state==WorkspacePageState.MainStart?0:1;
        return new(plan.Requests(phase),phase==0?"Authored Main start (scene visibility)":"Authored Main end (scene visibility)");
    }
}
public sealed record WorkspaceCompositionSettings(bool Camera,bool PartialSchedules,bool TextScale,bool CameraOrder,bool IsolateDepth,bool IsolateStencil) {
    public static WorkspaceCompositionSettings Resolve(WorkspaceComposition preset,int version,bool scheduled,bool layers){
        if(version is not (171 or 173))throw new InvalidDataException("Unsupported viewport version");
        if(!Enum.IsDefined(preset))throw new ArgumentOutOfRangeException(nameof(preset));
        if(version==171||!scheduled||preset==WorkspaceComposition.Standard)return new(false,false,false,false,false,false);
        if(preset==WorkspaceComposition.BoundedCamera)return new(true,false,false,false,false,false);
        return new(true,true,true,true,true,layers);
    }
}

public sealed record WorkspaceObjectPreview(int Object,string Name,string Class,int Packets,int NonemptyPackets,long Vertices,string[] Diagnostics) {
    // Lack of a packet is not proof of an unsupported object or native invisibility.
    public string State=>NonemptyPackets>0?(Diagnostics.Length>0?"Prepared with diagnostics":"Prepared"):
        Diagnostics.Length>0?"No geometry · reported diagnostic":Packets>0?"Empty packets":"No prepared packet";
}
public sealed record WorkspacePreviewEvidence(int Sdf,int Page,int Version,WorkspaceObjectPreview[] Objects,string[] OtherDiagnostics){
    public static WorkspacePreviewEvidence Build(DSF.MenusMaster.Core.Page selected,StoredDrawAudit audit){
        if(audit.Sdf!=selected.Sdf||audit.Page!=selected.Offset)throw new InvalidDataException("Workspace preview page identity mismatch");
        var objects=selected.Objects.GroupBy(o=>o.Offset).Where(g=>g.Count()==1).Select(g=>g.Single()).ToArray();
        var ids=objects.Select(o=>o.Offset).ToHashSet();var reasons=new Dictionary<int,List<string>>();var other=new List<string>();
        foreach(string message in audit.Omissions){int colon=message.IndexOf(':');
            // Page-level and ambiguous/unowned diagnostics are never assigned to objects.
            if(colon<=0||!int.TryParse(message.AsSpan(0,colon),out int id)||id==selected.Offset||!ids.Contains(id)){other.Add(message);continue;}
            if(!reasons.TryGetValue(id,out var list))reasons.Add(id,list=new());list.Add(message[(colon+1)..]);
        }
        var packets=audit.Draws.Where(d=>d.Page==selected.Offset).ToLookup(d=>d.Object);
        return new(selected.Sdf,selected.Offset,selected.Version,objects.Select(o=>{
            var draws=packets[o.Offset].ToArray();return new WorkspaceObjectPreview(o.Offset,o.Name,o.Class,draws.Length,draws.Count(d=>d.Vertices.Length>0),draws.Sum(d=>(long)d.Vertices.Length),reasons.TryGetValue(o.Offset,out var list)?list.Distinct(StringComparer.Ordinal).ToArray():Array.Empty<string>());
        }).ToArray(),other.ToArray());
    }
}
