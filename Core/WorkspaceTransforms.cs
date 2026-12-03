using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record WorkspaceDelta(int Object,double X,double Y);
public sealed record WorkspaceLayoutEdit(MenuObject Object,float[]? Position,float[]? Scale);

/// <summary>Revision-scoped visual proposals. Bounds are prepared draw AABBs, not native hit regions.</summary>
public static class WorkspaceTransforms {
    public const int BatchLimit=16;
    static void Need(bool condition,string message){if(!condition)throw new InvalidDataException(message);}
    public static void ValidateSelection(Page page,IReadOnlyList<MenuObject> selection){
        Need(page.Version==173&&selection.Count>=1&&selection.Count<=BatchLimit,"Select 1–16 editable SDF 173 objects.");
        var ids=selection.Select(o=>o.Offset).ToHashSet();Need(ids.Count==selection.Count,"Duplicate selection.");
        foreach(var old in selection){var o=WorkspaceAuthoring.FindObject(page,old);Need(o!=null&&WorkspaceAuthoring.VisualClass(o)&&WorkspaceAuthoring.PositionEditable(o),"Selection requires private visual position.");
            var seen=new HashSet<int>{old.Offset};var parent=o!.Parent;
            while(parent is int id){Need(seen.Add(id)&&seen.Count<=128&&!ids.Contains(id),"Selection contains an ancestor, cycle or unsupported parent chain.");var rows=page.Objects.Where(x=>x.Offset==id).Take(2).ToArray();Need(rows.Length==1,"Missing or ambiguous parent.");parent=rows[0].Parent;}
        }
    }
    /// <summary>Validate group identities and visible bounds before a single viewport translation.</summary>
    public static ManagedObjectBounds GroupBounds(Page page,IReadOnlyList<MenuObject> selection,IReadOnlyList<ManagedObjectBounds> bounds){
        ValidateSelection(page,selection);Need(selection.Count>=2,"Select at least two independent objects.");
        var rows=selection.Select(o=>{var matches=bounds.Where(v=>v.Object==o.Offset).Take(2).ToArray();Need(matches.Length==1,"Missing or ambiguous group bounds.");var b=matches[0];Need(new[]{b.Left,b.Top,b.Right,b.Bottom}.All(double.IsFinite)&&b.Right>b.Left&&b.Bottom>b.Top,"Invalid group bounds.");return b;}).ToArray();
        return new(-1,rows.Min(b=>b.Left),rows.Min(b=>b.Top),rows.Max(b=>b.Right),rows.Max(b=>b.Bottom));
    }
    public static WorkspaceDelta[] GroupTranslation(Page page,IReadOnlyList<MenuObject> selection,IReadOnlyList<ManagedObjectBounds> bounds,double dx,double dy){
        _=GroupBounds(page,selection,bounds);Need(double.IsFinite(dx)&&double.IsFinite(dy),"Invalid group translation.");return selection.Select(o=>new WorkspaceDelta(o.Offset,dx,dy)).ToArray();
    }
    public static WorkspaceDelta[] Arrange(Page page,IReadOnlyList<MenuObject> selection,IReadOnlyList<ManagedObjectBounds> bounds,string operation,double width=1280,double height=720){
        ValidateSelection(page,selection);Need(double.IsFinite(width)&&double.IsFinite(height)&&width>0&&height>0,"Invalid viewport extent.");
        var b=selection.Select(o=>{var rows=bounds.Where(v=>v.Object==o.Offset).Take(2).ToArray();Need(rows.Length==1,"Missing or ambiguous drawn bounds.");var v=rows[0];Need(new[]{v.Left,v.Top,v.Right,v.Bottom}.All(double.IsFinite)&&v.Right>v.Left&&v.Bottom>v.Top,"Invalid drawn bounds.");return v;}).ToArray();
        double left=b.Min(x=>x.Left),right=b.Max(x=>x.Right),top=b.Min(x=>x.Top),bottom=b.Max(x=>x.Bottom);
        if(operation.StartsWith("Viewport ",StringComparison.Ordinal)){var d=LayoutInteraction.Align(left,top,right,bottom,width,height,operation[9..]);return b.Select(x=>new WorkspaceDelta(x.Object,d.X,d.Y)).ToArray();}
        if(operation is "Distribute X" or "Distribute Y"){
            Need(b.Length>=3,"Distribution requires at least three objects.");bool horizontal=operation=="Distribute X";
            double Start(ManagedObjectBounds v)=>horizontal?v.Left:v.Top;double End(ManagedObjectBounds v)=>horizontal?v.Right:v.Bottom;
            var sorted=b.OrderBy(Start).ThenBy(x=>x.Object).ToArray();double span=End(sorted[^1])-Start(sorted[0]);double gap=(span-sorted.Sum(x=>End(x)-Start(x)))/(sorted.Length-1);
            Need(double.IsFinite(gap)&&gap>=0&&sorted.All(x=>End(x)<=End(sorted[^1])),"Distribution would overlap or change an outer boundary.");
            double cursor=Start(sorted[0]);var result=new List<WorkspaceDelta>();foreach(var item in sorted){double d=cursor-Start(item);result.Add(new(item.Object,horizontal?d:0,horizontal?0:d));cursor+=End(item)-Start(item)+gap;}return result.ToArray();
        }
        Need(b.Length>=2,"Selection alignment requires at least two objects.");
        return b.Select(x=>operation switch{
            "Align left"=>new WorkspaceDelta(x.Object,left-x.Left,0),"Align center X"=>new WorkspaceDelta(x.Object,(left+right-x.Left-x.Right)/2,0),"Align right"=>new WorkspaceDelta(x.Object,right-x.Right,0),
            "Align top"=>new WorkspaceDelta(x.Object,0,top-x.Top),"Align center Y"=>new WorkspaceDelta(x.Object,0,(top+bottom-x.Top-x.Bottom)/2),"Align bottom"=>new WorkspaceDelta(x.Object,0,bottom-x.Bottom),_=>throw new InvalidDataException("Unknown arrangement.")}).ToArray();
    }
    /// <summary>One fixed animation-aware root translation step. Unchanged rows are omitted.</summary>
    public static string? RootTranslationStep(Page page,IReadOnlyList<WorkspaceLayoutEdit> edits){
        ValidateSelection(page,edits.Select(e=>e.Object).ToArray());Need(edits.All(e=>e.Object.Parent==null&&e.Position is {Length:2}&&e.Position.All(v=>float.IsFinite(v)&&Math.Abs(v)<=32)&&e.Scale==null),"Animation-aware translation requires private root positions.");
        var rows=edits.Where(e=>!e.Position!.SequenceEqual(e.Object.Pivot!.Skip(6))).Select(e=>new{@object=e.Object.Offset,name=e.Object.Name,x=e.Position![0],y=e.Position[1]}).ToArray();return rows.Length==0?null:JsonSerializer.Serialize(new{groupMoveV492=new{sdf=page.Sdf,page=page.Offset,edits=rows}});
    }
    /// <summary>One fixed journal step, never a nested atomic sequence. Unchanged rows are omitted.</summary>
    public static string? LayoutBatch(Page page,IReadOnlyList<WorkspaceLayoutEdit> edits,bool propagate){
        ValidateSelection(page,edits.Select(e=>e.Object).ToArray());var rows=new List<JsonElement>();foreach(var e in edits){var step=WorkspaceAuthoring.LayoutStep(page,e.Object,e.Position,e.Scale,propagate);if(step==null)continue;using var doc=JsonDocument.Parse(step);rows.Add(doc.RootElement.GetProperty("layout")[0].Clone());}return rows.Count==0?null:JsonSerializer.Serialize(new{layout=rows});
    }
    public static string? TransformStep(Page page,MenuObject selected,EditableTransform2D info,float? rotation,float[]? anchor,bool propagate){
        Need(page.Version==173&&WorkspaceAuthoring.FindObject(page,selected)!=null&&info.Object==selected.Offset,"Stale transform selection.");
        var edit=new Dictionary<string,object>{{"sdf",page.Sdf},{"page",page.Offset},{"object",selected.Offset},{"name",selected.Name},{"propagate",propagate}};
        if(rotation is float r){Need(info.RotationWritable&&float.IsFinite(r)&&Math.Abs(r)<=32,"Protected or invalid rotation.");if(r!=info.RotationRadians)edit.Add("rotation",r);}
        if(anchor!=null){Need(info.AnchorWritable&&info.Anchor is {Length:2}&&anchor.Length==2&&anchor.All(v=>float.IsFinite(v)&&Math.Abs(v)<=32),"Protected or invalid anchor.");if(!anchor.SequenceEqual(info.Anchor!))edit.Add("anchor",anchor);}
        return edit.Count==5?null:JsonSerializer.Serialize(new{transform2D=edit});
    }
}
