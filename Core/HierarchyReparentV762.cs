namespace DSF.MenusMaster.Core;

public sealed record HierarchyReparentTargetV762(int Parent,string Name,int[] Children);
public sealed record HierarchyReparentInfoV762(int Object,int Parent,int Index,HierarchyReparentTargetV762[] Targets);
public sealed partial class Package {
    private sealed record ReparentPlanV762(Page Page,AdGraph Graph,Dictionary<int,StructuralHierarchyNode> Hierarchy,Dictionary<int,MenuObject> Objects,int[] Roots,HierarchyReparentInfoV762 Info);
    private static int ReparentSlotV762(Dictionary<int,StructuralHierarchyNode> h,int parent,int index)=>index==0?h[parent].Node!.Value:h[h[parent].Children[index-1]].Node!.Value+4;
    private ReparentPlanV762 PlanHierarchyReparentV762(int sdf,int page,int obj,string name){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);
        var by=p.Objects.ToDictionary(o=>o.Offset);var h=ReadStructuralHierarchy(p,g).ToDictionary(n=>n.Object);
        Need(by.TryGetValue(obj,out var selected)&&selected.Name==name&&ReorderClassV760(selected.Class)&&selected.Parent.HasValue&&selected.Class=="CObjectEmpty2D"&&h[obj].Children.Length>0,"Exact supported AD non-root group required");
        int old=selected!.Parent!.Value,cont=RequiredPtr(g,page+0xac);var roots=GraphChain(g,g.Ptr(cont),4,16).Select(n=>RequiredPtr(g,n+8)).ToArray();
        Need(g.Word(cont+8)==by.Count&&roots.Order().SequenceEqual(by.Values.Where(o=>o.Parent==null).Select(o=>o.Offset).Order())&&roots.All(r=>h[r].NextSibling==null),"Root list inventory");
        var seen=new HashSet<int>();var stack=new Stack<int>(roots.Reverse());while(stack.Count>0){int q=stack.Pop();Need(seen.Add(q)&&h.ContainsKey(q),"Invalid hierarchy ordering");foreach(int c in h[q].Children.Reverse())stack.Push(c);}Need(seen.Count==by.Count,"Incomplete hierarchy order");
        bool Group(int q){var row=h[q].Children;return by[q].Class=="CObjectEmpty2D"&&row.Length>=1&&row.Length<=GroupMaxChildren&&h[q].Node.HasValue&&row.All(r=>ReorderClassV760(by[r].Class))&&row.Take(row.Length-1).All(r=>h[r].Node.HasValue)&&Enumerable.Range(0,row.Length).All(i=>i==0?g.Relocations.Contains(ReparentSlotV762(h,q,i)):g.PrivateWord(ReparentSlotV762(h,q,i)));}
        var from=h[old].Children;int index=Array.IndexOf(from,obj);
        Need(Group(old)&&index>=0&&index<from.Length-1&&h[obj].Node.HasValue&&g.PrivateWord(obj+0x3c)&&g.PrivateWord(h[obj].Node!.Value+4),"Source must be a nonterminal group in a supported nonempty group with private links");
        int Depth(int q){int d=0;for(int? a=q;a.HasValue;a=by[a.Value].Parent)d++;return d;}
        var members=new HashSet<int>();int height=0;
        void Visit(int q,int level){Need(level<=GroupMaxDepth&&members.Count<GroupMaxMembers&&members.Add(q)&&ReorderClassV760(by[q].Class)&&h[q].Children.Length<=GroupMaxChildren,"Subtree class, depth, member or child bound");height=Math.Max(height,level);foreach(int c in h[q].Children)Visit(c,level+1);}
        Visit(obj,1);
        var targets=by.Keys.Where(q=>q!=old&&!members.Contains(q)&&Group(q)&&h[q].Children.Length<GroupMaxChildren&&Depth(q)+height<=GroupMaxDepth).OrderBy(q=>by[q].Name,StringComparer.Ordinal).ThenBy(q=>q).Select(q=>new HierarchyReparentTargetV762(q,by[q].Name,(int[])h[q].Children.Clone())).ToArray();
        Need(targets.Length>0,"No supported nonempty destination group outside the subtree within depth bound");return new(p,g,h,by,roots,new(obj,old,index,targets));
    }
    public HierarchyReparentInfoV762 InspectHierarchyReparentV762(int sdf,int page,int obj,string name)=>PlanHierarchyReparentV762(sdf,page,obj,name).Info;
    // Move a nonterminal group between nonempty groups, before an existing child.
    // All four pointer slots already exist; no allocation, relocation or registration changes.
    public byte[] CompileHierarchyReparentV762(int sdf,int page,int obj,string name,int parent,int index){
        Need(CanCompile,"Authenticated original or replay-verified session required");var plan=PlanHierarchyReparentV762(sdf,page,obj,name);var h=plan.Hierarchy;var g=plan.Graph;var info=plan.Info;
        var target=info.Targets.Single(t=>t.Parent==parent);Need(index>=0&&index<target.Children.Length,"Insert before an existing destination child; terminal position protected");
        var writes=new Dictionary<int,int>();void Add(int s,int t){Need(g.Relocations.Contains(s)&&g.Ptr(s)!=null&&g.Ptr(s)!=t&&writes.TryAdd(s,t),"Invalid or overlapping reparent link");}
        Add(ReparentSlotV762(h,info.Parent,info.Index),h[info.Parent].Children[info.Index+1]);Add(ReparentSlotV762(h,parent,index),obj);Add(h[obj].Node!.Value+4,target.Children[index]);Add(obj+0x3c,parent);
        var copy=(byte[])data.Clone();foreach(var w in writes)PutWord(copy,g.Start+w.Key,(uint)w.Value);
        var check=Parse(copy);var after=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var cg=new AdGraph(check,sdf);var ch=ReadStructuralHierarchy(after,cg).ToDictionary(q=>q.Object);
        Need(check.Bytes==Bytes&&check.Blocks.SequenceEqual(Blocks)&&check.Pages.Count==Pages.Count&&cg.Relocations.SetEquals(g.Relocations)&&cg.Classes.Count==g.Classes.Count&&g.Classes.All(q=>cg.Classes.GetValueOrDefault(q.Key)==q.Value),"Reparent changed binary metadata");
        Need(after.Objects.Count==plan.Objects.Count&&after.Objects.All(o=>plan.Objects.TryGetValue(o.Offset,out var prior)&&o.Name==prior.Name&&o.Class==prior.Class&&o.Uid==prior.Uid&&o.Parent==(o.Offset==obj?parent:prior.Parent)),"Reparent changed object identity or unrelated ownership");
        var source=h[info.Parent].Children.Where(q=>q!=obj).ToArray();var dest=target.Children.ToList();dest.Insert(index,obj);
        Need(ch.Count==h.Count&&h.All(q=>ch[q.Key].Node==q.Value.Node&&ch[q.Key].Children.SequenceEqual(q.Key==info.Parent?source:q.Key==parent?dest.ToArray():q.Value.Children)),"Reparent changed unrelated child hierarchy");
        int cont=RequiredPtr(cg,page+0xac);Need(GraphChain(cg,cg.Ptr(cont),4,16).Select(n=>RequiredPtr(cg,n+8)).SequenceEqual(plan.Roots),"Reparent changed root order");
        int cursor=0;foreach(int s in writes.Keys.Order()){int at=g.Start+s;Need(copy.AsSpan(cursor,at-cursor).SequenceEqual(data.AsSpan(cursor,at-cursor)),"Unexpected reparent write");cursor=at+4;}Need(copy.AsSpan(cursor).SequenceEqual(data.AsSpan(cursor)),"Unexpected reparent tail write");return copy;
    }
}
