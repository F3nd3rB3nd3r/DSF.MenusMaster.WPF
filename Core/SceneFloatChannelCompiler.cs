namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    private sealed record SceneFloatDonor(int Member,GroupTrack Track);
    private static SceneFloatDonor? FindSceneFloatDonor(AdGraph g,Page p,int scene,int obj,int channel){
        foreach(int sc in PageScenes(g,p).Where(s=>s!=scene)){
            try{
                if(!GraphChain(g,g.Ptr(sc+64),12,16).Any(q=>g.Ptr(q+4)==obj))continue;
                var plan=PlanGroupScene(g,sc,obj);var t=plan.Tracks.SingleOrDefault(t=>g.Word(t.Track+12)==channel);if(t==null||t.Animator==null||t.Holder==null||t.Keys.Length!=2)continue;
                int h=t.Holder.Value,env=RequiredPtr(g,h+12);var k=t.Keys;
                if(g.Word(env+16)!=1||g.Word(env+20)!=1||g.Word(env+24)!=1||k.Any(q=>g.Word(q+16)!=0||g.Word(q+20)!=2||Enumerable.Range(0,4).Any(i=>g.Word(q+28+4*i)!=0))||SceneFloat(g,h+16)!=SceneFloat(g,k[1]+12)-SceneFloat(g,k[0]+12)||SceneFloat(g,h+20)!=SceneFloat(g,k[0]+12))continue;
                return new(plan.List.Node,t);
            }catch(InvalidDataException){}
        }return null;
    }
    public byte[] CompileCreateFloatChannelV480(int sdf,int page,string sceneName,int obj,string objectName,int channel,float firstValue,float lastValue){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(channel is 0 or 1 or 34 or 35 or 58,"Unsupported authored channel");
        Need(new[]{firstValue,lastValue}.All(v=>float.IsFinite(v)&&(channel==58?v>=0&&v<=1:Math.Abs(v)<=32)),"Invalid channel values");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var o=p.Objects.Single(x=>x.Offset==obj&&x.Name==objectName);Need(o.Class is "CObjectSprite" or "CObjectText" or "CObjectMesh2D" or "CObjectEmpty2D","Unsupported target class");Need(channel!=58||o.Class=="CObjectSprite","Alpha creation requires a sprite");
        var t=PlanSceneCreation(p,g);var matches=t.Scenes.Where(s=>string.Equals(g.Name(RequiredPtr(g,s)),sceneName,StringComparison.OrdinalIgnoreCase)).ToArray();Need(matches.Length==1&&g.Name(RequiredPtr(g,matches[0]))==sceneName&&sceneName!="Main","Unique non-Main target scene required");int sc=matches[0];
        Need(g.Word(sc+8)==0&&g.Word(sc+36)==0&&(g.Word(sc+60)&65535)==0,"Unsupported target scene flags");float first=(float)SceneFloat(g,sc+76),last=(float)SceneFloat(g,sc+80);Need(float.IsFinite(first)&&float.IsFinite(last)&&first>=0&&last>first,"Invalid scene range");
        var members=GraphChain(g,g.Ptr(sc+64),12,16);Need(members.Count==g.Word(sc+60)>>16&&members.Count<65535,"Scene membership count");AnimationTerminal(g,sc+64);var member=members.Where(q=>g.Ptr(q+4)==obj).ToArray();Need(member.Length<=1,"Repeated membership");
        int trackTail=-1;if(member.Length==1){var old=PlanGroupScene(g,sc,obj);Need(old.Tracks.All(q=>g.Word(q.Track+12)!=channel),"Channel already exists");trackTail=old.Tracks.Length==0?member[0]+8:old.Tracks[^1].Track+20;AnimationTerminal(g,trackTail);}else if(members.Count>0)AnimationTerminal(g,members[^1]+12);
        var d=FindSceneFloatDonor(g,p,sc,obj,channel);Need(d!=null,"No compatible two-key linear template on this object");var tr=d!.Track;int manager=tr.Manager!.Value,registry=t.Registry;
        Need(g.Ptr(registry)==manager&&g.Word(registry+8)==0,"Animator registry mismatch");var animators=GraphChain(g,g.Ptr(registry+4),4,20);var holders=GraphChain(g,g.Ptr(manager),8,24);Need(g.Word(manager+4)==holders.Count&&holders.Count<100000,"Holder registry count");int animTail=animators.Count==0?registry+4:animators[^1]+4,holderTail=holders.Count==0?manager:holders[^1]+8;AnimationTerminal(g,animTail);AnimationTerminal(g,holderTail);
        var b=new PageRebuild(this,g,sdf);if(member.Length==0){int nm=b.Allocate(b.Raw(d.Member,16));b.Pointer(nm+4,obj);b.Scalar(nm+8,0);b.Scalar(nm+12,0);b.Pointer(members.Count==0?sc+64:members[^1]+12,nm);b.Scalar(sc+60,(uint)(members.Count+1)<<16);trackTail=nm+8;}
        var map=new Dictionary<int,int>();foreach(var a in tr.Alloc){int q=b.Allocate(b.Raw(a.A,a.N));map.Add(a.A,q);if(a.Typed)b.Type(q);}
        foreach(var a in tr.Alloc)foreach(int slot in RefSlots(g,a.A,a.N)){int f=slot-a.A,q=RequiredPtr(g,slot);if(a.A==tr.Track&&f==20||a.A==tr.Animator&&f==4||a.A==tr.Holder&&f==8){b.Scalar(map[a.A]+f,0);continue;}Need(map.ContainsKey(q)||a.A==tr.Animator&&f==16&&q==g.Ptr(obj+12),"Unexpected external channel dependency");b.Pointer(map[a.A]+f,map.GetValueOrDefault(q,q));}
        int nt=map[tr.Track],na=map[tr.Animator!.Value],nh=map[tr.Holder!.Value];b.Pointer(trackTail,nt);b.Pointer(animTail,na);b.Pointer(holderTail,nh);b.Scalar(manager+4,(uint)(holders.Count+1));
        void Float(int a,float v)=>b.Scalar(a,unchecked((uint)BitConverter.SingleToInt32Bits(v)));Float(nh+16,last-first);Float(nh+20,first);Float(map[tr.Keys[0]]+12,first);Float(map[tr.Keys[1]]+12,last);Float(map[tr.Keys[0]]+24,firstValue);Float(map[tr.Keys[1]]+24,lastValue);
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var proof=PlanGroupScene(cg,sc,obj).Tracks.Single(x=>x.Track==nt);Need(proof.Animator==na&&proof.Holder==nh&&proof.Keys.SequenceEqual(tr.Keys.Select(k=>map[k]))&&GraphChain(cg,cg.Ptr(registry+4),4,20).SequenceEqual(animators.Append(na))&&GraphChain(cg,cg.Ptr(manager),8,24).SequenceEqual(holders.Append(nh)),"New float channel ownership mismatch");
        var after=check.ReadRenderScenes(sdf,page).Single(x=>x.Offset==sc).Tracks.Single(x=>x.Offset==nt);Need(after.Channel==channel&&after.Object==obj&&after.Keys.Count==2&&after.Keys[0].Frame==first&&after.Keys[1].Frame==last&&after.Keys[0].Value==firstValue&&after.Keys[1].Value==lastValue,"New float channel preview mismatch");return result;
    }
}
