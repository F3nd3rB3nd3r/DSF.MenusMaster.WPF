namespace DSF.MenusMaster.Core;

public sealed partial class Package {
    private sealed record LayoutTrack(int Track,int Channel,int? Value);
    private static List<LayoutTrack> LayoutTracks(AdGraph g,Page p,int obj){
        var rows=new List<LayoutTrack>();foreach(int scene in PageScenes(g,p))foreach(int item in GraphChain(g,g.Ptr(scene+0x40),12,16)){
            if(g.Ptr(item+4)!=obj)continue;
            foreach(int q in GraphChain(g,g.Ptr(item+8),20,24)){
                uint channel=g.Word(q+12);if(channel is not (0 or 1 or 34 or 35))continue;
                int? value=g.Ptr(q+8);bool owned=g.Ptr(q+4)==null&&g.Word(q+16)==6&&value.HasValue&&value.Value%4==0&&value.Value<=g.Size-4&&SingleOwner(g,value.Value,4,q+8)&&!g.Relocations.Contains(value.Value)&&!g.Classes.ContainsKey(value.Value)&&float.IsFinite(BitConverter.Int32BitsToSingle(unchecked((int)g.Word(value.Value))));
                rows.Add(new(q,(int)channel,owned?value:null));
            }
        }return rows;
    }
    /// <summary>Fixed authored position/scale, private static scene tracks and the bounded Stage215 sprite reset profile.</summary>
    public byte[] CompileLayoutPropagation(int sdf,int page,int obj,string name,float[]? position,float[]? scale,bool scene){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(position!=null||scale!=null,"Empty layout edit");Need((position==null||position.Length==2)&&(scale==null||scale.Length==2),"Layout vector length");var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var o=p.Objects.Single(t=>t.Offset==obj&&t.Name==name);var g=new AdGraph(this,sdf);
        var copy=(byte[])data.Clone();var changed=new HashSet<int>();
        void Put(int at,uint value){Need(at>=0&&at<=g.Size-4&&!g.Relocations.Contains(at)&&!g.Classes.ContainsKey(at),"Protected layout slot");if(g.Word(at)==value)return;Need(changed.Add(at),"Overlapping layout edit");PutWord(copy,g.Start+at,value);}
        void MergeBase(byte[] b,int at,int n){for(int i=at;i<at+n;i+=4)Put(i,ReadWord(b,g.Start+i));}
        uint Bits(float v)=>unchecked((uint)BitConverter.SingleToInt32Bits(v));
        if(position!=null){var b=CompileBasePosition(sdf,page,obj,name,position[0],position[1]);MergeBase(b,o.PositionMatrix!.Value+28,12);}
        if(scale!=null){var b=CompileBaseScale(sdf,page,obj,name,scale[0],scale[1]);MergeBase(b,RequiredPtr(g,obj+0x94)+4,8);}
        var tracks=new List<(int Track,int Value,uint Bits)>();if(scene)foreach(var t in LayoutTracks(g,p,obj)){
            bool pos=t.Channel<2;var values=pos?position:scale;if(values==null)continue;int i=pos?t.Channel:t.Channel-34;float old=pos?o.Pivot![6+i]:o.Scale![i],next=values[i];if(Bits(old)==Bits(next))continue;
            Need(t.Value.HasValue,"Animated/shared/unsupported scene transform track");int q=t.Value!.Value;float v=BitConverter.Int32BitsToSingle(unchecked((int)g.Word(q)));Need(pos||old!=0,"Cannot propagate zero base scale");float n=(float)(pos?(double)v+((double)next-old):(double)v*((double)next/old));Need(float.IsFinite(n)&&Math.Abs(n)<=32,"Scene transform outside safe range");Put(q,Bits(n));tracks.Add((t.Track,q,Bits(n)));
        }
        // Reference Stage225 only propagates sprite reset values if the entire
        // Stage215 ownership/membership plan is proven, otherwise leaves them alone.
        SpritePlan? plan=null;if(position!=null&&o.Class=="CObjectSprite"){try{plan=PlanSprite(g,p,o);}catch(InvalidDataException){}if(plan!=null)for(int i=0;i<2;i++)Put(plan.Channels[i].Value,Bits(position[i]));}
        // A registered text-root may only receive reset propagation after the
        // first proof transaction has been reconstructed and hash-verified.
        if(journalButtonProofName!=null&&p.Name=="Main Menu"&&name=="Text."+journalButtonProofName){
            Need(scale==null,"Registered proof root scale/reset propagation not verified");
            if(position!=null){Need(scene&&o.Class=="CObjectText","Proof root position must propagate static scenes");var rootTracks=LayoutTracks(g,p,obj).Where(t=>t.Channel is 0 or 1).ToArray();Need(rootTracks.Length==2&&rootTracks.Select(t=>t.Channel).OrderBy(i=>i).SequenceEqual(new[]{0,1})&&rootTracks.All(t=>t.Value.HasValue),"Proof root track profile changed");
                var button=DirectLinks(p,g).Single(t=>t.Name==journalButtonProofName);Need(g.Ptr(button.Button+12)==obj,"Proof root binding mismatch");
                int saved=RequiredPtr(g,page+0x11c);var records=GraphChain(g,g.Ptr(saved),4,8).Select(n=>RequiredPtr(g,n)).Where(r=>g.Ptr(r+8)==obj).ToArray();Need(records.Length==1,"Proof reset record mismatch");
                var channels=GraphChain(g,g.Ptr(records[0]),8,12);for(int i=0;i<2;i++){var q=channels.Single(v=>g.Word(v)==i);int value=RequiredPtr(g,q+4);Need(SingleOwner(g,value,4,q+4)&&RefSlots(g,value,4).Length==0&&!g.Classes.ContainsKey(value)&&g.Word(value)==Bits(o.Pivot![6+i]),"Proof reset value not private or disagrees with base");Put(value,Bits(position[i]));}
            }
        }
        Need(changed.Count>0,"No changed fields");var check=Parse(copy);var cp=check.Pages.Single(v=>v.Sdf==sdf&&v.Offset==page);var co=cp.Objects.Single(v=>v.Offset==obj&&v.Name==name);var cg=new AdGraph(check,sdf);Need(check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count,"Layout reparse mismatch");if(position!=null)Need(co.Pivot is {Length:8}&&co.Pivot.Skip(6).Select(Bits).SequenceEqual(position.Select(Bits)),"Position reparse mismatch");if(scale!=null)Need(co.Scale is {Length:2}&&co.Scale.Select(Bits).SequenceEqual(scale.Select(Bits)),"Scale reparse mismatch");if(plan!=null)PlanSprite(cg,cp,co);if(tracks.Count>0){var actual=LayoutTracks(cg,cp,obj);Need(tracks.All(t=>actual.Any(a=>a.Track==t.Track&&a.Value==t.Value)&&cg.Word(t.Value)==t.Bits),"Scene track reparse mismatch");}return copy;
    }
}
