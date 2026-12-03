namespace DSF.MenusMaster.Core;

// Engine-domain values recovered from Driver.exe, not D3D9 enums. Default
// merging is a diagnostic hypothesis; actual pass overrides and dynamic state
// ordering are not known. Translate through the recovered lookup tables, not raw enum values.
public sealed record GuiMaterialPassPlan(int Offset,uint Technique,string? HashName,string Role,string Effect,
    IReadOnlyDictionary<string,uint> Overrides,IReadOnlyDictionary<string,uint> CandidateDefaults,IReadOnlyDictionary<string,uint>? CandidateD3DStates,string[] Unresolved);
public sealed record GuiMaterialPlan(string Uid,string Name,bool AuthenticatedMesh,GuiMaterialPassPlan[] Passes,
    int[] OrdinaryCandidates,int[] StencilTestCandidates,int[] StencilWriteCandidates,bool WriteDispatchAmbiguous);
public sealed record GuiCaptureStateProfile(string Role,int Draws,Dictionary<string,uint> States);
public sealed record GuiStateDifference(string State,uint Candidate,uint Captured);
public sealed record GuiStateComparison(int PassOffset,string Role,int CapturedDraws,GuiStateDifference[] Differences,string[] UnmodeledCaptureStates);
public static class GuiMaterialState {
    // These are the 21 distinct integer defaults at 00BBC420..00BBC619,
    // registered through 00BAA1F0. The repeated ztest entry is identical.
    public static IReadOnlyDictionary<string,uint> Defaults()=>new Dictionary<string,uint>(StringComparer.Ordinal){
        ["rs_zwriteenable"]=1,["rs_alphablendenable"]=0,["rs_blendfunction"]=0,["rs_srcblend"]=4,["rs_destblend"]=5,
        ["rs_blendfunctionalpha"]=0,["rs_srcblendalpha"]=4,["rs_destblendalpha"]=5,["rs_cullmode"]=2,["rs_alphafunc"]=7,
        ["rs_stencilfunc"]=7,["rs_ztestenable"]=1,["rs_colorwriteenable"]=15,["rs_ztestfunc"]=3,["rs_alpharef"]=0,
        ["rs_stencilenable"]=0,["rs_stencilfail"]=0,["rs_stencilzfail"]=0,["rs_stencilpass"]=0,["rs_stencilref"]=0,["rs_stencilmask"]=255
    };
    // BC2210 dispatch: native lookup arrays E9858C, E985AC, E985C4,
    // E98600, E9860C. Candidate snapshot, not an ordered dirty-state replay.
    static readonly uint[] Comparison={1,2,3,4,5,6,7,8},BlendOp={1,2,3,4,5,1},BlendFactor={1,2,3,4,5,6,9,10,7,8,11,14,14,15,15},Cull={1,3,2},StencilOp={1,2,3,4,5,7,8,6};
    public static IReadOnlyDictionary<string,uint>? TranslateCandidate(IReadOnlyDictionary<string,uint> s){
        uint V(string k)=>s["rs_"+k];
        uint L(uint[] a,string k){uint i=V(k);if(i>=(uint)a.Length)throw new InvalidDataException("Invalid engine enum "+k);return a[(int)i];}
        try{
            if(!new[]{"zwriteenable","ztestenable","alphablendenable","stencilenable"}.All(k=>V(k)<=1)||V("colorwriteenable")>15||V("stencilref")>255||V("stencilmask")>255||V("alpharef")>65535)return null;
            uint alpha=L(Comparison,"alphafunc");uint zfunc=L(Comparison,"ztestfunc");bool blending=V("alphablendenable")!=0;
            var d=new Dictionary<string,uint>(StringComparer.Ordinal){
                ["ZFUNC"]=V("ztestenable")!=0?zfunc:8u,["ZWRITEENABLE"]=V("zwriteenable"),["ALPHATESTENABLE"]=alpha==8?0u:1u,
                ["ALPHABLENDENABLE"]=blending?1u:0u,["SEPARATEALPHABLENDENABLE"]=blending?1u:0u,["CULLMODE"]=L(Cull,"cullmode"),
                ["STENCILENABLE"]=V("stencilenable"),["STENCILFAIL"]=L(StencilOp,"stencilfail"),["STENCILZFAIL"]=L(StencilOp,"stencilzfail"),["STENCILPASS"]=L(StencilOp,"stencilpass"),["STENCILFUNC"]=L(Comparison,"stencilfunc"),["STENCILREF"]=V("stencilref"),["STENCILMASK"]=V("stencilmask"),["COLORWRITEENABLE"]=V("colorwriteenable"),
                ["SRCBLEND"]=L(BlendFactor,"srcblend"),["DESTBLEND"]=L(BlendFactor,"destblend"),["SRCBLENDALPHA"]=L(BlendFactor,"srcblendalpha"),["DESTBLENDALPHA"]=L(BlendFactor,"destblendalpha")
            };
            // ALWAYS disables alpha testing and does not write ALPHAREF/FUNC.
            if(alpha!=8){d["ALPHAFUNC"]=alpha;d["ALPHAREF"]=V("alpharef")>>8;}
            if(blending){d["BLENDOP"]=L(BlendOp,"blendfunction");d["BLENDOPALPHA"]=L(BlendOp,"blendfunctionalpha");}
            return d;
        }catch(KeyNotFoundException){return null;}catch(InvalidDataException){return null;}
    }
    public static GuiMaterialPassPlan Inspect(MaterialPass pass){
        var defaults=Defaults().ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);var over=new Dictionary<string,uint>(StringComparer.Ordinal);var unresolved=new List<string>();
        foreach(var g in pass.Parameters.Where(p=>p.Name.StartsWith("rs_",StringComparison.Ordinal)).GroupBy(p=>p.Name,StringComparer.Ordinal)){
            var p=g.First();if(g.Count()!=1||p.Type!=11||p.Words.Length!=4||p.Words[0]!=0||p.Words[2]!=0||p.Words[3]!=0||!defaults.ContainsKey(p.Name)){unresolved.Add(p.Name);continue;}
            over.Add(p.Name,p.Words[1]);defaults[p.Name]=p.Words[1];
        }
        string? name=pass.Technique switch{0x4e7019c2u=>"Default",0x6814338eu=>"Normal",0x01e64cedu=>"Mask",_=>null};
        string role=pass.Technique switch{0x4e7019c2u=>"ordinary",0x6814338eu=>"stencil-test",0x01e64cedu or 0xf252e434u=>"stencil-write",_=>"unresolved"};
        return new(pass.Offset,pass.Technique,name,role,pass.Effect,over,defaults,unresolved.Count==0?TranslateCandidate(defaults):null,unresolved.ToArray());
    }
    public static GuiMaterialPlan Inspect(RenderMaterial m,bool authenticated){
        var p=m.Passes.Select(Inspect).ToArray();int[] Pick(string role)=>p.Where(x=>x.Role==role&&x.Unresolved.Length==0&&x.CandidateD3DStates!=null).Select(x=>x.Offset).ToArray();
        var w=Pick("stencil-write");return new(m.Uid,m.Name,authenticated,p,Pick("ordinary"),Pick("stencil-test"),w,w.Length>1);
    }
    public static GuiCaptureStateProfile[] CapturedProfiles(){
        using var stream=typeof(GuiMaterialState).Assembly.GetManifestResourceStream("DSF.MenusMaster.Core.GuiCaptureStateProfiles.json")??throw new InvalidDataException("Missing capture profiles");
        return System.Text.Json.JsonSerializer.Deserialize<GuiCaptureStateProfile[]>(stream,new System.Text.Json.JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new InvalidDataException("Invalid capture profiles");
    }
    // Compare every shared state, including inactive registers. No assertion
    // that a given material was the source of the captured draw.
    public static GuiStateComparison[] CompareOrdinaryMesh(GuiMaterialPlan material,GuiCaptureStateProfile[] profiles)=>
        material.AuthenticatedMesh?material.Passes.Where(p=>p.Role=="ordinary"&&p.CandidateD3DStates!=null).SelectMany(p=>profiles.Where(c=>c.Role=="mesh-ordinary").Select(c=>new GuiStateComparison(p.Offset,c.Role,c.Draws,p.CandidateD3DStates!.Where(x=>c.States.TryGetValue(x.Key,out uint value)&&value!=x.Value).Select(x=>new GuiStateDifference(x.Key,x.Value,c.States[x.Key])).OrderBy(x=>x.State,StringComparer.Ordinal).ToArray(),c.States.Keys.Where(k=>!p.CandidateD3DStates!.ContainsKey(k)).OrderBy(k=>k,StringComparer.Ordinal).ToArray()))).ToArray():Array.Empty<GuiStateComparison>();
    // Scope deliberately restricted to the already authenticated mesh shader
    // path. Other effects are catalogued but cannot be chosen for execution.
    public static bool IsOrdinaryMeshPass(MaterialPass p){
        if(p.Technique!=0x4e7019c2u||p.Effect is not (Package.MeshEffect or Package.FilmMeshEffect))return false;
        var x=Inspect(p);if(x.Unresolved.Length!=0||x.CandidateD3DStates==null)return false;var s=x.Overrides;
        return s.Count==0||s.Count==1&&s.TryGetValue("rs_alphablendenable",out uint blend)&&blend==1||s.Count==2&&s.TryGetValue("rs_alphafunc",out uint func)&&func==6&&s.TryGetValue("rs_alpharef",out uint reference)&&reference==32750;
    }
}
public sealed partial class Package {
    public IReadOnlyList<GuiMaterialPlan> ReadGuiMaterialPlans(){var authenticated=ReadMeshMaterialCandidates();return ReadMaterialCatalog().Select(m=>GuiMaterialState.Inspect(m,authenticated.Contains(m.Uid))).ToArray();}
    public IReadOnlyDictionary<string,MaterialPass> ReadMeshOrdinaryPasses(bool includePreviewAliases=false){
        var verified=includePreviewAliases?ReadPreviewMeshMaterialCandidates():ReadMeshMaterialCandidates();var result=new Dictionary<string,MaterialPass>(StringComparer.Ordinal);
        foreach(var m in ReadMaterialCatalog().Where(x=>verified.Contains(x.Uid))){var p=m.Passes.Where(GuiMaterialState.IsOrdinaryMeshPass).ToArray();if(p.Length==1)result.Add(m.Uid,p[0]);}return result;
    }
}
