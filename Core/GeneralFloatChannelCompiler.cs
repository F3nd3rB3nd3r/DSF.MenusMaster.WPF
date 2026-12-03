namespace DSF.MenusMaster.Core;

public sealed record AuthoredFloatKey(float Frame,float Value);

public sealed partial class Package {
    // v0.48.0 journal path stays byte-identical. This version resolves a
    // same-class, same-channel donor anywhere in the same authenticated SDF.
    private SceneFloatDonor? FindGeneralFloatDonor(AdGraph g,int sdf,int targetScene,int obj,string objectClass,int channel){
        foreach(var p in Pages.Where(x=>x.Sdf==sdf&&x.Version==173)){
            foreach(int sc in PageScenes(g,p).Where(s=>s!=targetScene)){
                foreach(int member in GraphChain(g,g.Ptr(sc+64),12,16)){
                    int other=RequiredPtr(g,member+4);
                    if(GraphKind(g,other)!=objectClass||g.Ptr(other+12)!=g.Ptr(obj+12))continue;
                    if(!GraphChain(g,g.Ptr(member+8),20,24).Any(t=>g.Word(t+12)==channel&&g.Ptr(t+4).HasValue))continue;
                    try{
                        var plan=PlanGroupScene(g,sc,other);var t=plan.Tracks.SingleOrDefault(t=>g.Word(t.Track+12)==channel);
                        if(t==null||t.Animator==null||t.Holder==null||t.Keys.Length!=2)continue;
                        int h=t.Holder.Value,env=RequiredPtr(g,h+12);var k=t.Keys;
                        if(g.Word(env+16)!=1||g.Word(env+20)!=1||g.Word(env+24)!=1||k.Any(q=>g.Word(q+16)!=0||g.Word(q+20)!=2||Enumerable.Range(0,4).Any(i=>g.Word(q+28+4*i)!=0))||SceneFloat(g,h+16)!=SceneFloat(g,k[1]+12)-SceneFloat(g,k[0]+12)||SceneFloat(g,h+20)!=SceneFloat(g,k[0]+12))continue;
                        return new(plan.List.Node,t);
                    }catch(InvalidDataException){}
                }
            }
        }return null;
    }
    public byte[] CompileAuthorFloatChannelV481(int sdf,int page,string sceneName,int obj,string objectName,int channel,IReadOnlyList<AuthoredFloatKey> keys,bool convertConstant){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(channel is 0 or 1 or 34 or 35 or 58,"Unsupported authored channel");
        Need(keys.Count is >=2 and <=128&&keys.All(k=>float.IsFinite(k.Frame)&&float.IsFinite(k.Value)&&(channel==58?k.Value>=0&&k.Value<=1:Math.Abs(k.Value)<=32))&&keys.Zip(keys.Skip(1),(a,b)=>a.Frame<b.Frame).All(x=>x),"Invalid or unordered keys");
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var o=p.Objects.Single(x=>x.Offset==obj&&x.Name==objectName);
        Need(o.Class is "CObjectSprite" or "CObjectText" or "CObjectMesh2D" or "CObjectEmpty2D","Unsupported target class");Need(channel!=58||o.Class=="CObjectSprite","Alpha creation requires a sprite");
        var target=PlanSceneCreation(p,g);var matches=target.Scenes.Where(s=>string.Equals(g.Name(RequiredPtr(g,s)),sceneName,StringComparison.OrdinalIgnoreCase)).ToArray();Need(matches.Length==1&&g.Name(RequiredPtr(g,matches[0]))==sceneName&&sceneName!="Main","Unique non-Main target scene required");int sc=matches[0];
        Need(g.Word(sc+8)==0&&g.Word(sc+36)==0&&(g.Word(sc+60)&65535)==0,"Unsupported target scene flags");float first=(float)SceneFloat(g,sc+76),last=(float)SceneFloat(g,sc+80);Need(float.IsFinite(first)&&float.IsFinite(last)&&first>=0&&last>first&&keys[0].Frame>=first&&keys[^1].Frame<=last,"Keys outside scene frame range");
        var members=GraphChain(g,g.Ptr(sc+64),12,16);Need(members.Count==g.Word(sc+60)>>16&&members.Count<65535,"Scene membership count");AnimationTerminal(g,sc+64);var member=members.Where(q=>g.Ptr(q+4)==obj).ToArray();Need(member.Length<=1,"Repeated membership");
        int trackTail=-1;int? successor=null;var retired=new List<SpriteAlloc>();int[] oldTrackIds=Array.Empty<int>();int replaceIndex=-1;
        if(member.Length==1){
            var old=PlanGroupScene(g,sc,obj);oldTrackIds=old.Tracks.Select(q=>q.Track).ToArray();var existing=old.Tracks.Where(q=>g.Word(q.Track+12)==channel).ToArray();
            if(convertConstant){Need(existing.Length==1&&existing[0].Animator==null&&g.Word(existing[0].Track+16)==6,"Conversion requires one private constant float channel");var tr0=existing[0];replaceIndex=Array.IndexOf(oldTrackIds,tr0.Track);trackTail=replaceIndex==0?member[0]+8:oldTrackIds[replaceIndex-1]+20;successor=g.Ptr(tr0.Track+20);retired.AddRange(tr0.Alloc);}
            else{Need(existing.Length==0,"Channel already exists");trackTail=old.Tracks.Length==0?member[0]+8:old.Tracks[^1].Track+20;}
            AnimationTerminal(g,trackTail);
        }else{Need(!convertConstant,"No constant channel to convert");if(members.Count>0)AnimationTerminal(g,members[^1]+12);}
        var d=FindGeneralFloatDonor(g,sdf,sc,obj,o.Class,channel);Need(d!=null,"No compatible same-SDF class/channel template");var tr=d!.Track;int manager=tr.Manager!.Value,registry=target.Registry;
        Need(g.Ptr(registry)==manager&&g.Word(registry+8)==0,"Animator registry mismatch");var animators=GraphChain(g,g.Ptr(registry+4),4,20);var holders=GraphChain(g,g.Ptr(manager),8,24);Need(g.Word(manager+4)==holders.Count&&holders.Count<100000,"Holder registry count");int animTail=animators.Count==0?registry+4:animators[^1]+4,holderTail=holders.Count==0?manager:holders[^1]+8;AnimationTerminal(g,animTail);AnimationTerminal(g,holderTail);
        var b=new PageRebuild(this,g,sdf);if(member.Length==0){int nm=b.Allocate(b.Raw(d.Member,16));b.Pointer(nm+4,obj);b.Scalar(nm+8,0);b.Scalar(nm+12,0);b.Pointer(members.Count==0?sc+64:members[^1]+12,nm);b.Scalar(sc+60,(uint)(members.Count+1)<<16);trackTail=nm+8;}
        foreach(var a in retired)b.Retire(a.A,a.N);
        int donorEnv=RequiredPtr(g,tr.Holder!.Value+12);var alloc=tr.Alloc.Where(a=>!tr.Keys.Contains(a.A)).ToArray();var map=new Dictionary<int,int>();
        foreach(var a in alloc){int q=b.Allocate(b.Raw(a.A,a.N));map.Add(a.A,q);if(a.Typed)b.Type(q);}
        var nk=keys.Select(k=>{int q=b.Allocate(b.Raw(tr.Keys[0],44));b.Type(q);return q;}).ToArray();
        foreach(var a in alloc)foreach(int slot in RefSlots(g,a.A,a.N)){int f=slot-a.A,q=RequiredPtr(g,slot);if(a.A==tr.Track&&f==20||a.A==tr.Animator&&f==4||a.A==tr.Holder&&f==8){b.Scalar(map[a.A]+f,0);continue;}if(a.A==donorEnv&&f is 4 or 8)continue;Need(map.ContainsKey(q)||a.A==tr.Animator&&f==16&&q==g.Ptr(obj+12),"Unexpected external channel dependency");b.Pointer(map[a.A]+f,map.GetValueOrDefault(q,q));}
        int env=map[donorEnv];b.Pointer(env+4,nk[0]);b.Pointer(env+8,nk[^1]);b.Scalar(env+12,(uint)nk.Length);
        void Float(int a,float v)=>b.Scalar(a,unchecked((uint)BitConverter.SingleToInt32Bits(v)));
        for(int i=0;i<nk.Length;i++){int q=nk[i];if(i+1<nk.Length)b.Pointer(q+4,nk[i+1]);else b.Scalar(q+4,0);if(i>0)b.Pointer(q+8,nk[i-1]);else b.Scalar(q+8,0);Float(q+12,keys[i].Frame);Float(q+24,keys[i].Value);}
        int nt=map[tr.Track],na=map[tr.Animator!.Value],nh=map[tr.Holder!.Value];b.Pointer(trackTail,nt);if(successor.HasValue)b.Pointer(nt+20,successor.Value);b.Pointer(animTail,na);b.Pointer(holderTail,nh);b.Scalar(manager+4,(uint)(holders.Count+1));Float(nh+16,keys[^1].Frame-keys[0].Frame);Float(nh+20,keys[0].Frame);b.CheckRetired(retired);
        var result=b.Build();var check=Parse(result);var cg=new AdGraph(check,sdf);var tracks=PlanGroupScene(cg,sc,obj).Tracks;var proof=tracks.Single(x=>x.Track==nt);var expected=convertConstant?oldTrackIds.Select((v,i)=>i==replaceIndex?nt:v):oldTrackIds.Append(nt);
        Need(tracks.Select(x=>x.Track).SequenceEqual(expected)&&proof.Animator==na&&proof.Holder==nh&&proof.Keys.SequenceEqual(nk)&&GraphChain(cg,cg.Ptr(registry+4),4,20).SequenceEqual(animators.Append(na))&&GraphChain(cg,cg.Ptr(manager),8,24).SequenceEqual(holders.Append(nh)),"New float channel ownership mismatch");
        var after=check.ReadRenderScenes(sdf,page).Single(x=>x.Offset==sc).Tracks.Single(x=>x.Offset==nt);Need(after.Channel==channel&&after.Object==obj&&after.Keys.Count==keys.Count&&after.Keys.Zip(keys,(a,k)=>a.Frame==k.Frame&&a.Value==k.Value&&a.Shape==2).All(x=>x),"New float channel preview mismatch");return result;
    }
}
