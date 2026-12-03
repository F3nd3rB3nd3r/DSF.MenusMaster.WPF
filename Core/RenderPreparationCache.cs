namespace DSF.MenusMaster.Core;

/// <summary>Operation counts, not measured frame timings or GPU performance.</summary>
public sealed record RenderCacheStatistics(long GraphHits,long GraphBuilds,long CatalogHits,long CatalogBuilds,long OrdinaryHits,long OrdinaryBuilds,long StencilHits,long StencilBuilds,long MeshHits,long MeshDecodes,int RetainedMeshes,long EstimatedMeshBytes,long SceneHits,long SceneBuilds);

public sealed partial class Package {
    // Per parsed revision. No draw packets, mutable public catalog results,
    // sampled poses, or compiler graphs are shared with the cache.
    readonly object renderCacheGate=new();
    bool renderCachingEnabled=true;
    (int Sdf,bool Legacy,AdGraph Graph)? cachedRenderGraph;
    Entry[]? renderDirectory;
    sealed record SceneSource(int Sdf,int Page,int Version,bool Camera,bool TextScale,bool SpriteDimensions,bool ActivationChannels,(int Offset,string Class)[] Objects,IReadOnlyList<RenderScene> Scenes);
    SceneSource? cachedSceneSource;
    IReadOnlyDictionary<string,MeshProfile?>? cachedRenderCatalog;
    IReadOnlyDictionary<string,MaterialPass>? cachedOrdinary,cachedStencil;
    readonly Dictionary<MeshProfile,MeshData?> cachedRenderMeshes=new();
    const long RenderMeshBudget=16L*1024*1024;
    const int RenderMeshEntryLimit=256;
    const int RenderGraphRecordLimit=500000;
    long retainedMeshBytes,graphHits,graphBuilds,catalogHits,catalogBuilds,ordinaryHits,ordinaryBuilds,stencilHits,stencilBuilds,meshHits,meshDecodes,sceneHits,sceneBuilds;

    /// <summary>Disable for differential verification. Changing the setting drops retained data; counts are cumulative.</summary>
    public bool RenderCachingEnabled {get{lock(renderCacheGate)return renderCachingEnabled;}set{lock(renderCacheGate){if(renderCachingEnabled==value)return;renderCachingEnabled=value;ClearRenderCacheCore();}}}
    public void ClearRenderCaches(){lock(renderCacheGate)ClearRenderCacheCore();}
    void ClearRenderCacheCore(){cachedRenderGraph=null;cachedSceneSource=null;renderDirectory=null;ClearRenderResources();}
    void ClearRenderResources(){cachedRenderCatalog=null;cachedOrdinary=null;cachedStencil=null;cachedRenderMeshes.Clear();retainedMeshBytes=0;}
    public RenderCacheStatistics ReadRenderCacheStatistics(){lock(renderCacheGate)return new(graphHits,graphBuilds,catalogHits,catalogBuilds,ordinaryHits,ordinaryBuilds,stencilHits,stencilBuilds,meshHits,meshDecodes,cachedRenderMeshes.Count,retainedMeshBytes,sceneHits,sceneBuilds);}

    AdGraph RenderGraph(int sdf,bool legacy=false){lock(renderCacheGate){
        // Blocks is historically a public List; repeat the constructor's guard even on a hit.
        Need(Blocks.Any(b=>b.Sdf==sdf&&(b.Version==173||legacy&&b.Version==171)),"AD SDF required (AB permitted only for explicit legacy profile)");
        if(renderCachingEnabled&&cachedRenderGraph is { } hit&&hit.Sdf==sdf&&hit.Legacy==legacy){graphHits++;return hit.Graph;}
        var graph=new AdGraph(this,sdf,legacy);graphBuilds++;
        if(renderCachingEnabled){if((long)graph.Relocations.Count+graph.Classes.Count<=RenderGraphRecordLimit)cachedRenderGraph=(sdf,legacy,graph);else cachedRenderGraph=null;}return graph;
    }}
    // Only private sampling callers use shared decoded scene definitions.
    // Public scene readers still return fresh mutable key/parameter collections.
    IReadOnlyList<RenderScene> RenderScenesForSampling(Page p,AdGraph g,bool camera=false,bool textScale=false,bool spriteDimensions=false,bool activationChannels=false){lock(renderCacheGate){
        var objects=p.Objects.Select(o=>(o.Offset,o.Class)).ToArray();
        if(renderCachingEnabled&&cachedSceneSource is { } hit&&hit.Sdf==p.Sdf&&hit.Page==p.Offset&&hit.Version==p.Version&&hit.Camera==camera&&hit.TextScale==textScale&&hit.SpriteDimensions==spriteDimensions&&hit.ActivationChannels==activationChannels&&objects.SequenceEqual(hit.Objects)){sceneHits++;return hit.Scenes;}
        var rows=ReadRenderScenes(p,g,camera,textScale,spriteDimensions,activationChannels);sceneBuilds++;
        if(renderCachingEnabled){long tracks=rows.Sum(r=>(long)r.Tracks.Count),keys=rows.Sum(r=>r.Tracks.Sum(t=>(long)t.Keys.Count)),members=rows.Sum(r=>(long)r.Members.Count);
            cachedSceneSource=rows.Count<=2048&&tracks<=20000&&keys<=100000&&members<=100000&&objects.Length<=20000?new(p.Sdf,p.Offset,p.Version,camera,textScale,spriteDimensions,activationChannels,objects,rows):null;}
        return rows;
    }}
    void CheckRenderDirectory(){
        // Directory is also public. Never retain a catalog for a changed ordered directory.
        if(renderDirectory!=null&&Directory.SequenceEqual(renderDirectory))return;
        ClearRenderResources();renderDirectory=Directory.ToArray();
    }
    IReadOnlyDictionary<string,MeshProfile?> RenderMeshCatalog(){lock(renderCacheGate){
        if(renderCachingEnabled){CheckRenderDirectory();if(cachedRenderCatalog!=null){catalogHits++;return cachedRenderCatalog;}}
        var rows=ReadMeshCatalog();catalogBuilds++;if(renderCachingEnabled)cachedRenderCatalog=rows;return rows;
    }}
    IReadOnlyDictionary<string,MaterialPass> RenderMaterialPasses(bool stencil){lock(renderCacheGate){
        if(renderCachingEnabled){CheckRenderDirectory();var existing=stencil?cachedStencil:cachedOrdinary;if(existing!=null){if(stencil)stencilHits++;else ordinaryHits++;return existing;}}
        var rows=stencil?ReadMeshStencilPasses(includePreviewAliases:true):ReadMeshOrdinaryPasses(includePreviewAliases:true);
        if(stencil){stencilBuilds++;if(renderCachingEnabled)cachedStencil=rows;}else{ordinaryBuilds++;if(renderCachingEnabled)cachedOrdinary=rows;}return rows;
    }}
    MeshData? RenderDecodedMesh(MeshProfile? profile){
        if(profile==null||!profile.Supported)return null;
        lock(renderCacheGate){
            // Profiles contain offsets/counts and identities, not mutable public arrays.
            if(renderCachingEnabled&&cachedRenderMeshes.TryGetValue(profile,out var existing)){meshHits++;return existing;}
            var mesh=ReadMesh(profile);meshDecodes++;
            // Conservative approximate managed payload accounting, not an actual heap measurement.
            long cost=mesh==null?128:256L+96L*mesh.Vertices.Length+4L*mesh.Indices.Length;
            if(renderCachingEnabled&&cost<=RenderMeshBudget){
                if(cachedRenderMeshes.Count>=RenderMeshEntryLimit||retainedMeshBytes+cost>RenderMeshBudget){cachedRenderMeshes.Clear();retainedMeshBytes=0;}
                cachedRenderMeshes.Add(profile,mesh);retainedMeshBytes+=cost;
            }
            return mesh;
        }
    }
}
