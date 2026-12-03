namespace DSF.MenusMaster.Core;

// The serialized node is a private pair of object pointers, not a child array.
public sealed record StructuralHierarchyNode(int Object,int? Node,int? FirstChild,int? NextSibling,int[] Children);
public sealed partial class Package {
    public StructuralHierarchyNode[] ReadStructuralHierarchy(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);return ReadStructuralHierarchy(p,new AdGraph(this,sdf));}
    public IEnumerable<StructuralHierarchyNode> ReadBlockStructuralHierarchy(int sdf){var g=new AdGraph(this,sdf);foreach(var p in Pages.Where(p=>p.Sdf==sdf&&p.Version==173))foreach(var node in ReadStructuralHierarchy(p,g))yield return node;}
    // Ordered preorder for the workspace. Unlike class table enumeration, this
    // reflects the serialized root list and each first-child/next-sibling chain.
    public int[] ReadStructuralObjectOrder(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var h=ReadStructuralHierarchy(p,g).ToDictionary(x=>x.Object);int cont=RequiredPtr(g,p.Offset+0xac);var roots=GraphChain(g,g.Ptr(cont),4,16).Select(n=>RequiredPtr(g,n+8)).ToArray();Need(roots.Order().SequenceEqual(p.Objects.Where(o=>o.Parent==null).Select(o=>o.Offset).Order()),"Root list inventory");var seen=new HashSet<int>();var order=new List<int>();var stack=new Stack<int>(roots.Reverse());while(stack.Count>0){int a=stack.Pop();Need(seen.Add(a)&&h.ContainsKey(a),"Invalid hierarchy ordering");order.Add(a);foreach(int q in h[a].Children.Reverse())stack.Push(q);}Need(order.Count==p.Objects.Count,"Incomplete hierarchy order");return order.ToArray();}
    private static StructuralHierarchyNode[] ReadStructuralHierarchy(Page p,AdGraph g){
        var objects=p.Objects.ToDictionary(o=>o.Offset);var expected=p.Objects.Where(o=>o.Parent.HasValue).ToLookup(o=>o.Parent!.Value,o=>o.Offset);
        var pairs=new Dictionary<int,(int? Node,int? First,int? Next)>();
        foreach(var o in p.Objects){int? node=g.Ptr(o.Offset+0x50);int? first=null,next=null;
            if(node is int h){Need(h%4==0&&h<=g.Size-8&&SingleOwner(g,h,8,o.Offset+0x50)&&Enumerable.Range(h,8).All(q=>!g.Classes.ContainsKey(q)),"Hierarchy pair ownership");first=g.Ptr(h);next=g.Ptr(h+4);Need(RefSlots(g,h,8).SequenceEqual(new[]{h,h+4}.Where(q=>g.Relocations.Contains(q)))&&(first.HasValue||g.Word(h)==0)&&(next.HasValue||g.Word(h+4)==0),"Hierarchy pair shape");}
            else Need(g.Word(o.Offset+0x50)==0,"Nonzero unrelocated hierarchy pointer");
            Need(first==null||objects.TryGetValue(first.Value,out var child)&&child.Parent==o.Offset,"First child owner");Need(next==null||objects.TryGetValue(next.Value,out var sibling)&&sibling.Parent==o.Parent&&next!=o.Offset,"Sibling owner");pairs.Add(o.Offset,(node,first,next));
        }
        var rows=new List<StructuralHierarchyNode>();foreach(var o in p.Objects.OrderBy(o=>o.Offset)){var pair=pairs[o.Offset];var list=new List<int>();var seen=new HashSet<int>();for(int? q=pair.First;q.HasValue;q=pairs[q.Value].Next){Need(seen.Add(q.Value)&&objects[q.Value].Parent==o.Offset,"Invalid child chain");list.Add(q.Value);}Need(list.Order().SequenceEqual(expected[o.Offset].Order()),"Child chain differs from parent pointers");rows.Add(new(o.Offset,pair.Node,pair.First,pair.Next,list.ToArray()));}return rows.ToArray();
    }
}
