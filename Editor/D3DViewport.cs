using System.IO;
using DSF.MenusMaster.Core;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace DSF.MenusMaster.Editor;
internal sealed partial class D3DViewport : IDisposable {
    const string Library="DSFMenusD3D9_v2.dll";
    const uint ExpectedAbi=0x0002000Cu;
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate uint AbiVersion();
    // Resolve only the adjacent, versioned DLL. Do not silently search PATH.
    static readonly Lazy<IntPtr> NativeHandle=new(LoadNative);
    static D3DViewport(){NativeLibrary.SetDllImportResolver(typeof(D3DViewport).Assembly,(name,assembly,searchPath)=>name==Library?NativeHandle.Value:IntPtr.Zero);}
    static IntPtr LoadNative(){
        string full=System.IO.Path.Combine(AppContext.BaseDirectory,Library);
        if(!File.Exists(full))throw new DllNotFoundException($"Missing renderer: {full}. Run Build.ps1 and launch build/app/DSF.MenusMaster.Editor.exe.");
        IntPtr h=NativeLibrary.Load(full);
        try{
            var required=typeof(D3DViewport).GetMethods(System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic)
                .Select(m=>(Method:m,Import:m.GetCustomAttributes(typeof(DllImportAttribute),false).OfType<DllImportAttribute>().SingleOrDefault()))
                .Where(x=>x.Import?.Value==Library).Select(x=>string.IsNullOrEmpty(x.Import!.EntryPoint)?x.Method.Name:x.Import.EntryPoint!).Append("mm_abi_version").Distinct().ToArray();
            var missing=required.Where(n=>!NativeLibrary.TryGetExport(h,n,out _)).ToArray();
            if(missing.Length!=0)throw new EntryPointNotFoundException($"Renderer ABI mismatch in {full}: missing {string.Join(", ",missing)}. Rebuild the native DLL; diagnostic outlines are not wireframe mode.");
            uint abi=Marshal.GetDelegateForFunctionPointer<AbiVersion>(NativeLibrary.GetExport(h,"mm_abi_version"))();
            if(abi!=ExpectedAbi)throw new InvalidOperationException($"Renderer ABI mismatch: expected 0x{ExpectedAbi:X8}, got 0x{abi:X8} from {full}.");
            return h;
        }catch{NativeLibrary.Free(h);throw;}
    }
    [StructLayout(LayoutKind.Sequential)] internal struct Vertex { public float X,Y,Z,Rhw;public uint Color;public float U,V; }
    [StructLayout(LayoutKind.Sequential)] internal struct MeshVertex { public float X,Y,R,G,B,A; }
    [StructLayout(LayoutKind.Sequential)] internal struct SpriteVertex {public float X,Y,Z,Index,U,V;public uint Color;}
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_load_sprite_shaders(IntPtr ctx,[In] uint[] vs,uint vn,[In] uint[] ps,uint pn);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw_sprite_shader(IntPtr ctx,[In] SpriteVertex[] v,uint n,int tex,[In] float[] matrix,int clearDepth);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_load_mesh_shaders(IntPtr ctx,[In] uint[] vs,uint vn,[In] uint[] ps,uint pn);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw_mesh_material(IntPtr ctx,[In] MeshVertex[] v,uint n,int mode,[In] float[] tint,[In] uint[] states,uint count);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw_mesh_shader(IntPtr ctx,[In] MeshVertex[] v,uint n,int mode,[In] float[] tint);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw_masked_mesh_shader(IntPtr ctx,[In] MeshVertex[] v,uint n,int mode,[In] float[] tint,int applied);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_clear_stencil(IntPtr ctx);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_clear_depth(IntPtr ctx);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw_masked_sprite2_material(IntPtr ctx,[In] Vertex[] v,uint n,int tex,int mode,int applied,[In] uint[] states,uint count);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw_masked_sprite2_shader(IntPtr ctx,[In] Vertex[] v,uint n,int tex,int drawing,int applied);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_create(IntPtr hwnd,uint w,uint h,out IntPtr ctx);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr mm_surface(IntPtr ctx);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void mm_destroy(IntPtr ctx);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void mm_clear_textures(IntPtr ctx);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_upload_dds(IntPtr ctx,byte[] d,uint len,out int id);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_begin(IntPtr ctx);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw(IntPtr ctx,[In] Vertex[] v,uint count,int tex,int mode,int flags,int drawing,int applied);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_end(IntPtr ctx);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_readback(IntPtr ctx,[Out] byte[] bytes,uint len);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_probe_shader(IntPtr ctx,[In] uint[] code,uint count,int stage);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_load_sprite2_shaders(IntPtr ctx,[In] uint[] vs,uint vn,[In] uint[] ps,uint pn);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw_sprite2_shader(IntPtr ctx,[In] Vertex[] v,uint n,int tex);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_draw_sprite2_material(IntPtr ctx,[In] Vertex[] v,uint n,int tex,int mode,[In] uint[] states,uint count);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_copy_readback(IntPtr ctx,[Out] byte[] bytes,uint len);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_set_copy_mode(IntPtr ctx,int enabled);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_set_gui_mesh_depth(IntPtr ctx,int enabled);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_readback_gui(IntPtr ctx,int copied,[Out] byte[] bytes,uint len);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_resolve_readback(IntPtr ctx,[Out] byte[] bytes,uint len);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_hdr_pass(IntPtr ctx,[In] byte[] request,uint length,[Out] byte[] output,uint outputLength,out int phase);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_hdr_chain(IntPtr ctx,[In] byte[] request,uint length,[Out] byte[] output,uint outputLength,out int nodeIndex,out int phase);
    public static HdrNativeChainReport ExecuteHdrReduction(IntPtr owner,HdrNativeChainFixture fixture){
        IntPtr ctx=IntPtr.Zero;
        try {
            Check(mm_create(owner,1,1,out ctx),"Create isolated HDR reduction device");
            var bytes=new byte[fixture.OutputBytes];int hr=mm_hdr_chain(ctx,fixture.Request,(uint)fixture.Request.Length,bytes,(uint)bytes.Length,out int node,out int phase);
            if(hr<0||node!=fixture.Stages.Length-1||phase!=8)throw new InvalidOperationException($"HDR chain node {node} (step {node+6}), phase {phase}, HRESULT 0x{hr:X8}; no partial readback accepted.");
            return HdrPassLab.CompareNativeReduction(fixture,bytes);
        }finally{if(ctx!=IntPtr.Zero)mm_destroy(ctx);}
    }
    public static HdrNativeBloomReport ExecuteHdrBloom(IntPtr owner,HdrNativeBloomFixture fixture){
        IntPtr ctx=IntPtr.Zero;
        try {
            Check(mm_create(owner,1,1,out ctx),"Create isolated HDR bloom device");
            var bytes=new byte[fixture.OutputBytes];int hr=mm_hdr_chain(ctx,fixture.Request,(uint)fixture.Request.Length,bytes,(uint)bytes.Length,out int node,out int phase);
            if(hr<0||node!=fixture.Stages.Length-1||phase!=8)throw new InvalidOperationException($"HDR bloom node {node} (step {node+14}), phase {phase}, HRESULT 0x{hr:X8}; no partial readback accepted.");
            return HdrPassLab.CompareNativeBloom(fixture,bytes);
        }finally{if(ctx!=IntPtr.Zero)mm_destroy(ctx);}
    }
    public static HdrNativeFullReport ExecuteHdrFull(IntPtr owner,HdrPassLab lab,HdrNativeFullFixture fixture)=>lab.CompareNativeFull(fixture,ExecuteHdrGraphReadback(owner,fixture));
    public static (HdrNativeFullReport Report,byte[] Bgra) ExecuteHdrResolved(IntPtr owner,HdrPassLab lab,HdrNativeFullFixture fixture){
        if(!fixture.Resolved||fixture.Stages.Length!=32)throw new InvalidDataException("Expected resolved HDR graph");
        var bytes=ExecuteHdrGraphReadback(owner,fixture);var report=lab.CompareNativeFull(fixture,bytes);var last=fixture.Stages[^1];
        if(last.Step!=31||last.Format!=21||last.Width!=1920||last.Height!=1080)throw new InvalidDataException("Unexpected resolve output layout");return(report,bytes.AsSpan(last.Offset,last.Bytes).ToArray());
    }
    static byte[] ExecuteHdrGraphReadback(IntPtr owner,HdrNativeFullFixture fixture){
        IntPtr ctx=IntPtr.Zero;
        try {
            Check(mm_create(owner,1,1,out ctx),"Create isolated HDR full graph device");
            var bytes=new byte[fixture.OutputBytes];int hr=mm_hdr_chain(ctx,fixture.Request,(uint)fixture.Request.Length,bytes,(uint)bytes.Length,out int node,out int phase);
            if(hr<0||node!=fixture.Stages.Length-1||phase!=8)throw new InvalidOperationException($"HDR full graph node {node}, phase {phase}, HRESULT 0x{hr:X8}; no partial readback accepted.");return bytes;
        }finally{if(ctx!=IntPtr.Zero)mm_destroy(ctx);}
    }
    // Use a dedicated throwaway device, never the active WPF D3DImage context.
    public static HdrNativeReport ExecuteHdrFixture(IntPtr owner,HdrNativeFixture fixture){
        IntPtr ctx=IntPtr.Zero;
        try {
            Check(mm_create(owner,1,1,out ctx),"Create isolated HDR D3D9Ex device");
            var bytes=new byte[fixture.OutputBytes];int hr=mm_hdr_pass(ctx,fixture.Request,(uint)fixture.Request.Length,bytes,(uint)bytes.Length,out int phase);
            string[] phases={"request validation","device/format capabilities","shader creation","texture upload","target allocation","constant/sampler/state binding","draw","readback","complete"};
            if(hr<0||phase!=8)throw new InvalidOperationException($"Isolated HDR pass {fixture.Step}: {phases[Math.Clamp(phase,0,8)]} failed (HRESULT 0x{hr:X8}); no fallback or partial result.");
            return HdrPassLab.CompareNative(fixture,bytes);
        }finally{if(ctx!=IntPtr.Zero)mm_destroy(ctx);}
    }
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int mm_filter_chain(IntPtr ctx,int input,[In] uint[] vs1,uint vn1,[In] uint[] ps1,uint pn1,[In] uint[] vs2,uint vn2,[In] uint[] ps2,uint pn2,[In] float[] const1,[In] float[] const2);
    readonly D3DImage image=new();readonly Dictionary<string,int> cachedTextures=new(StringComparer.Ordinal);long cacheBytes;IntPtr context;JsonElement last;IReadOnlyList<OriginalShader>? lastShaders;IntPtr hwnd;bool disposed,lastCopy,resetting,lastAlphaCopy,lastGuiMeshDepth;public ImageSource Image=>image;public string Status {get;private set;}="D3D9Ex not initialized";public bool LastFrameComplete{get;private set;}public bool LastFrameRendered{get;private set;}
    internal sealed record FrameDrawProfile(int Draws,int Textures,int UploadFailures,int MeshShaderDraws,int MeshFallbacks,int Sprite3DShaderDraws,int Sprite3DFallbacks,int Sprite2DShaderDraws,int Sprite2DFallbacks,int MaterialSpriteDraws=0,int MaterialSpriteFallbacks=0,int MaterialMeshDraws=0,int MaterialMeshFallbacks=0,int MaskedMaterialDraws=0,int MaskedMaterialFallbacks=0,int StencilResets=0,int CameraDepthResets=0,int CameraExitResets=0);
    internal FrameDrawProfile? LastDrawProfile{get;private set;}
    internal sealed record FrameCoverage(ViewportExecutionPlan Expected,FrameDrawProfile Executed,bool MeshReady,bool Sprite2DReady,bool Sprite3DReady,bool GeometryComplete,bool CandidateCoverageComplete,int FixedFunctionDraws,string Target);
    internal FrameCoverage? LastCoverage{get;private set;}
    // Only the main workspace opts into retained devices. Modal diagnostics keep their original lifecycle.
    readonly bool retainDevice;
    bool rendering,frontBufferLost;
    string? deviceProfile;
    long deviceCreates,deviceReleases,textureCacheClears,renderAttempts,renderedFrames,totalUploads,totalReuses;
    double lastRenderMs;
    int lastUploads,lastReuses;
    internal sealed record RenderPerformance(bool RetentionEnabled,long Attempts,long RenderedFrames,long DeviceCreates,long DeviceReleases,long TextureCacheClears,long TextureUploads,long TextureReuses,int CachedTextures,long EstimatedCacheBytes,double LastRenderMilliseconds,int LastUploads,int LastReuses);
    internal RenderPerformance Performance=>new(retainDevice,renderAttempts,renderedFrames,deviceCreates,deviceReleases,textureCacheClears,totalUploads,totalReuses,cachedTextures.Count,cacheBytes,lastRenderMs,lastUploads,lastReuses);
    internal string PerformanceSummary=>$"GPU submit / WPF lock: {lastRenderMs:F1} ms · {lastUploads} new / {lastReuses} cached textures · session: {deviceCreates} device creates, {deviceReleases} releases, {textureCacheClears} cache clears, {renderedFrames} rendered frames · retention {(retainDevice?"on":"off")}";
    public D3DViewport(bool retainWorkspaceDevice=false){retainDevice=retainWorkspaceDevice&&Environment.GetEnvironmentVariable("DSF_MM_DISABLE_GPU_REUSE")!="1";image.IsFrontBufferAvailableChanged+=FrontChanged;}
    // Clear frame eligibility and recovery packet immediately, without destroying valid GPU resources.
    public void InvalidateFrame(bool releaseDevice=false){
        LastFrameComplete=LastFrameRendered=false;LastDrawProfile=null;LastCoverage=null;
        last=default;lastShaders=null;lastUploads=lastReuses=0;lastRenderMs=0;
        if(releaseDevice||!retainDevice)ResetDevice();
        else Status="Preview invalidated; GPU resources retained for compatible frames";
    }
    static string ProfileKey(IReadOnlyList<OriginalShader>? shaders,bool copy,bool alpha,bool depth)=>
        $"{copy}/{alpha}/{depth}/"+string.Join(";",(shaders??Array.Empty<OriginalShader>()).Select(x=>$"{x.EffectUid}/{x.Stage}/{x.Sha256}").OrderBy(x=>x,StringComparer.Ordinal));
    void FrontChanged(object sender,DependencyPropertyChangedEventArgs e){
        if(disposed||resetting||rendering)return;
        if(!image.IsFrontBufferAvailable){if(retainDevice){frontBufferLost=true;LastFrameRendered=LastFrameComplete=false;LastDrawProfile=null;LastCoverage=null;}return;}
        if(context==IntPtr.Zero||last.ValueKind!=JsonValueKind.Object)return;
        try{Render(hwnd,last,lastShaders,lastCopy,lastAlphaCopy,lastGuiMeshDepth);}catch(Exception ex){Status="GPU recovery: "+ex.Message;}
    }
    static void Check(int hr,string op){if(hr<0)throw new InvalidOperationException($"{op}: HRESULT 0x{hr:X8}");}
    public void Render(IntPtr owner,JsonElement packet,IReadOnlyList<OriginalShader>? shaders=null,bool offscreenCopy=false,bool alphaCopy=false,bool guiMeshDepth=false){
        if(disposed)throw new ObjectDisposedException(nameof(D3DViewport));
        if(rendering)throw new InvalidOperationException("Reentrant GPU render");
        rendering=true;var watch=System.Diagnostics.Stopwatch.StartNew();renderAttempts++;lastUploads=lastReuses=0;
        try{
            if(retainDevice){var profile=ProfileKey(shaders,offscreenCopy,alphaCopy,guiMeshDepth);
                if(context!=IntPtr.Zero&&(frontBufferLost||hwnd!=owner||deviceProfile!=profile))ResetDevice();
                deviceProfile=profile;frontBufferLost=false;
            }
            RenderCore(owner,packet,shaders,offscreenCopy,alphaCopy,guiMeshDepth);
            if(LastFrameRendered)renderedFrames++;
        }catch{
            // Never reuse a partially failed context or recover its stale packet.
            if(retainDevice){last=default;lastShaders=null;ResetDevice();}
            throw;
        }finally{lastRenderMs=watch.Elapsed.TotalMilliseconds;rendering=false;}
    }
    void RenderCore(IntPtr owner,JsonElement packet,IReadOnlyList<OriginalShader>? shaders,bool offscreenCopy,bool alphaCopy,bool guiMeshDepth){if(disposed)throw new ObjectDisposedException(nameof(D3DViewport));LastFrameComplete=LastFrameRendered=false;LastDrawProfile=null;LastCoverage=null;hwnd=owner;last=packet;lastShaders=shaders;lastCopy=offscreenCopy;lastAlphaCopy=alphaCopy;lastGuiMeshDepth=guiMeshDepth;var expected=ViewportExecutionPlan.Read(packet,shaders?.Select(sh=>sh.EffectUid)??Enumerable.Empty<string>());uint w=(uint)packet.Int("width"),h=(uint)packet.Int("height");if(w!=1280||h!=720)throw new InvalidDataException("Unexpected viewport size");if(context==IntPtr.Zero){Check(mm_create(hwnd,w,h,out context),"Create D3D9Ex device");deviceCreates++;}if(!image.IsFrontBufferAvailable){Status="WPF front buffer unavailable";return;}
        var textures=new Dictionary<string,int>(StringComparer.Ordinal);int failed=0,drawn=0,uploaded=0,reused=0,shaderDrawn=0,shaderFailed=0,spriteDrawn=0,spriteFailed=0,sprite2Drawn=0,sprite2Failed=0,materialDrawn=0,materialFailed=0,meshMaterialDrawn=0,meshMaterialFailed=0,maskedMaterialDrawn=0,maskedMaterialFailed=0,stencilResets=0,cameraDepthResets=0,cameraExitResets=0;string shaderStatus="original shaders off",spriteStatus="3D shaders off",sprite2Status="2D shaders off";bool meshReady=false,spriteReady=false,sprite2Ready=false;image.Lock();try{image.SetBackBuffer(D3DResourceType.IDirect3DSurface9,mm_surface(context));var requested=packet.GetProperty("textures").EnumerateObject().ToArray();var missing=requested.Where(row=>!cachedTextures.ContainsKey(row.Value.Str("file"))).GroupBy(row=>row.Value.Str("file"),StringComparer.Ordinal).Select(g=>g.First()).ToArray();long newBytes=missing.Sum(row=>(long)row.Value.Int("width")*row.Value.Int("height")*6);if(missing.Length>0&&(cachedTextures.Count+missing.Length>128||cacheBytes+newBytes>128L*1024*1024)){mm_clear_textures(context);cachedTextures.Clear();cacheBytes=0;textureCacheClears++;}foreach(var row in requested){string file=row.Value.Str("file");if(!cachedTextures.TryGetValue(file,out var id)){var bytes=File.ReadAllBytes(file);var hr=mm_upload_dds(context,bytes,(uint)bytes.Length,out id);if(hr<0){failed++;continue;}cachedTextures[file]=id;cacheBytes+=(long)row.Value.Int("width")*row.Value.Int("height")*6;uploaded++;totalUploads++;lastUploads++;}else{reused++;totalReuses++;lastReuses++;}textures[row.Name]=id;}
        if(shaders?.Any(x=>x.EffectUid=="3d53b8e264000000")==true){var vs=shaders.Single(x=>x.EffectUid=="3d53b8e264000000"&&x.Stage=="vertex");var ps=shaders.Single(x=>x.EffectUid=="3d53b8e264000000"&&x.Stage=="pixel");int hr=mm_load_mesh_shaders(context,vs.Code,(uint)vs.Code.Length,ps.Code,(uint)ps.Code.Length);meshReady=hr>=0;shaderStatus=meshReady?"original mesh shader candidate enabled":$"mesh shader creation failed 0x{hr:X8}";}if(shaders?.Any(x=>x.EffectUid=="be184b1a64000000")==true){var vs=shaders.Single(x=>x.EffectUid=="be184b1a64000000"&&x.Stage=="vertex");var ps=shaders.Single(x=>x.EffectUid=="be184b1a64000000"&&x.Stage=="pixel");int hr=mm_load_sprite_shaders(context,vs.Code,(uint)vs.Code.Length,ps.Code,(uint)ps.Code.Length);spriteReady=hr>=0;spriteStatus=spriteReady?"captured 3D pair enabled":$"3D pair creation failed 0x{hr:X8}";}if(shaders?.Any(x=>x.EffectUid=="f8a36b8864000000")==true){var vs=shaders.Single(x=>x.EffectUid=="f8a36b8864000000"&&x.Stage=="vertex");var ps=shaders.Single(x=>x.EffectUid=="f8a36b8864000000"&&x.Stage=="pixel");int hr=mm_load_sprite2_shaders(context,vs.Code,(uint)vs.Code.Length,ps.Code,(uint)ps.Code.Length);sprite2Ready=hr>=0;sprite2Status=sprite2Ready?"captured 2D pair enabled":$"2D pair creation failed 0x{hr:X8}";}Check(mm_set_copy_mode(context,alphaCopy?2:offscreenCopy?1:0),"Configure final-copy render target");Check(mm_set_gui_mesh_depth(context,guiMeshDepth?1:0),"Configure experimental ordinary mesh depth profile");var materialProfiles=packet.Rows("materialProfiles").ToDictionary(p=>p.Int("mode"),p=>p.Rows("states").Select(v=>v.GetUInt32()).ToArray());var materialIndices=shaders?.Any(x=>x.EffectUid=="f8a36b8864000000")==true?packet.Rows("materialEligible").Select(v=>v.GetInt32()).ToHashSet():new HashSet<int>();var meshMaterial=packet.TryGetProperty("meshMaterial",out var mm)?mm:default;var meshStates=meshMaterial.Rows("states").Select(v=>v.GetUInt32()).ToArray();var meshIndices=shaders?.Any(x=>x.EffectUid==Package.MeshEffect)==true?meshMaterial.Rows("eligible").Select(v=>v.GetInt32()).ToHashSet():new HashSet<int>();var maskedProfiles=packet.Rows("maskedProfiles").ToDictionary(p=>p.Int("bit"),p=>p.Rows("profiles").ToDictionary(r=>r.Int("mode"),r=>r.Rows("states").Select(v=>v.GetUInt32()).ToArray()));var maskedIndices=shaders?.Any(x=>x.EffectUid=="f8a36b8864000000")==true?packet.Rows("maskedEligible").Select(v=>v.GetInt32()).ToHashSet():new HashSet<int>();var resetIndices=packet.Rows("stencilResetBefore").Select(v=>v.GetInt32()).ToHashSet();var drawRows=packet.Rows("draws").ToArray();int packetCount=drawRows.Length;var exitResets=packet.Rows("cameraExitResetBefore").Select(v=>v.GetInt32()).ToHashSet();int Flags(JsonElement d)=>d.TryGetProperty("flags",out var f)?f.GetInt32():0;bool Camera(JsonElement d)=>(Flags(d)&3)==3;if(exitResets.Any(i=>i<=0||i>=packetCount||!Camera(drawRows[i-1])||Camera(drawRows[i])))throw new InvalidDataException("Invalid camera exit reset index");if(resetIndices.Any(i=>i<=0||i>=packetCount))throw new InvalidDataException("Invalid stencil reset index");Check(mm_begin(context),"Begin frame");try{foreach(var (d,drawIndex) in drawRows.Select((d,i)=>(d,i))){int flagsForDraw=Flags(d);if((flagsForDraw&4)!=0){Check(mm_clear_depth(context),"Clear depth at prepared camera packet boundary");cameraDepthResets++;flagsForDraw&=~4;}if(exitResets.Contains(drawIndex)){Check(mm_clear_depth(context),"Clear depth at camera exit (editor policy)");cameraExitResets++;}if(resetIndices.Contains(drawIndex)){Check(mm_clear_stencil(context),"Clear stencil at page layer boundary");stencilResets++;}if(meshReady&&flagsForDraw==0&&d.TryGetProperty("meshShader",out var ms)){var mv=ms.Rows("vertices").Select(v=>new MeshVertex{X=v.GetProperty("x").GetSingle()-.5f,Y=v.GetProperty("y").GetSingle()-.5f,R=v.GetProperty("r").GetSingle(),G=v.GetProperty("g").GetSingle(),B=v.GetProperty("b").GetSingle(),A=v.GetProperty("a").GetSingle()}).ToArray();var tint=ms.Rows("tint").Select(v=>v.GetSingle()).ToArray();if(meshIndices.Contains(drawIndex)&&d.Int("drawing")==0&&d.Int("applied")==0&&d.Int("flags")==0){int mh=mm_draw_mesh_material(context,mv,(uint)mv.Length,ms.Int("mode"),tint,meshStates,(uint)meshStates.Length);if(mh>=0){meshMaterialDrawn++;shaderDrawn++;drawn++;continue;}}int hr=d.Int("drawing")==0&&d.Int("applied")==0?mm_draw_mesh_shader(context,mv,(uint)mv.Length,ms.Int("mode"),tint):d.TryGetProperty("stencilShader",out var mp)&&mp.Str("role")=="mesh-test"&&mp.Int("bit")==d.Int("applied")&&d.Int("drawing")==0?mm_draw_masked_mesh_shader(context,mv,(uint)mv.Length,ms.Int("mode"),tint,d.Int("applied")):unchecked((int)0x80070057);if(hr>=0){shaderDrawn++;drawn++;continue;}shaderFailed++;}string uid=d.Str("texture");if(uid!=""&&!textures.ContainsKey(uid))continue;int tex=uid==""?-1:textures[uid];if(spriteReady&&tex>=0&&flagsForDraw==3&&d.Int("drawing")==0&&d.Int("applied")==0&&d.Int("mode")==2&&d.TryGetProperty("spriteShader",out var ss)){var sv=ss.Rows("vertices").Select(v=>new SpriteVertex{X=v.GetProperty("x").GetSingle(),Y=v.GetProperty("y").GetSingle(),Z=v.GetProperty("z").GetSingle(),Index=v.GetProperty("index").GetSingle(),U=v.GetProperty("u").GetSingle(),V=v.GetProperty("v").GetSingle(),Color=v.GetProperty("color").GetUInt32()}).ToArray();var matrix=ss.Rows("constants").Select(v=>v.GetSingle()).ToArray();if(sv.Length!=6||matrix.Length!=16)throw new InvalidDataException("Invalid captured 3D shader packet");int hr=mm_draw_sprite_shader(context,sv,(uint)sv.Length,tex,matrix,0);if(hr>=0){spriteDrawn++;drawn++;continue;}}var vs=d.Rows("vertices").Select(v=>new Vertex{X=v.GetProperty("x").GetSingle()-.5f,Y=v.GetProperty("y").GetSingle()-.5f,Z=v.TryGetProperty("z",out var z)?Math.Clamp(z.GetSingle(),0,1):.5f,Rhw=v.TryGetProperty("rhw",out var rw)?rw.GetSingle():1,Color=v.GetProperty("color").GetUInt32(),U=v.GetProperty("u").GetSingle(),V=v.GetProperty("v").GetSingle()}).ToArray();if(vs.Length==0)continue;bool maskedSprite=d.TryGetProperty("stencilShader",out var sp)&&(sp.Str("role")=="sprite-write"&&sp.Int("bit")==d.Int("drawing")&&d.Int("applied")==0||sp.Str("role")=="sprite-test"&&sp.Int("bit")==d.Int("applied")&&d.Int("drawing")==0);bool materialCandidate=materialIndices.Contains(drawIndex)&&materialProfiles.ContainsKey(d.Int("mode"))&&!maskedSprite&&d.Int("drawing")==0&&d.Int("applied")==0&&d.Int("flags")==0; uint[]? maskedStates=null;bool maskedCandidate=maskedIndices.Contains(drawIndex)&&d.Int("drawing")==0&&d.Int("flags")==0&&StencilShaderPolicy.IsBit(d.Int("applied"))&&maskedProfiles.TryGetValue(d.Int("applied"),out var maskedModes)&&maskedModes.TryGetValue(d.Int("mode"),out maskedStates);if(sprite2Ready&&flagsForDraw==0&&tex>=0&&(d.Bool("original2dCandidate")||maskedSprite||materialCandidate||maskedCandidate)){var normalized=vs.Select(v=>new Vertex{X=v.X/w,Y=v.Y/h,Z=v.Z,Rhw=v.Rhw,Color=v.Color,U=v.U,V=v.V}).ToArray();int hr=maskedCandidate?mm_draw_masked_sprite2_material(context,normalized,(uint)normalized.Length,tex,d.Int("mode"),d.Int("applied"),maskedStates!,8):materialCandidate?mm_draw_sprite2_material(context,normalized,(uint)normalized.Length,tex,d.Int("mode"),materialProfiles[d.Int("mode")],8):maskedSprite?mm_draw_masked_sprite2_shader(context,normalized,(uint)normalized.Length,tex,d.Int("drawing"),d.Int("applied")):mm_draw_sprite2_shader(context,normalized,(uint)normalized.Length,tex);if(hr>=0){sprite2Drawn++;if(materialCandidate)materialDrawn++;if(maskedCandidate)maskedMaterialDrawn++;drawn++;continue;}sprite2Failed++;}Check(mm_draw(context,vs,(uint)vs.Length,tex,d.Int("mode"),flagsForDraw,d.TryGetProperty("drawing",out var dr)?dr.GetInt32():0,d.TryGetProperty("applied",out var ap)?ap.GetInt32():0),"Draw triangle list");drawn++;}}finally{Check(mm_end(context),"End frame");}shaderFailed=Math.Max(0,expected.Mesh-shaderDrawn);spriteFailed=Math.Max(0,expected.Sprite3D-spriteDrawn);sprite2Failed=Math.Max(0,expected.Sprite2D-sprite2Drawn);materialFailed=expected.MaterialSprite-materialDrawn;meshMaterialFailed=expected.MaterialMesh-meshMaterialDrawn;maskedMaterialFailed=expected.MaskedMaterial-maskedMaterialDrawn;image.AddDirtyRect(new Int32Rect(0,0,(int)w,(int)h));Status=$"D3D9Ex candidate: {drawn} draw packets, {textures.Count} DDS textures, {failed} upload failures ({uploaded} new, {reused} cached); {shaderStatus}; {shaderDrawn} original mesh draws, {shaderFailed} requested mesh candidates not executed; {spriteStatus}; {spriteDrawn} original 3D draws, {spriteFailed} requested 3D candidates not executed; {sprite2Status}; {sprite2Drawn} original 2D draws, {sprite2Failed} requested 2D candidates not executed; {materialDrawn} recovered material draws, {materialFailed} material fallbacks; {meshMaterialDrawn} capture-backed mesh draws, {meshMaterialFailed} mesh material fallbacks; {maskedMaterialDrawn} recovered masked draws, {maskedMaterialFailed} masked material fallbacks; {stencilResets} stencil-only layer resets; {cameraDepthResets} camera entry depth clears; {cameraExitResets} optional camera exit clears; {(alphaCopy?"A8 GUI target + A8 copy + X8 presentation":offscreenCopy?"separate GUI target + final copy":"direct target")}";LastDrawProfile=new(drawn,textures.Count,failed,shaderDrawn,shaderFailed,spriteDrawn,spriteFailed,sprite2Drawn,sprite2Failed,materialDrawn,materialFailed,meshMaterialDrawn,meshMaterialFailed,maskedMaterialDrawn,maskedMaterialFailed,stencilResets,cameraDepthResets,cameraExitResets);LastFrameRendered=true;LastFrameComplete=failed==0&&drawn==expected.Draws;LastCoverage=new(expected,LastDrawProfile!,meshReady,sprite2Ready,spriteReady,LastFrameComplete,expected.Matches(drawn,shaderDrawn,sprite2Drawn,spriteDrawn,materialDrawn,meshMaterialDrawn,maskedMaterialDrawn,stencilResets,cameraDepthResets,cameraExitResets,failed),drawn-shaderDrawn-spriteDrawn-sprite2Drawn,alphaCopy?"AlphaA8":offscreenCopy?"SeparateX8":"DirectX8");Status+=LastCoverage.CandidateCoverageComplete?"; prepared dispatch coverage complete":"; WARNING: prepared dispatch coverage incomplete";}finally{image.Unlock();}}
    public byte[] Readback(bool requireComplete=true){if(context==IntPtr.Zero||!LastFrameRendered||(requireComplete&&!LastFrameComplete)||!image.IsFrontBufferAvailable)throw new InvalidOperationException("Render a complete GPU frame first");const int width=1280,height=720;var bytes=new byte[width*height*4];image.Lock();try{Check(mm_readback(context,bytes,(uint)bytes.Length),"Read back D3D9 render target");}finally{image.Unlock();}return bytes;}
    public byte[] ReadbackGui(bool copied){if(context==IntPtr.Zero||!lastAlphaCopy||!LastFrameComplete||!image.IsFrontBufferAvailable)throw new InvalidOperationException("Render a complete A8 GUI frame first");var bytes=new byte[1280*720*4];image.Lock();try{Check(mm_readback_gui(context,copied?1:0,bytes,(uint)bytes.Length),"Read back A8 GUI surface");}finally{image.Unlock();}return bytes;}
    public void SavePng(string file){const int width=1280,height=720;var source=BitmapSource.Create(width,height,96,96,PixelFormats.Bgr32,null,Readback(false),width*4);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(source));using var output=File.Create(file);encoder.Save(output);}
    public string[] ProbeShaders(IReadOnlyList<OriginalShader> shaders){if(context==IntPtr.Zero)throw new InvalidOperationException("Render a page first to initialize D3D9Ex");return shaders.Select(s=>{int hr=mm_probe_shader(context,s.Code,(uint)s.Code.Length,s.Stage=="vertex"?0:1);return $"{s.EffectUid} / {s.Stage} / {s.Bytes} bytes — HRESULT 0x{hr:X8} {(hr>=0?"accepted":"rejected")}";}).ToArray();}
    public void ResetDevice(){if(disposed||resetting)return;LastFrameComplete=LastFrameRendered=false;LastDrawProfile=null;LastCoverage=null;resetting=true;try{if(context!=IntPtr.Zero){image.Lock();try{image.SetBackBuffer(D3DResourceType.IDirect3DSurface9,IntPtr.Zero);}finally{image.Unlock();}mm_destroy(context);context=IntPtr.Zero;deviceReleases++;}cachedTextures.Clear();cacheBytes=0;deviceProfile=null;Status="D3D9Ex device released; next render recreates the device and textures";}finally{resetting=false;}}
    public void Dispose(){if(disposed)return;image.IsFrontBufferAvailableChanged-=FrontChanged;ResetDevice();disposed=true;}
}
