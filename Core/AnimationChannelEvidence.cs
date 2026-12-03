using System.Text;

namespace DSF.MenusMaster.Core;

public enum AnimationPayloadKind { Unsupported, FloatConstant, IntConstant, FloatKeys, IntKeys, StringConstant, StringKeys }
public sealed record AnimationStringKey(double Frame,int Shape,string Value);
public sealed record AnimationChannelEvidence(int Sdf,int Page,int Scene,int Object,int Offset,int Channel,int Type,string OwnerClass,string Animator,AnimationPayloadKind Kind,RenderTrack? Numeric,string? Text,int Pre,int Post,IReadOnlyList<AnimationStringKey> StringKeys);

public static class SpriteDimensionPreview {
    // Existing textureless constraint-backed leaf profile only. Zero sampled extent is allowed.
    public static bool TryResolve(double[] stored,IReadOnlyDictionary<int,double> channels,out double[] size){
        size=(double[])stored.Clone();if(stored.Length!=2||stored.Any(v=>!double.IsFinite(v)||v<=0||v>8)||channels.ContainsKey(34)||channels.ContainsKey(35)||!channels.ContainsKey(2)&&!channels.ContainsKey(3))return false;
        var next=(double[])stored.Clone();for(int i=0;i<2;i++)if(channels.TryGetValue(i+2,out double v)){if(!double.IsFinite(v)||v<0||v>8)return false;next[i]=(float)v;}
        size=next;return true;
    }
}

public sealed partial class Package {
    static bool SpriteDimensionCandidate(Page p,AdGraph g,MenuObject o){
        if(p.Version!=173||o.Class!="CObjectSprite"||o.NativeSize is not {Length:2}||o.NativeSize.Any(v=>v!=0)||p.Objects.Any(x=>x.Parent==o.Offset)||Constraint(g,o) is not {Length:2} box||box.Any(v=>!double.IsFinite(v)||v<=0||v>8))return false;
        return RenderResource(g,o.Offset+0xbc) is int r&&g.Classes.GetValueOrDefault(r)=="CResSprite"&&g.Ptr(r+0x2c)==null&&g.Word(r+0x2c)==0;
    }
    // Inspection only. Never feed an unclassified channel into scene activation or the renderer.
    public IReadOnlyList<AnimationChannelEvidence> ReadAnimationChannelEvidence(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);return ReadAnimationChannelEvidence(p,RenderGraph(sdf));}
    public IEnumerable<AnimationChannelEvidence> ReadAllAnimationChannelEvidence(){foreach(var group in Pages.Where(p=>p.Version==173).GroupBy(p=>p.Sdf)){var g=RenderGraph(group.Key);foreach(var p in group)foreach(var row in ReadAnimationChannelEvidence(p,g))yield return row;}}
    IReadOnlyList<AnimationChannelEvidence> ReadAnimationChannelEvidence(Page p,AdGraph g){
        var baseline=ReadRenderScenes(p,g,textScale:true).ToDictionary(s=>s.Offset,s=>s.Tracks.Select(t=>t.Offset).ToHashSet());
        var result=new List<AnimationChannelEvidence>();var by=p.Objects.ToDictionary(o=>o.Offset);int? sl=g.Ptr(p.Offset+0xc4);if(sl==null||g.Ptr(sl.Value+8)!=p.Offset)return result;
        foreach(int sc in GraphChain(g,g.Ptr(sl.Value+0xc),0x28,0x130)){Need(g.Ptr(sc+0xc)==sl,"Scene owner");foreach(int item in GraphChain(g,g.Ptr(sc+0x40),12,16)){int obj=RequiredPtr(g,item+4);foreach(int q in GraphChain(g,g.Ptr(item+8),20,24)){if(baseline[sc].Contains(q))continue;int ch=g.Int(q+12),type=g.Int(q+16);var an=g.Ptr(q+4);var val=g.Ptr(q+8);string cls=by.TryGetValue(obj,out var o)?o.Class:g.Classes.GetValueOrDefault(obj)??"Unknown";string ac=an==null?"constant":g.Classes.GetValueOrDefault(an.Value)??"unknown";
            var kind=AnimationPayloadKind.Unsupported;RenderTrack? numeric=null;string? text=null;int pre=0,post=0;var sk=new List<AnimationStringKey>();
            string? ReadString(int a,int limit){if(a<0||a>=g.Size)return null;int n=0;while(n<limit&&a+n<g.Size){int pos=a+n;if(g.Relocations.Contains(pos)||g.Classes.ContainsKey(pos))return null;byte b=data[g.Start+pos];if(b==0)return Encoding.ASCII.GetString(data,g.Start+a,n);if(b<32||b>=127)return null;n++;}return null;}
            if(an==null&&val is int v&&(type==5||type==6)&&!g.Relocations.Contains(v)&&!g.Classes.ContainsKey(v)){double x=type==5?unchecked((int)g.Word(v)):SceneFloat(g,v);if(double.IsFinite(x)){kind=type==5?AnimationPayloadKind.IntConstant:AnimationPayloadKind.FloatConstant;numeric=new(obj,q,ch,x,0,0,Array.Empty<RenderKey>(),type==5);}}
            else if(an==null&&val is int str&&type==7){text=ReadString(str,1024);if(text!=null)kind=AnimationPayloadKind.StringConstant;}
            else if(type==0&&an is int a&&(ac is "CChannelAnimatorSingleValue" or "CChannelAnimatorInt" or "CChannelAnimatorString")&&g.Ptr(a+20) is int holder&&g.Ptr(holder+12) is int env){
                bool integer=ac=="CChannelAnimatorInt",strings=ac=="CChannelAnimatorString";string ec=strings?"CAnimEnvelopeString":integer?"CAnimEnvelopeInteger":"CAnimEnvelopeFloat",kc=strings?"CKeyString":integer?"CKeyInteger":"CKeyFloat";
                if(g.Classes.GetValueOrDefault(env)==ec){pre=g.Int(env+16);post=g.Int(env+20);bool valid=pre<=5&&post<=5&&(!integer||pre==1&&post==1);var keys=new List<RenderKey>();int? prev=null;double last=double.NegativeInfinity;
                    foreach(int k in GraphChain(g,g.Ptr(env+4),4,strings?25:integer?28:44)){int shape=g.Int(k+20);double frame=SceneFloat(g,k+12);if(g.Classes.GetValueOrDefault(k)!=kc||g.Ptr(k+8)!=prev||!double.IsFinite(frame)||frame<last||shape>4){valid=false;break;}
                        if(strings){var s=ReadString(k+24,64);if(s==null){valid=false;break;}sk.Add(new(frame,shape,s));}
                        else{double x=integer?unchecked((int)g.Word(k+24)):SceneFloat(g,k+24);var pars=integer?new double[4]:Enumerable.Range(0,4).Select(i=>SceneFloat(g,k+28+4*i)).ToArray();if(g.Ptr(k+24)!=null||!double.IsFinite(x)||pars.Any(v=>!double.IsFinite(v))||(integer&&shape!=3)){valid=false;break;}keys.Add(new(frame,x,shape,pars));}prev=k;last=frame;}
                    int count=keys.Count+sk.Count;if(valid&&count>0&&count==g.Int(env+12)&&prev==g.Ptr(env+8)){kind=strings?AnimationPayloadKind.StringKeys:integer?AnimationPayloadKind.IntKeys:AnimationPayloadKind.FloatKeys;if(!strings)numeric=new(obj,q,ch,null,pre,post,keys,integer);}else sk.Clear();
                }
            }
            result.Add(new(p.Sdf,p.Offset,sc,obj,q,ch,type,cls,ac,kind,numeric,text,pre,post,sk));
        }}}
        return result;
    }
}
