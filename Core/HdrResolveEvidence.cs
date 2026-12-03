using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
namespace DSF.MenusMaster.Core;

// Authenticated capture manifest and original serialized area-map DDS.
// This does not establish a runtime texture pointer -> DDS identity.
public sealed class HdrResolveEvidence {
    public const string ManifestSha="e5a4f1629661bfe9550874746c0bc1a04bed0949527bf2c0e55e550d81aa9c35";
    public const string AreaUid="30f21cff3475262d",AreaDdsSha="1b687fe9051fb315203dc33255dfe8b5780fe87567ad6e9b23caa51ae0d9f5ff";
    public CompositionStep Step {get;}
    readonly byte[] area;
    static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    HdrResolveEvidence(CompositionStep step,byte[] areaBytes){Step=step;area=areaBytes;}
    public static HdrResolveEvidence Read(Package misc){
        if(misc.Sha256!=CapturedCompositionGraph.MiscSha)throw new InvalidDataException("Resolve requires authenticated SfxMisc");
        using var s=typeof(HdrResolveEvidence).Assembly.GetManifestResourceStream("DSF.MenusMaster.Core.HdrResolveCapture.json")??throw new InvalidDataException("Missing resolve capture evidence");using var m=new MemoryStream();s.CopyTo(m);byte[] b=m.ToArray();if(Hash(b)!=ManifestSha)throw new InvalidDataException("Resolve capture manifest hash mismatch");
        using var doc=JsonDocument.Parse(b);var r=doc.RootElement.GetProperty("resolve");
        static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
        static CompositionSurface Surface(JsonElement e)=>new(I(e,"width"),I(e,"height"),I(e,"format"));
        var samples=r.GetProperty("sampledSlots").EnumerateArray().Select(e=>new CompositionSample(I(e,"stage"),S(e,"ptr"),Surface(e),I(e,"stage") switch{0=>new[]{"g_samDiffuseMap"},1=>new[]{"g_samAreaMap"},_=>Array.Empty<string>()},Array.Empty<int>(),e.GetProperty("sampler").Clone())).ToArray();
        var step=new CompositionStep(31,S(r,"pair"),Surface(r.GetProperty("target")),I(r,"firstFrame"),I(r,"firstRow"),I(r,"observedAcrossFrames"),new[]{"0fb4b59564000000"},samples,Array.Empty<int>(),r.GetProperty("vertexConstantBlocks").Clone(),r.GetProperty("state").Clone());
        if(step.Pair!="0x9F53016F/0x5FABC78E"||step.Target!=new CompositionSurface(1920,1080,21)||step.ObservedAcrossFrames!=13)throw new InvalidDataException("Unexpected resolve profile");
        var matches=misc.Textures.Where(t=>t.Width==165&&t.Height==165).ToArray();if(matches.Length!=1||matches[0].Uid!=AreaUid||matches[0].Offset!=0x285530)throw new InvalidDataException("Area-map candidate identity mismatch");var dds=misc.ReadTexture(matches[0]);
        if(dds.Length!=128+165*165*4||Hash(dds)!=AreaDdsSha)throw new InvalidDataException("Area-map candidate hash mismatch");
        uint U(int p)=>BinaryPrimitives.ReadUInt32LittleEndian(dds.AsSpan(p,4));
        if(U(0)!=0x20534444||U(4)!=124||U(12)!=165||U(16)!=165||U(76)!=32||U(80)!=65||U(84)!=0||U(88)!=32||U(92)!=255||U(96)!=65280||U(100)!=16711680||U(104)!=0xff000000)throw new InvalidDataException("Area-map candidate DDS channel layout mismatch");
        // Original package hash authenticates the static material/effect binding;
        // resolve's runtime slot 1 is overridden by the full-size weight target.
        var materials=misc.ReadMaterialCatalog();
        foreach(var id in new[]{"e012e585ecf0702c","e012e58601f1702c"}){
            var material=materials.Single(m=>m.Uid==id);
            if(material.Passes.Count!=12||material.Passes.Any(p=>p.Parameters.Count(t=>t.Name=="g_texAreaMap"&&t.Type==9&&t.Words.SequenceEqual(new uint[]{0xff1cf230,0x2d267534,0,0}))!=1))throw new InvalidDataException("Original serialized area-map binding mismatch");
        }
        // DDS is low-byte R, then G, B, A; do not treat as D3D A8 BGRA storage.
        return new(step,dds[128..]);
    }
    public float[] AreaTexel(int x,int y){if(x<0||y<0||x>=165||y>=165)throw new ArgumentOutOfRangeException();int p=4*(y*165+x);return new[]{area[p]/255f,area[p+1]/255f,area[p+2]/255f,area[p+3]/255f};}
}

// Explicit bounded bridge from editor presentation, not scene-linear HDR.
// The unused X byte is intentionally ignored and sampled alpha is 1.
public sealed class HdrEditorFrame {
    public const int Width=1280,Height=720;
    readonly byte[] bytes;
    public string RgbSha256 {get;}
    public HdrEditorFrame(byte[] bgrx){if(bgrx.Length!=Width*Height*4)throw new InvalidDataException("Expected complete 1280x720 BGRX editor readback");bytes=(byte[])bgrx.Clone();var rgb=new byte[Width*Height*3];for(int p=0,j=0;p<bytes.Length;p+=4){rgb[j++]=bytes[p+2];rgb[j++]=bytes[p+1];rgb[j++]=bytes[p];}RgbSha256=Convert.ToHexString(SHA256.HashData(rgb)).ToLowerInvariant();}
    public float[] SampleScene(int x,int y){if(x<0||y<0||x>=1920||y>=1080)throw new ArgumentOutOfRangeException();int sx=(2*x+1)*Width/(2*1920),sy=(2*y+1)*Height/(2*1080),p=4*(sy*Width+sx);return new[]{bytes[p+2]/255f,bytes[p+1]/255f,bytes[p]/255f,1f};}
}
