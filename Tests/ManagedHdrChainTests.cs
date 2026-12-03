using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedHdrChainTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed HDR chain: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float F(JsonElement e,string k)=>e.GetProperty(k).GetSingle();
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected chain rejection");}
    public static void Run(string resources,string root){
        string path=Path.Combine(resources,"SfxMisc(5).fchunk");if(!File.Exists(path))path=Path.Combine(resources,"SfxMisc.fchunk");var package=Package.Open(path,true);var lab=new HdrPassLab(package);
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-hdr-native-chain-oracle.json")));var r=oracle.RootElement;Need(S(r,"sourceSha")==package.Sha256,"source identity");int cases=0,pixels=0,stages=0,links=0;
        foreach(var e in r.GetProperty("cases").EnumerateArray()){
            var fixture=lab.PrepareNativeReduction(I(e,"pattern"),F(e,"previousLuminance"),F(e,"adaptation"));Need(fixture.Request.Length==I(e,"requestBytes")&&Hash(fixture.Request)==S(e,"requestSha256")&&fixture.OutputBytes==I(e,"outputBytes"),"exact graph wire bytes");
            var rows=e.GetProperty("stages").EnumerateArray().ToArray();Need(rows.Length==fixture.Stages.Length,"stage count");var synthetic=new byte[fixture.OutputBytes];
            for(int j=0;j<rows.Length;j++){
                var a=fixture.Stages[j];var b=rows[j];string tag=$"pattern {fixture.Pattern}, step {a.Step}";
                Need(a.Step==I(b,"step")&&a.Width==I(b,"width")&&a.Height==I(b,"height")&&a.Format==I(b,"format")&&a.Offset==I(b,"offset")&&a.Bytes==I(b,"bytes")&&a.RequestSha256==S(b,"requestSha256"),tag+" stage wire/layout");
                var deps=b.GetProperty("links").EnumerateArray().Select(v=>v.EnumerateArray().Select(x=>x.GetInt32()).ToArray()).ToArray();Need(a.Links.Length==deps.Length,tag+" dependency count");for(int k=0;k<deps.Length;k++){Need(a.Links[k].InputOrdinal==deps[k][0]&&a.Links[k].SourceOrdinal==deps[k][1],tag+" dependency");links++;}
                byte[] expected=File.ReadAllBytes(Path.Combine(root,"evidence",S(b,"expectedFile")));Need(Hash(expected)==S(b,"expectedSha256")&&expected.Length==a.Bytes&&a.Expected.Length==a.Bytes,tag+" independent buffer identity");
                for(int k=0;k<a.Bytes;k+=4){float cpu=BinaryPrimitives.ReadSingleLittleEndian(a.Expected.AsSpan(k,4)),reference=BinaryPrimitives.ReadSingleLittleEndian(expected.AsSpan(k,4));Need(float.IsFinite(cpu)&&Math.Abs((double)cpu-reference)<=3e-5+3e-5*Math.Abs(reference),tag+$" CPU pixel {k/4}");pixels++;}
                a.Expected.CopyTo(synthetic,a.Offset);stages++;
            }
            // Synthetic readback only: validate concatenated target slicing and
            // metrics using the managed expected buffers (not GPU execution).
            var exact=HdrPassLab.CompareNativeReduction(fixture,synthetic);Need(exact.Stages.All(s=>s.MaximumAbsoluteError==0&&s.MeanAbsoluteError==0&&s.ExactRedMatches==s.PixelCount&&s.BitwiseRedMatches==s.PixelCount),"synthetic exact chain readback");
            var last=fixture.Stages[^1];float old=BinaryPrimitives.ReadSingleLittleEndian(synthetic.AsSpan(last.Offset,4));float changed=old+1;BinaryPrimitives.WriteSingleLittleEndian(synthetic.AsSpan(last.Offset,4),changed);var diff=HdrPassLab.CompareNativeReduction(fixture,synthetic);Need(diff.Stages.Take(7).All(s=>s.MaximumAbsoluteError==0)&&diff.Stages[^1].MaximumAbsoluteError==Math.Abs((double)changed-old)&&diff.Stages[^1].ExactRedMatches==0,"isolated final-stage error");
            BinaryPrimitives.WriteSingleLittleEndian(synthetic.AsSpan(last.Offset,4),float.NaN);Reject(()=>HdrPassLab.CompareNativeReduction(fixture,synthetic));Reject(()=>HdrPassLab.CompareNativeReduction(fixture,Array.Empty<byte>()));cases++;
        }
        Reject(()=>lab.PrepareNativeReduction(3));Reject(()=>lab.PrepareNativeReduction(0,-1,.375f));Reject(()=>lab.PrepareNativeReduction(0,.75f,1.1f));
        Need(cases==2&&stages==16&&links==14&&pixels==43690,"corpus coverage");Console.WriteLine($"PASS managed native chain: {cases} exact graph hashes, {stages} stages, {links} links, {pixels} CPU pixels, synthetic readback metrics. No GPU.");
    }
}
