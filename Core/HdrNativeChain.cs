using System.Buffers.Binary;
using System.Security.Cryptography;
namespace DSF.MenusMaster.Core;

public sealed record HdrChainLink(int InputOrdinal,int SourceOrdinal);
public sealed record HdrChainStage(int Step,int Width,int Height,int Format,int Offset,int Bytes,HdrChainLink[] Links,string RequestSha256,string ExpectedSha256,byte[] Expected);
public sealed record HdrNativeChainFixture(int Pattern,float PreviousLuminance,float Adaptation,byte[] Request,int OutputBytes,HdrChainStage[] Stages);
public sealed record HdrChainComparison(int Step,int Width,int Height,int Format,int PixelCount,int ExactRedMatches,int BitwiseRedMatches,double MaximumAbsoluteError,double MeanAbsoluteError,float CpuCenter,float GpuCenter,double CpuMean,double GpuMean,string RawTargetSha256);
public sealed record HdrNativeChainReport(string Scope,int Pattern,float PreviousLuminance,float Adaptation,HdrChainComparison[] Stages);

public sealed partial class HdrPassLab {
    static string ChainHash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    // Chosen experimental graph, not proven native resource ownership. HDG1
    // embeds existing HDP1 descriptors. Linked slot upload payloads are ignored
    // by native execution; only stage 6 slot 0 and stage 13 slot 1 are uploaded.
    public HdrNativeChainFixture PrepareNativeReduction(int pattern,float previousLuminance=.75f,float adaptation=.375f){
        if(pattern is not (0 or 1)||!float.IsFinite(previousLuminance)||previousLuminance<0||!float.IsFinite(adaptation)||adaptation<0||adaptation>1)throw new InvalidDataException("Invalid native reduction fixture");
        var expected=new Dictionary<int,byte[]>();
        ExecuteReductionFixtureCore(pattern,previousLuminance,adaptation,true,(step,t)=>{
            var bytes=new byte[checked(t.Width*t.Height*4)];for(int i=0;i<t.Width*t.Height;i++)BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i*4,4),t.Rgba[i*4]);expected.Add(step,bytes);
        });
        using var memory=new MemoryStream();using var w=new BinaryWriter(memory);w.Write(0x31474448u);w.Write(8);
        var stages=new List<HdrChainStage>();var offset=0;
        for(int step=6;step<=13;step++){
            var constants=new Dictionary<int,float[]>();var uniform=new Dictionary<int,float[]>();if(step==13){constants.Add(0,new[]{adaptation,0f,0f,0f});uniform.Add(1,new[]{previousLuminance,0f,0f,1f});}
            var fixture=PrepareNativeFixtureCore(step,pattern,constants,new Dictionary<int,float[]>(),uniform);
            if(fixture.Format!=114||fixture.OutputBytes!=expected[step].Length||fixture.Inputs[0].Stage!="pixel"||fixture.Inputs[0].Slot!=0||fixture.Inputs[0].Format!=114)throw new InvalidDataException("Unexpected reduction format");
            HdrChainLink[] links=step==6?Array.Empty<HdrChainLink>():new[]{new HdrChainLink(0,step-7)};
            if(step>6&&(fixture.Inputs[0].Width!=stages[^1].Width||fixture.Inputs[0].Height!=stages[^1].Height))throw new InvalidDataException("Reduction dependency extent mismatch");
            if(fixture.Inputs.Length!=(step==13?2:1)||(step==13&&(fixture.Inputs[1].Slot!=1||fixture.Inputs[1].Stage!="pixel"||fixture.Inputs[1].Format!=114||fixture.Inputs[1].Width!=1||fixture.Inputs[1].Height!=1)))throw new InvalidDataException("Unexpected reduction sampler profile");
            w.Write(fixture.Request.Length);w.Write(fixture.OutputBytes);w.Write(links.Length);w.Write(fixture.Request);foreach(var link in links){w.Write(link.InputOrdinal);w.Write(link.SourceOrdinal);}
            stages.Add(new(step,fixture.Width,fixture.Height,fixture.Format,offset,fixture.OutputBytes,links,ChainHash(fixture.Request),ChainHash(expected[step]),expected[step]));offset=checked(offset+fixture.OutputBytes);
        }
        w.Flush();return new(pattern,previousLuminance,adaptation,memory.ToArray(),offset,stages.ToArray());
    }
    public static HdrNativeChainReport CompareNativeReduction(HdrNativeChainFixture fixture,byte[] raw){
        if(raw.Length!=fixture.OutputBytes||fixture.Stages.Length!=8)throw new InvalidDataException("Invalid chain readback extent");
        var comparisons=new List<HdrChainComparison>();int cursor=0;
        foreach(var stage in fixture.Stages){
            if(stage.Offset!=cursor||stage.Format!=114||stage.Bytes!=checked(stage.Width*stage.Height*4)||stage.Expected.Length!=stage.Bytes||stage.Bytes>raw.Length-cursor)throw new InvalidDataException("Invalid chain stage layout");
            var bytes=raw.AsSpan(cursor,stage.Bytes);double max=0,sum=0,cpuSum=0,gpuSum=0;int exact=0,bits=0;int pixels=stage.Width*stage.Height;
            for(int i=0;i<pixels;i++){
                var c=stage.Expected.AsSpan(i*4,4);var g=bytes.Slice(i*4,4);float cpu=BinaryPrimitives.ReadSingleLittleEndian(c),gpu=BinaryPrimitives.ReadSingleLittleEndian(g);
                if(!float.IsFinite(cpu)||!float.IsFinite(gpu))throw new InvalidDataException($"Nonfinite R32F readback at step {stage.Step}, pixel {i}");
                double d=Math.Abs((double)cpu-gpu);max=Math.Max(max,d);sum+=d;cpuSum+=cpu;gpuSum+=gpu;if(cpu==gpu)exact++;if(c.SequenceEqual(g))bits++;
            }
            int center=4*((stage.Height/2)*stage.Width+stage.Width/2);
            comparisons.Add(new(stage.Step,stage.Width,stage.Height,stage.Format,pixels,exact,bits,max,sum/pixels,BinaryPrimitives.ReadSingleLittleEndian(stage.Expected.AsSpan(center,4)),BinaryPrimitives.ReadSingleLittleEndian(bytes.Slice(center,4)),cpuSum/pixels,gpuSum/pixels,Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()));cursor+=stage.Bytes;
        }
        if(cursor!=raw.Length)throw new InvalidDataException("Trailing readback data");
        return new("Experimental same-device GPU R32F reduction (6–13); explicit synthetic source and adaptation fixtures; per-pixel comparison with independent managed CPU chain. Not native game ownership or visual parity.",fixture.Pattern,fixture.PreviousLuminance,fixture.Adaptation,comparisons.ToArray());
    }
}
