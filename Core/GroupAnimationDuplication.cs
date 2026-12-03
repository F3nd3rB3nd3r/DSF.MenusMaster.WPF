namespace DSF.MenusMaster.Core;

public sealed record GroupAnimationSummary(int ConstantTracks,int FloatTracks,int Keyframes,int SharedSourceHolders);
public sealed partial class Package {
    private sealed record GroupTrack(int Track,int? Animator,int? Holder,int? Manager,int? Registry,List<SpriteAlloc> Alloc,int[] Keys);
    private sealed record GroupScenePlan(int Scene,SpriteList List,GroupTrack[] Tracks);
    private static void AnimationShape(AdGraph g,int a,int n,string? kind,IEnumerable<int> slots){
        Need(a%4==0&&GraphKind(g,a)==kind&&RefSlots(g,a,n).Select(q=>q-a).SequenceEqual(slots.Order())&&Enumerable.Range(a+1,n-1).All(q=>!g.Classes.ContainsKey(q)),"Unsupported animation allocation shape");
    }
    private static void AnimationOwners(AdGraph g,int a,int n,IEnumerable<int> slots){
        var incoming=Inbound(g,a,n);Need(incoming.All(q=>q.Target==a)&&incoming.Select(q=>q.Slot).Order().SequenceEqual(slots.Order()),"Unexpected animation allocation owners");
    }
    private static bool FiniteWord(AdGraph g,int a)=>float.IsFinite(BitConverter.Int32BitsToSingle(unchecked((int)g.Word(a))));
    private static void AnimationTerminal(AdGraph g,int a){Need(g.Ptr(a).HasValue||g.Word(a)==0,"Nonzero unrelocated animation link");}
    private static GroupScenePlan PlanGroupScene(AdGraph g,int sc,int obj){
        var nodes=GraphChain(g,g.Ptr(sc+0x40),12,16);var matches=nodes.Where(n=>g.Ptr(n+4)==obj).ToArray();Need(matches.Length==1,"Missing/repeated scene membership");int item=matches[0],i=nodes.IndexOf(item),prev=i==0?sc+0x40:nodes[i-1]+12;
        AnimationShape(g,item,16,null,new[]{4}.Concat(new[]{8,12}.Where(f=>g.Ptr(item+f).HasValue)));AnimationOwners(g,item,16,new[]{prev});AnimationTerminal(g,item+8);AnimationTerminal(g,item+12);
        Need(g.Word(sc+0x3c)>>16==nodes.Count&&nodes.Count<65535,"Scene membership count");
        var list=new SpriteList(sc+0x40,12,16,4,item,prev,nodes,null);var tracks=GraphChain(g,g.Ptr(item+8),20,24);var result=new List<GroupTrack>();Need(tracks.Count<=256&&tracks.Select(t=>g.Word(t+12)).Distinct().Count()==tracks.Count,"Repeated or oversized scene channel list");
        int owner=item+8;foreach(int t in tracks){
            AnimationOwners(g,t,24,new[]{owner});AnimationTerminal(g,t+20);int? an=g.Ptr(t+4);var alloc=new List<SpriteAlloc>{new(t,24,false)};int[] links=g.Ptr(t+20).HasValue?new[]{20}:Array.Empty<int>();
            if(an==null){
                uint type=g.Word(t+16);Need((type is 5 or 6 or 7)&&g.Word(t+4)==0,"Unsupported constant channel type");AnimationShape(g,t,24,null,new[]{8}.Concat(links));int v=RequiredPtr(g,t+8),n=type==7?48:4;
                AnimationShape(g,v,n,null,Array.Empty<int>());AnimationOwners(g,v,n,new[]{t+8});
                if(type==6)Need(g.Word(t)==0x40000&&FiniteWord(g,v),"Unsupported constant float");
                if(type==5)Need(g.Word(t)==0x40000,"Unsupported constant integer");
                if(type==7){Need(g.Word(t)==0x300000&&(g.Word(t+12) is 37 or 38 or 91 or 173),"Unsupported string channel");string name=g.Name(v);Need(name.Length<48&&Enumerable.Range(0,48).Where(j=>j>=name.Length).All(j=>((g.Word(v+(j&~3))>>(8*(j&3)))&255)==0),"Unsupported fixed string storage");Need(g.Classes.ContainsKey(v+48)||g.Incoming.ContainsKey(v+48),"Unconfirmed fixed string extent");}
                alloc.Add(new(v,n,false));result.Add(new(t,null,null,null,null,alloc,Array.Empty<int>()));
            }else{
                int a=an.Value;Need(g.Word(t+16)==0&&g.Word(t+8)==0&&g.Word(t)==0,"Unsupported keyed track");AnimationShape(g,t,24,null,new[]{4}.Concat(links));
                AnimationShape(g,a,40,"CChannelAnimatorSingleValue",new[]{16,20}.Concat(g.Ptr(a+4).HasValue?new[]{4}:Array.Empty<int>()));AnimationTerminal(g,a+4);Need(new[]{8,12,28,32,36}.All(f=>g.Word(a+f)==0)&&g.Word(a+24)==0xc922d770,"Unsupported animator scalar profile");
                int menu=RequiredPtr(g,a+16),manager=RequiredPtr(g,menu+0x4c),registry=RequiredPtr(g,sc+0x18);Need(GraphKind(g,menu)=="CMenu"&&g.Ptr(obj+0xc)==menu&&g.Ptr(registry)==manager&&g.Word(registry+8)==0,"Unknown animator registry");AnimationShape(g,registry,12,null,new[]{0,4});
                var animators=GraphChain(g,g.Ptr(registry+4),4,20);int ai=animators.IndexOf(a);Need(ai>=0&&animators.All(q=>GraphKind(g,q) is "CChannelAnimatorSingleValue" or "CChannelAnimatorInt" or "CChannelAnimatorString"),"Animator absent from page registry");AnimationOwners(g,a,40,new[]{t+4,ai==0?registry+4:animators[ai-1]+4});
                int h=RequiredPtr(g,a+20),env=RequiredPtr(g,h+12),value=RequiredPtr(g,h);AnimationShape(g,h,24,null,new[]{0,12}.Concat(g.Ptr(h+8).HasValue?new[]{8}:Array.Empty<int>()));AnimationTerminal(g,h+8);Need(g.Word(h+4)==0x10001&&FiniteWord(g,h+16)&&FiniteWord(g,h+20),"Unsupported holder flags");
                var holders=GraphChain(g,g.Ptr(manager),8,24);int hi=holders.IndexOf(h);Need(hi>=0&&g.Word(manager+4)==holders.Count&&!g.Relocations.Contains(manager+4)&&!g.Classes.ContainsKey(manager+4),"Envelope manager membership/count");int hp=hi==0?manager:holders[hi-1]+8;
                var owners=Inbound(g,h,24);Need(owners.All(o=>o.Target==h)&&owners.Any(o=>o.Slot==hp)&&owners.Any(o=>o.Slot==a+20)&&owners.Where(o=>o.Slot!=hp).All(o=>o.Slot>=20&&GraphKind(g,o.Slot-20)=="CChannelAnimatorSingleValue"&&g.Ptr(o.Slot-4)==menu),"Unknown holder alias");
                AnimationShape(g,value,4,null,Array.Empty<int>());AnimationOwners(g,value,4,new[]{h});Need(g.Word(value)==0,"Unknown holder private value");
                AnimationShape(g,env,28,"CAnimEnvelopeFloat",new[]{4,8});AnimationOwners(g,env,28,new[]{h+12});var keys=GraphChain(g,g.Ptr(env+4),4,44);Need(keys.Count is >=1 and <=128&&g.Word(env+12)==keys.Count&&g.Ptr(env+8)==keys[^1]&&g.Word(env+16)<=5&&g.Word(env+20)<=5,"Unsupported float envelope");
                alloc.AddRange(new[]{new SpriteAlloc(a,40,true),new(h,24,false),new(value,4,false),new(env,28,true)});
                for(int j=0;j<keys.Count;j++){int k=keys[j];int? before=j==0?null:keys[j-1],after=j+1==keys.Count?null:keys[j+1];AnimationShape(g,k,44,"CKeyFloat",new[]{4,8}.Where(f=>g.Ptr(k+f).HasValue));Need(g.Ptr(k+4)==after&&g.Ptr(k+8)==before,"Key links");AnimationTerminal(g,k+4);AnimationTerminal(g,k+8);AnimationOwners(g,k,44,new[]{before.HasValue?before.Value+4:env+4,after.HasValue?after.Value+8:env+8});Need(g.Word(k+20)<=4&&new[]{12,24,28,32,36,40}.All(f=>FiniteWord(g,k+f))&&(j==0||SceneFloat(g,k+12)>SceneFloat(g,keys[j-1]+12)),"Invalid float key data");alloc.Add(new(k,44,true));}
                result.Add(new(t,a,h,manager,registry,alloc,keys.ToArray()));
            }
            var spans=alloc.OrderBy(r=>r.A).ToArray();Need(spans.Zip(spans.Skip(1),(x,y)=>x.A+x.N<=y.A).All(x=>x),"Overlapping animation allocations");owner=t+20;
        }
        return new(sc,list,result.ToArray());
    }
    private static GroupAnimationSummary SummarizeGroupAnimation(AdGraph g,IEnumerable<GroupMemberPlan> members){var tracks=members.SelectMany(m=>m.Scenes).SelectMany(s=>s.Tracks).ToArray();return new(tracks.Count(t=>t.Animator==null),tracks.Count(t=>t.Animator!=null),tracks.Sum(t=>t.Keys.Length),tracks.Where(t=>t.Holder.HasValue&&g.Incoming[t.Holder.Value].Count>2).Select(t=>t.Holder!.Value).Distinct().Count());}
}
