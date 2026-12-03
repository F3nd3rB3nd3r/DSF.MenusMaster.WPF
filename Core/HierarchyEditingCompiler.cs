namespace DSF.MenusMaster.Core;

public sealed record HierarchyEditInfo(int Sdf,int Page,int Root,int[] Members,int? Parent,int Index,int ConstantTracks,int FloatTracks,int Keyframes);
public sealed partial class Package {
    private sealed record HierarchyEditPlan(Page Page,CopyDestination Destination,Dictionary<int,StructuralHierarchyNode> Hierarchy,Dictionary<int,MenuObject> Objects,GroupMemberPlan[] Members,int[] Roots);
    private HierarchyEditPlan PlanHierarchyEdit(AdGraph g,Page p,int root,string name){
        var dst=PlanCopyDestination(g,p);var h=ReadStructuralHierarchy(p,g).ToDictionary(x=>x.Object);var by=p.Objects.ToDictionary(x=>x.Offset);
        Need(by.TryGetValue(root,out var o)&&o.Name==name,"Exact hierarchy source required");var members=new List<GroupMemberPlan>();var seen=new HashSet<int>();
        void Visit(int a,int depth){Need(depth<=GroupMaxDepth&&members.Count<GroupMaxMembers&&seen.Add(a),"Hierarchy edit bounds or cycle");Need(h[a].Children.Length<=GroupMaxChildren,"Hierarchy child bound");members.Add(PlanGroupMember(g,p,by[a],h,true));foreach(int q in h[a].Children)Visit(q,depth+1);}
        Visit(root,0);var alloc=members.SelectMany(m=>m.Alloc).OrderBy(a=>a.A).ToArray();Need(alloc.Zip(alloc.Skip(1),(a,b)=>a.A+a.N<=b.A).All(x=>x),"Aliased object storage");
        var roots=GraphChain(g,g.Ptr(dst.Container),4,16).Select(n=>RequiredPtr(g,n+8)).ToArray();return new(p,dst,h,by,members.ToArray(),roots);
    }
    public HierarchyEditInfo InspectHierarchyEdit(int sdf,int page,int root,string name){var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var plan=PlanHierarchyEdit(g,p,root,name);var par=plan.Objects[root].Parent;var anim=SummarizeGroupAnimation(g,plan.Members);return new(sdf,page,root,plan.Members.Select(m=>m.Object.Offset).ToArray(),par,Array.IndexOf(par.HasValue?plan.Hierarchy[par.Value].Children:plan.Roots,root),anim.ConstantTracks,anim.FloatTracks,anim.Keyframes);}
    // Preserve all existing object/track addresses. Only change the registered
    // parent and sibling order; this is NOT a draw-order or world-space operation.
    public byte[] CompileHierarchyMove(int sdf,int page,int root,string name,int? parent,int index){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var plan=PlanHierarchyEdit(g,p,root,name);var h=plan.Hierarchy;var by=plan.Objects;var dst=plan.Destination;int? oldParent=by[root].Parent;
        Need(!parent.HasValue||by.TryGetValue(parent.Value,out var target)&&target.Class=="CObjectEmpty2D"&&!plan.Members.Any(m=>m.Object.Offset==parent.Value),"Destination must be a non-descendant Empty2D on this page");
        foreach(int q in new[]{oldParent,parent}.Where(q=>q.HasValue).Select(q=>q!.Value).Distinct())_ = PlanGroupMember(g,p,by[q],h,true);
        var roots=plan.Roots.ToList();var kids=h.ToDictionary(x=>x.Key,x=>x.Value.Children.ToList());List<int> ListFor(int? a)=>a.HasValue?kids[a.Value]:roots;
        var from=ListFor(oldParent);Need(from.Remove(root),"Missing original hierarchy member");var to=ListFor(parent);Need(index>=0&&index<=to.Count&&(!parent.HasValue||to.Count<GroupMaxChildren),"Destination insertion index or child bound");to.Insert(index,root);Need(roots.Count>0,"Page must retain a root");
        // Bound resulting depth and prove the resulting parent graph is acyclic.
        var expectedParent=by.ToDictionary(x=>x.Key,x=>x.Key==root?parent:x.Value.Parent);
        foreach(int a in by.Keys){var seen=new HashSet<int>();for(int? q=a;q.HasValue;q=expectedParent[q.Value])Need(seen.Add(q.Value),"Hierarchy cycle");}
        foreach(var m in plan.Members){int depth=0;for(int? q=expectedParent[m.Object.Offset];q.HasValue;q=expectedParent[q.Value])depth++;Need(depth<=GroupMaxDepth,"Resulting hierarchy depth bound");}
        Need(oldParent!=parent||!to.SequenceEqual(parent.HasValue?h[parent.Value].Children:plan.Roots),"Hierarchy move has no effect");
        var b=new PageRebuild(this,g,sdf);var retired=new List<SpriteAlloc>();
        void Link(int slot,int? value){if(g.Ptr(slot)==value&&(!value.HasValue?g.Word(slot)==0:true))return;if(value.HasValue)b.Pointer(slot,value.Value);else b.ClearPointer(slot);}
        void Retire(int a,int n,bool typed){if(typed)b.RetireTyped(a,n);else b.Retire(a,n);retired.Add(new(a,n,typed));}
        var next=new Dictionary<int,int?>();foreach(var a in by.Keys)next[a]=null;foreach(var list in kids.Values)for(int i=0;i+1<list.Count;i++)next[list[i]]=list[i+1];
        foreach(int a in by.Keys.Order()){int? first=kids[a].Count==0?null:kids[a][0];int? sibling=next[a];var prior=h[a];if(first==prior.FirstChild&&sibling==prior.NextSibling)continue;
            if(prior.Node is int node){Link(node,first);Link(node+4,sibling);}else{Need(first.HasValue||sibling.HasValue,"Unexpected empty hierarchy pair");int n=b.Allocate(new byte[8]);if(first.HasValue)b.Pointer(n,first.Value);if(sibling.HasValue)b.Pointer(n+4,sibling.Value);b.Pointer(a+0x50,n);}}
        Link(root+0x3c,parent);
        if(!roots.SequenceEqual(plan.Roots)){
            var nodes=GraphChain(g,g.Ptr(dst.Container),4,16);var map=nodes.ToDictionary(n=>RequiredPtr(g,n+8));
            if(!oldParent.HasValue&&parent.HasValue)Retire(map[root],16,true);
            if(oldParent.HasValue&&!parent.HasValue){int donor=nodes[0];Need(nodes.All(n=>g.Word(n)==g.Word(donor)&&g.Word(n+12)==g.Word(donor+12)),"Unsupported root node scalar variation");int n=b.Allocate(b.Raw(donor,16));b.Type(n);b.Scalar(n+4,0);b.Pointer(n+8,root);map.Add(root,n);}
            // Newly allocated root nodes have no original graph slot.
            int[] ordered=roots.Select(q=>map[q]).ToArray();Link(dst.Container,ordered[0]);for(int i=0;i<ordered.Length;i++){int? n=i+1<ordered.Length?ordered[i+1]:null;if(ordered[i]>=g.Size){if(n.HasValue)b.Pointer(ordered[i]+4,n.Value);}else Link(ordered[i]+4,n);}
        }
        b.CheckRetired(retired);var result=b.Build();var check=Parse(result);var cp=ValidateHierarchyResult(check,p,by.Keys.ToHashSet(),expectedParent,kids,roots,g,dst);var cg=new AdGraph(check,sdf);var after=check.PlanCopyDestination(cg,cp);Need(after.Animators.SequenceEqual(dst.Animators)&&after.TextObjects.SequenceEqual(dst.TextObjects),"Move changed animator or text registrations");return result;
    }
    // Remove only verified private records and their registrations. Shared resources
    // are intentionally untouched. The payload is append-only, not compacted.
    public byte[] CompileHierarchyDelete(int sdf,int page,int root,string name){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var plan=PlanHierarchyEdit(g,p,root,name);var dst=plan.Destination;var h=plan.Hierarchy;var gone=plan.Members.Select(m=>m.Object.Offset).ToHashSet();var keep=plan.Objects.Keys.Where(q=>!gone.Contains(q)).ToHashSet();Need(keep.Count>0,"Deletion of the final page object is not supported");
        int? parent=plan.Objects[root].Parent;if(parent.HasValue)_=PlanGroupMember(g,p,plan.Objects[parent.Value],h,true);
        var b=new PageRebuild(this,g,sdf);var retired=new List<SpriteAlloc>();
        void Retire(int a,int n,bool typed){if(typed)b.RetireTyped(a,n);else b.Retire(a,n);retired.Add(new(a,n,typed));}
        void Link(int slot,int? value){if(g.Ptr(slot)==value&&(!value.HasValue?g.Word(slot)==0:true))return;if(value.HasValue)b.Pointer(slot,value.Value);else b.ClearPointer(slot);}
        // Rebuild a known list in its existing order, including head and tail removal.
        int[] Filter(int head,int link,int extent,IEnumerable<int> nodes,HashSet<int> remove,bool typed,int? tail=null){var old=nodes.ToArray();Need(remove.IsSubsetOf(old),"Missing list deletion member");var rows=old.Where(n=>!remove.Contains(n)).ToArray();Link(head,rows.Length>0?rows[0]:null);for(int i=0;i<rows.Length;i++)Link(rows[i]+link,i+1<rows.Length?rows[i+1]:null);if(tail.HasValue)Link(tail.Value,rows.Length>0?rows[^1]:null);foreach(int q in old.Where(remove.Contains))Retire(q,extent,typed);return rows;}
        void Index(SpriteIndex ix,Func<(uint Key,uint Value),bool> keepRow){var rows=ix.Rows.Where(keepRow).ToArray();Need(ix.Count>rows.Length,"No deleted index member");Retire(ix.Arr,ix.Count*8,false);if(rows.Length==0)Link(ix.H+8,null);else {int a=b.Allocate(new byte[8*rows.Length]);for(int i=0;i<rows.Length;i++){b.Scalar(a+8*i,rows[i].Key);if(ix.Relocated)b.Pointer(a+8*i+4,checked((int)rows[i].Value));else b.Scalar(a+8*i+4,rows[i].Value);}b.Pointer(ix.H+8,a);}b.Scalar(ix.H+16,(uint)rows.Length);b.Scalar(ix.H+20,(uint)rows.Length);}
        if(parent.HasValue){var siblings=h[parent.Value].Children;int i=Array.IndexOf(siblings,root);Need(i>=0,"Missing source child");Link(i==0?h[parent.Value].Node!.Value:h[siblings[i-1]].Node!.Value+4,h[root].NextSibling);}
        else {var l=plan.Members[0].Root!;Filter(l.Head,l.Link,l.Extent,l.Nodes,new(){l.Node},true);}
        Index(dst.Indexes[dst.Index],r=>!gone.Contains(checked((int)r.Value)));var uids=plan.Members.Select(m=>m.Object.Uid).ToHashSet();
        foreach(var group in plan.Members.SelectMany(m=>m.Render).GroupBy(r=>r.List.Head)){var r=group.First();Filter(r.List.Head,r.List.Link,r.List.Extent,r.List.Nodes,group.Select(x=>x.List.Node).ToHashSet(),true,r.List.Head+8);Index(dst.Indexes[r.Index.H],x=>!uids.Contains(x.Key));}
        foreach(var group in plan.Members.SelectMany(m=>m.Scenes).GroupBy(s=>s.Scene)){var l=group.First().List;var rows=Filter(l.Head,l.Link,l.Extent,l.Nodes,group.Select(s=>s.List.Node).ToHashSet(),false);b.Scalar(group.Key+0x3c,(g.Word(group.Key+0x3c)&65535u)|((uint)rows.Length<<16));}
        var saved=plan.Members[0].Saved;Filter(saved.Head,saved.Link,saved.Extent,saved.Nodes,plan.Members.Select(m=>m.Saved.Node).ToHashSet(),false);
        var tracks=plan.Members.SelectMany(m=>m.Scenes).SelectMany(s=>s.Tracks).ToArray();var deadAnimators=tracks.Where(t=>t.Animator.HasValue).Select(t=>t.Animator!.Value).ToHashSet();
        // Track and animator records are private; a holder graph can be shared.
        // Retire it only when every animator owner is among the selected tracks.
        var holders=GraphChain(g,g.Ptr(dst.Manager),8,24);var deadHolders=new HashSet<int>();foreach(var group in tracks.Where(t=>t.Holder.HasValue).GroupBy(t=>t.Holder!.Value)){int a=group.Key,i=holders.IndexOf(a);Need(i>=0,"Missing holder registry membership");int prev=i==0?dst.Manager:holders[i-1]+8;var owners=Inbound(g,a,24);if(owners.Where(x=>x.Slot!=prev).All(x=>deadAnimators.Contains(x.Slot-20)))deadHolders.Add(a);}
        // Filter animator and holder chains without retiring the records twice.
        void FilterRegistry(int head,int link,int[] old,HashSet<int> remove){Need(remove.IsSubsetOf(old),"Registry member missing");var rows=old.Where(n=>!remove.Contains(n)).ToArray();Link(head,rows.Length>0?rows[0]:null);for(int i=0;i<rows.Length;i++)Link(rows[i]+link,i+1<rows.Length?rows[i+1]:null);}
        if(deadAnimators.Count>0)FilterRegistry(dst.Registry+4,4,dst.Animators,deadAnimators);
        if(deadHolders.Count>0){FilterRegistry(dst.Manager,8,holders.ToArray(),deadHolders);b.Scalar(dst.Manager+4,(uint)(holders.Count-deadHolders.Count));}
        var seen=new HashSet<int>();foreach(var t in tracks)foreach(var a in t.Alloc){bool own=t.Animator==null||a.A==t.Track||a.A==t.Animator||t.Holder.HasValue&&deadHolders.Contains(t.Holder.Value);if(own&&seen.Add(a.A))Retire(a.A,a.N,a.Typed);}
        foreach(var m in plan.Members){foreach(var a in m.Alloc)Retire(a.A,a.N,a.Typed);if(m.Hierarchy.Node is int node)Retire(node,8,false);}
        var texts=dst.TextObjects.Where(keep.Contains).ToArray();if(texts.Length!=dst.TextObjects.Length){Retire(dst.TextArray,4*(dst.TextPrefix+dst.TextObjects.Length),false);int ar=b.Allocate(new byte[4*(dst.TextPrefix+texts.Length)]);for(int i=0;i<texts.Length;i++)b.Pointer(ar+4*(dst.TextPrefix+i),texts[i]);b.Pointer(dst.Container+0x1c,ar);b.Scalar(dst.Container+0x20,(uint)dst.TextPrefix+((uint)texts.Length<<16));}
        b.Scalar(dst.Container+8,(uint)keep.Count);b.CheckRetired(retired);var result=b.Build();var check=Parse(result);var cp=ValidateHierarchyResult(check,p,keep,plan.Objects.Where(x=>keep.Contains(x.Key)).ToDictionary(x=>x.Key,x=>x.Value.Parent),h.Where(x=>keep.Contains(x.Key)).ToDictionary(x=>x.Key,x=>x.Value.Children.Where(keep.Contains).ToList()),plan.Roots.Where(keep.Contains).ToList(),g,dst);var cg=new AdGraph(check,sdf);var after=check.PlanCopyDestination(cg,cp);Need(after.Animators.SequenceEqual(dst.Animators.Where(q=>!deadAnimators.Contains(q)))&&after.TextObjects.SequenceEqual(texts)&&GraphChain(cg,cg.Ptr(dst.Manager),8,24).SequenceEqual(holders.Where(q=>!deadHolders.Contains(q)))&&cg.Word(dst.Manager+4)==holders.Count-deadHolders.Count,"Deletion registry mismatch");return result;
    }
    private Page ValidateHierarchyResult(Package check,Page p,HashSet<int> keep,Dictionary<int,int?> parents,Dictionary<int,List<int>> kids,List<int> roots,AdGraph g,CopyDestination dst){
        Need(check.Blocks.Count==Blocks.Count&&check.Pages.Count==Pages.Count,"Hierarchy edit page inventory changed");Page? selected=null;foreach(var old in Pages){int bi=Blocks.FindIndex(b=>b.Sdf==old.Sdf);var np=check.Pages.Single(v=>v.Sdf==check.Blocks[bi].Sdf&&v.Offset==old.Offset);bool edit=old==p;Need(np.Name==old.Name&&np.Version==old.Version&&np.Background==old.Background&&np.Foreground==old.Foreground&&np.Cursor==old.Cursor,"Page identity changed");var expected=old.Objects.Where(o=>!edit||keep.Contains(o.Offset)).ToDictionary(o=>o.Offset);Need(np.Objects.Count==expected.Count&&np.Objects.All(o=>expected.ContainsKey(o.Offset)),"Object inventory mismatch");foreach(var o in np.Objects){var v=expected[o.Offset];Need(o.Name==v.Name&&o.Uid==v.Uid&&o.Class==v.Class&&o.Parent==(edit?parents[o.Offset]:v.Parent)&&o.TextureUid==v.TextureUid&&o.ResourceClass==v.ResourceClass&&o.StoredText==v.StoredText&&(o.Pivot??Array.Empty<float>()).SequenceEqual(v.Pivot??Array.Empty<float>())&&(o.Scale??Array.Empty<float>()).SequenceEqual(v.Scale??Array.Empty<float>()),"Surviving object changed");}if(edit)selected=np;}
        var cp=selected!;var cg=new AdGraph(check,cp.Sdf);var h=ReadStructuralHierarchy(cp,cg);Need(h.All(x=>x.Children.SequenceEqual(kids[x.Object]))&&GraphChain(cg,cg.Ptr(dst.Container),4,16).Select(n=>RequiredPtr(cg,n+8)).SequenceEqual(roots),"Hierarchy ordering mismatch");Need(RegisteredButtons(cp,cg).SequenceEqual(RegisteredButtons(p,g))&&check.DirectLinks(cp,cg).SequenceEqual(DirectLinks(p,g)),"Hierarchy edit changed navigation");
        foreach(int sub in dst.RenderTargets.Values)Need(GraphChain(cg,cg.Ptr(sub+4),4,16).Select(n=>RequiredPtr(cg,n+8)).SequenceEqual(GraphChain(g,g.Ptr(sub+4),4,16).Select(n=>RequiredPtr(g,n+8)).Where(keep.Contains)),"Surviving render order changed");
        Need(GraphChain(cg,cg.Ptr(dst.Scene+0x40),12,16).Select(n=>RequiredPtr(cg,n+4)).SequenceEqual(GraphChain(g,g.Ptr(dst.Scene+0x40),12,16).Select(n=>RequiredPtr(g,n+4)).Where(keep.Contains)),"Surviving scene order changed");
        Need(GraphChain(cg,cg.Ptr(dst.Saved),4,8).Select(n=>RequiredPtr(cg,RequiredPtr(cg,n)+8)).SequenceEqual(GraphChain(g,g.Ptr(dst.Saved),4,8).Select(n=>RequiredPtr(g,RequiredPtr(g,n)+8)).Where(keep.Contains)),"Surviving saved-state order changed");
        return cp;
    }
}
