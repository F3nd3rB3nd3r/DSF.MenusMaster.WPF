namespace DSF.MenusMaster.Core;

// v0.68.0: distinguish lossless serialized occurrence recovery from partial
// schedules. Neither establishes native stencil lifetime or pixel coverage.
public sealed partial class Package {
    const string LegacyScheduleSource="8f7c133493e8e4cadd53fdd063a70a5ef42d090816114f34d6b7db9e1fa07cb7";
    public bool SupportsLegacyPartialSchedules=>Sha256==LegacyScheduleSource;
    public RenderSchedule ReadOccurrenceAwareRenderSchedule(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=RenderGraph(sdf);
        var strict=ReadRenderSchedule(p,g);return RecoverStrictOccurrences(p,g)?.Schedule??strict;
    }
    PartialScheduleResult? RecoverStrictOccurrences(Page p,AdGraph g){
        // Reuse the complete v0.60 event authentication only for the zero-loss
        // profile, not the eight profiles that suppress missing consumers.
        if(Sha256!="8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3"||p.Version!=173||p.Sdf!=20705312||p.Offset!=3657856)return null;
        var candidate=RecoverPartialSchedule(p,g);
        if(candidate==null||candidate.Suppressed.Length!=0||candidate.RepeatedProducerOccurrences!=5)return null;
        var nonempty=ReadRenderSchedule(p,g,repeatedProducers:true,requireNonemptyProducer:true);
        if(!nonempty.Supported||nonempty.Unmatched.Count!=0||PartialScheduleEventHash(nonempty)!=PartialScheduleEventHash(candidate.Schedule))return null;
        return candidate;
    }
    public PartialScheduleResult? ReadLegacyPartialRenderSchedule(int sdf,int page){
        var p=LegacyPage(sdf,page);return RecoverLegacyPartialSchedule(p,RenderGraph(sdf,true));
    }
    PartialScheduleResult? RecoverLegacyPartialSchedule(Page p,AdGraph g){
        if(!SupportsLegacyPartialSchedules||p.Version!=171||p.Sdf!=6836256||p.Offset!=3750276)return null;
        var historical=LegacySchedule(p,g);if(!historical.Supported||historical.Events.Count!=2443||historical.Unmatched.Count!=55)return null;
        var strict=LegacySchedule(p,g,true);if(!strict.Supported||strict.Unsupported.Count!=0||strict.Events.Count!=2443||strict.Unmatched.Count!=56)return null;
        var missing=strict.Unmatched.ToArray();var skip=missing.Select(e=>e.Offset).ToHashSet();
        var retained=strict.Events.Where(e=>e.Kind!="draw"||!skip.Contains(e.Offset)).ToArray();
        if(skip.Count!=missing.Length||strict.Events.Count-retained.Length!=56||retained.Length!=2387)return null;
        var candidate=strict with{Events=retained,Unmatched=Array.Empty<RenderScheduleEntry>()};
        if(PartialScheduleEventHash(candidate)!="368b15e4b459f5476f025ffe9366546551570ce9ab8e6202ba243c0c83dc4fa1")return null;
        return new(candidate,missing,0);
    }
}
