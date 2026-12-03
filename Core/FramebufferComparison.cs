using System.Security.Cryptography;
namespace DSF.MenusMaster.Core;

public sealed record FramebufferDifference(int Width,int Height,int Pixels,int ChangedPixels,int MaxChannelDelta,double MeanAbsoluteChannelDelta,int? Left,int? Top,int? Right,int? Bottom,string BaselineRgbSha256,string CandidateRgbSha256) {
    public bool Exact=>ChangedPixels==0;
}
/// <summary>Compare two tightly packed D3D9 X8R8G8B8 readbacks; ignore the undefined X byte. No native device required.</summary>
public sealed record AlphaCopyDifference(FramebufferDifference Rgb,int ChangedAlphaPixels,int AlphaOnlyPixels,int MaxAlphaDelta,double MeanAbsoluteAlphaDelta,string BaselineRgbaSha256,string CandidateRgbaSha256) { public bool Exact=>Rgb.Exact&&ChangedAlphaPixels==0; }
public static class FramebufferComparison {
    // Only for actual A8R8G8B8 sources, not X8 presentation surfaces.
    public static AlphaCopyDifference CompareAlpha(byte[] baseline,byte[] candidate,int width,int height){
        var rgb=Compare(baseline,candidate,width,height);int count=0,alphaOnly=0,max=0;long sum=0;var rgbaA=new byte[baseline.Length];var rgbaB=new byte[candidate.Length];
        for(int p=0;p<baseline.Length;p+=4){int delta=Math.Abs(baseline[p+3]-candidate[p+3]);if(delta!=0){count++;if(baseline[p]==candidate[p]&&baseline[p+1]==candidate[p+1]&&baseline[p+2]==candidate[p+2])alphaOnly++;}max=Math.Max(max,delta);sum+=delta;
            for(int c=0;c<3;c++){rgbaA[p+c]=baseline[p+2-c];rgbaB[p+c]=candidate[p+2-c];}rgbaA[p+3]=baseline[p+3];rgbaB[p+3]=candidate[p+3];}
        return new(rgb,count,alphaOnly,max,(double)sum/rgb.Pixels,Convert.ToHexString(SHA256.HashData(rgbaA)).ToLowerInvariant(),Convert.ToHexString(SHA256.HashData(rgbaB)).ToLowerInvariant());
    }
    public static FramebufferDifference Compare(byte[] baseline,byte[] candidate,int width,int height){
        if(width<=0||height<=0||width>8192||height>8192)throw new ArgumentOutOfRangeException(nameof(width));
        int pixels=checked(width*height);if(baseline.Length!=checked(pixels*4)||candidate.Length!=baseline.Length)throw new InvalidDataException("Invalid packed framebuffer length");
        var rgbA=new byte[checked(pixels*3)];var rgbB=new byte[rgbA.Length];int changed=0,max=0,l=width,t=height,r=-1,b=-1;long total=0;
        for(int i=0;i<pixels;i++){int p=i*4,q=i*3;bool diff=false;for(int c=0;c<3;c++){int a=baseline[p+2-c],v=candidate[p+2-c],d=Math.Abs(a-v);rgbA[q+c]=(byte)a;rgbB[q+c]=(byte)v;total+=d;max=Math.Max(max,d);diff|=d!=0;}
            if(!diff)continue;changed++;int x=i%width,y=i/width;l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);}
        return new(width,height,pixels,changed,max,(double)total/(pixels*3L),changed==0?null:l,changed==0?null:t,changed==0?null:r,changed==0?null:b,Convert.ToHexString(SHA256.HashData(rgbA)).ToLowerInvariant(),Convert.ToHexString(SHA256.HashData(rgbB)).ToLowerInvariant());
    }
}
