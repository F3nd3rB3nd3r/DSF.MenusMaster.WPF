using System.Security.Cryptography;
using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedHdrNativeTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed HDR native fixture: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static float F(JsonElement e,string k)=>e.GetProperty(k).GetSingle();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float[] V(JsonElement e)=>e.EnumerateArray().Select(x=>x.GetSingle()).ToArray();
    static Dictionary<int,float[]> C(JsonElement e)=>e.EnumerateObject().ToDictionary(x=>int.Parse(x.Name),x=>V(x.Value));
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected fixture rejection");}
    public static void Run(string resources,string root){
        string path=Path.Combine(resources,"SfxMisc(5).fchunk");if(!File.Exists(path))path=Path.Combine(resources,"SfxMisc.fchunk");var package=Package.Open(path,true);Run(new HdrPassLab(package),package.Sha256,root);
    }
    public static void Run(HdrPassLab lab,string sha,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-hdr-native-oracle.json")));var r=oracle.RootElement;Need(S(r,"sourceSha")==sha,"source identity");int cases=0,inputs=0,samples=0;
        foreach(var e in r.GetProperty("cases").EnumerateArray()){
            int step=I(e,"step");var fixture=lab.PrepareNativeFixture(step,I(e,"pattern"),C(e.GetProperty("pixelConstants")),C(e.GetProperty("vertexTextureColors")));string tag=$"step {step}";
            Need(fixture.Width==I(e,"width")&&fixture.Height==I(e,"height")&&fixture.Format==I(e,"format")&&fixture.OutputBytes==I(e,"outputBytes"),tag+" target");
            Need(fixture.Request.Length==I(e,"requestBytes")&&Hash(fixture.Request)==S(e,"requestSha256"),tag+" exact request bytes");
            var tex=e.GetProperty("inputs").EnumerateArray().ToArray();Need(fixture.Inputs.Length==tex.Length,tag+" texture count");
            for(int i=0;i<tex.Length;i++){var a=fixture.Inputs[i];var b=tex[i];Need(a.Stage==S(b,"stage")&&a.Slot==I(b,"slot")&&a.Width==I(b,"width")&&a.Height==I(b,"height")&&a.Format==I(b,"format")&&a.AddressU==I(b,"addressU")&&a.AddressV==I(b,"addressV")&&a.Filter==I(b,"filter")&&a.Sha256==S(b,"sha256"),tag+" texture identity");inputs++;}
            var points=e.GetProperty("samples").EnumerateArray().ToArray();Need(fixture.Samples.Length==points.Length,tag+" samples");
            // Construct a synthetic readback, not a GPU result. Check pitch-free
            // packed target addressing and comparison metrics on all formats.
            var raw=new byte[fixture.OutputBytes];int bpp=HdrNativeStorage.BytesPerPixel(fixture.Format);
            for(int i=0;i<points.Length;i++){
                var a=fixture.Samples[i];var b=points[i];var expected=V(b.GetProperty("expected"));
                Need(a.X==I(b,"x")&&a.Y==I(b,"y")&&a.U==F(b,"u")&&a.V==F(b,"v"),tag+" coordinate");
                // Quantized half and UNORM outputs can differ at rounding ties.
                // Keep the bound at one destination storage unit for comparison.
                for(int k=0;k<4;k++){float tolerance=fixture.Format switch{21=>1f/255+1e-6f,23=>1f/(k==1?63:31)+1e-6f,113=>MathF.Max(1e-5f,MathF.Abs(expected[k])/1024),_=>3e-5f+3e-5f*MathF.Abs(expected[k])};Need(MathF.Abs(a.Expected[k]-expected[k])<=tolerance,tag+" expected channel");}
                HdrNativeStorage.Encode(fixture.Format,a.Expected,raw.AsSpan((a.Y*fixture.Width+a.X)*bpp,bpp));samples++;
            }
            var comparison=HdrPassLab.CompareNative(fixture,raw);Need(comparison.RawTargetSha256==Hash(raw)&&comparison.Samples.Length==points.Length&&comparison.MaximumAbsoluteError==0&&comparison.MeanAbsoluteError==0,tag+" synthetic exact readback");
            Reject(()=>HdrPassLab.CompareNative(fixture,Array.Empty<byte>()));cases++;
        }
        Need(cases==31&&inputs==37&&samples==697,"corpus coverage");
        var c=lab.PrepareNativeFixture(0,0,new Dictionary<int,float[]>{{0,new[]{.25f,.5f,.75f,1f}}},new Dictionary<int,float[]>());var bad=new byte[c.OutputBytes];var report=HdrPassLab.CompareNative(c,bad);Need(report.MaximumAbsoluteError==1f&&report.MeanAbsoluteError==.625,"nonzero readback error");
        Reject(()=>lab.PrepareNativeFixture(0,0,new Dictionary<int,float[]>(),new Dictionary<int,float[]>()));
        Reject(()=>lab.PrepareNativeFixture(14,0,lab.SuggestedPixelConstants(14),new Dictionary<int,float[]>()));
        Reject(()=>lab.PrepareNativeFixture(0,4,new Dictionary<int,float[]>{{0,new[]{.25f,.5f,.75f,1f}}},new Dictionary<int,float[]>()));
        // Independent channel-order checks and explicit RGBA32F vertex storage.
        Span<byte> rgba=stackalloc byte[16];HdrNativeStorage.Encode(116,new[]{.25f,-2f,3.5f,.75f},rgba);Need(HdrNativeStorage.Decode(116,rgba).SequenceEqual(new[]{.25f,-2f,3.5f,.75f}),"RGBA32F");
        HdrNativeStorage.Encode(21,new[]{1f,0f,.5f,.25f},rgba[..4]);Need(rgba[..4].SequenceEqual(new byte[]{128,0,255,64}),"BGRA8 memory order");
        HdrNativeStorage.Encode(23,new[]{1f,1f,1f,1f},rgba[..2]);Need(rgba[0]==255&&rgba[1]==255,"RGB565 packing");
        Console.WriteLine($"PASS managed native HDR fixture: {cases} exact wire hashes, {inputs} textures, {samples} sample expectations and synthetic readback checks. No GPU.");
    }
}
