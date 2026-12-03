namespace DSF.MenusMaster.Core;

/// <summary>2D root pivot placement in the renderer's normalized authored coordinate system.
/// This maps the authored pivot, not the top-left drawn bounds (anchors can shift those).
/// Canvas coordinates are already unscaled by WPF GetPosition(canvas).</summary>
public readonly record struct CanvasPlacementPoint(float X,float Y);
public static class WorkspaceCanvasPlacement {
    public static CanvasPlacementPoint FromPixels(double x,double y,int width=1280,int height=720,int snap=0){
        if(width is <1 or >8192||height is <1 or >8192||!double.IsFinite(x)||!double.IsFinite(y)||x<0||y<0||x>width||y>height||snap is not (0 or 1 or 4 or 8 or 16))throw new InvalidDataException("Invalid canvas placement point or extent.");
        if(snap!=0){
            // Exact viewport edges remain reachable even when the snap grid does not divide the extent.
            if(x!=width)x=Math.Clamp(LayoutInteraction.SnapDelta(x,snap),0,width);
            if(y!=height)y=Math.Clamp(LayoutInteraction.SnapDelta(y,snap),0,height);
        }
        return new((float)(x/width),(float)(y/height));
    }
    public static string NextName(Page target,string kind,IEnumerable<string>? occupied=null){
        _=WorkspaceVisualToolbox.ClassFor(kind);string stem="Custom"+char.ToUpperInvariant(kind[0])+kind[1..];
        var names=target.Objects.Select(o=>o.Name).Concat(occupied??Array.Empty<string>()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if(!names.Contains(stem))return stem;
        for(int i=2;i<=names.Count+2;i++){string name=stem+i.ToString(System.Globalization.CultureInfo.InvariantCulture);if(!names.Contains(name))return name;}
        throw new InvalidDataException("No unique toolbox name available.");
    }
    public static MenuObject[] RetainGroup(Page page,IEnumerable<MenuObject> previous)=>previous.Select(o=>WorkspaceAuthoring.FindObject(page,o)).OfType<MenuObject>().DistinctBy(o=>o.Offset).Take(WorkspaceTransforms.BatchLimit).ToArray();
}
