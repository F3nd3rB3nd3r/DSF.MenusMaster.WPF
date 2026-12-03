using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedHdrBloomTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed HDR bloom: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float F(JsonElement e,string k)=>e.GetProperty(k).GetSingle();
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Near(double a,double b,string tag)=>Need(double.IsFinite(a)&&Math.Abs(a-b)<=.004+.004*Math.Abs(b),tag);
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected bloom rejection");}
    public static void Run(string resources,string root){
        string path=Path.Combine(resources,"SfxMisc(5).fchunk");if(!File.Exists(path))path=Path.Combine(resources,"SfxMisc.fchunk");var package=Package.Open(path,true);var lab=new HdrPassLab(package);
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-hdr-native-bloom-oracle.json")));var r=oracle.RootElement;Need(S(r,"sourceSha")==package.Sha256,"source identity");int cases=0,stages=0,pixels=0,samples=0;
        foreach(var e in r.GetProperty("cases").EnumerateArray()){
            var fixture=lab.PrepareNativeBloom(I(e,"pattern"),F(e,"luminance"),F(e,"threshold"));Need(fixture.Request.Length==I(e,"requestBytes")&&Hash(fixture.Request)==S(e,"requestSha256")&&fixture.OutputBytes==I(e,"outputBytes"),"graph bytes");var raw=new byte[fixture.OutputBytes];
            var rows=e.GetProperty("stages").EnumerateArray().ToArray();Need(rows.Length==fixture.Stages.Length,"stage count");
            for(int j=0;j<rows.Length;j++){
                var a=fixture.Stages[j];var b=rows[j];string tag=$"pattern {fixture.Pattern}, step {a.Step}";Need(a.Step==I(b,"step")&&a.Width==I(b,"width")&&a.Height==I(b,"height")&&a.Format==I(b,"format")&&a.Offset==I(b,"offset")&&a.Bytes==I(b,"bytes")&&a.SourceStep==I(b,"sourceStep")&&a.AccumulationSeedStep==I(b,"accumulationSeedStep")&&a.RequestSha256==S(b,"requestSha256"),tag+" wire/layout");
                // Float instruction order may differ by an FP16 rounding unit;
                // check stored sample values and per-channel mean numerically.
                foreach(var sample in b.GetProperty("samples").EnumerateArray()){
                    var c=HdrNativeStorage.Decode(113,a.Expected.AsSpan(8*(I(sample,"y")*a.Width+I(sample,"x")),8));var expected=sample.GetProperty("expected").EnumerateArray().Select(v=>v.GetSingle()).ToArray();for(int k=0;k<4;k++)Near(c[k],expected[k],tag+" sample");samples++;
                }
                a.Expected.CopyTo(raw,a.Offset);pixels+=a.Width*a.Height;stages++;
            }
            var exact=HdrPassLab.CompareNativeBloom(fixture,raw);Need(exact.Stages.All(x=>x.BitwiseTexels==x.Pixels&&x.MaximumAbsoluteError.All(v=>v==0)&&x.MeanAbsoluteError.All(v=>v==0)),"synthetic exact GPU metrics");
            for(int j=0;j<rows.Length;j++){var mean=rows[j].GetProperty("mean").EnumerateArray().Select(x=>x.GetDouble()).ToArray();for(int k=0;k<4;k++)Near(exact.Stages[j].CpuMean[k],mean[k],$"step {j+14} mean");}
            var last=fixture.Stages[^1];var v0=HdrNativeStorage.Decode(113,raw.AsSpan(last.Offset,8));BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(last.Offset,2),BitConverter.HalfToUInt16Bits((Half)(v0[0]+1)));var different=HdrPassLab.CompareNativeBloom(fixture,raw);Need(different.Stages.Take(13).All(x=>x.MaximumAbsoluteError.All(v=>v==0))&&different.Stages[^1].MaximumAbsoluteError[0]>.9&&different.Stages[^1].MaximumAbsoluteError.Skip(1).All(v=>v==0)&&different.Stages[^1].BitwiseTexels==different.Stages[^1].Pixels-1,"one-channel isolated change");
            BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(last.Offset,2),0x7e00);Reject(()=>HdrPassLab.CompareNativeBloom(fixture,raw));Reject(()=>HdrPassLab.CompareNativeBloom(fixture,Array.Empty<byte>()));cases++;
        }
        Reject(()=>lab.PrepareNativeBloom(3));Reject(()=>lab.PrepareNativeBloom(0,0));Reject(()=>lab.PrepareNativeBloom(0,.25f,-1));Need(cases==2&&stages==28&&pixels==2197200&&samples==84,"coverage");Console.WriteLine("Managed HDR bloom: 2 graph identities, 28 stages, 84 stored sample checks and 2,197,200 synthetic comparison pixels. No GPU.");
    }
}
