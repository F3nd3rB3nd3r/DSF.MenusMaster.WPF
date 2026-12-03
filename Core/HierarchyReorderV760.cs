namespace DSF.MenusMaster.Core;

public sealed record HierarchyReorderInfoV760(int Sdf,int Page,int Object,string Name,int? Parent,int Index,int MaxIndex,int[] Siblings);
public sealed partial class Package {
    private sealed record HierarchyReorderPlanV760(Page Page,AdGraph Graph,Dictionary<int,StructuralHierarchyNode> Hierarchy,int[] Roots,int[] RootNodes,HierarchyReorderInfoV760 Info);
    private static bool ReorderClassV760(string kind)=>kind is "CObjectEmpty2D" or "CObjectSprite" or "CObjectText" or "CObjectMesh2D";
    private HierarchyReorderPlanV760 PlanHierarchyReorderV760(int sdf,int page,int obj,string name){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);
        var by=p.Objects.ToDictionary(o=>o.Offset);Need(by.TryGetValue(obj,out var selected)&&selected.Name==name&&ReorderClassV760(selected.Class),"Exact supported AD object required");
        var h=ReadStructuralHierarchy(p,g).ToDictionary(n=>n.Object);int cont=RequiredPtr(g,page+0xac);
        var nodes=GraphChain(g,g.Ptr(cont),4,16).ToArray();var roots=nodes.Select(n=>RequiredPtr(g,n+8)).ToArray();
        Need(g.Word(cont+8)==p.Objects.Count&&roots.Order().SequenceEqual(by.Values.Where(o=>o.Parent==null).Select(o=>o.Offset).Order())&&roots.All(r=>h[r].NextSibling==null),"Root list inventory");
        // Reject disconnected/cyclic graphs before writing any relationship.
        var seen=new HashSet<int>();var stack=new Stack<int>(roots.Reverse());while(stack.Count>0){int q=stack.Pop();Need(seen.Add(q)&&h.ContainsKey(q),"Invalid hierarchy ordering");foreach(int c in h[q].Children.Reverse())stack.Push(c);}Need(seen.Count==by.Count,"Incomplete hierarchy order");
        int? parent=selected!.Parent;var siblings=parent.HasValue?h[parent.Value].Children:roots;int index=Array.IndexOf(siblings,obj);
        Need(index>=0&&siblings.All(q=>ReorderClassV760(by[q].Class)),"Mixed or invalid sibling class profile");
        int max;
        if(parent is int par){
            // Every nonterminal child has a privately owned hierarchy pair.
            // Keep the terminal child fixed; no new pointer slots or storage needed.
            Need(by[par].Class=="CObjectEmpty2D"&&siblings.Length>=3&&h[par].Node.HasValue&&siblings.Take(siblings.Length-1).All(q=>h[q].Node.HasValue),"Requires an Empty2D parent with at least two nonterminal children");
            max=siblings.Length-2;Need(index<=max,"Terminal child is protected by fixed-footprint reordering");
            var slots=siblings.Take(siblings.Length-1).Select(q=>h[q].Node!.Value+4).Prepend(h[par].Node!.Value).ToArray();
            Need(slots.Distinct().Count()==slots.Length&&g.Relocations.Contains(slots[0])&&slots.Skip(1).All(g.PrivateWord),"Protected child link slots");
        }else{
            Need(nodes.Length>=2,"Requires at least two root objects");max=nodes.Length-1;
            // Root list nodes remain at their original addresses; only their object
            // pointers are permuted. Identical non-link words establish interchangeability.
            for(int i=0;i<nodes.Length;i++){
                int n=nodes[i];bool last=i==nodes.Length-1;
                AnimationShape(g,n,16,"CObjectList::CNode",last?new[]{8}:new[]{4,8});AnimationOwners(g,n,16,new[]{i==0?cont:nodes[i-1]+4});AnimationTerminal(g,n+4);
                Need(g.Word(n)==g.Word(nodes[0])&&g.Word(n+12)==g.Word(nodes[0]+12)&&g.PrivateWord(n+8),"Protected root node scalar or reference profile");
            }
        }
        return new(p,g,h,roots,nodes,new(sdf,page,obj,name,parent,index,max,(int[])siblings.Clone()));
    }
    public HierarchyReorderInfoV760 InspectHierarchyReorderV760(int sdf,int page,int obj,string name)=>PlanHierarchyReorderV760(sdf,page,obj,name).Info;
    // Fixed-size sibling permutation: neither allocation nor relocation metadata
    // changes. This is hierarchy order, NOT independent draw order or reparenting.
    public byte[] CompileHierarchyReorderV760(int sdf,int page,int obj,string name,int index){
        Need(CanCompile,"Authenticated original or replay-verified session required");var plan=PlanHierarchyReorderV760(sdf,page,obj,name);var info=plan.Info;var g=plan.Graph;
        Need(index>=0&&index<=info.MaxIndex&&index!=info.Index,"Invalid or unchanged sibling insertion index");
        var ordered=info.Siblings.ToList();ordered.RemoveAt(info.Index);ordered.Insert(index,obj);var copy=(byte[])data.Clone();var writes=new Dictionary<int,int>();
        void Write(int slot,int target){Need(g.Relocations.Contains(slot)&&writes.TryAdd(slot,target),"Duplicate or unrelocated reorder write");PutWord(copy,g.Start+slot,(uint)target);}
        if(info.Parent is int par){Write(plan.Hierarchy[par].Node!.Value,ordered[0]);for(int i=0;i+1<ordered.Count;i++)Write(plan.Hierarchy[ordered[i]].Node!.Value+4,ordered[i+1]);}
        else for(int i=0;i<ordered.Count;i++)Write(plan.RootNodes[i]+8,ordered[i]);
        var check=Parse(copy);var after=check.PlanHierarchyReorderV760(sdf,page,obj,name);
        Need(check.Bytes==Bytes&&check.Blocks.SequenceEqual(Blocks)&&check.Pages.Count==Pages.Count&&after.Graph.Relocations.SetEquals(g.Relocations)&&after.Graph.Classes.Count==g.Classes.Count&&g.Classes.All(q=>after.Graph.Classes.GetValueOrDefault(q.Key)==q.Value),"Reorder changed binary metadata");
        Need(after.Info.Index==index&&after.Info.Siblings.SequenceEqual(ordered)&&after.RootNodes.SequenceEqual(plan.RootNodes)&&after.Roots.SequenceEqual(info.Parent==null?ordered.ToArray():plan.Roots),"Reorder root or sibling mismatch");
        Need(plan.Page.Objects.OrderBy(o=>o.Offset).Select(o=>(o.Offset,o.Parent,o.Name,o.Class,o.Uid)).SequenceEqual(after.Page.Objects.OrderBy(o=>o.Offset).Select(o=>(o.Offset,o.Parent,o.Name,o.Class,o.Uid))),"Reorder changed object identity");
        Need(plan.Hierarchy.All(q=>after.Hierarchy[q.Key].Node==q.Value.Node&&after.Hierarchy[q.Key].Children.SequenceEqual(info.Parent==q.Key?ordered.ToArray():q.Value.Children)),"Reorder changed unrelated hierarchy");
        // All other bytes (including scene, control, render and saved-state records)
        // come from the original buffer; independently compare the untouched spans.
        int cursor=0;foreach(int slot in writes.Keys.Order()){int at=g.Start+slot;Need(copy.AsSpan(cursor,at-cursor).SequenceEqual(data.AsSpan(cursor,at-cursor)),"Unexpected reorder write");cursor=at+4;}Need(copy.AsSpan(cursor).SequenceEqual(data.AsSpan(cursor)),"Unexpected reorder tail write");
        return copy;
    }
}
