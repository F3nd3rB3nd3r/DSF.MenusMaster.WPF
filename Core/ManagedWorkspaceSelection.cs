namespace DSF.MenusMaster.Core;

/// <summary>Read-only page identity and parent topology for a revision-bound workspace.</summary>
public static class ManagedWorkspaceSelection {
    public static Page? FindPage(IEnumerable<Page> pages,Page previous){
        var matches=pages.Where(p=>p.Sdf==previous.Sdf&&p.Offset==previous.Offset&&p.Version==previous.Version&&p.Name==previous.Name).Take(2).ToArray();
        return matches.Length==1?matches[0]:null;
    }
    // Only use across revisions of the same authenticated project.
    public static Page? FindRevisionPage(Package previous,Package next,Page selected){
        if(previous.Blocks.Count!=next.Blocks.Count)return null;
        int index=previous.Blocks.FindIndex(b=>b.Sdf==selected.Sdf);if(index<0||FindPage(previous.Pages,selected)==null)return null;
        for(int i=0;i<previous.Blocks.Count;i++){
            var a=previous.Blocks[i];var b=next.Blocks[i];if(a.Version!=b.Version)return null;
            var before=previous.Pages.Where(p=>p.Sdf==a.Sdf).Select(p=>(p.Offset,p.Name,p.Version)).ToArray();var after=next.Pages.Where(p=>p.Sdf==b.Sdf).Select(p=>(p.Offset,p.Name,p.Version)).ToArray();int common=Math.Min(before.Length,after.Length);
            if(!before.Take(common).SequenceEqual(after.Take(common)))return null;
        }
        return FindPage(next.Pages,selected with{Sdf=next.Blocks[index].Sdf});
    }
    public static IReadOnlyDictionary<int,int?> ParentMap(IEnumerable<MenuObject> objects){
        var unique=objects.GroupBy(o=>o.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
        var result=new Dictionary<int,int?>();
        foreach(var o in unique.Values){
            var seen=new HashSet<int>{o.Offset};var current=o;bool valid=true;
            while(current.Parent is int parent){if(!seen.Add(parent)||!unique.TryGetValue(parent,out var ancestor)){valid=false;break;}current=ancestor;}
            result.Add(o.Offset,valid?o.Parent:null);
        }
        return result;
    }
    public static int? HitBounds(IEnumerable<ManagedObjectBounds> bounds,double x,double y){
        if(!double.IsFinite(x)||!double.IsFinite(y))return null;
        // A diagnostic bounding-box hit, not a triangle or alpha hit test.
        return bounds.Where(b=>b.Right>b.Left&&b.Bottom>b.Top&&x>=b.Left&&x<=b.Right&&y>=b.Top&&y<=b.Bottom).Select(b=>(int?)b.Object).LastOrDefault();
    }
}
