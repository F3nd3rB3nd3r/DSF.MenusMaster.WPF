using System.Buffers.Binary;
using System.Security.Cryptography;

namespace DSF.MenusMaster.Core;

public sealed record HdrNativeSample(int X,int Y,float U,float V,float[] Expected);
public sealed record HdrNativeInput(string Stage,int Slot,int Width,int Height,int Format,int AddressU,int AddressV,int Filter,string Sha256);
public sealed record HdrNativeFixture(int Step,string Pair,int Width,int Height,int Format,int Pattern,byte[] Request,int OutputBytes,HdrNativeInput[] Inputs,HdrNativeSample[] Samples);
public sealed record HdrNativeComparison(int X,int Y,float U,float V,float[] Cpu,float[] Gpu,float[] AbsoluteError);
public sealed record HdrNativeReport(string Scope,int Step,string Pair,int Width,int Height,int Format,int Pattern,HdrNativeInput[] Inputs,string RawTargetSha256,HdrNativeComparison[] Samples,float MaximumAbsoluteError,double MeanAbsoluteError);

// Storage bytes are explicit little-endian D3D9 layout. A32 RGBA is used only
// for a supplied uniform vertex texture that cannot be represented by R32F.
public static class HdrNativeStorage {
    public static int BytesPerPixel(int format)=>format switch{21=>4,23=>2,113=>8,114=>4,116=>16,_=>throw new InvalidDataException("Unsupported native fixture format")};
    public static void Encode(int format,IReadOnlyList<float> rgba,Span<byte> dest){
        if(dest.Length!=BytesPerPixel(format)||rgba.Count!=4||!rgba.All(float.IsFinite))throw new InvalidDataException("Invalid native texel");
        static int U(float v,int n)=>(int)MathF.Round(Math.Clamp(v,0f,1f)*n,MidpointRounding.ToEven);
        switch(format){
            case 21:dest[0]=(byte)U(rgba[2],255);dest[1]=(byte)U(rgba[1],255);dest[2]=(byte)U(rgba[0],255);dest[3]=(byte)U(rgba[3],255);break;
            case 23:BinaryPrimitives.WriteUInt16LittleEndian(dest,(ushort)((U(rgba[0],31)<<11)|(U(rgba[1],63)<<5)|U(rgba[2],31)));break;
            case 113:for(int i=0;i<4;i++){Half h=(Half)rgba[i];if(!Half.IsFinite(h))throw new InvalidDataException("Half overflow");BinaryPrimitives.WriteUInt16LittleEndian(dest.Slice(i*2,2),BitConverter.HalfToUInt16Bits(h));}break;
            case 114:BinaryPrimitives.WriteSingleLittleEndian(dest,rgba[0]);break;
            case 116:for(int i=0;i<4;i++)BinaryPrimitives.WriteSingleLittleEndian(dest.Slice(i*4,4),rgba[i]);break;
        }
    }
    public static float[] Decode(int format,ReadOnlySpan<byte> src){
        if(src.Length!=BytesPerPixel(format))throw new InvalidDataException("Invalid native texel length");
        switch(format){
            case 21:return new[]{src[2]/255f,src[1]/255f,src[0]/255f,src[3]/255f};
            case 23:ushort v=BinaryPrimitives.ReadUInt16LittleEndian(src);return new[]{((v>>11)&31)/31f,((v>>5)&63)/63f,(v&31)/31f,1f};
            case 113:var h=new float[4];for(int i=0;i<4;i++)h[i]=(float)BitConverter.UInt16BitsToHalf(BinaryPrimitives.ReadUInt16LittleEndian(src.Slice(i*2,2)));return h;
            case 114:return new[]{BinaryPrimitives.ReadSingleLittleEndian(src),0f,0f,1f};
            case 116:var f=new float[4];for(int i=0;i<4;i++)f[i]=BinaryPrimitives.ReadSingleLittleEndian(src.Slice(i*4,4));return f;
            default:throw new InvalidDataException("Unsupported native fixture format");
        }
    }
    public static float[] RoundTrip(int format,float[] value){Span<byte> b=stackalloc byte[BytesPerPixel(format)];Encode(format,value,b);return Decode(format,b);}
}

public sealed partial class HdrPassLab {
    // Wire format HDP1: 10 u32 header words, two SM3 streams, constant rows
    // (register + float4), texture rows (9 u32 descriptor words + padded data).
    // All values are explicit. No native capture ownership is inferred.
    public HdrNativeFixture PrepareNativeFixture(int index,int pattern,IReadOnlyDictionary<int,float[]> pixelConstants,IReadOnlyDictionary<int,float[]> vertexTextureColors)=>PrepareNativeFixtureCore(index,pattern,pixelConstants,vertexTextureColors,null);
    HdrNativeFixture PrepareNativeFixtureCore(int index,int pattern,IReadOnlyDictionary<int,float[]> pixelConstants,IReadOnlyDictionary<int,float[]> vertexTextureColors,IReadOnlyDictionary<int,float[]>? uniformPixelInputs,Func<int,int,int,float[]>? customPixelTexel=null,bool includeSamples=true,IReadOnlySet<int>? zeroPixelSlots=null){
        var info=Inspect(index);if(!info.Supported||pattern is <0 or >3)throw new InvalidDataException("Unsupported native diagnostic profile");
        if(!pixelConstants.Keys.OrderBy(i=>i).SequenceEqual(info.MissingPixelConstants)||!vertexTextureColors.Keys.OrderBy(i=>i).SequenceEqual(info.Vertex.SamplerSlots)||pixelConstants.Values.Concat(vertexTextureColors.Values).Any(v=>v.Length!=4||!v.All(float.IsFinite)))throw new InvalidDataException("Supply exact finite fixture registers and vertex sampler colors");
        var step=CapturedStep(index);var pair=shaders[step.Pair];var target=step.Target;int bpp=HdrNativeStorage.BytesPerPixel(target.Format);
        if(target.Width<1||target.Height<1||target.Width>4096||target.Height>4096)throw new InvalidDataException("Target extent");
        if(uniformPixelInputs!=null&&uniformPixelInputs.Any(p=>!info.Slots.Any(s=>s.Slot==p.Key)||p.Value.Length!=4||!p.Value.All(float.IsFinite)))throw new InvalidDataException("Invalid uniform pixel input");
        float[] PixelTexel(int slot,int x,int y)=>customPixelTexel!=null?customPixelTexel(slot,x,y):uniformPixelInputs!=null&&uniformPixelInputs.TryGetValue(slot,out var color)?color:Texel(slot,x,y,pattern);
        var pixelFormats=info.Slots.ToDictionary(s=>s.Slot,s=>step.Samples.Single(x=>x.Slot==s.Slot).Surface.Format);
        var vertexFormats=vertexTextureColors.ToDictionary(x=>x.Key,x=>x.Value[1]==0&&x.Value[2]==0&&x.Value[3]==1?114:116);
        var vsConstants=info.Vertex.ExternalFloatRegisters.ToDictionary(i=>i,i=>constantCache[index][i]);
        using var memory=new MemoryStream();using var w=new BinaryWriter(memory);
        foreach(uint v in new uint[]{0x31504448u,(uint)target.Width,(uint)target.Height,(uint)target.Format,index==0?1u:0u,(uint)pair.Vs.Code.Length,(uint)pair.Ps.Code.Length,(uint)vsConstants.Count,(uint)pixelConstants.Count,(uint)(info.Slots.Length+vertexTextureColors.Count)})w.Write(v);
        foreach(uint v in pair.Vs.Code)w.Write(v);foreach(uint v in pair.Ps.Code)w.Write(v);
        void Constants(IReadOnlyDictionary<int,float[]> c){foreach(var x in c.OrderBy(x=>x.Key)){w.Write(x.Key);foreach(float v in x.Value)w.Write(v);}}
        Constants(vsConstants);Constants(pixelConstants);
        var inputs=new List<HdrNativeInput>();
        void Texture(int stage,int slot,int width,int height,int format,int addressU,int addressV,int filter,Func<int,int,float[]> color){
            if(width<1||height<1||width>4096||height>4096)throw new InvalidDataException("Texture extent");int pixelBytes=HdrNativeStorage.BytesPerPixel(format);var data=new byte[checked(width*height*pixelBytes)];
            if(stage!=0||zeroPixelSlots==null||!zeroPixelSlots.Contains(slot))for(int y=0;y<height;y++)for(int x=0;x<width;x++)HdrNativeStorage.Encode(format,color(x,y),data.AsSpan((y*width+x)*pixelBytes,pixelBytes));
            foreach(int v in new[]{stage,slot,width,height,format,addressU,addressV,filter,data.Length})w.Write(v);w.Write(data);for(int i=0;i<((4-data.Length%4)%4);i++)w.Write((byte)0);
            inputs.Add(new(stage==0?"pixel":"vertex",slot,width,height,format,addressU,addressV,filter,Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant()));
        }
        foreach(var s in info.Slots.OrderBy(s=>s.Slot))Texture(0,s.Slot,s.Width,s.Height,pixelFormats[s.Slot],s.AddressU,s.AddressV,s.Filter,(x,y)=>PixelTexel(s.Slot,x,y));
        foreach(var s in vertexTextureColors.OrderBy(x=>x.Key))Texture(1,s.Key,1,1,vertexFormats[s.Key],3,3,1,(_,_)=>s.Value);
        w.Flush();if(memory.Length>128*1024*1024)throw new InvalidDataException("Fixture memory budget");
        // Sample pixel centers, including all border corners. The GPU quad uses
        // D3D9 half-pixel position correction without modifying UVs. Step 0's
        // unusual clip-space Y sign is handled by its explicit flipped position.
        var samples=new List<HdrNativeSample>();
        int[] Grid(int n)=>new[]{0,n/4,n/2,3*n/4,n-1}.Distinct().OrderBy(x=>x).ToArray();
        if(includeSamples)foreach(int y in Grid(target.Height))foreach(int x in Grid(target.Width)){
            float u=(x+.5f)/target.Width,v=(y+.5f)/target.Height;
            var sample=EvaluateCore(index,u,v,pixelConstants,(s,a,b)=>HdrNativeStorage.RoundTrip(pixelFormats[s],PixelTexel(s,a,b)),false,vertexTextureColors);
            samples.Add(new(x,y,u,v,HdrNativeStorage.RoundTrip(target.Format,sample.Color)));
        }
        return new(index,step.Pair,target.Width,target.Height,target.Format,pattern,memory.ToArray(),checked(target.Width*target.Height*bpp),inputs.ToArray(),samples.ToArray());
    }
    public static HdrNativeReport CompareNative(HdrNativeFixture fixture,byte[] raw){
        if(raw.Length!=fixture.OutputBytes)throw new InvalidDataException("Unexpected native readback extent");int bpp=HdrNativeStorage.BytesPerPixel(fixture.Format);
        var samples=fixture.Samples.Select(s=>{var gpu=HdrNativeStorage.Decode(fixture.Format,raw.AsSpan((s.Y*fixture.Width+s.X)*bpp,bpp));if(!gpu.All(float.IsFinite))throw new InvalidDataException("Nonfinite GPU sample");return new HdrNativeComparison(s.X,s.Y,s.U,s.V,s.Expected,gpu,gpu.Zip(s.Expected).Select(p=>MathF.Abs(p.First-p.Second)).ToArray());}).ToArray();
        var errors=samples.SelectMany(s=>s.AbsoluteError).ToArray();return new("Isolated native pass over synthetic captured-format textures; point/linear level-zero sampler model; no native game blend state, texture ownership or framebuffer parity claim",fixture.Step,fixture.Pair,fixture.Width,fixture.Height,fixture.Format,fixture.Pattern,fixture.Inputs,Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant(),samples,errors.Max(),errors.Average(x=>(double)x));
    }
}
