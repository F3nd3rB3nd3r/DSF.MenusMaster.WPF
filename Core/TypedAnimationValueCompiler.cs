using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace DSF.MenusMaster.Core;

public sealed record TypedAnimationValue(int Scene,int Object,int Track,int Channel,int Index,string Kind,string Value,int Capacity,bool Writable,string Reason);
public sealed partial class Package {
    private sealed record TypedValuePlan(int Offset,int Length,string Kind,string Value);
    // Raw value-only editing. No frame changes, registration growth, interpolation,
    // or automatic translation of strings into destination resource identifiers.
    private IEnumerable<(int Scene,int Object,int Track)> TypedValueTracks(Page p,AdGraph g){
        int? sl=g.Ptr(p.Offset+0xc4);if(sl==null||g.Ptr(sl.Value+8)!=p.Offset)yield break;
        var objects=p.Objects.Select(o=>o.Offset).ToHashSet();
        foreach(int sc in GraphChain(g,g.Ptr(sl.Value+12),40,0x130)){
            Need(g.Ptr(sc+12)==sl,"Scene owner");
            foreach(int m in GraphChain(g,g.Ptr(sc+64),12,16)){
                int obj=RequiredPtr(g,m+4);if(!objects.Contains(obj))continue;
                foreach(int t in GraphChain(g,g.Ptr(m+8),20,24)){
                    int? a=g.Ptr(t+4);if(a==null&&(g.Word(t+16) is 5 or 7)||a!=null&&(GraphKind(g,a) is "CChannelAnimatorInt" or "CChannelAnimatorString"))yield return(sc,obj,t);
                }
            }
        }
    }
    private TypedValuePlan[] PlanTypedValues(Page p,AdGraph g,int sc,int obj,int t){
        var members=GraphChain(g,g.Ptr(sc+64),12,16);int m=members.Single(q=>g.Ptr(q+4)==obj),mi=members.IndexOf(m);
        AnimationShape(g,m,16,null,new[]{4}.Concat(new[]{8,12}.Where(f=>g.Ptr(m+f).HasValue)));AnimationOwners(g,m,16,new[]{mi==0?sc+64:members[mi-1]+12});
        var tracks=GraphChain(g,g.Ptr(m+8),20,24);int ti=tracks.IndexOf(t);Need(ti>=0&&tracks.Count(q=>g.Word(q+12)==g.Word(t+12))==1,"Ambiguous channel membership");
        AnimationOwners(g,t,24,new[]{ti==0?m+8:tracks[ti-1]+20});AnimationTerminal(g,t+20);
        int? a=g.Ptr(t+4);int[] links=g.Ptr(t+20).HasValue?new[]{20}:Array.Empty<int>();
        string ReadText(int q){string text=g.Name(q);Need(text.Length is >0 and <=63,"Empty or oversized existing string");Need(Enumerable.Range(q,text.Length+1).All(i=>!g.Relocations.Contains(i)&&!g.Classes.ContainsKey(i)),"String overlaps metadata");return text;}
        if(a==null){
            uint type=g.Word(t+16);Need((type is 5 or 7)&&g.Word(t+4)==0,"Expected constant integer or string");AnimationShape(g,t,24,null,new[]{8}.Concat(links));int v=RequiredPtr(g,t+8);
            if(type==5){Need(g.Word(t)==0x40000,"Integer constant scalar profile");AnimationShape(g,v,4,null,Array.Empty<int>());AnimationOwners(g,v,4,new[]{t+8});return new[]{new TypedValuePlan(v,4,"IntConstant",unchecked((int)g.Word(v)).ToString(CultureInfo.InvariantCulture))};}
            Need(g.Word(t)==0x300000&&(g.Word(t+12) is 37 or 38 or 91 or 173),"String constant channel profile");string text=ReadText(v);AnimationOwners(g,v,text.Length+1,new[]{t+8});return new[]{new TypedValuePlan(v,text.Length+1,"StringConstant",text)};
        }
        int an=a.Value;string? ac=GraphKind(g,an);bool str=ac=="CChannelAnimatorString";Need(str||ac=="CChannelAnimatorInt","Expected integer or string animator");
        Need(g.Word(t)==0&&g.Word(t+16)==0&&g.Word(t+8)==0,"Keyed track scalar profile");AnimationShape(g,t,24,null,new[]{4}.Concat(links));
        // String animator tail size is not established; only the known 28-byte prefix is inspected.
        AnimationShape(g,an,str?28:40,ac,new[]{16,20}.Concat(g.Ptr(an+4).HasValue?new[]{4}:Array.Empty<int>()));AnimationTerminal(g,an+4);
        Need(new[]{8,12}.All(f=>g.Word(an+f)==0)&&g.Word(an+24)==0xc922d770,"Animator scalar profile");
        int menu=RequiredPtr(g,an+16),reg=RequiredPtr(g,sc+24),manager=RequiredPtr(g,menu+0x4c);Need(GraphKind(g,menu)=="CMenu"&&g.Ptr(p.Offset+0xb8)==menu&&g.Ptr(obj+12)==menu&&g.Ptr(reg)==manager,"Animator registry context");
        var animators=GraphChain(g,g.Ptr(reg+4),4,20);int ai=animators.IndexOf(an);Need(ai>=0,"Animator not registered");AnimationOwners(g,an,str?28:40,new[]{t+4,ai==0?reg+4:animators[ai-1]+4});
        int h=RequiredPtr(g,an+20),env=RequiredPtr(g,h+12);AnimationShape(g,h,24,null,new[]{0,12}.Concat(g.Ptr(h+8).HasValue?new[]{8}:Array.Empty<int>()));
        var holders=GraphChain(g,g.Ptr(manager),8,24);int hi=holders.IndexOf(h);Need(hi>=0&&g.Word(manager+4)==holders.Count&&g.Word(h+4)==0x10001,"Holder registration");AnimationOwners(g,h,24,new[]{an+20,hi==0?manager:holders[hi-1]+8});
        AnimationShape(g,env,28,str?"CAnimEnvelopeString":"CAnimEnvelopeInteger",new[]{4,8});AnimationOwners(g,env,28,new[]{h+12});
        var keys=GraphChain(g,g.Ptr(env+4),4,str?25:28);Need(keys.Count is >=1 and <=128&&g.Word(env+12)==keys.Count&&g.Ptr(env+8)==keys[^1],"Envelope count, tail or key index");
        Need(str?g.Word(env+16)<=5&&g.Word(env+20)<=5:g.Word(env+16)==1&&g.Word(env+20)==1,"Envelope behavior profile");
        var plans=new List<TypedValuePlan>();
        for(int i=0;i<keys.Count;i++){
            int k=keys[i];Need(g.Ptr(k+8)==(i==0?(int?)null:keys[i-1])&&g.Ptr(k+4)==(i+1==keys.Count?(int?)null:keys[i+1]),"Key links");AnimationTerminal(g,k+4);AnimationTerminal(g,k+8);
            Need(FiniteWord(g,k+12)&&(i==0||SceneFloat(g,k+12)>=SceneFloat(g,keys[i-1]+12))&&g.Word(k+20)==(str?2u:3u),"Key frame/shape profile");
            string value=str?ReadText(k+24):unchecked((int)g.Word(k+24)).ToString(CultureInfo.InvariantCulture);int len=str?value.Length+1:4;
            AnimationShape(g,k,24+len,str?"CKeyString":"CKeyInteger",new[]{4,8}.Where(f=>g.Ptr(k+f).HasValue));AnimationOwners(g,k,24+len,new[]{i==0?env+4:keys[i-1]+4,i+1==keys.Count?env+8:keys[i+1]+8});
            plans.Add(new(k+24,len,str?"StringKey":"IntKey",value));
        }
        return plans.ToArray();
    }
    public IReadOnlyList<TypedAnimationValue> InspectTypedAnimationValuesV730(int sdf,int page){
        var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var result=new List<TypedAnimationValue>();
        foreach(var (sc,obj,t) in TypedValueTracks(p,g)){
            int? a=g.Ptr(t+4);bool str=a==null?g.Word(t+16)==7:GraphKind(g,a)=="CChannelAnimatorString";string kind=(str?"String":"Int")+(a==null?"Constant":"Key");
            try{var plans=PlanTypedValues(p,g,sc,obj,t);for(int j=0;j<plans.Length;j++){var v=plans[j];result.Add(new(sc,obj,t,g.Int(t+12),a==null?-1:j,v.Kind,v.Value,str?v.Length-1:0,true,""));}}
            catch(Exception e) when(e is InvalidDataException or InvalidOperationException or OverflowException){result.Add(new(sc,obj,t,g.Int(t+12),-1,kind,"",0,false,e.Message));}
        }return result;
    }
    public byte[] CompileTypedAnimationValueV730(int sdf,int page,int scene,int obj,int track,int index,string kind,string expected,string value){
        Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);
        Need(TypedValueTracks(p,g).Count(x=>x==(scene,obj,track))==1,"Stale or ambiguous typed track identity");var plans=PlanTypedValues(p,g,scene,obj,track);bool constant=g.Ptr(track+4)==null;Need(constant?index==-1:index>=0&&index<plans.Length,"Invalid key index");int ix=constant?0:index;var v=plans[ix];Need(v.Kind==kind&&v.Value==expected&&expected!=value,"Stale typed value or no change");
        var copy=(byte[])data.Clone();var span=copy.AsSpan(g.Start+v.Offset,v.Length);
        if(kind.StartsWith("Int",StringComparison.Ordinal)){Need(int.TryParse(value,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int n)&&n.ToString(CultureInfo.InvariantCulture)==value,"Canonical signed int32 required");BinaryPrimitives.WriteInt32LittleEndian(span,n);}
        else{Need(value.Length==v.Length-1&&value.All(c=>c>=32&&c<=126),"Only same-length printable ASCII replacement is supported");Encoding.ASCII.GetBytes(value).AsSpan().CopyTo(span);}
        var check=Parse(copy);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var updated=check.PlanTypedValues(cp,cg,scene,obj,track);var after=updated[ix];
        Need(updated.SequenceEqual(plans.Select((row,i)=>i==ix?row with{Value=value}:row))&&after==(v with{Value=value})&&cg.Relocations.SetEquals(g.Relocations)&&cg.Classes.Count==g.Classes.Count&&check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count,"Typed animation reparse mismatch");return copy;
    }
}
