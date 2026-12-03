using System.Security.Cryptography;
using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record CompositionSurface(int Width,int Height,int Format);
public sealed record CompositionSample(int Slot,string TexturePointer,CompositionSurface Surface,string[] DeclaredSamplerNames,int[] EarlierDescriptorMatches,JsonElement Sampler);
public sealed record CompositionStep(int Step,string Pair,CompositionSurface Target,int FirstFrame,int FirstRow,int ObservedAcrossFrames,string[] MatchingEffects,CompositionSample[] Samples,int[] MissingDeclaredSamplerSlots,JsonElement VertexConstantBlocks,JsonElement State);
public sealed record CompositionCopy(int Frame,int Pid,int BeforeRow,string Source,string Destination,int Filter,int[] SourceDesc,int[] DestinationDesc);
public sealed record CompositionBloomAccumulation(int Frame,int Pid,string Target,int FirstRow,int LastRow,CompositionSurface Surface);
public sealed record CompositionCaptureReport(string Scope,string ManifestSha,string SourceSha,string CaptureZipSha,int FrameCount,int[] HdrFrames,CompositionStep[] Steps,CompositionCopy[] Copies,CompositionBloomAccumulation[] BloomAccumulations);

/// <summary>Read-only capture evidence. Descriptor matches are possible dependencies, not proven edges; surface copies are actual observed edges.</summary>
public static class CapturedCompositionGraph {
    public const string ManifestSha="5bfc5f8564ae4d3a8f0419cb951a5249f37adaf565a6456f3327d0b5167f1553";
    public const string MiscSha="aec519cfabde5d625d4dfe4fe859021b7bbf6e1bcec427d21cc8a11a41621111";
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()??throw new InvalidDataException("Missing capture text");
    static int[] A(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(x=>x.GetInt32()).ToArray();
    static CompositionSurface Surface(JsonElement e)=>new(I(e,"width"),I(e,"height"),I(e,"format"));
    public static CompositionCaptureReport Read(Package misc){
        if(misc.Sha256!=MiscSha)throw new InvalidDataException("Exact audited retail SfxMisc required for HDR shader identification");
        using var stream=typeof(CapturedCompositionGraph).Assembly.GetManifestResourceStream("DSF.MenusMaster.Core.CapturePipeline.json")??throw new InvalidDataException("Missing embedded capture manifest");using var memory=new MemoryStream();stream.CopyTo(memory);var bytes=memory.ToArray();if(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()!=ManifestSha)throw new InvalidDataException("Capture manifest hash mismatch");
        using var doc=JsonDocument.Parse(bytes);var r=doc.RootElement;var pairs=r.GetProperty("pairs").EnumerateArray().ToDictionary(x=>S(x,"pair"),StringComparer.Ordinal);var effects=misc.ReadShaderEffectCatalog();var steps=new List<CompositionStep>();
        foreach(var x in r.GetProperty("hdrSequence").EnumerateArray()){
            int step=I(x,"step");if(step!=steps.Count||!x.GetProperty("texturePointerToSurfaceUnproven").GetBoolean())throw new InvalidDataException("Unexpected capture step topology");string pair=S(x,"pair");var p=pairs[pair];string vs=S(p.GetProperty("vertex"),"sha256"),ps=S(p.GetProperty("pixel"),"sha256");var matches=effects.Where(e=>e.Programs.Count==2&&e.Programs.Any(y=>y.Stage=="VS"&&y.Sha==vs)&&e.Programs.Any(y=>y.Stage=="PS"&&y.Sha==ps)).ToArray();if(matches.Length==0)throw new InvalidDataException("Captured pair missing from authenticated SfxMisc");var candidates=matches.Select(e=>e.Uid).Distinct(StringComparer.Ordinal).OrderBy(y=>y,StringComparer.Ordinal).ToArray();
            // A bound slot is not necessarily read by this shader. CTAB declaration
            // is a stronger criterion, but still does not establish a surface link.
            var samplers=matches[0].Programs.Single(y=>y.Stage=="PS").Constants.Where(y=>y.RegisterSet==3).SelectMany(y=>Enumerable.Range(y.Register,y.Count).Select(i=>(Slot:i,Name:y.Name))).ToLookup(y=>y.Slot,y=>y.Name);
            var samples=x.GetProperty("sampledSlots").EnumerateArray().Select(y=>{var d=Surface(y);int slot=I(y,"stage");return new CompositionSample(slot,S(y,"ptr"),d,samplers[slot].OrderBy(z=>z,StringComparer.Ordinal).ToArray(),steps.Where(s=>s.Target==d).Select(s=>s.Step).ToArray(),y.GetProperty("sampler").Clone());}).ToArray();
            var missing=samplers.Select(y=>y.Key).Except(samples.Select(y=>y.Slot)).OrderBy(y=>y).ToArray();steps.Add(new(step,pair,Surface(x.GetProperty("target")),I(x,"firstFrame"),I(x,"firstRow"),I(x,"observedAcrossFrames"),candidates,samples,missing,x.GetProperty("vertexConstantBlocks").Clone(),x.GetProperty("state").Clone()));
        }
        var copies=r.GetProperty("frames").EnumerateArray().SelectMany(f=>f.GetProperty("blits").EnumerateArray().Select(b=>new CompositionCopy(I(f,"frame"),I(f,"pid"),I(b,"beforeRow"),S(b,"source"),S(b,"destination"),I(b,"filter"),A(b,"sourceDesc"),A(b,"destinationDesc")))).ToArray();
        var bloom=new List<CompositionBloomAccumulation>();var hdrFrames=A(r,"hdrFrames");
        foreach(var frame in r.GetProperty("frames").EnumerateArray()){
            int frameId=I(frame,"frame");if(!hdrFrames.Contains(frameId))continue;
            var matches=frame.GetProperty("passes").EnumerateArray().Where(p=>Surface(p.GetProperty("desc"))==steps[22].Target&&p.GetProperty("clear").ValueKind==JsonValueKind.Null&&I(p,"last")-I(p,"first")==5&&p.GetProperty("pairs").TryGetProperty(steps[22].Pair,out var n)&&n.GetInt32()==6).ToArray();
            if(matches.Length==1){var p=matches[0];bloom.Add(new(frameId,I(frame,"pid"),S(p,"target"),I(p,"first"),I(p,"last"),Surface(p.GetProperty("desc"))));}
        }
        return new("Captured HDR order and shader identities; texture/surface descriptor matches are candidate links only; explicit blits and six-draw bloom accumulation surface runs are observed evidence",ManifestSha,misc.Sha256,S(r,"captureZipSha256"),I(r,"frameCount"),hdrFrames,steps.ToArray(),copies,bloom.ToArray());
    }
}
