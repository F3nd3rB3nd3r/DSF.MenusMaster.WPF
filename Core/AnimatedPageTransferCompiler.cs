namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    // Secondary memberships are deferred only inside the whole-page transaction.
    // No intermediate static page is returned to the caller.
    public NativeSubtreeTransferPlan InspectPopulatedPageV502(int sdf,int page,int shell)=>InspectAnimatedPageCore(sdf,page,shell,false);
    private NativeSubtreeTransferPlan InspectAnimatedPageCore(int sdf,int page,int shell,bool logic){
        var plan=InspectPopulatedPageCore(sdf,page,shell,true,logic);var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var g=new AdGraph(this,sdf);var t=PlanSceneCreation(p,g);
        Need(t.Scenes.Length<=65&&t.Wrappers.Length==t.Scenes.Length,"Secondary scene/wrapper bound or mismatch");
        if(t.Scenes.Length==1)return plan;
        var donor=Pages.Where(x=>x.Sdf==sdf&&x.Version==173).SelectMany(x=>SceneCreationDonors(x,g)).FirstOrDefault();Need(donor!=null,"No compatible scene shell profile");
        var animators=new List<int>();int tracks=0;
        for(int i=1;i<t.Scenes.Length;i++){
            int sc=t.Scenes[i],w=t.Wrappers[i],node=RequiredPtr(g,w+16);string name=g.Name(RequiredPtr(g,sc));ValidateNewPageName(name);AnimationOwners(g,w,28,new[]{t.Array+4*i});
            Need(g.Name(RequiredPtr(g,w))==name&&g.Ptr(node+24)==sc&&g.Word(w+4)==PagePacked(name)&&g.Word(sc+4)==PagePacked(name),"Secondary playback order/name mismatch");
            // Require exactly the same non-membership scalar profile as the scene
            // factory. Never normalize a different native playback configuration.
            Need(Enumerable.Range(0,76).Select(j=>4*j).Where(f=>f is not (0 or 4 or 12 or 20 or 24 or 40 or 60 or 64 or 76 or 80 or 288)).All(f=>g.Word(sc+f)==g.Word(donor!.Scene+f)),"Secondary scene scalar profile differs");
            Need(Enumerable.Range(0,7).Select(j=>4*j).Where(f=>f is not (0 or 4 or 8 or 16)).All(f=>g.Word(w+f)==g.Word(donor!.Wrapper+f))&&Enumerable.Range(0,9).Select(j=>4*j).Where(f=>f is not (24 or 28)).All(f=>g.Word(node+f)==g.Word(donor!.Node+f)),"Secondary playback wrapper scalar mismatch");
            double first=SceneFloat(g,sc+76),last=SceneFloat(g,sc+80);Need(double.IsFinite(first)&&double.IsFinite(last)&&first>=0&&last>first&&last<=100000,"Unsupported secondary scene bounds");
            foreach(int member in GraphChain(g,g.Ptr(sc+64),12,16)){
                var mp=PlanGroupScene(g,sc,RequiredPtr(g,member+4));foreach(var tr in mp.Tracks){Need(++tracks<=4096,"Secondary track bound");if(tr.Animator is int a){Need(tr.Holder is int h&&g.Incoming[h].Count==2,"Shared secondary animation holder protected");animators.Add(a);}}
            }
        }
        Need(animators.SequenceEqual(GraphChain(g,g.Ptr(t.Registry+4),4,40)),"Secondary animator order differs from scene order");return plan;
    }
    public byte[] CompileDuplicatePageV502(int sdf,int page,int shell,string name)=>CompileDuplicatePageCore(sdf,page,shell,name,true);

    private byte[] CopySecondaryMembersV502(int sdf,int sourcePage,int destination,int sourceScene,int targetScene,IReadOnlyDictionary<int,int>? objectMap=null){
        var g=new AdGraph(this,sdf);var sp=Pages.Single(p=>p.Sdf==sdf&&p.Offset==sourcePage);var dp=Pages.Single(p=>p.Sdf==sdf&&p.Offset==destination);var target=PlanSceneCreation(dp,g);
        Need(target.Scenes.Contains(targetScene)&&g.Ptr(targetScene+64)==null&&g.Word(targetScene+60)==0,"Target scene not empty");
        var members=GraphChain(g,g.Ptr(sourceScene+64),12,16);if(members.Count==0)return (byte[])data.Clone();
        var plans=members.Select(m=>PlanGroupScene(g,sourceScene,RequiredPtr(g,m+4))).ToArray();int reg=target.Registry,manager=RequiredPtr(g,reg);var oldAnim=GraphChain(g,g.Ptr(reg+4),4,40);var oldHolders=GraphChain(g,g.Ptr(manager),8,24);Need(g.Word(manager+4)==oldHolders.Count,"Holder count mismatch");
        int animTail=oldAnim.Count==0?reg+4:oldAnim[^1]+4,holderTail=oldHolders.Count==0?manager:oldHolders[^1]+8,memberTail=targetScene+64;var b=new PageRebuild(this,g,sdf);var newAnim=new List<int>();var newHolders=new List<int>();var copies=new List<(int Obj,GroupScenePlan Plan,int Member,Dictionary<int,int>[] Maps)>();
        foreach(var plan in plans){int obj=RequiredPtr(g,plan.List.Node+4);var oldObj=sp.Objects.Single(o=>o.Offset==obj);var newObj=dp.Objects.Single(o=>o.Class==oldObj.Class&&(objectMap==null?o.Name==oldObj.Name:o.Offset==objectMap[obj]));int m=b.Allocate(b.Raw(plan.List.Node,16));b.Pointer(m+4,newObj.Offset);b.Scalar(m+8,0);b.Scalar(m+12,0);b.Pointer(memberTail,m);memberTail=m+12;int trackTail=m+8;var maps=new List<Dictionary<int,int>>();
            foreach(var tr in plan.Tracks){var map=new Dictionary<int,int>();foreach(var a in tr.Alloc){int q=b.Allocate(b.Raw(a.A,a.N));map.Add(a.A,q);if(a.Typed)b.Type(q);}
                foreach(var a in tr.Alloc)foreach(int slot in RefSlots(g,a.A,a.N)){int f=slot-a.A,q=RequiredPtr(g,slot);if(a.A==tr.Track&&f==20||a.A==tr.Animator&&f==4||a.A==tr.Holder&&f==8){b.Scalar(map[a.A]+f,0);continue;}Need(map.ContainsKey(q)||a.A==tr.Animator&&f==16&&q==g.Ptr(dp.Offset+0xb8),"Unexpected secondary track dependency");b.Pointer(map[a.A]+f,map.GetValueOrDefault(q,q));}
                b.Pointer(trackTail,map[tr.Track]);trackTail=map[tr.Track]+20;maps.Add(map);
                if(tr.Animator is int a0&&tr.Holder is int h){Need(tr.Manager==manager&&g.Incoming[h].Count==2,"Shared or foreign animation holder protected");int na=map[a0],nh=map[h];b.Pointer(animTail,na);animTail=na+4;newAnim.Add(na);b.Pointer(holderTail,nh);holderTail=nh+8;newHolders.Add(nh);}
            }copies.Add((newObj.Offset,plan,m,maps.ToArray()));
        }
        b.Scalar(targetScene+60,(uint)members.Count<<16);if(newHolders.Count>0)b.Scalar(manager+4,(uint)(oldHolders.Count+newHolders.Count));var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);
        Need(GraphChain(cg,cg.Ptr(targetScene+64),12,16).SequenceEqual(copies.Select(c=>c.Member))&&GraphChain(cg,cg.Ptr(reg+4),4,40).SequenceEqual(oldAnim.Concat(newAnim))&&GraphChain(cg,cg.Ptr(manager),8,24).SequenceEqual(oldHolders.Concat(newHolders))&&cg.Word(manager+4)==oldHolders.Count+newHolders.Count,"Secondary registration mismatch");
        foreach(var c in copies){var cp=PlanGroupScene(cg,targetScene,c.Obj);Need(cp.List.Node==c.Member&&cp.Tracks.Length==c.Plan.Tracks.Length,"Secondary member mismatch");for(int i=0;i<cp.Tracks.Length;i++){var tr=c.Plan.Tracks[i];var map=c.Maps[i];var nt=cp.Tracks[i];Need(nt.Track==map[tr.Track]&&nt.Alloc.Count==tr.Alloc.Count&&nt.Keys.SequenceEqual(tr.Keys.Select(k=>map[k])),"Secondary track identity mismatch");foreach(var a in tr.Alloc)for(int f=0;f<a.N;f+=4){if(a.A==tr.Track&&f==20||a.A==tr.Animator&&f==4||a.A==tr.Holder&&f==8)continue;int? q=g.Ptr(a.A+f);Need(q.HasValue?cg.Ptr(map[a.A]+f)==map.GetValueOrDefault(q.Value,q.Value):!cg.Relocations.Contains(map[a.A]+f)&&cg.Word(map[a.A]+f)==g.Word(a.A+f),"Secondary track data mismatch");}}}
        return result;
    }
    private byte[] CompleteAnimatedPageTransfer(int sdf,int page,int dest,Package current,byte[] bytes){
        var g=new AdGraph(this,sdf);var source=Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var scenes=PageScenes(g,source);void Apply(byte[] next){bytes=next;current=Parse(bytes);current.journalVerified=true;current.journalButtonProofName=journalButtonProofName;}
        foreach(int sc in scenes.Skip(1)){string n=g.Name(RequiredPtr(g,sc));Apply(current.CompileCreateSceneV480(sdf,dest,n,(float)SceneFloat(g,sc+76),(float)SceneFloat(g,sc+80)));var cg=new AdGraph(current,sdf);int ns=PageScenes(cg,current.Pages.Single(p=>p.Sdf==sdf&&p.Offset==dest)).Single(q=>cg.Name(RequiredPtr(cg,q))==n);if(g.Ptr(sc+64).HasValue)Apply(current.CopySecondaryMembersV502(sdf,page,dest,sc,ns));}
        foreach(var r in RegisteredButtons(source,g)){string name=g.Name(RequiredPtr(g,r.Button+4));foreach(int ev in GraphChain(g,g.Ptr(r.Button+16),16,24).Where(e=>g.Word(e+4)==3)){int action=g.Int(ev+8);string sn=g.Name(RequiredPtr(g,ev+20));var button=current.ReadWorkspaceLogic(sdf,dest).Buttons.Single(b=>b.Name==name);Apply(current.CompileBindButtonAnimationCore(sdf,dest,button.Offset,name,action,sn,ev));var cg=new AdGraph(current,sdf);int e2=GraphChain(cg,cg.Ptr(button.Offset+16),16,24).Single(e=>cg.Word(e+4)==3&&cg.Int(e+8)==action);Need(Enumerable.Range(0,50).Select(i=>4*i).Where(f=>f is not (12 or 16 or 20 or 188)).All(f=>g.Word(ev+f)==cg.Word(e2+f)),"Animation event playback differs from source");}}
        var final=current.Pages.Single(p=>p.Sdf==sdf&&p.Offset==dest);var fg=new AdGraph(current,sdf);_=current.PlanCopyDestination(fg,final,true,true);Need(PageScenes(fg,final).Select(q=>fg.Name(RequiredPtr(fg,q))).SequenceEqual(scenes.Select(q=>g.Name(RequiredPtr(g,q)))),"Secondary scene order mismatch");
        return bytes;
    }
}
