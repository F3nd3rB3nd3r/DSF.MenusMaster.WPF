using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;

namespace DSF.MenusMaster.Core;

public sealed record HdrBloomStage(int Step,int Width,int Height,int Format,int Offset,int Bytes,int SourceStep,int AccumulationSeedStep,string RequestSha256,string ExpectedSha256,byte[] Expected);
public sealed record HdrNativeBloomFixture(int Pattern,float Luminance,float Threshold,byte[] Request,int OutputBytes,HdrBloomStage[] Stages);
public sealed record HdrBloomComparison(int Step,int SourceStep,int AccumulationSeedStep,int Width,int Height,int Pixels,int BitwiseTexels,double[] MaximumAbsoluteError,double[] MeanAbsoluteError,float[] CpuCenter,float[] GpuCenter,double[] CpuMean,double[] GpuMean,string RawTargetSha256);
public sealed record HdrNativeBloomReport(string Scope,int Pattern,float Luminance,float Threshold,HdrBloomComparison[] Stages);

public sealed partial class HdrPassLab {
    // Candidate sampler graph. The six upsample passes share an accumulation
    // destination in all 13 captures; texture-to-surface ownership is unproven.
    // Repeated captured slot-zero pointers constrain branch choices 23–27.
    static readonly int[] BloomSources={-1,14,15,16,17,18,19,20,21,20,19,18,17,16};
    sealed record BloomImage(int Width,int Height,Vector4[] Values);
    static Vector4 BloomHalf(Vector4 c){
        var r=new Vector4((float)(Half)c.X,(float)(Half)c.Y,(float)(Half)c.Z,(float)(Half)c.W);
        if(!float.IsFinite(r.X)||!float.IsFinite(r.Y)||!float.IsFinite(r.Z)||!float.IsFinite(r.W))throw new InvalidDataException("Nonfinite FP16 bloom value");return r;
    }
    static float[] BloomArray(Vector4 c)=>new[]{c.X,c.Y,c.Z,c.W};
    static Vector4 BloomSample(BloomImage image,float u,float v){
        float x=u*image.Width-.5f,y=v*image.Height-.5f;int ix=(int)MathF.Floor(x),iy=(int)MathF.Floor(y);float a=x-ix,b=y-iy;
        Vector4 At(int px,int py)=>image.Values[Math.Clamp(py,0,image.Height-1)*image.Width+Math.Clamp(px,0,image.Width-1)];
        var p=At(ix,iy);var q=At(ix,iy+1);return (p+(At(ix+1,iy)-p)*a)*(1-b)+(q+(At(ix+1,iy+1)-q)*a)*b;
    }
    public HdrNativeBloomFixture PrepareNativeBloom(int pattern,float luminance=.25f,float threshold=.125f){
        if(pattern is not (0 or 1)||!float.IsFinite(luminance)||luminance<=0||!float.IsFinite(threshold)||threshold<0)throw new InvalidDataException("Invalid bloom fixture");
        if(capture.BloomAccumulations.Length!=capture.HdrFrames.Length||capture.BloomAccumulations.Length!=13)throw new InvalidDataException("Missing shared bloom destination capture evidence");
        var images=new Dictionary<int,BloomImage>();var first=Inspect(14).Slots.Single(s=>s.Slot==0);
        var initial=new BloomImage(first.Width,first.Height,new Vector4[checked(first.Width*first.Height)]);
        for(int y=0;y<initial.Height;y++)for(int x=0;x<initial.Width;x++){var c=Texel(0,x,y,pattern);initial.Values[y*initial.Width+x]=BloomHalf(new(c[0],c[1],c[2],c[3]));}
        var stages=new List<HdrBloomStage>();using var memory=new MemoryStream();using var w=new BinaryWriter(memory);w.Write(0x32474448u);w.Write(14);int offset=0;
        var weights=new[]{BitConverter.Int32BitsToSingle(0x3dfd690a),BitConverter.Int32BitsToSingle(0x3d5efe84),BitConverter.Int32BitsToSingle(0x3e4f5cdb),BitConverter.Int32BitsToSingle(0x3e745dfd)};
        for(int step=14;step<=27;step++){
            var captured=capture.Steps[step];var info=Inspect(step);int sourceStep=BloomSources[step-14],seedStep=step>=23?step-1:-1;var source=sourceStep<0?initial:images[sourceStep];var target=captured.Target;
            if(target.Format!=113||info.Slots.Single(s=>s.Slot==0).Width!=source.Width||info.Slots.Single(s=>s.Slot==0).Height!=source.Height||info.Slots.Single(s=>s.Slot==0).Filter!=2)throw new InvalidDataException("Bloom descriptor mismatch");
            int State(string key)=>captured.State.GetProperty(key).GetInt32();
            if(State("ALPHABLENDENABLE")!=(seedStep<0?0:1)||State("COLORWRITEENABLE")!=15||State("SEPARATEALPHABLENDENABLE")!=(seedStep<0?0:1)||State("BLENDOP")!=1||(seedStep>=0&&(State("SRCBLEND")!=2||State("DESTBLEND")!=2||State("SRCBLENDALPHA")!=2||State("DESTBLENDALPHA")!=2||State("BLENDOPALPHA")!=1)))throw new InvalidDataException("Bloom state mismatch");
            if(step>=23&&captured.Samples.Single(s=>s.Slot==0).TexturePointer!=capture.Steps[sourceStep+1].Samples.Single(s=>s.Slot==0).TexturePointer)throw new InvalidDataException("Bloom repeated texture pointer mismatch");
            var constants=new Dictionary<int,float[]>();var vertex=new Dictionary<int,float[]>();var uniforms=new Dictionary<int,float[]>();
            if(step==14){constants.Add(0,new[]{threshold,0f,0f,0f});vertex.Add(0,new[]{luminance,0f,0f,1f});uniforms.Add(1,new[]{luminance,0f,0f,1f});}
            var fixture=PrepareNativeFixtureCore(step,pattern,constants,vertex,uniforms);
            if(fixture.Inputs.Length!=(step==14?3:1)||fixture.Inputs[0].Stage!="pixel"||fixture.Inputs[0].Slot!=0||fixture.Inputs[0].Format!=113)throw new InvalidDataException("Bloom sampler profile");
            var result=new BloomImage(target.Width,target.Height,new Vector4[checked(target.Width*target.Height)]);var seed=seedStep<0?null:images[seedStep];if(seed!=null&&(seed.Width!=result.Width||seed.Height!=result.Height))throw new InvalidDataException("Bloom accumulation extent");
            var vc=constantCache[step];var expected=new byte[fixture.OutputBytes];
            for(int y=0;y<result.Height;y++)for(int x=0;x<result.Width;x++){
                int p=y*result.Width+x;float u=(x+.5f)/result.Width,v=(y+.5f)/result.Height;Vector4 color;
                if(step==14){color=BloomSample(source,u,v);float l=MathF.Max(color.X*.299f+color.Y*.587f+color.Z*.114f,.0001f);color.W=Math.Clamp(l-(luminance+threshold),0f,1f)/l;}
                else{
                    Vector4 Tap(int reg,float sign)=>BloomSample(source,u+vc[reg][0]*sign,v+vc[reg][1]*sign);
                    color=Tap(1,-1)*weights[0]+Tap(0,-1)*weights[1]+Tap(2,-1)*weights[2]+BloomSample(source,u,v)*weights[3]+Tap(2,1)*weights[2]+Tap(1,1)*weights[0]+Tap(0,1)*weights[1];
                }
                // Check the fast full-buffer model against the original managed
                // token evaluator at border/center points before blending.
                if((x==0&&y==0)||(x==result.Width/2&&y==result.Height/2)||(x==result.Width-1&&y==result.Height-1)){
                    var token=EvaluateCore(step,u,v,constants,(slot,a,b)=>slot==1?new[]{luminance,0f,0f,1f}:BloomArray(source.Values[b*source.Width+a]),false,vertex).Color;
                    if(BloomArray(color).Zip(token).Any(t=>MathF.Abs(t.First-t.Second)>0.00015f+0.00015f*MathF.Abs(t.Second)))throw new InvalidDataException($"Bloom arithmetic mismatch at {step}:{x},{y}");
                }
                if(seed!=null)color+=seed.Values[p];color=BloomHalf(color);result.Values[p]=color;
                var span=expected.AsSpan(p*8,8);BinaryPrimitives.WriteUInt16LittleEndian(span,BitConverter.HalfToUInt16Bits((Half)color.X));BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(2),BitConverter.HalfToUInt16Bits((Half)color.Y));BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(4),BitConverter.HalfToUInt16Bits((Half)color.Z));BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(6),BitConverter.HalfToUInt16Bits((Half)color.W));
            }
            images.Add(step,result);w.Write(fixture.Request.Length);w.Write(fixture.OutputBytes);w.Write(sourceStep<0?0:1);w.Write(seedStep<0?uint.MaxValue:(uint)(seedStep-14));w.Write(fixture.Request);if(sourceStep>=0){w.Write(0);w.Write(sourceStep-14);}
            stages.Add(new(step,target.Width,target.Height,113,offset,expected.Length,sourceStep,seedStep,ChainHash(fixture.Request),ChainHash(expected),expected));offset=checked(offset+expected.Length);
        }
        w.Flush();return new(pattern,luminance,threshold,memory.ToArray(),offset,stages.ToArray());
    }
    public static HdrNativeBloomReport CompareNativeBloom(HdrNativeBloomFixture fixture,byte[] raw){
        if(raw.Length!=fixture.OutputBytes||fixture.Stages.Length!=14)throw new InvalidDataException("Invalid bloom readback extent");var rows=new List<HdrBloomComparison>();int cursor=0;
        foreach(var s in fixture.Stages){if(s.Offset!=cursor||s.Format!=113||s.Bytes!=checked(s.Width*s.Height*8)||s.Expected.Length!=s.Bytes||s.Bytes>raw.Length-cursor)throw new InvalidDataException("Invalid bloom stage layout");var bytes=raw.AsSpan(cursor,s.Bytes);int pixels=s.Width*s.Height,exact=0;var max=new double[4];var sum=new double[4];var cpu=new double[4];var gpu=new double[4];float[] cc=Array.Empty<float>(),gc=Array.Empty<float>();
            for(int p=0;p<pixels;p++){var a=s.Expected.AsSpan(p*8,8);var b=bytes.Slice(p*8,8);if(a.SequenceEqual(b))exact++;var c=HdrNativeStorage.Decode(113,a);var g=HdrNativeStorage.Decode(113,b);if(!c.All(float.IsFinite)||!g.All(float.IsFinite))throw new InvalidDataException($"Nonfinite bloom pixel {s.Step}:{p}");for(int k=0;k<4;k++){double e=Math.Abs((double)c[k]-g[k]);max[k]=Math.Max(max[k],e);sum[k]+=e;cpu[k]+=c[k];gpu[k]+=g[k];}if(p==(s.Height/2)*s.Width+s.Width/2){cc=c;gc=g;}}
            rows.Add(new(s.Step,s.SourceStep,s.AccumulationSeedStep,s.Width,s.Height,pixels,exact,max,sum.Select(x=>x/pixels).ToArray(),cc,gc,cpu.Select(x=>x/pixels).ToArray(),gpu.Select(x=>x/pixels).ToArray(),Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()));cursor+=s.Bytes;
        }if(cursor!=raw.Length)throw new InvalidDataException("Trailing bloom bytes");return new("Experimental same-device FP16 bloom 14–27; captured shared accumulation destination and ONE+ONE states, repeated pointer-constrained candidate links, synthetic luminance/threshold, linear level-zero approximation. No game surface identity or GPU parity claim.",fixture.Pattern,fixture.Luminance,fixture.Threshold,rows.ToArray());
    }
}
