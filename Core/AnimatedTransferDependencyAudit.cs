namespace DSF.MenusMaster.Core;

public sealed record AnimationTransferScene(int Offset,string Name,int SelectedMembers,int ExternalMembers,int Constants,int Keyed,int SharedHolderTracks,int StringTracks,int IntegerTracks,int OutsideConstantMainProfile);
public sealed record AnimationTransferTexture(string Uid,int SourceObjects,int DestinationPayloads);
public sealed record AnimationTransferDependencies(int Members,int Controls,IReadOnlyList<AnimationTransferScene> Scenes,IReadOnlyList<AnimationTransferTexture> Textures){
    public int KeyedTracks=>Scenes.Sum(s=>s.Keyed);
    public int SharedHolderTracks=>Scenes.Sum(s=>s.SharedHolderTracks);
    public int ExternalSceneMembers=>Scenes.Sum(s=>s.ExternalMembers);
    public int OutsideConstantMainProfile=>Scenes.Sum(s=>s.OutsideConstantMainProfile);
}
public sealed partial class Package {
    // Read-only inventory, not transfer eligibility. External membership and
    // resource identities must not be silently discarded to force a copy.
    public AnimationTransferDependencies InspectAnimatedTransferDependenciesV730(Package donor,int sourceSdf,int sourcePage,int root,int destinationSdf,int destinationPage){
        Need(donor.IsAuthenticatedOriginal||ReferenceEquals(donor,this),"Authenticated external donor required");
        var source=donor.Pages.Single(p=>p.Sdf==sourceSdf&&p.Offset==sourcePage&&p.Version==173);
        _=Pages.Single(p=>p.Sdf==destinationSdf&&p.Offset==destinationPage&&p.Version==173);
        var g=new AdGraph(donor,sourceSdf);var ids=TransferMembers(source,ReadStructuralHierarchy(source,g).ToDictionary(n=>n.Object),root);
        var scenes=new List<AnimationTransferScene>();foreach(int sc in PageScenes(g,source)){
            var members=GraphChain(g,g.Ptr(sc+64),12,16);var selected=members.Where(m=>ids.Contains(RequiredPtr(g,m+4))).ToArray();if(selected.Length==0)continue;
            string name=g.Name(RequiredPtr(g,sc));int constants=0,keyed=0,shared=0,strings=0,integers=0,outside=0;
            foreach(int m in selected)foreach(int t in GraphChain(g,g.Ptr(m+8),20,24)){
                int? an=g.Ptr(t+4);uint type=g.Word(t+16),channel=g.Word(t+12);string? cls=GraphKind(g,an);
                if(an==null)constants++;else{keyed++;if(g.Ptr(an.Value+20) is int h&&g.Incoming.TryGetValue(h,out var owners)&&owners.Count>2)shared++;}
                if(an==null&&type==7||cls=="CChannelAnimatorString")strings++;
                if(an==null&&type==5||cls=="CChannelAnimatorInt")integers++;
                if(name!="Main"||an!=null||type is not (5 or 6)||channel is not (0 or 1 or 2 or 3 or 4 or 5 or 25 or 34 or 35))outside++;
            }
            scenes.Add(new(sc,name,selected.Length,members.Count-selected.Length,constants,keyed,shared,strings,integers,outside));
        }
        var textures=source.Objects.Where(o=>ids.Contains(o.Offset)&&o.TextureUid!=null).GroupBy(o=>o.TextureUid!,StringComparer.Ordinal).Select(gr=>new AnimationTransferTexture(gr.Key,gr.Count(),Textures.Count(t=>t.Uid==gr.Key))).OrderBy(t=>t.Uid,StringComparer.Ordinal).ToArray();
        int controls=RegisteredButtons(source,g).Count(r=>g.Ptr(r.Button+12) is int v&&ids.Contains(v));return new(ids.Count,controls,scenes,textures);
    }
}
