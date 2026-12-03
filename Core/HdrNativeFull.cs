using System.Security.Cryptography;
namespace DSF.MenusMaster.Core;

public sealed record HdrFullLink(int InputOrdinal,string Stage,int Slot,int SourceStep);
public sealed record HdrFullStage(int Step,int Width,int Height,int Format,int Offset,int Bytes,int SeedStep,HdrFullLink[] Links,HdrNativeInput[] Inputs,Dictionary<int,float[]> PixelConstants,string RequestSha256);
public sealed record HdrNativeFullFixture(int Pattern,byte[] Request,int OutputBytes,HdrFullStage[] Stages,bool Resolved=false,HdrEditorFrame? EditorFrame=null);
public sealed record HdrFullStageReport(int Step,int Width,int Height,int Format,int SeedStep,HdrFullLink[] Links,HdrNativeComparison[] Samples,float MaximumAbsoluteError,double MeanAbsoluteError,string RawTargetSha256);
public sealed record HdrNativeFullReport(string Scope,int Pattern,HdrFullStageReport[] Stages,string? EditorRgbSha256=null,string? AreaMapCandidateUid=null);

public sealed partial class HdrPassLab {
    // Explicit candidate topology. 0 and 1 are independent init diagnostics;
    // captured scene/particle pixels remain unavailable; resolved mode uses the original serialized lookup.
    static (string Stage,int Slot,int Source)[] FullLinks(int step)=>step switch {
        4=>new[]{("pixel",0,2)},5=>new[]{("pixel",0,4)},6=>new[]{("pixel",0,5)},
        >=7 and <=12=>new[]{("pixel",0,step-1)},13=>new[]{("pixel",0,12),("pixel",1,3)},
        14=>new[]{("pixel",0,4),("pixel",1,13),("vertex",0,13)},
        >=15 and <=27=>new[]{("pixel",0,BloomSources[step-14])},
        28=>new[]{("pixel",1,27),("pixel",2,2),("vertex",0,13)},
        29=>new[]{("pixel",0,28)},30=>new[]{("pixel",0,29)},31=>new[]{("pixel",0,28),("pixel",1,30)},_=>Array.Empty<(string,int,int)>()};
    // Same external scene fixture is used at pass 4/s1 and pass 28/s0.
    // The legacy 31-node profile uses a synthetic lookup; resolved mode uses the authenticated asset.
    float[] FullExternal(int step,int slot,int x,int y,int pattern,bool resolved=false,HdrEditorFrame? frame=null){
        if(step==3)return new[]{.75f,0f,0f,1f};
        if(resolved&&step==30&&slot==1)return resolve.AreaTexel(x,y);
        if(frame!=null&&((step==4&&slot==1)||(step==28&&slot==0)))return frame.SampleScene(x,y);
        // A GUI-only presentation has no separately recovered particle target.
        if(frame!=null&&step==2)return new[]{0f,0f,0f,0f};
        return Texel(step==4&&slot==1?0:slot,x,y,pattern);
    }
    Dictionary<int,float[]> FullConstants(int step)=>step switch {13=>new(){{0,new[]{.375f,0f,0f,0f}}},14=>new(){{0,new[]{.125f,0f,0f,0f}}},_=>SuggestedPixelConstants(step)};
    public HdrNativeFullFixture PrepareNativeFull(int pattern)=>PrepareNativeFullCore(pattern,false,null);
    public HdrNativeFullFixture PrepareNativeResolved(int pattern,HdrEditorFrame? frame=null)=>PrepareNativeFullCore(pattern,true,frame);
    HdrNativeFullFixture PrepareNativeFullCore(int pattern,bool resolved,HdrEditorFrame? frame){
        int count=resolved?32:31;
        if(pattern is not (0 or 1))throw new InvalidDataException("Full graph requires constant or grid fixture");
        if(capture.Steps.Length!=31||capture.BloomAccumulations.Length!=13)throw new InvalidDataException("Unexpected HDR capture inventory");
        if(capture.Steps[4].Samples.Single(x=>x.Slot==1).TexturePointer!=capture.Steps[28].Samples.Single(x=>x.Slot==0).TexturePointer)throw new InvalidDataException("Shared scene input pointer mismatch");
        if(capture.Steps[4].Samples.Single(x=>x.Slot==0).TexturePointer!=capture.Steps[28].Samples.Single(x=>x.Slot==2).TexturePointer)throw new InvalidDataException("Shared particle input pointer mismatch");
        var stages=new List<HdrFullStage>();using var memory=new MemoryStream();using var w=new BinaryWriter(memory);w.Write(0x33474448u);w.Write(count);int offset=0;
        for(int step=0;step<count;step++){
            var info=Inspect(step);var constants=FullConstants(step);var proposed=FullLinks(step);int seed=step>=23&&step<=27?step-1:-1;
            var state=CapturedStep(step).State;int State(string name)=>state.GetProperty(name).GetInt32();
            if(State("COLORWRITEENABLE")!=15||State("ALPHABLENDENABLE")!=(seed<0?0:1)||State("SEPARATEALPHABLENDENABLE")!=(seed<0?0:1)||(seed>=0&&(State("SRCBLEND")!=2||State("DESTBLEND")!=2||State("SRCBLENDALPHA")!=2||State("DESTBLENDALPHA")!=2||State("BLENDOP")!=1||State("BLENDOPALPHA")!=1)))throw new InvalidDataException("Full graph blend profile mismatch");
            var vertex=info.Vertex.SamplerSlots.ToDictionary(i=>i,i=>new[]{.75f,0f,0f,1f});
            // Linked descriptor payloads are ignored by native execution. Keep
            // HDP1 compatibility but zero-fill them, and skip isolated samples.
            var f=PrepareNativeFixtureCore(step,pattern,constants,vertex,null,(slot,x,y)=>FullExternal(step,slot,x,y,pattern,resolved,frame),false,proposed.Where(l=>l.Stage=="pixel").Select(l=>l.Slot).ToHashSet());
            var links=new List<HdrFullLink>();foreach(var l in proposed){int ordinal=Array.FindIndex(f.Inputs,t=>t.Stage==l.Stage&&t.Slot==l.Slot);if(ordinal<0||l.Source>=step||l.Source<0)throw new InvalidDataException("Invalid full graph link");var t=f.Inputs[ordinal];var src=stages[l.Source];if(t.Width!=src.Width||t.Height!=src.Height||t.Format!=src.Format)throw new InvalidDataException("Full graph link descriptor mismatch");links.Add(new(ordinal,l.Stage,l.Slot,l.Source));}
            if(seed>=0&&(stages[seed].Width!=f.Width||stages[seed].Height!=f.Height||stages[seed].Format!=113||f.Format!=113))throw new InvalidDataException("Full graph seed mismatch");
            w.Write(f.Request.Length);w.Write(f.OutputBytes);w.Write(links.Count);w.Write(seed<0?uint.MaxValue:(uint)seed);w.Write(f.Request);foreach(var l in links){w.Write(l.InputOrdinal);w.Write(l.SourceStep);}
            stages.Add(new(step,f.Width,f.Height,f.Format,offset,f.OutputBytes,seed,links.ToArray(),f.Inputs,constants,ChainHash(f.Request)));offset=checked(offset+f.OutputBytes);
        }
        w.Flush();if(memory.Length>128*1024*1024||offset>128*1024*1024)throw new InvalidDataException("Full graph memory budget");return new(pattern,memory.ToArray(),offset,stages.ToArray(),resolved,frame);
    }
    // Local, conditioned CPU check: use actual preceding GPU storage bytes,
    // not synthetic stand-ins. It isolates per-pass arithmetic/storage errors;
    // it does not claim end-to-end CPU framebuffer parity.
    public HdrNativeFullReport CompareNativeFull(HdrNativeFullFixture fixture,byte[] raw){
        if(raw.Length!=fixture.OutputBytes||fixture.Stages.Length!=(fixture.Resolved?32:31)||fixture.Pattern is not (0 or 1))throw new InvalidDataException("Invalid full graph readback extent");
        int offset=0;foreach(var s in fixture.Stages){if(s.Step<0||s.Step>=fixture.Stages.Length||fixture.Stages[s.Step]!=s||s.Offset!=offset||s.Bytes!=checked(s.Width*s.Height*HdrNativeStorage.BytesPerPixel(s.Format))||s.Bytes>raw.Length-offset)throw new InvalidDataException("Invalid full graph stage layout");offset+=s.Bytes;}if(offset!=raw.Length)throw new InvalidDataException("Trailing graph readback bytes");
        float[] Read(int step,int x,int y){var s=fixture.Stages[step];if(x<0||y<0||x>=s.Width||y>=s.Height)throw new InvalidDataException("Readback coordinate outside target");int b=HdrNativeStorage.BytesPerPixel(s.Format);var value=HdrNativeStorage.Decode(s.Format,raw.AsSpan(s.Offset+(y*s.Width+x)*b,b));if(!value.All(float.IsFinite))throw new InvalidDataException($"Nonfinite sampled readback at {step}:{x},{y}");return value;}
        var rows=new List<HdrFullStageReport>();
        foreach(var s in fixture.Stages){
            var info=Inspect(s.Step);var vertex=info.Vertex.SamplerSlots.ToDictionary(i=>i,i=>Read(s.Links.Single(l=>l.Stage=="vertex"&&l.Slot==i).SourceStep,0,0));
            float[] Pixel(int slot,int x,int y){var l=s.Links.SingleOrDefault(a=>a.Stage=="pixel"&&a.Slot==slot);return l!=null?Read(l.SourceStep,x,y):HdrNativeStorage.RoundTrip(s.Inputs.Single(t=>t.Stage=="pixel"&&t.Slot==slot).Format,FullExternal(s.Step,slot,x,y,fixture.Pattern,fixture.Resolved,fixture.EditorFrame));}
            int[] Grid(int n)=>new[]{0,n/4,n/2,3*n/4,n-1}.Distinct().OrderBy(x=>x).ToArray();var samples=new List<HdrNativeComparison>();
            foreach(int y in Grid(s.Height))foreach(int x in Grid(s.Width)){float u=(x+.5f)/s.Width,v=(y+.5f)/s.Height;var c=EvaluateCore(s.Step,u,v,s.PixelConstants,Pixel,false,vertex).Color;if(s.SeedStep>=0){var prior=Read(s.SeedStep,x,y);c=c.Zip(prior,(a,b)=>a+b).ToArray();}var expected=HdrNativeStorage.RoundTrip(s.Format,c);var gpu=Read(s.Step,x,y);samples.Add(new(x,y,u,v,expected,gpu,expected.Zip(gpu,(a,b)=>MathF.Abs(a-b)).ToArray()));}
            var errors=samples.SelectMany(x=>x.AbsoluteError).ToArray();rows.Add(new(s.Step,s.Width,s.Height,s.Format,s.SeedStep,s.Links,samples.ToArray(),errors.Max(),errors.Average(x=>(double)x),Convert.ToHexString(SHA256.HashData(raw.AsSpan(s.Offset,s.Bytes))).ToLowerInvariant()));
        }
        return new(fixture.Resolved?"Experimental 32-node graph including post-HDR resolve; authenticated serialized lookup DDS; runtime binding unproven; explicit missing pixel constants, texture ownership unproven. Conditioned CPU checks, not game or end-to-end parity. "+(fixture.EditorFrame!=null?"Editor BGRX display input nearest-resampled to 1920x1080; alpha 1, no inverse tone mapping, zero particle fixture; GUI is normally drawn after resolve, so this completed-page experiment deliberately differs in order.":"Synthetic scene and particle inputs."):"Experimental 31-node HDR graph, initialization 0/1 independent; conditioned per-pass CPU sample checks use prior GPU readbacks, not an end-to-end CPU reference; explicit synthetic scene, particle, history, area-map and missing constants; texture ownership unproven; step 30 is not the final display resolve.",fixture.Pattern,rows.ToArray(),fixture.EditorFrame?.RgbSha256,fixture.Resolved?HdrResolveEvidence.AreaUid:null);
    }
}
