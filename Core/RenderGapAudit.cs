namespace DSF.MenusMaster.Core;

// Diagnostics over the exact prepared frame, not an estimate of native pixel fidelity.
public sealed record RenderGapReason(string Category,string Reason,int Count,string[] Details);
public sealed record RenderGapClass(string Class,int Objects,int ObjectsWithPackets,int Packets,long Vertices);
public sealed record RenderGapBlend(int Mode,string Role,int Packets,long Vertices);
public sealed record RenderGapLayer(int Page,string Name,int Packets,long Vertices,int DistinctObjects,int CameraPackets,int MaskWrites,int MaskReads);
public sealed record RenderGapReport(int Sdf,int Page,int Version,int PreparedPackets,int NonemptyPackets,long Vertices,int PlannedShaderPackets,int PlannedFixedFunctionPackets,int MeshDescriptors,int Sprite2DDescriptors,int Sprite3DDescriptors,int StencilDescriptors,int EmptyPackets,RenderGapClass[] SelectedClasses,RenderGapLayer[] Layers,RenderGapReason[] Reasons,int UnresolvedPacketIdentities) {
    public RenderGapBlend[] BlendRoles {get;init;}=Array.Empty<RenderGapBlend>();
    public string Summary=>$"Prepared dispatch: {PlannedShaderPackets} shader / {PlannedFixedFunctionPackets} fixed-function packets; {Reasons.Sum(r=>r.Count)} diagnostic entries (not necessarily missing visuals).";
}
public static class RenderGapAudit {
    // Existing preparation diagnostics have a numeric offset prefix, but offsets are
    // not globally unique across SDF blocks and layer context is not always supplied.
    // Preserve the full messages; do not infer object ownership from an offset alone.
    public static string Category(string reason){
        if(reason.StartsWith("offline ",StringComparison.Ordinal)||reason.StartsWith("scalar activation diagnostic",StringComparison.Ordinal)||reason.StartsWith("native requests are recorded",StringComparison.Ordinal)||reason.StartsWith("channel writes are traced",StringComparison.Ordinal)||reason.StartsWith("compatible textureless",StringComparison.Ordinal))return "Projection information";
        if(reason.Contains("tracks outside",StringComparison.Ordinal)||reason.StartsWith("scene sample unresolved",StringComparison.Ordinal)||reason.Contains("authored color channel",StringComparison.Ordinal)||reason.Contains("authored color operation",StringComparison.Ordinal)||reason.Contains("animated sprite color",StringComparison.Ordinal)||reason.StartsWith("sprite-dimension sample",StringComparison.Ordinal)||reason.StartsWith("text-scale sample",StringComparison.Ordinal)||reason.StartsWith("sampled text-scale",StringComparison.Ordinal))return "Animation channels";
        if(reason.Contains("layer",StringComparison.Ordinal))return "Layer composition";
        if(reason.Contains("schedule",StringComparison.Ordinal)||reason.Contains("mask",StringComparison.Ordinal))return "Schedule / mask";
        if(reason.Contains("font",StringComparison.Ordinal)||reason.Contains("text metrics",StringComparison.Ordinal))return "Text / font (may be empty)";
        if(reason.Contains("texture",StringComparison.Ordinal)||reason.Contains("UV",StringComparison.Ordinal)||reason.StartsWith("unbound sprite",StringComparison.Ordinal))return "Texture / sprite resource";
        if(reason.Contains("camera",StringComparison.Ordinal)||reason.Contains("3D",StringComparison.Ordinal))return "Camera / 3D";
        if(reason.Contains("mesh",StringComparison.Ordinal))return "Mesh resource";
        if(reason.Contains("geometry",StringComparison.Ordinal)||reason.Contains("vertex",StringComparison.Ordinal)||reason.Contains("ancestor",StringComparison.Ordinal))return "Geometry / transform (may be intentional)";
        if(reason.Contains("color operation",StringComparison.Ordinal)||reason.Contains("framebuffer",StringComparison.Ordinal))return "Material / blend";
        return "Other / unclassified";
    }
    static string Reason(string message){int sep=message.IndexOf(':');return sep>0&&int.TryParse(message.AsSpan(0,sep),out _)?message[(sep+1)..]:message;}
    public static RenderGapReport Build(Page selected,IEnumerable<Page> pages,StoredDrawAudit audit,ViewportExecutionPlan dispatch){
        if(audit.Sdf!=selected.Sdf||audit.Page!=selected.Offset)throw new InvalidDataException("Render gap audit page identity");
        var scope=pages.Where(p=>p.Sdf==selected.Sdf&&p.Version==selected.Version).GroupBy(p=>p.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
        var owned=scope.ToDictionary(k=>k.Key,k=>k.Value.Objects.GroupBy(o=>o.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single()));
        var draws=audit.Draws.Where(d=>d.Vertices.Length>0).ToArray();int shader=checked(dispatch.Mesh+dispatch.Sprite2D+dispatch.Sprite3D);
        if(dispatch.Draws!=draws.Length||shader<0||shader>draws.Length)throw new InvalidDataException("Render gap audit dispatch counts");
        var selectedDraws=draws.Where(d=>d.Page==selected.Offset).ToLookup(d=>d.Object);
        var classes=selected.Objects.GroupBy(o=>o.Class).OrderBy(g=>g.Key,StringComparer.Ordinal).Select(g=>{var ids=g.Select(o=>o.Offset).Distinct().ToArray();var packets=ids.SelectMany(id=>selectedDraws[id]).ToArray();return new RenderGapClass(g.Key,g.Count(),ids.Count(id=>selectedDraws.Contains(id)),packets.Length,packets.Sum(d=>(long)d.Vertices.Length));}).ToArray();
        var layers=draws.GroupBy(d=>d.Page).Select(g=>new RenderGapLayer(g.Key,scope.GetValueOrDefault(g.Key)?.Name??"Unresolved page",g.Count(),g.Sum(d=>(long)d.Vertices.Length),g.Select(d=>d.Object).Distinct().Count(),g.Count(d=>(d.Flags&3)==3),g.Count(d=>d.Drawing!=0),g.Count(d=>d.Applied!=0))).ToArray();
        var reasons=audit.Omissions.GroupBy(Reason,StringComparer.Ordinal).Select(g=>new RenderGapReason(Category(g.Key),g.Key,g.Count(),g.ToArray())).OrderByDescending(g=>g.Count).ThenBy(g=>g.Reason,StringComparer.Ordinal).ToArray();
        var blendRoles=draws.GroupBy(d=>(d.Mode,Role:d.Drawing!=0?"mask-write":d.Applied!=0?"mask-test":"ordinary")).OrderBy(g=>g.Key.Mode).ThenBy(g=>g.Key.Role,StringComparer.Ordinal).Select(g=>new RenderGapBlend(g.Key.Mode,g.Key.Role,g.Count(),g.Sum(d=>(long)d.Vertices.Length))).ToArray();
        return new(selected.Sdf,selected.Offset,selected.Version,audit.Draws.Count,draws.Length,draws.Sum(d=>(long)d.Vertices.Length),shader,draws.Length-shader,draws.Count(d=>d.MeshShader!=null),draws.Count(d=>d.Original2dCandidate),draws.Count(d=>d.SpriteShader!=null),draws.Count(d=>d.StencilShader!=null),audit.Draws.Count-draws.Length,classes,layers,reasons,draws.Count(d=>!owned.TryGetValue(d.Page,out var objects)||!objects.ContainsKey(d.Object))){BlendRoles=blendRoles};
    }
}
