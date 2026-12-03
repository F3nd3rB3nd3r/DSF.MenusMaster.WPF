namespace DSF.MenusMaster.Core;

public sealed record AnimatedSubtreeTransferPlan(int Objects,int Controls,int Scenes,int Tracks,int Keys);
public sealed partial class Package {
    private sealed record AnimatedRootProfile(CrossPageProfile Visual,TransferControl[] Controls,int[] Scenes,int Tracks,int Keys);
    // Same AD block, static Main, private secondary scenes. A scene touching a
    // different root is protected; never truncate a native animation's effects.
    private AnimatedRootProfile PlanAnimatedRoot(int sdf,int page,int root,string name,int destination){
        var source=Pages.Single(p=>p.Sdf==sdf&&p.Offset==page&&p.Version==173);var target=Pages.Single(p=>p.Sdf==sdf&&p.Offset==destination&&p.Version==173);var g=new AdGraph(this,sdf);
        var ids=TransferMembers(source,ReadStructuralHierarchy(source,g).ToDictionary(n=>n.Object),root);
        var controls=PlanTransferControls(source,g,ids,true);var owners=controls.ToDictionary(c=>c.Visual,c=>c.Button+12);
        var visual=PlanCrossPageCopy(g,source,target,root,name,true,true,false,owners,true);
        _=PlanCopyDestination(g,source,true,true);var st=PlanSceneCreation(source,g);var dt=PlanSceneCreation(target,g);
        Need(st.Scenes.Length==st.Wrappers.Length&&dt.Scenes.Length==dt.Wrappers.Length,"Scene/wrapper alignment required");
        var scenes=st.Scenes.Skip(1).Where(sc=>GraphChain(g,g.Ptr(sc+64),12,16).Any(m=>ids.Contains(RequiredPtr(g,m+4)))).ToArray();
        Need(scenes.Length is >0 and <=64&&dt.Scenes.Length+scenes.Length<=65,"Requires bounded secondary animation memberships");
        var donor=Pages.Where(p=>p.Sdf==sdf&&p.Version==173).SelectMany(p=>SceneCreationDonors(p,g)).FirstOrDefault();Need(donor!=null,"No compatible scene shell profile");
        var names=new HashSet<string>(dt.Scenes.Concat(dt.Wrappers).Select(q=>g.Name(RequiredPtr(g,q))),StringComparer.OrdinalIgnoreCase);
        var sceneNames=new HashSet<string>(StringComparer.Ordinal);int tracks=0,keys=0;
        foreach(int sc in scenes){int i=Array.IndexOf(st.Scenes,sc),w=st.Wrappers[i],node=RequiredPtr(g,w+16);string sn=g.Name(RequiredPtr(g,sc));ValidateNewPageName(sn);Need(names.Add(sn)&&sceneNames.Add(sn),"Destination scene name collision");
            AnimationOwners(g,w,28,new[]{st.Array+4*i});
            Need(g.Name(RequiredPtr(g,w))==sn&&g.Ptr(node+24)==sc&&g.Ptr(node+28)==page&&g.Word(w+4)==PagePacked(sn)&&g.Word(sc+4)==PagePacked(sn),"Secondary playback order/name mismatch");
            Need(Enumerable.Range(0,76).Select(j=>4*j).Where(f=>f is not (0 or 4 or 12 or 20 or 24 or 40 or 60 or 64 or 76 or 80 or 288)).All(f=>g.Word(sc+f)==g.Word(donor!.Scene+f)),"Secondary scene scalar profile differs");
            Need(Enumerable.Range(0,7).Select(j=>4*j).Where(f=>f is not (0 or 4 or 8 or 16)).All(f=>g.Word(w+f)==g.Word(donor!.Wrapper+f))&&Enumerable.Range(0,9).Select(j=>4*j).Where(f=>f is not (24 or 28)).All(f=>g.Word(node+f)==g.Word(donor!.Node+f)),"Secondary wrapper scalar mismatch");
            double first=SceneFloat(g,sc+76),last=SceneFloat(g,sc+80);Need(double.IsFinite(first)&&double.IsFinite(last)&&first>=0&&last>first&&last<=100000,"Unsupported secondary scene bounds");
            foreach(int m in GraphChain(g,g.Ptr(sc+64),12,16)){int obj=RequiredPtr(g,m+4);Need(ids.Contains(obj),"Secondary scene has members outside selected subtree");foreach(var tr in PlanGroupScene(g,sc,obj).Tracks){Need(++tracks<=4096,"Secondary track bound");keys=checked(keys+tr.Keys.Length);if(tr.Animator.HasValue)Need(tr.Holder is int h&&g.Incoming[h].Count==2,"Shared secondary animation holder protected");}}
        }
        foreach(var c in controls)foreach(int e in GraphChain(g,g.Ptr(c.Button+16),16,24).Where(e=>g.Word(e+4)==3))Need(sceneNames.Contains(g.Name(RequiredPtr(g,e+20))),"Native animation depends on a scene outside selected subtree");
        return new(visual,controls,scenes,tracks,keys);
    }
    public AnimatedSubtreeTransferPlan InspectAnimatedSubtreeV560(int sdf,int page,int root,string name,int destination){var p=PlanAnimatedRoot(sdf,page,root,name,destination);return new(p.Visual.Members.Length,p.Controls.Length,p.Scenes.Length,p.Tracks,p.Keys);}
    public byte[] CompileAnimatedSubtreeV560(int sdf,int page,int root,string name,int destination,string newName){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=PlanAnimatedRoot(sdf,page,root,name,destination);var g=new AdGraph(this,sdf);var oldTarget=Pages.Single(x=>x.Sdf==sdf&&x.Offset==destination);var oldScenes=PageScenes(g,oldTarget).ToArray();
        var names=p.Visual.Members.Select((m,i)=>(m.Object.Offset,Name:i==0?newName:newName+"_"+i.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToDictionary(t=>t.Offset,t=>t.Name);
        byte[] bytes=CompileNativeSubtreeTransferCore(sdf,page,root,name,destination,newName,false,-1,true);Package current=Parse(bytes);current.journalVerified=true;current.journalButtonProofName=journalButtonProofName;
        void Apply(byte[] next){bytes=next;current=Parse(bytes);current.journalVerified=true;current.journalButtonProofName=journalButtonProofName;}
        var dp=current.Pages.Single(x=>x.Sdf==sdf&&x.Offset==destination);var map=p.Visual.Members.ToDictionary(m=>m.Object.Offset,m=>dp.Objects.Single(o=>o.Name==names[m.Object.Offset]&&o.Class==m.Object.Class).Offset);
        var created=new List<int>();foreach(int sc in p.Scenes){string sn=g.Name(RequiredPtr(g,sc));Apply(current.CompileCreateSceneV480(sdf,destination,sn,(float)SceneFloat(g,sc+76),(float)SceneFloat(g,sc+80)));var cg=new AdGraph(current,sdf);int ns=PageScenes(cg,current.Pages.Single(x=>x.Sdf==sdf&&x.Offset==destination)).Single(q=>cg.Name(RequiredPtr(cg,q))==sn);created.Add(ns);Apply(current.CopySecondaryMembersV502(sdf,page,destination,sc,ns,map));}
        foreach(var c in p.Controls){string buttonName=names[c.Visual]+"_Control";foreach(int ev in GraphChain(g,g.Ptr(c.Button+16),16,24).Where(e=>g.Word(e+4)==3)){int action=g.Int(ev+8);string sn=g.Name(RequiredPtr(g,ev+20));var button=current.ReadWorkspaceLogic(sdf,destination).Buttons.Single(b=>b.Name==buttonName);Apply(current.CompileBindButtonAnimationCore(sdf,destination,button.Offset,buttonName,action,sn,ev));var cg=new AdGraph(current,sdf);int ne=GraphChain(cg,cg.Ptr(button.Offset+16),16,24).Single(e=>cg.Word(e+4)==3&&cg.Int(e+8)==action);Need(Enumerable.Range(0,50).Select(i=>4*i).Where(f=>f is not (12 or 16 or 20 or 188)).All(f=>g.Word(ev+f)==cg.Word(ne+f)),"Animation event playback differs from source");}}
        var final=current.Pages.Single(x=>x.Sdf==sdf&&x.Offset==destination);var fg=new AdGraph(current,sdf);Need(PageScenes(fg,final).SequenceEqual(oldScenes.Concat(created)),"Destination scene order changed");_=current.PlanCopyDestination(fg,final,true,true);
        return bytes;
    }
}
