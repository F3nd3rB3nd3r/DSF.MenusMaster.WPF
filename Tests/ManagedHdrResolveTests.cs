using System.Security.Cryptography;
using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedHdrResolveTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed HDR resolve: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static float[] V(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(x=>x.GetSingle()).ToArray();
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Near(float a,float b,string tag)=>Need(float.IsFinite(a)&&MathF.Abs(a-b)<=.005f+.005f*MathF.Abs(b),tag);
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected resolve graph rejection");}
    public static void Run(string resources,string root){
        string path=Path.Combine(resources,"SfxMisc(5).fchunk");if(!File.Exists(path))path=Path.Combine(resources,"SfxMisc.fchunk");var package=Package.Open(path,true);var lab=new HdrPassLab(package);
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-hdr-native-resolve-oracle.json")));var r=oracle.RootElement;Need(S(r,"sourceSha")==package.Sha256,"source identity");int cases=0,stages=0,samples=0;
        foreach(var e in r.GetProperty("cases").EnumerateArray()){
            HdrEditorFrame? frame=e.GetProperty("editorMode").GetBoolean()?MakeFrame():null;Need(frame==null||frame.RgbSha256==S(e,"editorRgbSha256"),"editor RGB hash");
            var fixture=lab.PrepareNativeResolved(I(e,"pattern"),frame);Need(fixture.Resolved,"resolve flag");Need(fixture.Request.Length==I(e,"requestBytes")&&Hash(fixture.Request)==S(e,"requestSha256")&&fixture.OutputBytes==I(e,"outputBytes"),"graph identity");var raw=new byte[fixture.OutputBytes];var rows=e.GetProperty("stages").EnumerateArray().ToArray();Need(rows.Length==32,"stage count");
            for(int j=0;j<rows.Length;j++){
                var a=fixture.Stages[j];var b=rows[j];Need(a.Step==I(b,"step")&&a.Width==I(b,"width")&&a.Height==I(b,"height")&&a.Format==I(b,"format")&&a.Offset==I(b,"offset")&&a.Bytes==I(b,"bytes")&&a.SeedStep==I(b,"seedStep")&&a.RequestSha256==S(b,"requestSha256"),"stage wire identity "+j);
                var links=b.GetProperty("links").EnumerateArray().ToArray();Need(links.Length==a.Links.Length,"link count");for(int k=0;k<links.Length;k++){var l=a.Links[k];var q=links[k];Need(l.InputOrdinal==I(q,"inputOrdinal")&&l.Stage==S(q,"stage")&&l.Slot==I(q,"slot")&&l.SourceStep==I(q,"sourceStep"),"link identity");}
                int bpp=HdrNativeStorage.BytesPerPixel(a.Format);var texel=new byte[bpp];HdrNativeStorage.Encode(a.Format,V(b,"syntheticRaw"),texel);for(int pos=a.Offset;pos<a.Offset+a.Bytes;pos+=bpp)texel.CopyTo(raw,pos);stages++;
            }
            var report=lab.CompareNativeFull(fixture,raw);Need(report.Stages.Length==32&&report.EditorRgbSha256==frame?.RgbSha256&&report.AreaMapCandidateUid==HdrResolveEvidence.AreaUid,"report count");
            for(int j=0;j<rows.Length;j++){var exp=rows[j].GetProperty("samples").EnumerateArray().ToArray();var actual=report.Stages[j].Samples;Need(exp.Length==actual.Length,"sample count");for(int k=0;k<exp.Length;k++){var s=actual[k];Need(s.X==I(exp[k],"x")&&s.Y==I(exp[k],"y"),"sample coordinate");var cpu=V(exp[k],"expected");var gpu=V(exp[k],"gpu");for(int c=0;c<4;c++){Near(s.Cpu[c],cpu[c],$"step {j} CPU");Near(s.Gpu[c],gpu[c],$"step {j} readback");Near(s.AbsoluteError[c],MathF.Abs(cpu[c]-gpu[c]),"error");}samples++;}}
            // Corrupt a sampled R32F predecessor, rather than a synthetic stand-in.
            var prior=fixture.Stages[13];System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(prior.Offset,4),0x7fc00000);Reject(()=>lab.CompareNativeFull(fixture,raw));Reject(()=>lab.CompareNativeFull(fixture,Array.Empty<byte>()));cases++;
        }
        Reject(()=>lab.PrepareNativeResolved(3));Reject(()=>new HdrEditorFrame(new byte[4]));Need(cases==3&&stages==96&&samples==2166,"coverage");RunArithmetic(lab,root);Console.WriteLine("Managed HDR resolve: 3 graph identities, 96 stages, 2,166 conditioned samples, 56 analytic resolve fixtures; no GPU.");
    }
    static HdrEditorFrame MakeFrame(){var bytes=new byte[1280*720*4];for(int y=0;y<720;y++)for(int x=0;x<1280;x++){int p=4*(y*1280+x);bytes[p]=(byte)((x*3+y*5)%256);bytes[p+1]=(byte)((x*7+y*2)%256);bytes[p+2]=(byte)((x+y*11)%256);bytes[p+3]=173;}return new HdrEditorFrame(bytes);}
    static void RunArithmetic(HdrPassLab lab,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-hdr-resolve-arithmetic.json")));var r=oracle.RootElement;var info=lab.Inspect(31);Need(info.Supported&&info.Pixel.Opcodes.Contains(18)&&info.MissingPixelConstants.SequenceEqual(new[]{0,1,2,3}),"resolve metadata");
        foreach(var a in r.GetProperty("areaSamples").EnumerateArray()){var actual=lab.ResolveEvidence.AreaTexel(I(a,"x"),I(a,"y"));var expected=V(a,"rgba");for(int c=0;c<4;c++)Near(actual[c],expected[c],"area sample");}
        var all=r.GetProperty("cases").EnumerateArray().ToArray();const int w=1920,h=1080;var colors=new float[w*h*4];var weights=new float[colors.Length];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){int p=4*(y*w+x);colors[p]=((3*x+5*y)%251)/250f;colors[p+1]=((7*x+2*y)%241)/240f;colors[p+2]=((x+11*y)%239)/238f;colors[p+3]=((2*x+y)%19)/18f;}
        var bound=new Dictionary<int,HdrLabTexture>{{0,new(w,h,colors)},{1,new(w,h,weights)}};
        for(int mode=0;mode<7;mode++){
            Array.Clear(weights,0,weights.Length);for(int y=0;y<h;y++)for(int x=0;x<w;x++){int p=4*(y*w+x);if(mode==1){weights[p]=.25f;weights[p+1]=.5f;weights[p+2]=.75f;weights[p+3]=.125f;}else if(mode==2){weights[p]=((x+y)%5)/4f;weights[p+1]=((x*2+y)%7)/6f;weights[p+2]=((x+y*2)%9)/8f;weights[p+3]=((3*x+y)%11)/10f;}else if(mode>=3)weights[p+mode-3]=.5f;}
            var rows=all.Where(e=>I(e,"mode")==mode).ToArray();var coordinates=rows.Select(e=>((I(e,"x")+.5f)/w,(I(e,"y")+.5f)/h)).ToArray();var results=lab.EvaluateTextureInputsBatch(31,coordinates,bound,lab.SuggestedPixelConstants(31));
            for(int j=0;j<rows.Length;j++){var exp=V(rows[j],"expected");Need(results[j].Reads.Length==I(rows[j],"readCount"),"resolve branch/read count");for(int c=0;c<4;c++)Need(MathF.Abs(results[j].Color[c]-exp[c])<2e-5f,"resolve arithmetic");}
        }
        Need(all.Length==56,"arithmetic coverage");
    }
}
