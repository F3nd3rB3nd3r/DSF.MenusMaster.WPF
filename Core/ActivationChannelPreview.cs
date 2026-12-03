namespace DSF.MenusMaster.Core;

// Editor candidate only: channel 62 values are consistent with the serialized
// low byte at +0x20. The native channel setter and ancestor behavior are not proven.
public static class ActivationChannelPreview {
    public static bool Valid(double value)=>value is 0 or 2 or 3;
    public static bool ValidAlignment(double value)=>value is 0 or 1 or 2;
    public static int ApplyAlignment(int stored,double value)=>ValidAlignment(stored)&&ValidAlignment(value)?(int)value:stored;
    public static ActivationObject Apply(ActivationObject stored,double value)=>Valid(stored.Low20)&&Valid(value)?stored with{Low20=(int)value}:stored;
}

public sealed partial class Package {
    RenderTrack? ReadDiscretePreviewTrack(Page page,AdGraph g,MenuObject o,int q){
        if(page.Version!=173)return null;
        int channel=g.Int(q+12);bool alignment=channel==119;
        if(alignment?o.Class!="CObjectText":channel!=62||o.Class is not ("CObjectSprite" or "CObjectText" or "CObjectMesh2D" or "CObjectEmpty2D"))return null;
        bool ValidValue(double value)=>alignment?ActivationChannelPreview.ValidAlignment(value):ActivationChannelPreview.Valid(value);
        if(!ValidValue(alignment?g.Word(o.Offset+0xc8):g.Word(o.Offset+0x20)&255))return null;
        var an=g.Ptr(q+4);var val=g.Ptr(q+8);uint type=g.Word(q+16);
        if(an==null&&g.Word(q+4)==0&&type==5&&val is int v&&v<=g.Size-4&&!g.Relocations.Contains(v)&&!g.Classes.ContainsKey(v)){
            int value=unchecked((int)g.Word(v));return ValidValue(value)?new(o.Offset,q,channel,value,0,0,Array.Empty<RenderKey>(),true):null;
        }
        if(type!=0||an is not int a||g.Classes.GetValueOrDefault(a)!="CChannelAnimatorInt"||g.Ptr(a+20) is not int holder||g.Ptr(holder+12) is not int env||g.Classes.GetValueOrDefault(env)!="CAnimEnvelopeInteger"||g.Word(env+16)!=1||g.Word(env+20)!=1)return null;
        var keys=new List<RenderKey>();int? prev=null;
        foreach(int k in GraphChain(g,g.Ptr(env+4),4,28)){
            if(keys.Count>=128||g.Classes.GetValueOrDefault(k)!="CKeyInteger"||g.Ptr(k+8)!=prev||g.Ptr(k+24)!=null||g.Word(k+20)!=3)return null;
            double frame=SceneFloat(g,k+12);int value=unchecked((int)g.Word(k+24));
            if(!double.IsFinite(frame)||!ValidValue(value)||keys.Count>0&&frame<=keys[^1].Frame)return null;
            keys.Add(new(frame,value,3,new double[4]));prev=k;
        }
        return keys.Count>0&&keys.Count==g.Word(env+12)&&prev==g.Ptr(env+8)?new(o.Offset,q,channel,null,1,1,keys,true):null;
    }
}
