namespace DSF.MenusMaster.Core;

// Offsets are relative to the SDF payload; a snapshot is tied to one package SHA.
// A proved extent is not an allocation inferred from the next class marker.
public sealed record StructuralReference(int Slot,uint Target,string Role,string? TargetClass,bool InPayload);
public sealed record StructuralPrivateSpan(int OwnerSlot,int Start,int Length,string Kind,string Ownership,int IncomingCount,int InteriorTypeCount,int RelocationCount);
public sealed record StructuralMembership(int Slot,int Object,string Kind,int Container,string Label);
public sealed record StructuralObject(int Offset,uint Uid,string Name,string Class,int? Parent,int[] Children,int KnownExtent,bool CompleteExtent,StructuralReference[] Outgoing,StructuralReference[] Incoming,StructuralPrivateSpan[] PrivateCandidates,StructuralMembership[] Memberships);
public sealed record StructuralBoundaryReference(int Object,StructuralReference Reference,string Boundary);
public sealed record StructuralSubtree(int Root,int[] Objects,int[] IncompleteExtents,StructuralPrivateSpan[] PrivateSpans,StructuralBoundaryReference[] Incoming,StructuralBoundaryReference[] Outgoing,string[] Blockers);
public sealed record StructuralPage(string PackageSha,int Sdf,int Page,string Name,int Version,int PayloadSize,StructuralObject[] Objects,string[] Issues) {
    public int[] Subtree(int root){
        var by=Objects.ToDictionary(o=>o.Offset);if(!by.ContainsKey(root))throw new InvalidDataException("Unknown subtree root");
        var result=new List<int>();var seen=new HashSet<int>();var stack=new Stack<int>();stack.Push(root);
        while(stack.Count>0){int id=stack.Pop();if(!seen.Add(id)||!by.TryGetValue(id,out var o))throw new InvalidDataException("Invalid subtree topology");result.Add(id);foreach(int child in o.Children.Reverse())stack.Push(child);}
        return result.ToArray();
    }
    public StructuralSubtree InspectSubtree(int root){
        var ids=Subtree(root);var selected=ids.ToHashSet();var rows=Objects.Where(o=>selected.Contains(o.Offset)).ToArray();
        var spans=rows.SelectMany(o=>o.PrivateCandidates).Where(s=>s.Ownership=="exclusive").OrderBy(s=>s.Start).ToArray();
        var ranges=rows.Select(o=>(Start:o.Offset,Length:o.KnownExtent)).Concat(spans.Select(s=>(Start:s.Start,Length:s.Length))).OrderBy(s=>s.Start).ToArray();
        var occupied=new HashSet<int>();bool overlap=false;
        foreach(var r in ranges)for(int i=0;i<r.Length;i++)if(!occupied.Add(r.Start+i))overlap=true;
        bool Internal(uint q)=>q<=int.MaxValue&&occupied.Contains((int)q);
        var incoming=rows.SelectMany(o=>o.Incoming.Select(r=>new StructuralBoundaryReference(o.Offset,r,Internal((uint)r.Slot)?"internal":r.Role is "root-list" or "name-index" or "scene" or "render" or "saved-state"?"registration":"external"))).ToArray();
        var outgoing=rows.SelectMany(o=>o.Outgoing.Select(r=>new StructuralBoundaryReference(o.Offset,r,!r.InPayload?"invalid":Internal(r.Target)?"internal":r.Role is "menu" or "page" or "object-container" or "resource-node" or "parent"?"known-external":"unresolved"))).ToArray();
        var incomplete=rows.Where(o=>!o.CompleteExtent).Select(o=>o.Offset).ToArray();var blockers=new List<string>();
        if(Issues.Length!=0)blockers.Add("Page registration diagnostics are incomplete or inconsistent");
        if(incomplete.Length!=0)blockers.Add("Full allocation extents are not established for all selected objects");
        if(overlap)blockers.Add("Known allocation spans overlap");
        if(rows.Any(o=>o.PrivateCandidates.Any(s=>s.Ownership!="exclusive")))blockers.Add("Unproved or aliased private fields");
        if(incoming.Any(r=>r.Boundary=="external"))blockers.Add("External inbound references require a rewrite or explicit policy");
        if(outgoing.Any(r=>r.Boundary is "invalid" or "unresolved"))blockers.Add("Unclassified or invalid outgoing targets require resolution");
        // Even a clean graph is not permission to compile: scene, list, index and UID rewrite rules are separate.
        return new(root,ids,incomplete,spans,incoming,outgoing,blockers.ToArray());
    }
}
public sealed partial class Package {
    // One AD graph per block, even for an entire package inventory.
    public StructuralPage ReadStructuralOwnership(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);return ReadStructuralOwnership(p,new AdGraph(this,sdf));}
    public IEnumerable<StructuralPage> ReadAllStructuralOwnership(){foreach(var group in Pages.Where(p=>p.Version==173).GroupBy(p=>p.Sdf)){var g=new AdGraph(this,group.Key);foreach(var p in group)yield return ReadStructuralOwnership(p,g);}}
    private StructuralPage ReadStructuralOwnership(Page p,AdGraph g){
        var by=p.Objects.ToDictionary(o=>o.Offset);var children=p.Objects.Where(o=>o.Parent.HasValue).ToLookup(o=>o.Parent!.Value,o=>o.Offset);
        var memberships=new List<StructuralMembership>();var issues=new List<string>();var roles=new Dictionary<int,string>();
        void Register(int slot,int obj,string kind,int container,string label){if(!by.ContainsKey(obj)){issues.Add($"{kind} slot {slot:X} targets object outside page: {obj:X}");return;}memberships.Add(new(slot,obj,kind,container,label));if(!roles.TryAdd(slot,kind)&&roles[slot]!=kind)issues.Add($"Ambiguous membership slot {slot:X}");}
        void Section(string name,Action read){try{read();}catch(InvalidDataException ex){issues.Add(name+": "+ex.Message);}}
        int cont=RequiredPtr(g,p.Offset+0xac);
        Section("root list",()=>{foreach(int n in GraphChain(g,g.Ptr(cont),4,16))Register(n+8,RequiredPtr(g,n+8),"root-list",cont,"");var actual=memberships.Where(m=>m.Kind=="root-list").Select(m=>m.Object).Order();if(!actual.SequenceEqual(p.Objects.Where(o=>o.Parent==null).Select(o=>o.Offset).Order()))issues.Add("Root list differs from parent topology");});
        Section("name index",()=>{int ix=RequiredPtr(g,cont+0x14);int count=g.Int(ix+0x14);int? arr=g.Ptr(ix+8);Need(count==by.Count&&g.ArrayOk(arr,count,8),"Name index extent");for(int i=0;i<count;i++){int slot=arr!.Value+8*i+4;Register(slot,RequiredPtr(g,slot),"name-index",ix,"");}});
        Section("scene lists",()=>{foreach(int sc in PageScenes(g,p)){string label=g.Name(RequiredPtr(g,sc));var nodes=GraphChain(g,g.Ptr(sc+0x40),12,16);if(nodes.Count!=g.Word(sc+0x3c)>>16)issues.Add($"Scene {sc:X} count mismatch");foreach(int n in nodes)Register(n+4,RequiredPtr(g,n+4),"scene",sc,label);}});
        Section("render groups",()=>{foreach(int group in GraphChain(g,g.Ptr(cont+4),12,16)){string label=g.Name(RequiredPtr(g,group));foreach(int sub in GraphChain(g,g.Ptr(group+8),24,28)){var nodes=GraphChain(g,g.Ptr(sub+4),4,16);if(g.Ptr(sub+12)!=(nodes.Count==0?(int?)null:nodes[^1]))issues.Add($"Render list {sub:X} tail mismatch");foreach(int n in nodes)Register(n+8,RequiredPtr(g,n+8),"render",sub,label);}}});
        Section("saved objects",()=>{if(g.Ptr(p.Offset+0x11c) is not int head)return;foreach(int node in GraphChain(g,g.Ptr(head),4,8)){int rec=RequiredPtr(g,node);Register(rec+8,RequiredPtr(g,rec+8),"saved-state",head,"");}});
        // Parent pointer is a relationship, not an allocation ownership claim.
        foreach(var o in p.Objects)if(o.Parent.HasValue)roles.TryAdd(o.Offset+0x3c,"child-parent");
        var byMembership=memberships.ToLookup(m=>m.Object);var objects=new List<StructuralObject>();
        StructuralReference Reference(int slot,string role){uint target=g.Word(slot);return new(slot,target,role,target<g.Size?g.Classes.GetValueOrDefault((int)target):null,target<g.Size);}
        foreach(var o in p.Objects.OrderBy(o=>o.Offset)){
            int a=o.Offset;bool sprite=o.Class=="CObjectSprite";bool twoD=o.Class is "CObjectSprite" or "CObjectText" or "CObjectMesh2D" or "CObjectEmpty2D";
            // Only sprite allocation length has been established by the structural recipe.
            // Other types expose a common 0x40-byte prefix, never a guessed full allocation.
            int extent=sprite?196:64;Need(a<=g.Size-extent,"Object known extent");bool complete=sprite;
            if(Enumerable.Range(a+1,extent-1).Any(g.Classes.ContainsKey)){issues.Add($"Object {a:X} has interior class marker; using prefix only");extent=64;complete=false;}
            var fields=new Dictionary<int,string>{{4,"name"},{0xc,"menu"},{0x10,"page"},{0x3c,"parent"}};
            if(twoD){foreach(var f in SpritePrivate)if(f.Field<=0x94||sprite)fields[f.Field]=f.Kind;fields[0xa0]="object-container";if(o.Class!="CObjectEmpty2D")fields[0xbc]="resource-node";}
            if(o.Class=="CObjectSprite3D")fields[0x104]="resource-node";
            var slots=Enumerable.Range(a,extent).Where(g.Relocations.Contains).Concat(fields.Keys.Select(f=>a+f).Where(g.Relocations.Contains)).Distinct().Order();
            var outgoing=slots.Select(s=>Reference(s,fields.GetValueOrDefault(s-a,"unclassified"))).ToArray();
            var incoming=Inbound(g,a,extent).OrderBy(r=>r.Slot).Select(r=>Reference(r.Slot,roles.GetValueOrDefault(r.Slot,"unclassified"))).ToArray();
            var privateSpans=new List<StructuralPrivateSpan>();
            void Span(int f,int length,string kind,bool typed){if(g.Ptr(a+f) is not int q)return;bool valid=q<=g.Size-length&&(!typed||GraphKind(g,q)==kind)&&!g.Relocations.Contains(q)&&(!typed?!g.Classes.ContainsKey(q):true);if(!valid){privateSpans.Add(new(a+f,q,length,kind,"unproved",0,0,0));return;}var refs=Inbound(g,q,length);int interior=Enumerable.Range(q+1,length-1).Count(g.Classes.ContainsKey),rel=RefSlots(g,q,length).Length;string ownership=interior!=0||rel!=0?"unproved":refs.Length==1&&refs[0]==(a+f,q)?"exclusive":"aliased";privateSpans.Add(new(a+f,q,length,kind,ownership,refs.Length,interior,rel));}
            Span(4,o.Name.Length+1,"name",false);if(twoD)foreach(var f in SpritePrivate.Where(f=>f.Field<=0x94||sprite))Span(f.Field,f.Size,f.Kind,true);
            objects.Add(new(a,o.Uid,o.Name,o.Class,o.Parent,children[a].Order().ToArray(),extent,complete,outgoing,incoming,privateSpans.ToArray(),byMembership[a].OrderBy(m=>m.Slot).ToArray()));
        }
        return new(Sha256,p.Sdf,p.Offset,p.Name,p.Version,g.Size,objects.ToArray(),issues.ToArray());
    }
}
