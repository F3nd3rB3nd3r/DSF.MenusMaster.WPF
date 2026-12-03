namespace DSF.MenusMaster.Core;

// Read-only AB preview. The separate bounded authoring path opts into ownership;
// preview does not grant compiler permissions.
public sealed partial class Package {
    Page LegacyPage(int sdf,int page)=>Pages.Single(p=>p.Sdf==sdf&&p.Offset==page&&p.Version==171);
    public IReadOnlyList<RenderScene> ReadLegacySplitScreenScenes(int sdf,int page)=>ReadRenderScenes(LegacyPage(sdf,page),RenderGraph(sdf,true));
    public RenderSchedule ReadLegacySplitScreenSchedule(int sdf,int page)=>LegacySchedule(LegacyPage(sdf,page),RenderGraph(sdf,true));
    RenderSchedule LegacySchedule(Page p,AdGraph g,bool requireNonemptyProducer=false){
        // Port the former AB mask gate: zone group names, member order and mask width must agree.
        RenderSchedule Rejected()=>new(false,Array.Empty<RenderScheduleEntry>(),Array.Empty<RenderMaskZone>(),Array.Empty<RenderScheduleEntry>(),Array.Empty<int>());
        try{
            if(p.Objects.Any(o=>o.MaskBits!=0&&(o.MaskBits&(o.MaskBits-1))!=0))return Rejected();
            var owned=p.Objects.Select(o=>o.Offset).ToHashSet();var groups=new Dictionary<string,int[]>(StringComparer.Ordinal);int cont=RequiredPtr(g,p.Offset+0xac);
            foreach(int gr in GraphChain(g,g.Ptr(cont+4),12,16)){
                var refs=new List<int>();foreach(int sub in GraphChain(g,g.Ptr(gr+8),24,28))foreach(int n in GraphChain(g,g.Ptr(sub+4),4,16)){
                    Need(g.Classes.GetValueOrDefault(n)=="CObjectList::CNodeRef","AB render node class");int reference=RequiredPtr(g,n+8);Need(owned.Contains(reference),"AB render reference outside page");refs.Add(reference);}
                groups[g.Name(RequiredPtr(g,gr))]=refs.ToArray();
            }
            foreach(var o in p.Objects.Where(o=>o.Class=="CObjectZone3D")){
                int a=o.Offset,mode=g.Int(a+0x118);if(mode<1||mode>10)return Rejected();
                int? camera=g.Ptr(a+0xe8);if(camera==null&&(RenderTyped(g,a+0x7c,"CMatrix2D",8)==null||RenderTyped(g,a+0x94,"CSizeBase2D<1>",2)==null))return Rejected();
                if(camera!=null&&g.Classes.GetValueOrDefault(camera.Value)!="CObjectCamera")return Rejected();
                string[] prefixes={"ZB.","ZF.","ZBD.","ZFD."};int[] slots={0xd8,0xdc,0xe0,0xe4};
                for(int i=0;i<4;i++){
                    int list=RequiredPtr(g,a+slots[i]),storage=RequiredPtr(g,list+8);string expected=prefixes[i]+o.Name;
                    // The serialized zone-list name is at the wrapper's first word.
                    if(g.Ptr(list) is not int name||g.Name(name)!=expected||!groups.TryGetValue(expected,out var members))return Rejected();
                    var nodes=GraphChain(g,g.Ptr(storage+4),4,16).ToArray();if(g.Ptr(storage+12)!=(nodes.Length==0?(int?)null:nodes[^1]))return Rejected();
                    var actual=nodes.Select(n=>{Need(g.Classes.GetValueOrDefault(n)=="CObjectList::CNodeRef","AB zone member class");int reference=RequiredPtr(g,n+8);Need(owned.Contains(reference),"AB zone reference outside page");return reference;}).ToArray();
                    if(!members.SequenceEqual(actual))return Rejected();
                }
            }
            return ReadRenderSchedule(p,g,requireNonemptyProducer:requireNonemptyProducer);
        }catch(InvalidDataException){return Rejected();}
    }
    public StoredDrawAudit PrepareLegacySplitScreenAudit(int sdf,int page,int width=1280,int height=720,RenderDependencySet? dependencies=null,bool scheduled=true,bool layers=true,int? scene=null,double? frame=null,bool recoverPartialSchedules=false){
        Need(width>0&&height>0&&width<=8192&&height<=8192,"Viewport bounds");Need(!recoverPartialSchedules||scheduled&&SupportsLegacyPartialSchedules,"AB partial recovery requires an authenticated stock package and authored schedule");var p=LegacyPage(sdf,page);var g=RenderGraph(sdf,true);var meshes=RenderMeshCatalog();
        SceneSample? sample=null;var omissions=new List<string>();var draws=new List<PreparedDraw>();var active=new HashSet<int>();var spans=new List<GuiLayerSpan>();long vertices=0;
        if(scene is int id){var selected=RenderScenesForSampling(p,g).Single(s=>s.Offset==id);sample=SampleRenderScene(selected,frame??selected.First);if(selected.Omitted!=0)omissions.Add($"{p.Offset}:AB scene omitted {selected.Omitted} tracks outside bounded numeric profile");}else Need(frame==null,"Frame requires scene");
        void Layer(Page q,bool selected){
            if(active.Count>=128||!active.Add(q.Offset)){omissions.Add($"{q.Offset}:AB layer recursion/cycle");return;}
            try{
                void Resolve(string name){if(string.IsNullOrEmpty(name))return;var matches=Pages.Where(x=>x.Sdf==sdf&&x.Version==171&&string.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)).ToArray();if(matches.Length!=1){omissions.Add($"{q.Offset}:missing or ambiguous AB layer {name}");return;}Layer(matches[0],false);}
                if(layers)Resolve(q.Background);RenderSchedule? schedule=scheduled?LegacySchedule(q,g,recoverPartialSchedules):null;
                if(schedule!=null&&(!schedule.Supported||schedule.Unmatched.Count!=0)){
                    var recovery=recoverPartialSchedules?RecoverLegacyPartialSchedule(q,g):null;
                    if(recovery!=null){schedule=recovery.Schedule;omissions.Add($"{q.Offset}:AB partial authored schedule retained ({recovery.Suppressed.Length} unresolved mask consumers suppressed)");foreach(var e in recovery.Suppressed)omissions.Add($"{e.Offset}:AB partial schedule suppressed unmatched mask bit {e.Applied}");}
                    else{omissions.Add($"{q.Offset}:unresolved AB mask schedule; bounded stored draw-order fallback");schedule=null;}
                }
                var owned=q.Objects.Select(o=>o.Offset).ToHashSet();Need((RawDrawOrder(q,g)??Array.Empty<int>()).All(owned.Contains),"AB draw order outside page");
                var metrics=dependencies==null?new Dictionary<int,PreparedText>():PrepareTextMetrics(q,g,dependencies,width,height);
                var a=PrepareStoredDrawAudit(q,g,meshes,width,height,dependencies,metrics,schedule,selected?sample:null,null,schedule!=null,false);
                IReadOnlyList<PreparedDraw> layerDraws=a.Draws;
                if(recoverPartialSchedules){layerDraws=PartialStencilPreparation.KeepWithPreparedProducers(layerDraws,q.Offset,out var skipped);foreach(int id in skipped)omissions.Add($"{id}:AB partial schedule mask consumer has no earlier prepared producer");if(layerDraws.Count>0)spans.Add(new(q.Offset,draws.Count,layerDraws.Count));}
                vertices+=layerDraws.Sum(d=>(long)d.Vertices.Length);Need(vertices<=400000,"Composite vertex budget exceeded");draws.AddRange(layerDraws);omissions.AddRange(a.Omissions);
                if(layers)Resolve(q.Foreground);
            }finally{active.Remove(q.Offset);}
        }
        Layer(p,true);return new(sdf,page,p.Name,draws,omissions){LayerSpans=spans.ToArray()};
    }
}
