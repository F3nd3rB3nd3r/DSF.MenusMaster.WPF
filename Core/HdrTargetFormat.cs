namespace DSF.MenusMaster.Core;

// Explicit software format round-trip candidate. No claim about D3D9
// hardware conversion rounding, blending, sRGB, dithering or rasterization.
public static class HdrTargetFormat {
    public static string Name(int format)=>format switch {21=>"A8R8G8B8",23=>"R5G6B5",113=>"A16B16G16R16F",114=>"R32F",_=>throw new InvalidDataException("Unsupported HDR target format")};
    public static float[] RoundTrip(int format,IReadOnlyList<float> rgba){
        if(rgba.Count!=4||!rgba.All(float.IsFinite))throw new InvalidDataException("Expected four finite shader-output channels");
        static float Unorm(float f,int maximum)=>MathF.Round(Math.Clamp(f,0f,1f)*maximum,MidpointRounding.ToEven)/maximum;
        static float HalfValue(float f){float h=(float)(Half)f;if(!float.IsFinite(h))throw new InvalidDataException("Half-float overflow outside diagnostic profile");return h;}
        return format switch {
            21=>rgba.Select(f=>Unorm(f,255)).ToArray(),
            23=>new[]{Unorm(rgba[0],31),Unorm(rgba[1],63),Unorm(rgba[2],31),1f},
            113=>rgba.Select(HalfValue).ToArray(),
            114=>new[]{rgba[0],0f,0f,1f},
            _=>throw new InvalidDataException("Unsupported HDR target format")
        };
    }
}
