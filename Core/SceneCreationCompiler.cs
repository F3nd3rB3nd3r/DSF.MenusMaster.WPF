using System.Text;

namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    private sealed record SceneCreationTarget(int List,int Container,int Registry,int Array,int[] Scenes,int[] Wrappers);
    private sealed record SceneCreationDonor(int Scene,int Wrapper,int Node);
    private SceneCreationTarget PlanSceneCreation(Page p,AdGraph g){
        int list=RequiredPtr(g,p.Offset+0xc4),container=RequiredPtr(g,p.Offset+0xac),registry=RequiredPtr(g,p.Offset+0xc0),ar=RequiredPtr(g,p.Offset+0xb4),n=g.Int(p.Offset+0x5c);
        Need(n is >0 and <10000&&g.Ptr(list+8)==p.Offset,"Unsupported scene wrapper array");
        AnimationShape(g,ar,checked(4*n),null,Enumerable.Range(0,n).Select(i=>4*i));AnimationOwners(g,ar,4*n,new[]{p.Offset+0xb4});
        var scenes=PageScenes(g,p).ToArray();Need(scenes.Length is >0 and <65535,"Unsupported scene list extent");
        for(int i=0;i<scenes.Length;i++){int q=scenes[i];Need(g.Ptr(q+0x14)==container&&g.Ptr(q+0x18)==registry&&g.Word(q+0x120)==((uint)i<<16),"Scene index or registration mismatch");}
        Need(g.Word(scenes[^1]+0x28)==0&&!g.Relocations.Contains(scenes[^1]+0x28),"Unsupported scene tail");
        var wrappers=Enumerable.Range(0,n).Select(i=>RequiredPtr(g,ar+4*i)).ToArray();Need(wrappers.Distinct().Count()==n&&wrappers.All(w=>g.Ptr(w+8)==p.Offset),"Wrapper ownership mismatch");
        return new(list,container,registry,ar,scenes,wrappers);
    }
    private static bool EmptySceneScalars(AdGraph g,int sc){
        // All 14 strict original donors share this scalar profile. Names, links,
        // frame bounds and registration index are separately reconstructed.
        for(int f=0;f<304;f+=4){if(f is 0 or 4 or 12 or 20 or 24 or 40 or 76 or 80 or 288)continue;uint expected=f switch{28=>6386558u,32=>1u,84=>1106247680u,92 or 164 or 172 or 176=>uint.MaxValue,116=>925353388u,120 or 192=>1065353216u,124 or 128 or 132 or 136 or 140 or 144 or 148 or 180 or 184 or 196 or 200 or 204 or 208 or 212 or 216 or 220=>3374503792u,292=>3212836864u,_=>0u};if(g.Word(sc+f)!=expected)return false;}return true;
    }
    private IEnumerable<SceneCreationDonor> SceneCreationDonors(Page p,AdGraph g){
        SceneCreationTarget target;try{target=PlanSceneCreation(p,g);}catch(InvalidDataException){yield break;}
        foreach(int w in target.Wrappers){SceneCreationDonor? donor=null;try{
            int q=RequiredPtr(g,w+16),sc=RequiredPtr(g,q+24);string nm=g.Name(RequiredPtr(g,w));
            AnimationShape(g,w,28,null,new[]{0,8,16});AnimationShape(g,q,36,null,new[]{24,28});AnimationOwners(g,q,36,new[]{w+16});
            Need(g.Word(w+12)==0&&g.Word(w+20)==5&&g.Word(w+24)==0&&g.Ptr(q+28)==p.Offset&&g.Word(q+32)==0&&Enumerable.Range(0,6).Select(i=>g.Word(q+4*i)).SequenceEqual(new uint[]{0,0,3374503792,3374503792,1114636288,0}),"Unsupported playback wrapper");
            Need(target.Scenes.Contains(sc)&&nm!="Main"&&nm==g.Name(RequiredPtr(g,sc)),"Donor scene identity");
            AnimationShape(g,sc,304,null,new[]{0,12,20,24}.Concat(g.Ptr(sc+40).HasValue?new[]{40}:Array.Empty<int>()));
            Need(EmptySceneScalars(g,sc)&&g.Word(sc+4)==PagePacked(nm)&&g.Word(w+4)==g.Word(sc+4),"Unsupported non-Main empty scene");
            donor=new(sc,w,q);
        }catch(InvalidDataException){}if(donor!=null)yield return donor;}
    }
    public byte[] CompileCreateSceneV480(int sdf,int page,string name,float first,float last){
        Need(CanCompile,"Authenticated original or replay-verified session required");ValidateNewPageName(name);Need(float.IsFinite(first)&&float.IsFinite(last)&&first>=0&&last>first&&last<=100000,"Invalid scene frame range");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var t=PlanSceneCreation(p,g);
        Need(!t.Scenes.Concat(t.Wrappers).Any(x=>string.Equals(g.Name(RequiredPtr(g,x)),name,StringComparison.OrdinalIgnoreCase)),"Duplicate scene or wrapper name");
        var d=Pages.Where(x=>x.Sdf==sdf&&x.Version==173).SelectMany(x=>SceneCreationDonors(x,g)).FirstOrDefault();Need(d!=null,"No compatible same-SDF scene template");
        var b=new PageRebuild(this,g,sdf);int ns=b.Allocate(b.Raw(d!.Scene,304)),sn=b.Allocate(Encoding.ASCII.GetBytes(name+"\0")),nw=b.Allocate(b.Raw(d.Wrapper,28)),wn=b.Allocate(Encoding.ASCII.GetBytes(name+"\0")),nq=b.Allocate(b.Raw(d.Node,36)),na=b.Allocate(new byte[4*(t.Wrappers.Length+1)]);
        b.Pointer(ns,sn);b.Scalar(ns+4,PagePacked(name));b.Pointer(ns+12,t.List);b.Pointer(ns+20,t.Container);b.Pointer(ns+24,t.Registry);b.Scalar(ns+40,0);b.Scalar(ns+76,unchecked((uint)BitConverter.SingleToInt32Bits(first)));b.Scalar(ns+80,unchecked((uint)BitConverter.SingleToInt32Bits(last)));b.Scalar(ns+288,(uint)t.Scenes.Length<<16);b.Pointer(t.Scenes[^1]+40,ns);
        b.Pointer(nw,wn);b.Scalar(nw+4,PagePacked(name));b.Pointer(nw+8,page);b.Pointer(nw+16,nq);b.Pointer(nq+24,ns);b.Pointer(nq+28,page);
        b.Retire(t.Array,4*t.Wrappers.Length);var ws=t.Wrappers.Append(nw).ToArray();for(int i=0;i<ws.Length;i++)b.Pointer(na+4*i,ws[i]);b.Pointer(page+0xb4,na);b.Scalar(page+0x5c,(uint)ws.Length);b.CheckRetired(new[]{new SpriteAlloc(t.Array,4*t.Wrappers.Length,false)});
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var ct=check.PlanSceneCreation(cp,cg);Need(ct.Scenes.SequenceEqual(t.Scenes.Append(ns))&&ct.Wrappers.SequenceEqual(ws)&&check.SceneCreationDonors(cp,cg).Any(x=>x.Scene==ns&&x.Wrapper==nw&&x.Node==nq),"Scene reconstruction identity mismatch");
        var scene=check.ReadRenderScenes(sdf,page).Single(x=>x.Offset==ns);Need(scene.Name==name&&scene.First==first&&scene.Last==last&&scene.Members.Count==0&&scene.Tracks.Count==0&&UniqueSceneTarget(cp,cg,1,name)&&UniqueSceneTarget(cp,cg,2,name),"New scene preview or callback identity mismatch");return result;
    }
}
