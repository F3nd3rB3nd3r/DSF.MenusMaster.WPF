namespace DSF.MenusMaster.Core;

// A deliberately bounded CPU diagnostic for authenticated SM3
// HDR programs. It does not emulate D3D rasterization, general mip selection, half
// precision, render state, texture formats, native vertex buffers or blending.
public sealed record HdrLabSlot(int Slot,int Width,int Height,int AddressU,int AddressV,int Filter,bool FilterApproximation);
public sealed record HdrLabRead(string Stage,int Slot,float U,float V,float[] Value,float? ExplicitLod=null);
public sealed record HdrLabSample(float U,float V,float[] ClipPosition,float[] Color,HdrLabRead[] Reads,int InstructionsExecuted=0,int LoopIterations=0,int ConditionalBranches=0,int BreaksTaken=0,float? VertexLuminanceFactor=null);
public sealed record HdrLabTexture(int Width,int Height,float[] Rgba);
public sealed record HdrReductionStage(int Step,int Width,int Height,int SourceWidth,int SourceHeight,float[] Center,float[] Mean,float[] Minimum,float[] Maximum);
public sealed record HdrReductionReport(string Scope,int Pattern,float PreviousLuminance,float Adaptation,HdrReductionStage[] Stages);
public sealed record HdrLabProgramInfo(string Stage,string Sha,int[] ExternalFloatRegisters,int[] SamplerSlots,int[] Opcodes,bool Supported);
public sealed record HdrLabStepInfo(int Step,string Pair,HdrLabProgramInfo Vertex,HdrLabProgramInfo Pixel,int[] MissingVertexConstants,int[] MissingPixelConstants,HdrLabSlot[] Slots,bool Supported,string Limitation);
public sealed partial class HdrPassLab {
    readonly CompositionCaptureReport capture;
    readonly HdrResolveEvidence resolve;
    CompositionStep CapturedStep(int index)=>index==31?resolve.Step:capture.Steps[index];
    public HdrResolveEvidence ResolveEvidence=>resolve;
    readonly Dictionary<string,(OriginalShader Vs,OriginalShader Ps)> shaders;
    // Single-threaded diagnostic instance; UI serializes work on one task.
    readonly Dictionary<int,HdrLabStepInfo> infoCache=new();
    readonly Dictionary<int,Dictionary<int,float[]>> constantCache=new();
    readonly Dictionary<string,(Program Vs,Program Ps)> programs=new(StringComparer.Ordinal);
    sealed record Instruction(int Op,uint Token,uint[] Args);
    sealed record Decl(int Type,int Register,int Usage,int Index);
    sealed class Program {
        public OriginalShader Shader {get;}
        public Instruction[] Instructions {get;}
        public Decl[] Declarations {get;}
        public HdrLabProgramInfo Info {get;}
        public Program(OriginalShader shader){
            Shader=shader;var instructions=new List<Instruction>();var code=shader.Code;
            if(code.Length<2||code[0]!=(shader.Stage=="vertex"?0xfffe0300u:0xffff0300u)||code[^1]!=65535)throw new InvalidDataException("Invalid SM3 boundaries");
            for(int p=1;p<code.Length-1;){uint t=code[p];int op=(int)(t&65535),n=op==65534?(int)((t>>16)&32767):(int)((t>>24)&15);if(p+1+n>code.Length-1||op==65535)throw new InvalidDataException("SM3 token extent");if(op!=65534)instructions.Add(new(op,t,code.AsSpan(p+1,n).ToArray()));p+=1+n;}
            Instructions=instructions.ToArray();Declarations=Instructions.Where(x=>x.Op==31&&x.Args.Length==2).Select(x=>new Decl(Type(x.Args[1]),Index(x.Args[1]),(int)(x.Args[0]&15),(int)((x.Args[0]>>16)&15))).ToArray();
            var definitions=Instructions.Where(x=>x.Op==81&&x.Args.Length==5).Select(x=>Index(x.Args[0])).ToHashSet();var external=new HashSet<int>();var slots=new HashSet<int>();bool supported=true;
            var ints=new Dictionary<int,int>();var nesting=new Stack<(int Op,int Index,bool HasElse)>();
            for(int i=0;i<Instructions.Length;i++){
                var x=Instructions[i];int n=Arity(x.Op);uint control=(x.Token>>16)&255;
                if(n<0||x.Args.Length!=n||((x.Token&0xf0000000u)!=0)||(control!=0&&x.Op is not (41 or 45))){supported=false;continue;}
                if(x.Op is 31 or 81)continue;
                if(x.Op==48){if(Type(x.Args[0])!=7||x.Args[1]>32||x.Args.Skip(2).Any(v=>v!=0)||!ints.TryAdd(Index(x.Args[0]),(int)x.Args[1]))supported=false;continue;}
                if(x.Op==38){if(Type(x.Args[0])!=7||!ints.ContainsKey(Index(x.Args[0])))supported=false;nesting.Push((38,i,false));continue;}
                if(x.Op==39){if(nesting.Count==0||nesting.Peek().Op!=38){supported=false;continue;}var q=nesting.Pop();End[q.Index]=i;continue;}
                if(x.Op==42){if(nesting.Count==0||nesting.Peek().Op!=41||nesting.Peek().HasElse){supported=false;continue;}var q=nesting.Pop();Else[q.Index]=i;nesting.Push((41,q.Index,true));continue;}
                if(x.Op==43){if(nesting.Count==0||nesting.Peek().Op!=41){supported=false;continue;}var q=nesting.Pop();End[q.Index]=i;if(q.HasElse)End[Else[q.Index]]=i;continue;}
                if(x.Op is 41 or 45){if(control is <1 or >6)supported=false;if(x.Op==41)nesting.Push((41,i,false));else if(!nesting.Any(q=>q.Op==38))supported=false;}
                else {uint dest=x.Args[0];if((dest&0x80000000)==0||(dest&0x00002000)!=0||(dest&0x0f000000)!=0||Type(dest) is not (0 or 6 or 8)||((dest>>16)&15)==0||((dest>>20)&15)>3)supported=false;}
                foreach(uint a in x.Args.Skip(x.Op is 41 or 45?0:1)){if((a&0x80000000)==0||(a&0x2000)!=0||((a>>24)&15) is not (0 or 1 or 11 or 12)||Type(a) is not (0 or 1 or 2 or 10))supported=false;if(Type(a)==2&&!definitions.Contains(Index(a)))external.Add(Index(a));if(Type(a)==10)slots.Add(Index(a));}
            }
            if(nesting.Count!=0)supported=false;
            RepeatCounts=ints;
            Info=new(shader.Stage,shader.Sha256,external.OrderBy(x=>x).ToArray(),slots.OrderBy(x=>x).ToArray(),Instructions.Select(x=>x.Op).Distinct().OrderBy(x=>x).ToArray(),supported);
        }
        readonly Dictionary<int,int> End=new(),Else=new();
        readonly Dictionary<int,int> RepeatCounts;
        static int Arity(int op)=>op switch{1 or 6 or 7 or 14 or 15 or 19=>2,2 or 5 or 8 or 9 or 10 or 11 or 66 or 95=>3,4 or 18 or 88=>4,31 or 41 or 45=>2,48 or 81=>5,38=>1,39 or 42 or 43=>0,_=>-1};
        static bool Compare(uint token,float a,float b)=>((token>>16)&255) switch {1=>a>b,2=>a==b,3=>a>=b,4=>a<b,5=>a!=b,6=>a<=b,_=>throw new InvalidDataException("Invalid comparison")};
        public Dictionary<(int,int),float[]> Execute(Dictionary<int,float[]> constants,Dictionary<int,float[]> inputs,Func<int,float,float,float?,float[]> sample,ExecutionStats stats){
            if(!Info.Supported)throw new InvalidDataException("Shader outside bounded diagnostic profile");
            var regs=new Dictionary<(int,int),float[]>();foreach(var c in constants){if(c.Value.Length!=4||!c.Value.All(float.IsFinite))throw new InvalidDataException("Invalid explicit constant");regs[(2,c.Key)]=(float[])c.Value.Clone();}foreach(var v in inputs)regs[(1,v.Key)]=(float[])v.Value.Clone();
            foreach(int reg in Info.ExternalFloatRegisters)if(!regs.ContainsKey((2,reg)))throw new InvalidDataException($"Missing {Shader.Stage} c{reg}");
            float[] Read(uint a){if(!regs.TryGetValue((Type(a),Index(a)),out var v))throw new InvalidDataException("Unbound source register");int mod=(int)((a>>24)&15);return Enumerable.Range(0,4).Select(i=>{float f=v[(int)((a>>(16+2*i))&3)];return mod switch{0=>f,1=>-f,11=>MathF.Abs(f),12=>-MathF.Abs(f),_=>throw new InvalidDataException("Unsupported source modifier")};}).ToArray();}
            var repeats=new Stack<(int Start,int Finish,int Remaining)>();
            for(int ip=0;ip<Instructions.Length;ip++){
                if(++stats.Instructions>4096)throw new InvalidDataException("Shader instruction budget exhausted");var x=Instructions[ip];var a=x.Args;if(x.Op is 31 or 48)continue;if(x.Op==81){regs[(2,Index(a[0]))]=a.Skip(1).Select(w=>BitConverter.Int32BitsToSingle(unchecked((int)w))).ToArray();continue;}
                if(x.Op==41||x.Op==45){float left=Read(a[0])[0],right=Read(a[1])[0];if(!float.IsFinite(left)||!float.IsFinite(right))throw new InvalidDataException("Nonfinite branch operand");bool take=Compare(x.Token,left,right);stats.Branches++;if(x.Op==41){if(!take)ip=Else.TryGetValue(ip,out int alt)?alt:End[ip];}else if(take){if(repeats.Count==0)throw new InvalidDataException("BREAKC outside REP");ip=repeats.Pop().Finish;stats.Breaks++;}continue;}
                if(x.Op==42){ip=End[ip];continue;}if(x.Op==43)continue;
                if(x.Op==38){int count=RepeatCounts[Index(a[0])];if(count==0){ip=End[ip];continue;}repeats.Push((ip,End[ip],count));stats.Iterations++;continue;}
                if(x.Op==39){if(repeats.Count==0)throw new InvalidDataException("ENDREP outside REP");var q=repeats.Pop();if(q.Finish!=ip)throw new InvalidDataException("REP mismatch");if(q.Remaining>1){repeats.Push((q.Start,q.Finish,q.Remaining-1));ip=q.Start;stats.Iterations++;}continue;}
                float[] s=Read(a[1]);bool texture=x.Op is 66 or 95;float[]? t=a.Length>2&&!texture?Read(a[2]):null;float[]? u=a.Length>3?Read(a[3]):null;
                float[] v=texture?(Type(a[2])==10?sample(Index(a[2]),s[0],s[1],x.Op==95?s[3]:null):throw new InvalidDataException("Invalid texture operand")):Enumerable.Range(0,4).Select(i=>x.Op switch{
                    1=>s[i],2=>s[i]+t![i],4=>s[i]*t![i]+u![i],5=>s[i]*t![i],6=>1f/s[0],7=>1f/MathF.Sqrt(MathF.Abs(s[0])),8=>s[0]*t![0]+s[1]*t[1]+s[2]*t[2],9=>s[0]*t![0]+s[1]*t[1]+s[2]*t[2]+s[3]*t[3],10=>MathF.Min(s[i],t![i]),11=>MathF.Max(s[i],t![i]),14=>MathF.Pow(2,s[0]),15=>MathF.Log2(MathF.Abs(s[0])),19=>s[i]-MathF.Floor(s[i]),18=>s[i]*t![i]+(1f-s[i])*u![i],88=>s[i]>=0?t![i]:u![i],_=>throw new InvalidDataException("Unsupported opcode")}).ToArray();
                var key=(Type(a[0]),Index(a[0]));if(!regs.TryGetValue(key,out var d))regs[key]=d=new[]{float.NaN,float.NaN,float.NaN,float.NaN};int mask=(int)((a[0]>>16)&15);bool sat=(a[0]&0x00100000)!=0;for(int i=0;i<4;i++)if((mask&(1<<i))!=0){float f=sat?Math.Clamp(v[i],0,1):v[i];if(!float.IsFinite(f))throw new InvalidDataException("Nonfinite or uninitialized shader lane");d[i]=f;}
            }return regs;
        }
    }
    sealed class ExecutionStats {public int Instructions,Iterations,Branches,Breaks;}
    static int Type(uint token)=>(int)(((token>>28)&7)|((token>>8)&24));
    static int Index(uint token)=>(int)(token&2047);
    public HdrPassLab(Package misc){
        capture=CapturedCompositionGraph.Read(misc);resolve=HdrResolveEvidence.Read(misc);var source=misc.ReadVerifiedMiscShaders();shaders=new(StringComparer.Ordinal);
        // Match captured pair using the authenticated effect candidates, not an
        // assumed unique technique. The fixed extraction catalog supplies one
        // exact byte-identical pair for every captured HDR step.
        foreach(var step in capture.Steps.Append(resolve.Step)){if(shaders.ContainsKey(step.Pair))continue;var matches=source.GroupBy(x=>x.EffectUid).Where(g=>step.MatchingEffects.Contains(g.Key,StringComparer.Ordinal)).ToArray();if(matches.Length==0)throw new InvalidDataException("Captured shader pair absent from fixed extraction catalog");var pair=matches[0];var vs=pair.Single(x=>x.Stage=="vertex");var ps=pair.Single(x=>x.Stage=="pixel");shaders.Add(step.Pair,(vs,ps));programs.Add(step.Pair,(new(vs),new(ps)));}
    }
    static Dictionary<int,float[]> VertexConstants(CompositionStep step){var result=new Dictionary<int,float[]>();foreach(var block in step.VertexConstantBlocks.EnumerateObject()){int reg=int.Parse(block.Name,System.Globalization.CultureInfo.InvariantCulture);var f=block.Value.EnumerateArray().Select(x=>x.GetSingle()).ToArray();if(f.Length%4!=0)throw new InvalidDataException("Constant block extent");for(int i=0;i<f.Length;i+=4)result.Add(reg+i/4,f.AsSpan(i,4).ToArray());}return result;}
    public HdrLabStepInfo Inspect(int index){if(infoCache.TryGetValue(index,out var cached))return cached;var step=CapturedStep(index);var p=programs[step.Pair];var vs=VertexConstants(step);constantCache[index]=vs;var slots=step.Samples.Where(s=>p.Ps.Info.SamplerSlots.Contains(s.Slot)).Select(s=>{int f=s.Sampler.GetProperty("MINFILTER").GetInt32(),u=s.Sampler.GetProperty("ADDRESSU").GetInt32(),v=s.Sampler.GetProperty("ADDRESSV").GetInt32();return new HdrLabSlot(s.Slot,s.Surface.Width,s.Surface.Height,u,v,f==1?1:2,f is not (1 or 2)||s.Sampler.GetProperty("MAGFILTER").GetInt32()!=f);}).ToArray();var missing=p.Vs.Info.ExternalFloatRegisters.Except(vs.Keys).ToArray();bool ok=p.Vs.Info.Supported&&p.Ps.Info.Supported&&missing.Length==0&&p.Ps.Info.SamplerSlots.All(i=>slots.Any(s=>s.Slot==i))&&slots.All(s=>(s.AddressU is 1 or 3)&&(s.AddressV is 1 or 3));return infoCache[index]=new(index,step.Pair,p.Vs.Info,p.Ps.Info,missing,p.Ps.Info.ExternalFloatRegisters,slots,ok,ok?"Explicit normalized sample, RGBA level 0, full float precision; supply missing PS constants and separate uniform VS sampler fixtures; bounded REP/IFC/BREAKC":"Outside bounded CPU shader or captured-input profile; register scan partial for unsupported tokens");}
    public int TargetFormat(int index)=>CapturedStep(index).Target.Format;
    // These are explicit suggested fixtures, not recovered native constants.
    public Dictionary<int,float[]> SuggestedPixelConstants(int index){
        if(index==29)return new(){{0,new[]{-1f/1920,0f,0f,0f}},{1,new[]{0f,-1f/1080,0f,0f}},{2,new[]{1f/1920,0f,0f,0f}},{3,new[]{0f,1f/1080,0f,0f}}};
        // Candidate cardinal offsets: c0/c3 vertical, c1/c2 horizontal. Native PS constants not captured.
        if(index==31)return new(){{0,new[]{0f,1f/1080,0f,0f}},{1,new[]{1f/1920,0f,0f,0f}},{2,new[]{-1f/1920,0f,0f,0f}},{3,new[]{0f,-1f/1080,0f,0f}}};
        if(index==30)return new(){{2,new[]{-1f/1920,0f,0f,0f}},{5,new[]{-1f/1080,0f,0f,0f}},{6,new[]{1f/1920,1f/1080,0f,0f}}};
        return Inspect(index).MissingPixelConstants.ToDictionary(i=>i,i=>new[]{.375f,.5f,.75f,1f});
    }
    public HdrLabStepInfo[] InspectAll()=>capture.Steps.Select(s=>Inspect(s.Step)).ToArray();
    // Synthetic texels are defined by a deterministic integer grid, not by
    // captured game pixels. Keep RGBA semantics independent of target format.
    public static float[] Texel(int slot,int x,int y,int pattern){if(pattern==0)return new[]{.25f,.5f,.75f,.5f};if(pattern==2&&slot==0)return new[]{1f,1f,0f,1f};if(pattern==3&&slot==0)return new[]{(x%4==0)?0f:1f,(y%4==0)?0f:1f,0f,1f};if(pattern is not (1 or 2 or 3))throw new ArgumentOutOfRangeException(nameof(pattern));return new[]{((x*3+y*5+slot*7)%29+1)/16f,((x*7+y*2+slot*11)%23+1)/16f,((x+y*11+slot*3)%19+1)/16f,((x*5+y*3+slot)%13+1)/16f};}
    static float[] Sample(HdrLabSlot s,float u,float v,Func<int,int,int,float[]> texel){if(!float.IsFinite(u)||!float.IsFinite(v))throw new InvalidDataException("Nonfinite texture coordinate");int Coord(int x,int n,int mode)=>mode==3?Math.Clamp(x,0,n-1):((x%n)+n)%n;float[] At(int x,int y)=>texel(s.Slot,Coord(x,s.Width,s.AddressU),Coord(y,s.Height,s.AddressV));float x=u*s.Width,y=v*s.Height;if(s.Filter==1)return At((int)MathF.Floor(x),(int)MathF.Floor(y));x-=.5f;y-=.5f;int ix=(int)MathF.Floor(x),iy=(int)MathF.Floor(y);float a=x-ix,b=y-iy;var c00=At(ix,iy);var c10=At(ix+1,iy);var c01=At(ix,iy+1);var c11=At(ix+1,iy+1);return Enumerable.Range(0,4).Select(i=>(c00[i]+(c10[i]-c00[i])*a)*(1-b)+(c01[i]+(c11[i]-c01[i])*a)*b).ToArray();}
    public HdrLabSample Evaluate(int index,float u,float v,int pattern,IReadOnlyDictionary<int,float[]> pixelConstants,IReadOnlyDictionary<int,float[]>? vertexTextureColors=null)=>EvaluateCore(index,u,v,pixelConstants,(slot,x,y)=>Texel(slot,x,y,pattern),true,vertexTextureColors);
    // Explicit caller-owned float buffers; only captured dimensions are checked.
    // The buffer contents are not authenticated as game textures.
    public HdrLabSample EvaluateTextureInputs(int index,float u,float v,IReadOnlyDictionary<int,HdrLabTexture> textures,IReadOnlyDictionary<int,float[]> pixelConstants,IReadOnlyDictionary<int,float[]>? vertexTextureColors=null){ValidateTextures(Inspect(index),textures);return EvaluateCore(index,u,v,pixelConstants,(slot,x,y)=>At(textures[slot],x,y),true,vertexTextureColors);}
    public HdrLabSample[] EvaluateTextureInputsBatch(int index,IReadOnlyList<(float U,float V)> coordinates,IReadOnlyDictionary<int,HdrLabTexture> textures,IReadOnlyDictionary<int,float[]> pixelConstants,IReadOnlyDictionary<int,float[]>? vertexTextureColors=null){
        if(coordinates.Count<1||coordinates.Count>1024)throw new InvalidDataException("Invalid diagnostic sample count");ValidateTextures(Inspect(index),textures);
        return coordinates.Select(p=>EvaluateCore(index,p.U,p.V,pixelConstants,(slot,x,y)=>At(textures[slot],x,y),true,vertexTextureColors)).ToArray();
    }
    static float[] At(HdrLabTexture t,int x,int y)=>t.Rgba.AsSpan(checked(4*(y*t.Width+x)),4).ToArray();
    static void ValidateTextures(HdrLabStepInfo info,IReadOnlyDictionary<int,HdrLabTexture> textures){if(!textures.Keys.OrderBy(i=>i).SequenceEqual(info.Slots.Select(s=>s.Slot).OrderBy(i=>i)))throw new InvalidDataException("Provide precisely the declared pixel texture slots");foreach(var s in info.Slots){var t=textures[s.Slot];if(t.Width!=s.Width||t.Height!=s.Height||t.Rgba.Length!=checked(t.Width*t.Height*4)||!t.Rgba.All(float.IsFinite))throw new InvalidDataException("Explicit texture dimensions or data do not match captured slot");}}
    HdrLabSample EvaluateCore(int index,float u,float v,IReadOnlyDictionary<int,float[]> pixelConstants,Func<int,int,int,float[]> texel,bool trace,IReadOnlyDictionary<int,float[]>? vertexTextureColors=null){
        if(!float.IsFinite(u)||!float.IsFinite(v)||u<0||u>1||v<0||v>1)throw new ArgumentOutOfRangeException(nameof(u));var info=Inspect(index);if(!info.Supported)throw new InvalidDataException(info.Limitation);var step=CapturedStep(index);var p=programs[step.Pair];if(!pixelConstants.Keys.OrderBy(x=>x).SequenceEqual(info.MissingPixelConstants))throw new InvalidDataException("Supply exactly the unrecorded pixel constant registers; no implicit defaults");
        var inputs=new Dictionary<int,float[]>();foreach(var d in p.Vs.Declarations.Where(d=>d.Type==1)){if(d.Usage is not (0 or 5)||d.Index!=0)throw new InvalidDataException("Unsupported synthetic vertex input");inputs.Add(d.Register,new[]{u,v,0f,1f});}
        vertexTextureColors??=new Dictionary<int,float[]>();if(!vertexTextureColors.Keys.OrderBy(i=>i).SequenceEqual(info.Vertex.SamplerSlots)||vertexTextureColors.Values.Any(color=>color.Length!=4||!color.All(float.IsFinite)))throw new InvalidDataException("Supply exactly the unrecorded vertex sampler fixtures as finite uniform float4 colors; no implicit defaults or pixel-slot aliasing");
        var reads=new List<HdrLabRead>();var stats=new ExecutionStats();
        static void ValidateLod(float? lod){if(lod.HasValue&&lod.Value!=0f)throw new InvalidDataException("Only explicit LOD zero is supported by this single-level fixture");}
        var vs=p.Vs.Execute(constantCache[index],inputs,(slot,x,y,lod)=>{ValidateLod(lod);if(!float.IsFinite(x)||!float.IsFinite(y))throw new InvalidDataException("Nonfinite vertex texture coordinate");var value=(float[])vertexTextureColors[slot].Clone();if(trace)reads.Add(new("vertex",slot,x,y,value,lod));return value;},stats);var outputs=p.Vs.Declarations.Where(d=>d.Type==6).ToDictionary(d=>(d.Usage,d.Index),d=>vs[(6,d.Register)]);var psInputs=new Dictionary<int,float[]>();foreach(var d in p.Ps.Declarations.Where(d=>d.Type==1)){if(!outputs.TryGetValue((d.Usage,d.Index),out var values))throw new InvalidDataException("Missing interpolant semantic");psInputs.Add(d.Register,values);}
        var ps=p.Ps.Execute(pixelConstants.ToDictionary(x=>x.Key,x=>x.Value),psInputs,(slot,x,y,lod)=>{ValidateLod(lod);var value=Sample(info.Slots.Single(s=>s.Slot==slot),x,y,texel);if(trace)reads.Add(new("pixel",slot,x,y,value,lod));return value;},stats);var color=ps[(8,0)];var position=outputs[(0,0)];if(!color.All(float.IsFinite)||!position.All(float.IsFinite))throw new InvalidDataException("Incomplete shader output");return new(u,v,position,color,reads.ToArray(),stats.Instructions,stats.Iterations,stats.Branches,stats.Breaks,info.Vertex.SamplerSlots.Length==0?null:outputs[(5,1)][3]);
    }
    // Explicit experimental graph 6 -> 7 -> ... -> 13. Every edge is chosen
    // by the lab, not proven by a capture texture-to-surface identity. RGBA
    // float data stays RGBA (no emulation of R32F channel conversion).
    public HdrReductionReport ExecuteReductionFixture(int pattern,float previousLuminance,float adaptation,bool convertTargets=false)=>ExecuteReductionFixtureCore(pattern,previousLuminance,adaptation,convertTargets,null);
    HdrReductionReport ExecuteReductionFixtureCore(int pattern,float previousLuminance,float adaptation,bool convertTargets,Action<int,HdrLabTexture>? observe){
        if(pattern is not (0 or 1)||!float.IsFinite(previousLuminance)||previousLuminance<0||!float.IsFinite(adaptation)||adaptation<0||adaptation>1)throw new InvalidDataException("Invalid reduction fixture");
        var first=Inspect(6).Slots.Single(s=>s.Slot==0);var source=new HdrLabTexture(first.Width,first.Height,new float[checked(first.Width*first.Height*4)]);
        for(int y=0;y<source.Height;y++)for(int x=0;x<source.Width;x++)(convertTargets?HdrTargetFormat.RoundTrip(114,Texel(0,x,y,pattern)):Texel(0,x,y,pattern)).CopyTo(source.Rgba,4*(y*source.Width+x));
        var rows=new List<HdrReductionStage>();
        for(int i=6;i<=13;i++){
            var info=Inspect(i);var target=capture.Steps[i].Target;var bound=new Dictionary<int,HdrLabTexture>{{0,source}};var constants=new Dictionary<int,float[]>();if(i==13){bound.Add(1,new(1,1,new[]{previousLuminance,0f,0f,1f}));constants.Add(0,new[]{adaptation,0f,0f,0f});}ValidateTextures(info,bound);
            var result=new HdrLabTexture(target.Width,target.Height,new float[checked(target.Width*target.Height*4)]);var min=Enumerable.Repeat(float.PositiveInfinity,4).ToArray();var max=Enumerable.Repeat(float.NegativeInfinity,4).ToArray();var sums=new double[4];
            for(int y=0;y<target.Height;y++)for(int x=0;x<target.Width;x++){
                var c=EvaluateCore(i,(x+.5f)/target.Width,(y+.5f)/target.Height,constants,(slot,a,b)=>At(bound[slot],a,b),false).Color;if(convertTargets)c=HdrTargetFormat.RoundTrip(target.Format,c);c.CopyTo(result.Rgba,4*(y*target.Width+x));for(int k=0;k<4;k++){min[k]=MathF.Min(min[k],c[k]);max[k]=MathF.Max(max[k],c[k]);sums[k]+=c[k];}
            }
            rows.Add(new(i,target.Width,target.Height,source.Width,source.Height,At(result,target.Width/2,target.Height/2),sums.Select(v=>(float)(v/(target.Width*target.Height))).ToArray(),min,max));observe?.Invoke(i,result);source=result;
        }return new(convertTargets?"Explicit hypothesis graph 6–13 with software R32F round-trip of source and each target; no native framebuffer reproduction":"Explicit hypothesis graph 6–13, captured dimensions and VS constants, synthetic source and previous luminance; point sampling; no R32F conversion or native framebuffer reproduction",pattern,previousLuminance,adaptation,rows.ToArray());
    }

}
