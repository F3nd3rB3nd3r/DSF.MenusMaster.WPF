namespace DSF.MenusMaster.Core;

public sealed record HierarchyReparentTargetV763(int Parent,string Name,int[] Children,int[] Indices);
public sealed record HierarchyReparentInfoV763(int Object,int Parent,int Index,HierarchyReparentTargetV763[] Targets);
public sealed partial class Package {
    private sealed record ReparentPlanV763(Page Page,AdGraph Graph,Dictionary<int,StructuralHierarchyNode> Hierarchy,Dictionary<int,MenuObject> Objects,int[] Roots,HierarchyReparentInfoV763 Info);
    // Existing private pair required even if its child/next pointer is null.
    private static int? ReparentSlotV763(Dictionary<int,StructuralHierarchyNode> h,int parent,int index){
        if(index==0)return h[parent].Node;
        return h[h[parent].Children[index-1]].Node is int n?n+4:null;
    }
    private static bool ReparentWritableV763(AdGraph g,int slot)=>slot>=0&&slot<=g.Size-4&&slot%4==0&&Enumerable.Range(slot,4).All(q=>!g.Incoming.ContainsKey(q)&&!g.Classes.ContainsKey(q))&&(g.Relocations.Contains(slot)||g.Word(slot)==0);
    private static bool ReparentLinkV763(AdGraph g,Dictionary<int,StructuralHierarchyNode> h,int parent,int index){
        if(ReparentSlotV763(h,parent,index) is not int s)return false;
        // ReadStructuralHierarchy already authenticated the sole owner of the pair.
        return index==0?(g.Relocations.Contains(s)||g.Word(s)==0):ReparentWritableV763(g,s);
    }
    private static Dictionary<int,int?> ReparentWritesV763(Dictionary<int,StructuralHierarchyNode> h,int obj,int old,int from,int parent,int index){
        int a=ReparentSlotV763(h,old,from)!.Value,b=ReparentSlotV763(h,parent,index)!.Value,c=h[obj].Node!.Value+4,d=obj+0x3c;
        if(new[]{a,b,c,d}.Distinct().Count()!=4)return new();
        return new(){[a]=h[obj].NextSibling,[b]=obj,[c]=index<h[parent].Children.Length?h[parent].Children[index]:null,[d]=parent};
    }
    private static bool BalancedReparentV763(AdGraph g,Dictionary<int,int?> writes)=>writes.Count==4&&writes.Count(w=>g.Relocations.Contains(w.Key)&&!w.Value.HasValue)==1&&writes.Count(w=>!g.Relocations.Contains(w.Key)&&w.Value.HasValue)==1;
    private ReparentPlanV763 PlanHierarchyReparentV763(int sdf,int page,int obj,string name){
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);
        var by=p.Objects.ToDictionary(o=>o.Offset);var h=ReadStructuralHierarchy(p,g).ToDictionary(n=>n.Object);
        Need(by.TryGetValue(obj,out var selected)&&selected.Name==name&&ReorderClassV760(selected.Class)&&selected.Parent.HasValue&&h[obj].Node.HasValue,"Exact supported AD child with existing private hierarchy pair required");
        int old=selected!.Parent!.Value,cont=RequiredPtr(g,page+0xac);var roots=GraphChain(g,g.Ptr(cont),4,16).Select(n=>RequiredPtr(g,n+8)).ToArray();
        Need(g.Word(cont+8)==by.Count&&roots.Order().SequenceEqual(by.Values.Where(o=>o.Parent==null).Select(o=>o.Offset).Order())&&roots.All(r=>h[r].NextSibling==null),"Root list inventory");
        var seen=new HashSet<int>();var stack=new Stack<int>(roots.Reverse());while(stack.Count>0){int q=stack.Pop();Need(seen.Add(q)&&h.ContainsKey(q),"Invalid hierarchy ordering");foreach(int c in h[q].Children.Reverse())stack.Push(c);}Need(seen.Count==by.Count,"Incomplete hierarchy order");
        bool Group(int q){var row=h[q].Children;return by[q].Class=="CObjectEmpty2D"&&row.Length<=GroupMaxChildren&&h[q].Node.HasValue&&row.All(r=>ReorderClassV760(by[r].Class))&&Enumerable.Range(0,row.Length).All(i=>ReparentLinkV763(g,h,q,i));}
        var from=h[old].Children;int pos=Array.IndexOf(from,obj);
        Need(Group(old)&&pos>=0&&g.PrivateWord(obj+0x3c)&&ReparentWritableV763(g,h[obj].Node!.Value+4)&&ReparentLinkV763(g,h,old,pos),"Unsupported source group or private link");
        int Depth(int q){int d=0;for(int? a=q;a.HasValue;a=by[a.Value].Parent)d++;return d;}
        var members=new HashSet<int>();int height=0;
        void Visit(int q,int level){Need(level<=GroupMaxDepth&&members.Count<GroupMaxMembers&&members.Add(q)&&ReorderClassV760(by[q].Class)&&h[q].Children.Length<=GroupMaxChildren,"Subtree class, depth, member or child bound");height=Math.Max(height,level);foreach(int c in h[q].Children)Visit(c,level+1);}
        Visit(obj,1);Need(Depth(old)+height<=GroupMaxDepth,"Source depth exceeds supported bound");
        var targets=new List<HierarchyReparentTargetV763>();
        foreach(int q in by.Keys.Where(q=>q!=old&&!members.Contains(q)&&Group(q)&&h[q].Children.Length<GroupMaxChildren&&Depth(q)+height<=GroupMaxDepth).OrderBy(q=>by[q].Name,StringComparer.Ordinal).ThenBy(q=>q)){
            var row=h[q].Children;
            var indices=Enumerable.Range(0,row.Length+1).Where(i=>ReparentLinkV763(g,h,q,i)&&BalancedReparentV763(g,ReparentWritesV763(h,obj,old,pos,q,i))).ToArray();
            if(indices.Length>0)targets.Add(new(q,by[q].Name,(int[])row.Clone(),indices));
        }
        Need(targets.Count>0,"No destination with an existing private pair and balanced relocation transition");return new(p,g,h,by,roots,new(obj,old,pos,targets.ToArray()));
    }
    public HierarchyReparentInfoV763 InspectHierarchyReparentV763(int sdf,int page,int obj,string name)=>PlanHierarchyReparentV763(sdf,page,obj,name).Info;
    // Exactly one relocation is retired and another takes its table entry.
    // No new storage or pointer slots, and no change to the relocation count.
    public byte[] CompileHierarchyReparentV763(int sdf,int page,int obj,string name,int parent,int index){
        Need(CanCompile,"Authenticated original or replay-verified session required");var plan=PlanHierarchyReparentV763(sdf,page,obj,name);var h=plan.Hierarchy;var g=plan.Graph;var info=plan.Info;
        var target=info.Targets.Single(t=>t.Parent==parent);Need(target.Indices.Contains(index),"Destination insertion position is not in the balanced profile");
        var writes=ReparentWritesV763(h,obj,info.Parent,info.Index,parent,index);Need(BalancedReparentV763(g,writes),"Unbalanced or overlapping relocation transition");
        int removed=writes.Single(w=>g.Relocations.Contains(w.Key)&&!w.Value.HasValue).Key,added=writes.Single(w=>!g.Relocations.Contains(w.Key)&&w.Value.HasValue).Key;
        Need(g.Word(added)==0&&!g.Classes.ContainsKey(added),"New relocation slot is not null and untyped");
        int footer=checked(g.Start+g.Size),count=I(footer+4),rt=checked(footer+20);var table=Enumerable.Range(0,count).Where(i=>I(rt+4*i)==removed).ToArray();Need(table.Length==1,"Relocation entry is missing or ambiguous");
        int tableSlot=checked(rt+4*table[0]);var copy=(byte[])data.Clone();var changed=new HashSet<int>();
        foreach(var w in writes){uint value=(uint)(w.Value??0);Need(w.Value==null||w.Value.Value>=0&&w.Value.Value<g.Size,"Invalid hierarchy target");if(g.Word(w.Key)==value)continue;int at=g.Start+w.Key;PutWord(copy,at,value);changed.Add(at);}
        PutWord(copy,tableSlot,(uint)added);changed.Add(tableSlot);
        var check=Parse(copy);var after=check.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var cg=new AdGraph(check,sdf);var ch=ReadStructuralHierarchy(after,cg).ToDictionary(q=>q.Object);
        var expectedRelocations=g.Relocations.ToHashSet();Need(expectedRelocations.Remove(removed)&&expectedRelocations.Add(added),"Invalid expected relocation change");
        Need(check.Bytes==Bytes&&check.Blocks.SequenceEqual(Blocks)&&check.Pages.Count==Pages.Count&&cg.Relocations.SetEquals(expectedRelocations)&&cg.Classes.Count==g.Classes.Count&&g.Classes.All(q=>cg.Classes.GetValueOrDefault(q.Key)==q.Value),"Reparent changed unrelated binary metadata");
        Need(after.Objects.Count==plan.Objects.Count&&after.Objects.All(o=>plan.Objects.TryGetValue(o.Offset,out var prior)&&o.Name==prior.Name&&o.Class==prior.Class&&o.Uid==prior.Uid&&o.Parent==(o.Offset==obj?parent:prior.Parent)),"Reparent changed object identity or unrelated ownership");
        var source=h[info.Parent].Children.Where(q=>q!=obj).ToArray();var dest=target.Children.ToList();dest.Insert(index,obj);
        Need(ch.Count==h.Count&&h.All(q=>ch[q.Key].Node==q.Value.Node&&ch[q.Key].Children.SequenceEqual(q.Key==info.Parent?source:q.Key==parent?dest.ToArray():q.Value.Children)),"Reparent changed unrelated child hierarchy");
        int cont=RequiredPtr(cg,page+0xac);Need(GraphChain(cg,cg.Ptr(cont),4,16).Select(n=>RequiredPtr(cg,n+8)).SequenceEqual(plan.Roots),"Reparent changed root order");
        int cursor=0;foreach(int at in changed.Order()){Need(copy.AsSpan(cursor,at-cursor).SequenceEqual(data.AsSpan(cursor,at-cursor)),"Unexpected reparent write");cursor=at+4;}Need(copy.AsSpan(cursor).SequenceEqual(data.AsSpan(cursor)),"Unexpected reparent tail write");return copy;
    }
}
