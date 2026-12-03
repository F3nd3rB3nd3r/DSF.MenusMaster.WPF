namespace DSF.MenusMaster.Core;

// RC2: capture-backed ordinary mesh state, not a reconstruction of native
// Default-pass dispatch. Inactive alpha/stencil registers differ between captures
// and are intentionally not used. Only states shared by both captured profiles
// are applied. Keep serialized candidate disagreements visible for investigation.
public sealed record GuiViewportMeshPass(string MaterialUid,int PassOffset,uint Technique,string Effect,GuiStateDifference[] Differences);
public sealed record GuiViewportMeshProfile(uint[] States,int CapturedDraws,GuiViewportMeshPass[] Passes,int[] Eligible);
public static class GuiViewportMeshMaterial {
    public static readonly string[] StateOrder={"ZENABLE","ZWRITEENABLE","ZFUNC","ALPHATESTENABLE","CULLMODE","STENCILENABLE","COLORWRITEENABLE","ALPHABLENDENABLE","SRCBLEND","DESTBLEND","BLENDOP","SEPARATEALPHABLENDENABLE","SRCBLENDALPHA","DESTBLENDALPHA","BLENDOPALPHA"};
    public static uint[] Consensus(IEnumerable<GuiCaptureStateProfile> profiles){
        var rows=profiles.Where(x=>x.Role=="mesh-ordinary"&&x.Draws>0).ToArray();
        if(rows.Length<2)return Array.Empty<uint>();
        var values=new List<uint>();
        foreach(string name in StateOrder){if(!rows[0].States.TryGetValue(name,out uint v)||rows.Any(x=>!x.States.TryGetValue(name,out uint other)||other!=v))return Array.Empty<uint>();values.Add(v);}
        // The native ABI accepts exactly this audited profile, not arbitrary states.
        return values.SequenceEqual(new uint[]{1,0,4,0,1,0,15,1,5,6,1,1,5,6,1})?values.ToArray():Array.Empty<uint>();
    }
    public static bool Eligible(PreparedDraw draw,int version,string? objectClass,IReadOnlySet<string> materials)=>
        version==173&&objectClass=="CObjectMesh2D"&&draw.Texture==null&&draw.Mode==2&&draw.Flags==0&&draw.Drawing==0&&draw.Applied==0&&draw.StencilShader==null&&draw.SpriteShader==null&&draw.MeshShader is { } mesh&&mesh.Effect==Package.MeshEffect&&materials.Contains(mesh.Material)&&mesh.Mode is >=0 and <=5&&mesh.Tint.Length==4&&mesh.Vertices.Length==draw.Vertices.Length&&mesh.Vertices.Length>0&&mesh.Vertices.Length%3==0;
    public static GuiViewportMeshProfile? Read(Package package,IReadOnlyList<PreparedDraw> draws){
        var captures=GuiMaterialState.CapturedProfiles();var states=Consensus(captures);if(states.Length==0)return null;
        var passes=package.ReadMeshOrdinaryPasses(includePreviewAliases:true);if(passes.Count==0)return null;
        var pages=package.Pages.GroupBy(p=>p.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
        var objects=pages.ToDictionary(x=>x.Key,x=>x.Value.Objects.GroupBy(o=>o.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single().Class));
        var ids=passes.Keys.ToHashSet(StringComparer.Ordinal);
        var eligible=draws.Select((d,i)=>(d,i)).Where(x=>pages.TryGetValue(x.d.Page,out var p)&&objects[x.d.Page].TryGetValue(x.d.Object,out var c)&&Eligible(x.d,p.Version,c,ids)).Select(x=>x.i).ToArray();
        var descriptions=passes.OrderBy(x=>x.Key,StringComparer.Ordinal).Select(x=>{
            var candidate=GuiMaterialState.Inspect(x.Value).CandidateD3DStates!;
            var diff=StateOrder.Select((name,i)=>(name,i)).Where(s=>candidate.TryGetValue(s.name,out uint v)&&v!=states[s.i]).Select(s=>new GuiStateDifference(s.name,candidate[s.name],states[s.i])).ToArray();
            return new GuiViewportMeshPass(x.Key,x.Value.Offset,x.Value.Technique,x.Value.Effect,diff);
        }).ToArray();
        return new(states,captures.Where(x=>x.Role=="mesh-ordinary").Sum(x=>x.Draws),descriptions,eligible);
    }
}
