namespace DSF.MenusMaster.Core;

// A diagnostic plan, not a reconstruction of native technique dispatch.
// Authored schedules supply one bit; the existing viewport uses that bit for
// both the stencil reference and read/write mask to keep zones independent.
public sealed record StencilShaderPlan(string Role,int Bit,uint? Technique,string? Effect);
public static class StencilShaderPolicy {
    public static bool IsBit(int bit)=>bit>0&&bit<=128&&(bit&(bit-1))==0;
    public static StencilShaderPlan? Sprite(int drawing,int applied,int framebuffer,bool textured)=>
        textured&&framebuffer==2&&drawing==0&&IsBit(applied)?new("sprite-test",applied,null,null):
        textured&&framebuffer==2&&applied==0&&IsBit(drawing)?new("sprite-write",drawing,null,null):null;
    public static StencilShaderPlan? Mesh(MaterialPass pass,int applied){
        if(!IsBit(applied)||pass.Technique!=0x6814338eu||pass.Effect is not (Package.MeshEffect or Package.FilmMeshEffect))return null;
        var raw=pass.Parameters.Where(x=>x.Name.StartsWith("rs_",StringComparison.Ordinal)).ToArray();
        var expected=new Dictionary<string,uint>(StringComparer.Ordinal){{"rs_alphafunc",6},{"rs_alpharef",32750},{"rs_cullmode",0},{"rs_stencilfunc",2},{"rs_alphablendenable",1}};
        if(raw.GroupBy(x=>x.Name,StringComparer.Ordinal).Any(g=>g.Count()!=1)||raw.Any(x=>x.Type!=11||x.Words.Length!=4||x.Words[0]!=0||x.Words[2]!=0||x.Words[3]!=0||!expected.TryGetValue(x.Name,out uint v)||x.Words[1]!=v))return null;
        var names=raw.Select(x=>x.Name).ToHashSet(StringComparer.Ordinal);
        if(!names.Contains("rs_cullmode")||!names.Contains("rs_stencilfunc"))return null;
        if(!(names.Count==2||names.Count==3&&names.Contains("rs_alphablendenable")||names.Count==4&&names.Contains("rs_alphafunc")&&names.Contains("rs_alpharef")))return null;
        return new("mesh-test",applied,pass.Technique,pass.Effect);
    }
    // Software model of the editor's existing per-bit stencil policy. This is
    // not a conversion of the engine's serialized state enums to D3D9 enums.
    public static byte Write(byte previous,int bit,bool alphaPass){if(!IsBit(bit))throw new ArgumentOutOfRangeException(nameof(bit));return alphaPass?(byte)((previous&~bit)|bit):previous;}
    public static bool Test(byte previous,int bit){if(!IsBit(bit))throw new ArgumentOutOfRangeException(nameof(bit));return (previous&bit)==bit;}
}
public sealed partial class Package {
    public IReadOnlyDictionary<string,MaterialPass> ReadMeshStencilPasses(bool includePreviewAliases=false){
        var verified=includePreviewAliases?ReadPreviewMeshMaterialCandidates():ReadMeshMaterialCandidates();var rows=new Dictionary<string,MaterialPass>(StringComparer.Ordinal);
        foreach(var m in ReadMaterialCatalog().Where(x=>verified.Contains(x.Uid))){var passes=m.Passes.Where(p=>StencilShaderPolicy.Mesh(p,1)!=null).ToArray();if(passes.Length==1)rows.Add(m.Uid,passes[0]);}
        return rows;
    }
}
