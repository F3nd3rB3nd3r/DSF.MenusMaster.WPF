namespace DSF.MenusMaster.Core;

public sealed record EditableTransform2D(int Object,float RotationRadians,float[]? Anchor,bool RotationWritable,bool AnchorWritable);

public sealed partial class Package {
    // The retail AD pivot basis is serialized as identity even for nonzero authored angles.
    // This bounded profile edits the authored controller and optional normalized anchor only.
    static uint TransformBits(float v)=>unchecked((uint)BitConverter.SingleToInt32Bits(v));
    static float TransformFloat(AdGraph g,int at)=>BitConverter.Int32BitsToSingle(unchecked((int)g.Word(at)));
    static bool TransformPlain(AdGraph g,int at,int n)=>at>=0&&at<=g.Size-n&&Inbound(g,at,n).Length==0&&RefSlots(g,at,n).Length==0&&Enumerable.Range(at,n).All(q=>!g.Classes.ContainsKey(q));
    static bool IdentityBasis(float[] m)=>m.Length==8&&m.Take(6).SequenceEqual(new[]{1f,0f,1f,0f,1f,1f});
    bool TransformProfile(AdGraph g,MenuObject o){int a=o.Offset;return Is2D(o)&&o.PrivatePosition&&o.Pivot is {Length:8}&&IdentityBasis(o.Pivot)&&RenderProfile(g,a)&&data[g.Start+a+0x35]==0&&data[g.Start+a+0x76]==0&&(g.Word(a+0x40)&0xffff0000u)==0&&(g.Word(a+0x40)&0xffffu&~0x777u)==0&&o.PositionMatrix is int m&&g.Word(m+36)==(o.Pivot[6]==0&&o.Pivot[7]==0?7u:5u);}
    EditableTransform2D TransformInfo(AdGraph g,MenuObject o){int a=o.Offset;float angle=Is2D(o)?TransformFloat(g,a+0x98):0;bool profile=TransformProfile(g,o);bool rot=profile&&float.IsFinite(angle)&&Math.Abs(angle)<=32&&TransformPlain(g,a+0x98,4);float[]? anchor=null;bool aw=false;
        if(Is2D(o)&&g.Ptr(a+0x80) is int q&&g.Classes.GetValueOrDefault(q)=="CMatrix2D"&&q<=g.Size-40){var raw=RenderFloats(g,q+4,8);if(raw!=null){anchor=new[]{(float)raw[6],(float)raw[7]};aw=profile&&data[g.Start+a+0x77]!=0&&IdentityBasis(raw.Select(x=>(float)x).ToArray())&&SingleOwner(g,q,40,a+0x80)&&RefSlots(g,q,40).Length==0&&Enumerable.Range(q+1,39).All(v=>!g.Classes.ContainsKey(v))&&g.Word(q+36)==(anchor[0]==0&&anchor[1]==0?7u:5u)&&anchor.All(v=>Math.Abs(v)<=32);}}
        return new(a,angle,anchor,rot,aw);
    }
    public EditableTransform2D? ReadEditableTransform2D(int sdf,int page,int obj){var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var o=p.Objects.Single(t=>t.Offset==obj);return Is2D(o)?TransformInfo(new AdGraph(this,sdf),o):null;}
    public IReadOnlyList<EditableTransform2D> ReadEditableTransforms2D(int sdf,int page){var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);return p.Objects.Where(Is2D).Select(o=>TransformInfo(g,o)).ToArray();}
    public IEnumerable<EditableTransform2D> ReadAllEditableTransforms2D(){foreach(var group in Pages.Where(p=>p.Version==173).GroupBy(p=>p.Sdf)){var g=new AdGraph(this,group.Key);foreach(var p in group)foreach(var o in p.Objects.Where(Is2D))yield return TransformInfo(g,o);}}
    public byte[] CompileTransform2D(int sdf,int page,int obj,string name,float? rotation,float[]? anchor,bool propagate){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(rotation.HasValue||anchor!=null,"Empty transform edit");Need(rotation==null||float.IsFinite(rotation.Value)&&Math.Abs(rotation.Value)<=32,"Rotation outside [-32,32] radians");Need(anchor==null||anchor.Length==2&&anchor.All(v=>float.IsFinite(v)&&Math.Abs(v)<=32),"Anchor bounds");
        var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var o=p.Objects.Single(t=>t.Offset==obj&&t.Name==name);var g=new AdGraph(this,sdf);var info=TransformInfo(g,o);Need(rotation==null||info.RotationWritable,"Unsupported or shared rotation profile");Need(anchor==null||info.AnchorWritable,"Unsupported or shared anchor matrix");
        var copy=(byte[])data.Clone();var changed=new Dictionary<int,uint>();var delta=new Dictionary<int,(float Old,float Next)>();
        void Put(int at,uint bits){Need(TransformPlain(g,at,4),"Protected transform word");if(g.Word(at)==bits)return;Need(changed.TryAdd(at,bits),"Overlapping transform edit");PutWord(copy,g.Start+at,bits);}
        void Channel(int channel,int at,float old,float next){if(TransformBits(old)==TransformBits(next))return;Put(at,TransformBits(next));delta.Add(channel,(old,next));}
        if(rotation is float r)Channel(25,obj+0x98,info.RotationRadians,r);
        if(anchor!=null){int a=RequiredPtr(g,obj+0x80);for(int i=0;i<2;i++)Channel(4+i,a+28+4*i,info.Anchor![i],anchor[i]);Put(a+36,(g.Word(a+36)&~2u)|(anchor[0]==0&&anchor[1]==0?2u:0u));}
        if(propagate&&delta.Count>0){
            // Every matching scene track must be private static float data. Animated/shared tracks are rejected rather than overwritten.
            foreach(int scene in PageScenes(g,p))foreach(int item in GraphChain(g,g.Ptr(scene+0x40),12,16)){if(g.Ptr(item+4)!=obj)continue;foreach(int t in GraphChain(g,g.Ptr(item+8),20,24)){if(!delta.TryGetValue(unchecked((int)g.Word(t+12)),out var d))continue;Need(g.Ptr(t+4)==null&&g.Word(t+4)==0&&g.Word(t+16)==6,"Animated or unsupported transform track");int v=RequiredPtr(g,t+8);Need(v%4==0&&SingleOwner(g,v,4,t+8)&&RefSlots(g,v,4).Length==0&&!g.Classes.ContainsKey(v),"Shared transform track");float old=TransformFloat(g,v),next=(float)((double)old+((double)d.Next-d.Old));Need(float.IsFinite(next)&&Math.Abs(next)<=32,"Propagated transform outside bounds");PutOwned(v,t+8,next);}}
            // Require one saved record, and one private reset value per changed channel. Preserve divergent authored reset values by rejecting them.
            int head=RequiredPtr(g,page+0x11c);var records=GraphChain(g,g.Ptr(head),4,8).Select(n=>RequiredPtr(g,n)).Where(v=>g.Ptr(v+8)==obj).ToArray();Need(records.Length==1,"Missing or repeated saved object record");var channels=GraphChain(g,g.Ptr(records[0]),8,12);
            foreach(var (id,d) in delta){var matches=channels.Where(n=>g.Word(n)==(uint)id).ToArray();Need(matches.Length==1,"Missing or repeated transform reset channel");int n=matches[0],v=RequiredPtr(g,n+4);Need(g.Word(v)==TransformBits(d.Old),"Divergent authored reset value");PutOwned(v,n+4,d.Next);}
        }
        void PutOwned(int at,int owner,float value){Need(at%4==0&&SingleOwner(g,at,4,owner)&&RefSlots(g,at,4).Length==0&&Enumerable.Range(at,4).All(q=>!g.Classes.ContainsKey(q)),"Protected transform value");uint bits=TransformBits(value);if(g.Word(at)==bits)return;Need(changed.TryAdd(at,bits),"Overlapping transform value");PutWord(copy,g.Start+at,bits);}
        Need(changed.Count>0,"No changed transform fields");var after=Parse(copy);var ap=after.Pages.Single(t=>t.Sdf==sdf&&t.Offset==page);var ao=ap.Objects.Single(t=>t.Offset==obj&&t.Name==name);var ag=new AdGraph(after,sdf);var ai=after.TransformInfo(ag,ao);
        Need(after.Pages.Count==Pages.Count&&after.Blocks.Count==Blocks.Count&&ao.Pivot!.SequenceEqual(o.Pivot!),"Transform reparse mismatch");Need(rotation==null||ai.RotationWritable&&TransformBits(ai.RotationRadians)==TransformBits(rotation.Value),"Rotation reparse mismatch");Need(anchor==null||ai.AnchorWritable&&ai.Anchor!.Select(TransformBits).SequenceEqual(anchor.Select(TransformBits)),"Anchor reparse mismatch");Need(changed.All(kv=>ag.Word(kv.Key)==kv.Value),"Transform value reparse mismatch");return copy;
    }
}
