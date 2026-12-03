using System.Globalization;
using System.Text.Json;

namespace DSF.MenusMaster.Core;

/// <summary>Portable workspace view models. No binary writes: all returned edits still require journal compilation.</summary>
public static class WorkspaceAuthoring {
    public static bool PositionEditable(MenuObject o)=>o.PrivatePosition&&o.Pivot is {Length:8};
    public static bool ScaleEditable(MenuObject o)=>o.PrivateScale&&o.Scale is {Length:2};
    public static bool VisualClass(MenuObject o)=>o.Class is "CObjectSprite" or "CObjectText" or "CObjectMesh2D";
    public static bool CanAuthor(Page? page,bool authenticated)=>authenticated&&page?.Version==173;

    // Serialized offsets are stable within the supported append/retire journal profiles.
    // Do not match by name alone: an object deleted and replaced with a namesake is not the same selection.
    public static MenuObject? FindObject(Page page,MenuObject previous){
        var matches=page.Objects.Where(o=>o.Offset==previous.Offset).Take(2).ToArray();
        if(matches.Length!=1)return null;
        var o=matches[0];return o.Uid==previous.Uid&&o.Name==previous.Name&&o.Class==previous.Class?o:null;
    }
    public static bool Matches(MenuObject o,string query)=>string.IsNullOrWhiteSpace(query)||
        o.Name.Contains(query.Trim(),StringComparison.OrdinalIgnoreCase)||o.Class.Contains(query.Trim(),StringComparison.OrdinalIgnoreCase)||
        $"0x{o.Offset:X}".Contains(query.Trim(),StringComparison.OrdinalIgnoreCase)||$"0x{o.Uid:X8}".Contains(query.Trim(),StringComparison.OrdinalIgnoreCase);

    public static float ReadNumber(string value){
        if(!float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float v)||!float.IsFinite(v))throw new InvalidDataException("Enter finite Float32 values using a decimal point.");return v;
    }
    /// <summary>Return null for an unchanged layout. Omit unchanged axes as a pair, and never write a protected field.</summary>
    public static string? LayoutStep(Page page,MenuObject selected,float[]? position,float[]? scale,bool propagate){
        if(page.Version!=173||FindObject(page,selected) is not MenuObject o)throw new InvalidDataException("Selection no longer belongs to this editable page.");
        bool Valid(float[] v)=>v.Length==2&&v.All(float.IsFinite);
        var values=new Dictionary<string,object>{{"sdf",page.Sdf},{"page",page.Offset},{"object",o.Offset},{"name",o.Name},{"scene185",propagate}};
        if(position!=null){if(!PositionEditable(o)||!Valid(position))throw new InvalidDataException("Private finite position required.");if(!position.SequenceEqual(o.Pivot!.Skip(6)))values.Add("position",position);}
        if(scale!=null){if(!ScaleEditable(o)||!Valid(scale))throw new InvalidDataException("Private finite scale required.");if(!scale.SequenceEqual(o.Scale!))values.Add("scale",scale);}
        return values.Count==5?null:JsonSerializer.Serialize(new{layout=new[]{new object[]{$"{page.Sdf}:{page.Offset}:{o.Offset}",values}}});
    }
    public static string DescribeStep(string json){
        using var doc=JsonDocument.Parse(json);var root=doc.RootElement;
        if(root.ValueKind!=JsonValueKind.Object)return "Invalid edit record";
        var parts=new List<string>();foreach(var field in root.EnumerateObject()){
            var value=field.Value;string label=field.Name is "placeVisualV490" or "placeVisualV491" or "placeVisualV492"?"Place visual":field.Name=="crossSdfTransferV520"?"Copy root across SDF":field.Name=="crossPackageTransferV550"?"Import root from package":field.Name=="crossPackageImportV551"?"Import root and missing texture":field.Name=="crossPackageMergeV552"?"Merge root dependencies":field.Name=="splitScreenOrderV570"?"SplitScreen hierarchy order":field.Name=="splitScreenPositionV570"?"SplitScreen static position":field.Name;
            if(value.ValueKind==JsonValueKind.Object){
                if(field.Name=="structural"&&value.TryGetProperty("options",out var options)&&options.ValueKind==JsonValueKind.Object&&options.TryGetProperty("op",out var op)&&op.ValueKind==JsonValueKind.String)label=op.GetString()!;
                else if(field.Name=="named"&&value.TryGetProperty("op",out var named)&&named.ValueKind==JsonValueKind.String)label=named.GetString()!;
                if(value.TryGetProperty("name",out var name)&&name.ValueKind==JsonValueKind.String)label+=" · "+name.GetString();
                else if(value.TryGetProperty("object",out var obj))label+=" · "+obj.ToString();
            }
            if(field.Name=="layout"&&value.ValueKind==JsonValueKind.Array)label=$"Layout · {value.GetArrayLength()} object(s)";
            if(field.Name=="groupMoveV492"&&value.TryGetProperty("edits",out var group)&&group.ValueKind==JsonValueKind.Array)label=$"Translate roots · {group.GetArrayLength()} object(s)";
            parts.Add(label);
        }return string.Join(" / ",parts);
    }
}
