using System.Buffers.Binary;
namespace DSF.MenusMaster.Core;

public sealed record AnimationKey(int Index,int Offset,float Frame,float Value,int Shape);
public sealed record AnimationCurve(int Sdf,int Page,int Scene,string SceneName,int Object,string ObjectName,int Track,int Channel,float First,float Last,IReadOnlyList<AnimationKey> Keys) {
    public string Id => $"{Scene}:{Object}:{Track}";
}
public sealed partial class Package {
    // Independent AD float-key reader. Same deliberately narrow ownership
    // profile as the tested reference compiler. Shared curves are not edited.
    private List<AnimationCurve> ReadCurves(Page p,AdGraph g,bool includeAlpha=false) {
        var rows=new List<AnimationCurve>();
        if(p.Version!=173)return rows;
        int Required(int? value)=>value??throw new InvalidDataException("Missing animation reference");
        string? Kind(int? value)=>value is int n?g.Classes.GetValueOrDefault(n):null;
        float Float(int a)=>BitConverter.Int32BitsToSingle(unchecked((int)g.Word(a)));
        bool Shape(int? a,int size,params int[] expected){if(a is not int q||q<0||q>g.Size-size)return false;return Enumerable.Range(0,size).Where(i=>g.Relocations.Contains(q+i)).SequenceEqual(expected);}
        (int Slot,int Target)[] Incoming(int a,int size)=>Enumerable.Range(0,size).SelectMany(i=>g.Incoming.TryGetValue(a+i,out var list)?list.Select(s=>(Slot:s,Target:a+i)):Enumerable.Empty<(int Slot,int Target)>()).ToArray();
        List<int> Chain(int? head,int link,int size){var list=new List<int>();var seen=new HashSet<int>();for(int? q=head;q.HasValue;q=g.Ptr(q.Value+link)){Need(q.Value>=0&&q.Value<=g.Size-size&&seen.Add(q.Value)&&list.Count<100000,"Invalid animation list");list.Add(q.Value);}return list;}
        var sceneList=g.Ptr(p.Offset+0xc4);if(sceneList is null||g.Ptr(sceneList.Value+8)!=p.Offset)return rows;
        var objects=p.Objects.ToDictionary(x=>x.Offset);
        foreach(int scene in Chain(g.Ptr(sceneList.Value+0xc),0x28,0x130)) {
            Need(g.Ptr(scene+0xc)==sceneList,"Scene list owner");
            string sceneName=g.Name(Required(g.Ptr(scene)));float first=Float(scene+0x4c),last=Float(scene+0x50);
            foreach(int item in Chain(g.Ptr(scene+0x40),12,16)) {
                if(g.Ptr(item+4) is not int objectId||!objects.TryGetValue(objectId,out var ob)||ob.Class is not ("CObjectSprite" or "CObjectText" or "CObjectMesh2D" or "CObjectEmpty2D"))continue;
                foreach(int track in Chain(g.Ptr(item+8),20,24)) {
                    if((g.Word(track+12) is not (0 or 1 or 34 or 35)&&!(includeAlpha&&ob.Class=="CObjectSprite"&&g.Word(track+12)==58))||g.Word(track+16)!=0||g.Ptr(track+4) is not int an)continue;
                    try {
                        int channel=g.Int(track+12),holder=Required(g.Ptr(an+20)),envelope=Required(g.Ptr(holder+12));
                        Need(g.Ptr(track+8)==null&&Shape(track,24,g.Ptr(track+20)==null?new[]{4}:new[]{4,20}),"Track shape");
                        var ti=Incoming(track,24);Need(ti.Length==1&&ti[0].Target==track,"Shared track");
                        Need(Kind(an)=="CChannelAnimatorSingleValue"&&Shape(an,40,g.Ptr(an+4)==null?new[]{16,20}:new[]{4,16,20})&&Kind(g.Ptr(an+16))=="CMenu","Animator shape");
                        var ai=Incoming(an,40);bool legacyAnimator=ai.Length==2&&ai.All(x=>x.Target==an)&&ai.Any(x=>x.Slot==track+4)&&ai.Any(x=>x.Slot!=track+4&&Kind(x.Slot-4)=="CChannelAnimatorSingleValue"&&g.Ptr(x.Slot)==an);
                        Need(Shape(holder,24,g.Ptr(holder+8)==null?new[]{0,12}:new[]{0,8,12})&&Kind(envelope)=="CAnimEnvelopeFloat"&&Shape(envelope,28,4,8),"Envelope shape");
                        var hi=Incoming(holder,24);bool legacyHolder=hi.Length==2&&hi.All(x=>x.Target==holder)&&hi.Any(x=>x.Slot==an+20)&&hi.Any(x=>x.Slot!=an+20&&Shape(x.Slot-8,24,0,8,12)&&Kind(g.Ptr(x.Slot+4))=="CAnimEnvelopeFloat");
                        var ei=Incoming(envelope,28);Need(ei.Length==1&&ei[0]==(holder+12,envelope),"Shared envelope");
                        var keys=Chain(g.Ptr(envelope+4),4,44);
                        // Preserve the historical parameterless inventory. In the
                        // authoring profile, registry-head animators and single-key
                        // float envelopes can be edited only with the full graph proof.
                        if(!legacyAnimator||!legacyHolder||keys.Count==1){
                            Need(includeAlpha&&hi.Length==2,"Outside historical editable curve inventory or shared holder");var proof=PlanGroupScene(g,scene,objectId).Tracks.Single(t=>t.Track==track);Need(proof.Animator==an&&proof.Holder==holder&&proof.Keys.SequenceEqual(keys)&&hi.Length==2,"Shared or unsupported extended curve");
                            int manager=proof.Manager!.Value;var holders=GraphChain(g,g.Ptr(manager),8,24);int pos=holders.IndexOf(holder);Need(pos>=0,"Holder not registered");AnimationOwners(g,holder,24,new[]{an+20,pos==0?manager:holders[pos-1]+8});
                        }
                        Need(keys.Count>=1&&keys.Count<=128&&g.Int(envelope+12)==keys.Count&&g.Ptr(envelope+8)==keys[^1],"Key list");
                        var values=new List<AnimationKey>();
                        for(int j=0;j<keys.Count;j++){
                            int k=keys[j];int? prev=j==0?null:keys[j-1],next=j+1==keys.Count?null:keys[j+1];var expected=new List<int>();if(next.HasValue)expected.Add(4);if(prev.HasValue)expected.Add(8);
                            Need(Kind(k)=="CKeyFloat"&&Shape(k,44,expected.ToArray())&&g.Ptr(k+8)==prev&&g.Ptr(k+4)==next,"Key shape");
                            var ki=Incoming(k,44);var expectedIn=new[]{prev.HasValue?prev.Value+4:envelope+4,next.HasValue?next.Value+8:envelope+8}.OrderBy(x=>x);Need(ki.All(x=>x.Target==k)&&ki.Select(x=>x.Slot).OrderBy(x=>x).SequenceEqual(expectedIn),"Shared key");
                            float frame=Float(k+12),value=Float(k+24);int shape=g.Int(k+20);Need(float.IsFinite(frame)&&float.IsFinite(value)&&shape<=4&&Enumerable.Range(0,4).All(i=>float.IsFinite(Float(k+28+4*i)))&&(j==0||frame>values[^1].Frame),"Invalid key data/order");values.Add(new(j,k,frame,value,shape));
                        }
                        rows.Add(new(p.Sdf,p.Offset,scene,sceneName,objectId,ob.Name,track,channel,first,last,values));
                    }catch(InvalidDataException){/* Unknown/shared profile: read-only. */}
                }
            }
        }
        return rows;
    }
    public IReadOnlyList<AnimationCurve> ReadAllAnimationCurves()=>ReadAllAnimationCurves(false);
    public IReadOnlyList<AnimationCurve> ReadAllAnimationCurves(bool includeAlpha){var rows=new List<AnimationCurve>();foreach(var group in Pages.Where(p=>p.Version==173).GroupBy(p=>p.Sdf)){var g=new AdGraph(this,group.Key);foreach(var p in group)rows.AddRange(ReadCurves(p,g,includeAlpha));}return rows;}
    // TCB is shape 0 in the verified CKeyFloat record. Preserve the fourth
    // parameter and every other field; the full native curve behavior is not executed here.
    public byte[] CompileAnimationTcb(int sdf,int page,string id,int index,float tension,float continuity,float bias){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var r=ReadCurves(p,g,true).Single(x=>x.Id==id);float[] values={tension,continuity,bias};
        Need(index>=0&&index<r.Keys.Count&&r.Keys[index].Shape==0&&values.All(v=>float.IsFinite(v)&&Math.Abs(v)<=1),"TCB shape or range");var k=r.Keys[index];var copy=(byte[])data.Clone();for(int j=0;j<3;j++)BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(g.Start+k.Offset+28+j*4,4),BitConverter.SingleToInt32Bits(values[j]));
        var check=Parse(copy);var cg=new AdGraph(check,sdf);var after=check.ReadCurves(check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page),cg,true).Single(x=>x.Id==id).Keys[index];Need(after==k&&Enumerable.Range(0,3).All(j=>cg.Word(k.Offset+28+j*4)==unchecked((uint)BitConverter.SingleToInt32Bits(values[j])))&&cg.Word(k.Offset+40)==g.Word(k.Offset+40),"TCB reparse mismatch");return copy;
    }
    public byte[] CompileAnimationKey(int sdf,int page,string id,int index,float frame,float value){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var r=ReadCurves(p,g,true).Single(x=>x.Id==id);
        Need(index>=0&&index<r.Keys.Count&&float.IsFinite(frame)&&float.IsFinite(value)&&(r.Channel==58?value>=0&&value<=1:Math.Abs(value)<=32)&&frame>=Math.Min(r.First,r.Last)&&frame<=Math.Max(r.First,r.Last),"Key bounds");Need((index==0||frame>r.Keys[index-1].Frame)&&(index+1==r.Keys.Count||frame<r.Keys[index+1].Frame),"Keyframes must be strictly ordered");
        var k=r.Keys[index];var copy=(byte[])data.Clone();BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(g.Start+k.Offset+12,4),BitConverter.SingleToInt32Bits(frame));BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(g.Start+k.Offset+24,4),BitConverter.SingleToInt32Bits(value));var check=Parse(copy);var after=check.ReadCurves(check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page),new AdGraph(check,sdf),true).Single(x=>x.Id==id).Keys[index];Need(after.Offset==k.Offset&&after.Frame==frame&&after.Value==value&&after.Shape==k.Shape,"Animation reparse mismatch");return copy;
    }
}
