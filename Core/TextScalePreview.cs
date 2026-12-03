namespace DSF.MenusMaster.Core;

/// <summary>Optional SDF 173 CObjectText font-scale preview. No native setter or lifecycle execution claim.</summary>
public static class TextScalePreview {
    public static bool TryResolve(double[] stored,IReadOnlyDictionary<int,double> channels,out double[] scale){
        scale=(double[])stored.Clone();
        if(stored.Length!=2||stored.Any(v=>!Valid(v)))return false;
        if(!channels.ContainsKey(107)&&!channels.ContainsKey(108))return false;
        var next=(double[])stored.Clone();
        for(int i=0;i<2;i++)if(channels.TryGetValue(107+i,out var value)){
            if(!Valid(value))return false;
            next[i]=(float)value;
            if(!Valid(next[i]))return false;
        }
        scale=next;return true;
    }
    static bool Valid(double v)=>double.IsFinite(v)&&v>0&&v<=10;
}
