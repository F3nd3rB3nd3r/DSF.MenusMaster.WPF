using System.Security.Cryptography;
using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedHdrFullTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed HDR full: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float[] V(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(x=>x.GetSingle()).ToArray();
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Near(float a,float b,string tag)=>Need(float.IsFinite(a)&&MathF.Abs(a-b)<=.005f+.005f*MathF.Abs(b),tag);
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected full graph rejection");}
    public static void Run(string resources,string root){
        string path=Path.Combine(resources,"SfxMisc(5).fchunk");if(!File.Exists(path))path=Path.Combine(resources,"SfxMisc.fchunk");var package=Package.Open(path,true);var lab=new HdrPassLab(package);
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-hdr-native-full-oracle.json")));var r=oracle.RootElement;Need(S(r,"sourceSha")==package.Sha256,"source identity");int cases=0,stages=0,samples=0;
        foreach(var e in r.GetProperty("cases").EnumerateArray()){
            var fixture=lab.PrepareNativeFull(I(e,"pattern"));Need(fixture.Request.Length==I(e,"requestBytes")&&Hash(fixture.Request)==S(e,"requestSha256")&&fixture.OutputBytes==I(e,"outputBytes"),"graph identity");var raw=new byte[fixture.OutputBytes];var rows=e.GetProperty("stages").EnumerateArray().ToArray();Need(rows.Length==31,"stage count");
            for(int j=0;j<rows.Length;j++){
                var a=fixture.Stages[j];var b=rows[j];Need(a.Step==I(b,"step")&&a.Width==I(b,"width")&&a.Height==I(b,"height")&&a.Format==I(b,"format")&&a.Offset==I(b,"offset")&&a.Bytes==I(b,"bytes")&&a.SeedStep==I(b,"seedStep")&&a.RequestSha256==S(b,"requestSha256"),"stage wire identity "+j);
                var links=b.GetProperty("links").EnumerateArray().ToArray();Need(links.Length==a.Links.Length,"link count");for(int k=0;k<links.Length;k++){var l=a.Links[k];var q=links[k];Need(l.InputOrdinal==I(q,"inputOrdinal")&&l.Stage==S(q,"stage")&&l.Slot==I(q,"slot")&&l.SourceStep==I(q,"sourceStep"),"link identity");}
                int bpp=HdrNativeStorage.BytesPerPixel(a.Format);var texel=new byte[bpp];HdrNativeStorage.Encode(a.Format,V(b,"syntheticRaw"),texel);for(int pos=a.Offset;pos<a.Offset+a.Bytes;pos+=bpp)texel.CopyTo(raw,pos);stages++;
            }
            var report=lab.CompareNativeFull(fixture,raw);Need(report.Stages.Length==31,"report count");
            for(int j=0;j<rows.Length;j++){var exp=rows[j].GetProperty("samples").EnumerateArray().ToArray();var actual=report.Stages[j].Samples;Need(exp.Length==actual.Length,"sample count");for(int k=0;k<exp.Length;k++){var s=actual[k];Need(s.X==I(exp[k],"x")&&s.Y==I(exp[k],"y"),"sample coordinate");var cpu=V(exp[k],"expected");var gpu=V(exp[k],"gpu");for(int c=0;c<4;c++){Near(s.Cpu[c],cpu[c],$"step {j} CPU");Near(s.Gpu[c],gpu[c],$"step {j} readback");Near(s.AbsoluteError[c],MathF.Abs(cpu[c]-gpu[c]),"error");}samples++;}}
            // Corrupt a sampled R32F predecessor, rather than a synthetic stand-in.
            var prior=fixture.Stages[13];System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(prior.Offset,4),0x7fc00000);Reject(()=>lab.CompareNativeFull(fixture,raw));Reject(()=>lab.CompareNativeFull(fixture,Array.Empty<byte>()));cases++;
        }
        Reject(()=>lab.PrepareNativeFull(3));Need(cases==2&&stages==62&&samples==1394,"coverage");Console.WriteLine("Managed HDR full: 2 graph identities, 62 stages, 1,394 conditioned samples; no GPU.");
    }
}
