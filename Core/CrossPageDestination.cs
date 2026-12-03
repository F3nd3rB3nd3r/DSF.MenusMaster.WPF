namespace DSF.MenusMaster.Core;

public sealed record CrossPageDestinationInfo(int Sdf,int Page,string Name,int Objects,int TextObjects,bool Eligible,string? Rejection,int FloatTracks=0,double FirstFrame=0,double LastFrame=0);
public sealed partial class Package {
    // One graph per block; callers can present only verified destinations and
    // still require the source-specific compatibility check on confirmation.
    public CrossPageDestinationInfo[] InspectCrossPageDestinations(int sdf,int source){
        var g=new AdGraph(this,sdf);return Pages.Where(p=>p.Sdf==sdf&&p.Offset!=source&&p.Version==173).Select(p=>{
            try{var plan=PlanCopyDestination(g,p);return new CrossPageDestinationInfo(sdf,p.Offset,p.Name,p.Objects.Count,plan.TextObjects.Length,true,null,plan.Animators.Length,SceneFloat(g,plan.Scene+0x4c),SceneFloat(g,plan.Scene+0x50));}
            catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException){return new CrossPageDestinationInfo(sdf,p.Offset,p.Name,p.Objects.Count,p.Objects.Count(o=>o.Class=="CObjectText"),false,e.Message);}
        }).ToArray();
    }
    // Bounded populated destination: one leading Main scene (additional verified
    // scenes for the v0.49.2 toolbox only), bounded registered controls or no buttons,
    // ordinary 2D objects and the audited empty-shell container layout. Never
    // infer a terminal slot from a count alone; check the complete chain.
    private sealed record CopyDestination(int Menu,int Container,int Scene,int Saved,int Index,
        Dictionary<(string Group,uint Key),int> RenderTargets,Dictionary<int,SpriteIndex> Indexes,
        int TextArray,int TextPrefix,int[] TextObjects,int Registry,int Manager,int[] Animators);
    // A copy does not splice the source chain. Terminal roots and render
    // nodes are safe if their exact owner set and null link are proven.
    private static SpriteList ReadCopySourceList(AdGraph g,int head,int obj,string kind,int? tail){
        var nodes=GraphChain(g,g.Ptr(head),4,16);var matches=nodes.Where(n=>g.Ptr(n+8)==obj).ToArray();Need(matches.Length==1,"Missing/repeated copy source membership");int q=matches[0],i=nodes.IndexOf(q),prev=i==0?head:nodes[i-1]+4;bool last=i==nodes.Count-1;
        AnimationShape(g,q,16,kind,last?new[]{8}:new[]{4,8});AnimationOwners(g,q,16,last&&tail.HasValue?new[]{prev,tail.Value}:new[]{prev});AnimationTerminal(g,q+4);if(tail.HasValue)Need(g.Ptr(tail.Value)==nodes[^1],"Copy source render tail mismatch");return new(head,4,16,8,q,prev,nodes,kind);
    }
    private static List<int> ReadValidatedRenderSubgroup(AdGraph g,int sub){
        // The terminal reference is owned by both its predecessor and the subgroup tail.
        AnimationTerminal(g,sub+4);var nodes=GraphChain(g,g.Ptr(sub+4),4,16);int prev=sub+4;
        for(int i=0;i<nodes.Count;i++){int q=nodes[i];bool last=i==nodes.Count-1;AnimationShape(g,q,16,"CObjectList::CNodeRef",last?new[]{8}:new[]{4,8});AnimationOwners(g,q,16,last?new[]{prev,sub+12}:new[]{prev});AnimationTerminal(g,q+4);prev=q+4;}
        Need(nodes.Count==0?g.Ptr(sub+12)==null&&g.Word(sub+12)==0:g.Ptr(sub+12)==nodes[^1],"Destination render tail");return nodes;
    }
    private CopyDestination PlanCopyDestination(AdGraph g,Page p,bool toolbox=false,bool multiScene=false){
        int menu=RequiredPtr(g,p.Offset+0xb8),cont=RequiredPtr(g,p.Offset+0xac),saved=RequiredPtr(g,p.Offset+0x11c),ix=RequiredPtr(g,cont+0x14);
        var scenes=PageScenes(g,p);Need(scenes.Count>0&&(multiScene||scenes.Count==1)&&g.Name(RequiredPtr(g,scenes[0]))=="Main"&&scenes.Count(q=>g.Name(RequiredPtr(g,q))=="Main")==1,"Destination requires unique leading Main scene");int scene=scenes[0];
        Need(!multiScene||toolbox,"Multi-scene profile is reserved for toolbox placement");
        if(scenes.Count>1){
            var registration=PlanSceneCreation(p,g);
            Need(registration.Scenes.SequenceEqual(scenes),"Destination scene registration mismatch");
            var names=scenes.Select(q=>g.Name(RequiredPtr(g,q))).ToArray();Need(names.Distinct(StringComparer.OrdinalIgnoreCase).Count()==names.Length,"Duplicate scene name");
            for(int i=1;i<scenes.Count;i++){
                int q=scenes[i];var wrappers=registration.Wrappers.Where(w=>g.Name(RequiredPtr(g,w))==names[i]).ToArray();Need(wrappers.Length==1,"Secondary scene requires one named playback wrapper");int w=wrappers[0],node=RequiredPtr(g,w+16);
                AnimationShape(g,w,28,null,new[]{0,8,16});AnimationShape(g,node,36,null,new[]{24,28});AnimationOwners(g,node,36,new[]{w+16});
                Need(g.Ptr(node+24)==q&&g.Ptr(node+28)==p.Offset&&g.Word(w+20)==5&&g.Word(w+12)==0&&g.Word(w+24)==0,"Secondary playback wrapper profile");
                AnimationOwners(g,q,304,new[]{scenes[i-1]+0x28,node+24});
                AnimationShape(g,q,304,null,new[]{0,12,20,24}.Concat(new[]{0x28,0x40}.Where(f=>g.Ptr(q+f).HasValue)));
                Need(g.Ptr(q+12)==registration.List&&(g.Word(q+0x3c)&65535)==0,"Secondary scene owner or member flags");
            }
        }
        if(p.Objects.Count==0){Need(scenes.Count==1,"Empty multi-scene destination not supported");PlanEmptyPage(g,p);}
        else {
            Need(p.Objects.Count<=4096&&p.Objects.All(o=>o.Class is "CObjectSprite" or "CObjectMesh2D" or "CObjectEmpty2D" or "CObjectText"),"Unsupported destination object classes/count");
            Need(GraphKind(g,menu)=="CMenu"&&g.Ptr(scene+0x14)==cont&&g.Ptr(scene+0x18)==g.Ptr(p.Offset+0xc0)&&g.Ptr(saved+4)==p.Offset&&SingleOwner(g,saved,8,p.Offset+0x11c),"Destination container owner mismatch");
            ValidateCopyInput(p,g,toolbox);
            Need(g.Word(cont+8)==p.Objects.Count&&g.Word(cont+0xc)==0&&g.Word(cont+0x10)==0&&g.Word(cont+0x18)==0x101&&(multiScene||g.Word(scene+0x28)==0)&&(g.Word(scene+0x3c)&65535)==0,"Destination container scalar profile");
            
            Need(p.Objects.All(o=>g.Ptr(o.Offset+0xc)==menu&&g.Ptr(o.Offset+0x10)==p.Offset&&g.Ptr(o.Offset+0xa0)==cont),"Destination object ownership");
            AnimationOwners(g,cont,40,new[]{p.Offset+0xac}.Concat(scenes.Select(q=>q+0x14)).Concat(p.Objects.Select(o=>o.Offset+0xa0)));
            ReadStructuralHierarchy(p,g);
        }
        int state=RequiredPtr(g,RequiredPtr(g,RequiredPtr(g,p.Offset+0xb4))+0x10);
        Need(g.Ptr(state+0x18)==scene&&g.Ptr(state+0x1c)==p.Offset,"Destination scene state ownership");
        AnimationOwners(g,scene,304,new[]{RequiredPtr(g,p.Offset+0xc4)+0xc,state+0x18});
        AnimationShape(g,scene,304,null,new[]{0,12,20,24}.Concat(new[]{0x28,0x40}.Where(f=>g.Ptr(scene+f).HasValue)));
        AnimationShape(g,cont,40,null,new[]{4,20,28}.Concat(g.Ptr(cont).HasValue?new[]{0}:Array.Empty<int>()));
        AnimationShape(g,saved,8,null,g.Ptr(saved).HasValue?new[]{0,4}:new[]{4});
        var ids=p.Objects.Select(o=>o.Offset).ToHashSet();var uids=p.Objects.ToDictionary(o=>o.Offset,o=>o.Uid);
        List<int> Chain(int head,int link,int n,int field,string? kind,bool track=false){
            AnimationTerminal(g,head);var nodes=GraphChain(g,g.Ptr(head),link,n);int prev=head;
            foreach(int q in nodes){AnimationOwners(g,q,n,new[]{prev});AnimationShape(g,q,n,kind,new[]{field}.Concat(g.Ptr(q+link).HasValue?new[]{link}:Array.Empty<int>()).Concat(track&&g.Ptr(q+8).HasValue?new[]{8}:Array.Empty<int>()));AnimationTerminal(g,q+link);if(track)AnimationTerminal(g,q+8);prev=q+link;}
            return nodes;
        }
        var indexes=new Dictionary<int,SpriteIndex>();
        void Index(int h,int owner,IEnumerable<uint> expected,bool relocated){
            Need(SingleOwner(g,h,32,owner)&&GraphKind(g,h)==null&&g.Word(h)==3&&g.Word(h+4)==uint.MaxValue&&g.Word(h+12)==0&&g.Word(h+24)==1&&g.Word(h+28)==1,"Destination index header profile");
            Need(Enumerable.Range(h+1,31).All(q=>!g.Classes.ContainsKey(q)),"Destination index interior class");var wanted=expected.Order().ToArray();int count=g.Int(h+20);Need(count==wanted.Length&&g.Int(h+16)==count,"Destination index count");
            if(count==0){Need(g.Word(h+8)==0&&RefSlots(g,h,32).Length==0,"Nonempty destination index pointer");indexes.Add(h,new(h,-1,0,new(),relocated));return;}
            int ar=RequiredPtr(g,h+8);Need(RefSlots(g,h,32).SequenceEqual(new[]{h+8})&&SingleOwner(g,ar,checked(count*8),h+8)&&Enumerable.Range(ar,count*8).All(q=>!g.Classes.ContainsKey(q)),"Destination index owner");
            var rows=Enumerable.Range(0,count).Select(i=>(Key:g.Word(ar+8*i),Value:g.Word(ar+8*i+4))).ToList();Need(rows.Zip(rows.Skip(1),(a,b)=>a.Key<b.Key).All(v=>v)&&RefSlots(g,ar,count*8).SequenceEqual(relocated?Enumerable.Range(0,count).Select(i=>ar+8*i+4):Enumerable.Empty<int>()),"Destination index order/relocations");
            Need(rows.Select(r=>relocated?r.Value:r.Key).Order().SequenceEqual(wanted)&&(relocated?rows.All(r=>SpriteNameHash(g.Name(RequiredPtr(g,checked((int)r.Value)+4)))==r.Key):rows.All(r=>r.Value==0)),"Destination index membership");indexes.Add(h,new(h,ar,count,rows,relocated));
        }
        var roots=Chain(cont,4,16,8,"CObjectList::CNode");Need(roots.Select(q=>RequiredPtr(g,q+8)).Order().SequenceEqual(p.Objects.Where(o=>o.Parent==null).Select(o=>o.Offset).Order()),"Destination root membership");Index(ix,cont+0x14,ids.Select(q=>(uint)q),true);
        var render=new Dictionary<(string,uint),int>();int groupOwner=cont+4;var rendered=new Dictionary<string,List<int>>(StringComparer.Ordinal);
        foreach(int group in GraphChain(g,g.Ptr(cont+4),12,16)){
            Need(SingleOwner(g,group,16,groupOwner)&&GraphKind(g,group)==null,"Destination render group owner");AnimationShape(g,group,16,null,new[]{0,8}.Concat(g.Ptr(group+12).HasValue?new[]{12}:Array.Empty<int>()));AnimationTerminal(g,group+12);groupOwner=group+12;string gn=g.Name(RequiredPtr(g,group));Need((gn is "M" or "D")&&!rendered.ContainsKey(gn),"Destination render group name");var groupObjects=new List<int>();rendered.Add(gn,groupObjects);int subOwner=group+8;
            foreach(int sub in GraphChain(g,g.Ptr(group+8),24,28)){
                Need(SingleOwner(g,sub,28,subOwner)&&GraphKind(g,sub)==null&&g.Word(sub+20)==1,"Destination render subgroup owner");AnimationShape(g,sub,28,null,new[]{16}.Concat(g.Ptr(sub+4).HasValue?new[]{4,12}:Array.Empty<int>()).Concat(g.Ptr(sub+24).HasValue?new[]{24}:Array.Empty<int>()));AnimationTerminal(g,sub+24);subOwner=sub+24;Need(render.TryAdd((gn,g.Word(sub)),sub),"Duplicate destination render subgroup");
                var targets=ReadValidatedRenderSubgroup(g,sub).Select(q=>RequiredPtr(g,q+8)).ToArray();Need(targets.All(ids.Contains),"Foreign destination render member");groupObjects.AddRange(targets);Index(RequiredPtr(g,sub+16),sub+16,targets.Select(q=>uids[q]),false);
            }
        }
        Need(rendered.Count==2&&rendered.Values.All(v=>v.Order().SequenceEqual(ids.Order())),"Destination M/D membership mismatch");
        int registry=RequiredPtr(g,scene+0x18),manager=RequiredPtr(g,menu+0x4c);Need(g.Ptr(registry)==manager&&g.Word(registry+8)==0,"Destination animator registry profile");AnimationShape(g,registry,12,null,new[]{0}.Concat(g.Ptr(registry+4).HasValue?new[]{4}:Array.Empty<int>()));AnimationTerminal(g,registry+4);AnimationOwners(g,registry,12,new[]{p.Offset+0xc0}.Concat(scenes.Select(q=>q+0x18)));
        var sceneTracks=scenes.SelectMany(sc=>{var sceneNodes=Chain(sc+0x40,12,16,4,null,true);var sceneObjects=sceneNodes.Select(q=>RequiredPtr(g,q+4)).ToArray();Need(g.Word(sc+0x3c)>>16==sceneNodes.Count&&sceneObjects.Distinct().Count()==sceneObjects.Length&&sceneObjects.All(ids.Contains),"Destination scene membership");return sceneObjects.SelectMany(q=>PlanGroupScene(g,sc,q).Tracks);}).ToArray();var registeredAnimators=GraphChain(g,g.Ptr(registry+4),4,40).ToArray();var expectedAnimators=sceneTracks.Where(t=>t.Animator.HasValue).Select(t=>t.Animator!.Value).ToArray();Need(registeredAnimators.Order().SequenceEqual(expectedAnimators.Order())&&expectedAnimators.Distinct().Count()==expectedAnimators.Length,"Destination animator registry membership");
        var savedNodes=Chain(saved,4,8,0,null);var records=savedNodes.Select(q=>RequiredPtr(g,q)).ToArray();Need(records.Select(r=>RequiredPtr(g,r+8)).Order().SequenceEqual(ids.Order()),"Destination saved membership");
        for(int i=0;i<records.Length;i++){int r=records[i];Need(SingleOwner(g,r,12,savedNodes[i])&&GraphKind(g,r)==null&&RefSlots(g,r,12).SequenceEqual(new[]{r,r+8}),"Destination saved record profile");}
        var texts=p.Objects.Where(o=>o.Class=="CObjectText").Select(o=>o.Offset).ToArray();int ta=RequiredPtr(g,cont+0x1c),prefix=(int)(g.Word(cont+0x20)&65535);int[] registered;
        if(texts.Length==0){Need(prefix==1&&g.Word(cont+0x20)==1&&SingleOwner(g,ta,4,cont+0x1c)&&g.Word(ta)==0&&RefSlots(g,ta,4).Length==0&&!g.Classes.ContainsKey(ta),"Destination empty text registry");registered=Array.Empty<int>();}
        else {var tr=ReadGroupTextRegistry(g,p,cont,texts[0]);registered=tr.Objects;Need(tr.Prefix==1,"Destination text prefix unsupported");}
        return new(menu,cont,scene,saved,ix,render,indexes,ta,prefix,registered,registry,manager,registeredAnimators);
    }
}
