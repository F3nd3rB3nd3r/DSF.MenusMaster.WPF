using System.Buffers.Binary;

namespace DSF.MenusMaster.Core;

// Partial static selector reconstruction, not a GUI draw-time policy. The
// globals are explicit inputs because their on-disk values need not be live values.
public static class TexturedTechniqueRemap {
    public const uint Default=0x4e7019c2, Alternate=0x81a34b93, ConditionalTarget=0xf59ddf6d, OtherContextAlias=0x370b0f1f, OtherSharedInput=0xaf357c52;
    public const uint InitialDefaultWord=Default, InitialConditionalWord=ConditionalTarget, InitialSharedWord=0x529fb1c6, InitialOtherSharedWord=0x57937537;
    // 005218F0..0052190D: both special requests load [00F3FFB4].
    public static uint NormalizeDefault(uint input,uint defaultWord)=>input is Alternate or ConditionalTarget?defaultWord:input;
    // 006A64B0 and 006C1C60: only these explicitly proven cases; the other
    // selector paths depend on additional arguments. Null means not modeled.
    public static uint? SubstituteContext(uint input,uint context)=>input is Alternate or OtherContextAlias?context:null;
    // 006BB0A8: only the taken flag branch is modeled. False enters other logic.
    public static uint? ConditionalCommon(uint input,bool flag,uint targetWord){if(!flag)return null;return input is Default or Alternate?targetWord:input;}
    // Four native epilogues select the same global for Default and Alternate.
    public static uint SharedOutput(uint input,uint sharedWord,uint otherWord)=>input is Default or Alternate?sharedWord:input==OtherSharedInput?otherWord:input;
}

public sealed record TexturedModelPayload(string Uid,int Stride,string VertexHash,string IndexHash,CameraModelVertex[] Vertices,int[] Indices);
public sealed record TexturedPassEvidence(MaterialPass Pass,string Sha,GuiMaterialPassPlan Candidate,GuiCompiledPassState Compiled);
public sealed record TexturedTechniqueEvidence(string Family,string Material,string MaterialSha,string NormalizedPassSha,TexturedPassEvidence[] Passes,ShaderEffectMetadata Effect,GuiCompiledEffectBase CompiledEffect,string TextureUid,string TextureSha,int TextureWidth,int TextureHeight,int TextureMipCount,string TextureFormat,bool AllStoredTextureBlocksOpaque,TexturedModelPayload Model){
    public string Classification=>"authenticated-context-dependent-alternate";
    public bool NativeDispatchValidated=>false;
    // Exact serialized selector only; do not treat two declarations as two draws.
    public TexturedPassEvidence? SelectSerializedPass(uint requested)=>Passes.SingleOrDefault(p=>p.Pass.Technique==requested);
}

public sealed partial class Package {
    const string MarkerMaterial="60127cb3d6eb482d",MarkerModel="0012e9d8780dd128",MarkerEffect="0bbbc3a464000000",MarkerTexture="60127cb26cea482d";
    const string MarkerVertexHash="bf424926415ecdc7c922924f583cacdcac31537960f22d5acccc59522b354a8a",MarkerIndexHash="bc8547bbb290bbd74a1afc4300bee578ba00c87fe55b8900d517ab9e3e8e193a";
    sealed record TexturedStockRow(string PackageSha,string Effect,string EffectSha);
    static readonly TexturedStockRow[] TexturedStockRows={
        new("ccd5f0e459bf34260172916e2062d7479dde404e114e06359c53477e97e4e8b2",BoxReferenceEffect,"3407438244b870c76c1926b6807aaffcd0dc2f86e8df32ea533c03b1f313e4eb"),
        new("ccd5f0e459bf34260172916e2062d7479dde404e114e06359c53477e97e4e8b2",MarkerEffect,"6e8f58d353e4eb8bc4cab93e04728e9bfe5b8d5cffd886ad29cff28074c9e211"),
        new("f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28",BoxReferenceEffect,"4948ff27f50fe38ca22ba802c8e87bceaab61b62de252a85cb4ea769cb43af34"),
        new("8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3",BoxReferenceEffect,"2ee1c97ae658b198cca349dd499c4f556d07b9bd61cb02590873a4989909c388"),
        new("8d33fcb803934b962b393e049ae1b65caa611e88ee57d883d4370f239f06e7a3",MarkerEffect,"3491fe46c2dd334ae06adb12364087415debb3570ed6712443d2b72cd5aad851"),
        new("3be7fc3c08c85b607881e557f3a41e7c1756a4f9e72e597c36cd6285e08bf527",BoxReferenceEffect,"06d3208c65ede263b18b9a186d35160a56ef8bbd85c905723495ea601ed61ad5"),
        new("3be7fc3c08c85b607881e557f3a41e7c1756a4f9e72e597c36cd6285e08bf527",MarkerEffect,"655526117b32f01557ce2a583508010a61d1bbba9adb964a98d531e5076d7bd4")
    };
    /// <summary>Authenticated stock textured material alternatives. Inspection only: no shader eligibility or native draw scheduling is changed.</summary>
    public IReadOnlyList<TexturedTechniqueEvidence> ReadTexturedTechniqueEvidence(){
        var rows=TexturedStockRows.Where(r=>r.PackageSha==Sha256).ToArray();if(rows.Length==0)return Array.Empty<TexturedTechniqueEvidence>();
        var materials=ReadMaterialCatalog();var effects=ReadShaderEffectCatalog();var meshes=ReadMeshCatalog();var result=new List<TexturedTechniqueEvidence>();
        foreach(var row in rows){
            bool box=row.Effect==BoxReferenceEffect;string uid=box?BoxReferenceMaterial:MarkerMaterial,model=box?BoxReferenceModel:MarkerModel,texture=box?BoxReferenceTexture:MarkerTexture;
            string materialSha=box?"cecad8a53627e994c1cfb1e9209028390803950dbd4193ed7262bf5fa38983ed":"b3b48edb43ab79178007510fb3f424fc37c3395555bc228e15778f436273aa43";
            string textureSha=box?"eefe05e7bafa08cc5bc5121df04b8d602570127b6790811c57f12a2dc1503749":"a47d9ad08c7541d1fbe074dc84f48945fb2d06fc5fa323fb0e9b0359acdc56d9";
            var m=materials.Single(x=>x.Uid==uid);var mc=Directory.Single(x=>x.Tag=="MACO"&&x.Offset==m.Offset);
            Need(mc.Length==(box?1216:1232)&&ResourceSha(mc.Offset,mc.Length)==materialSha,"Textured material authentication");
            var e=effects.Single(x=>x.Uid==row.Effect);Need(e.Sha==row.EffectSha&&e.Programs.Count==2&&e.Programs.Single(x=>x.Stage=="PS").Sha=="49ba18cf74d0b766589465ef3ba4c758545c6270d7519dc50a25c205b41f698b"&&e.Programs.Single(x=>x.Stage=="VS").Sha=="c31f4c951a4cfc78b63a2be28e269bddaa3bb2ffc6ca9be96d7b3faed6246a4c","Textured shader authentication");
            var effectChunk=Directory.Single(x=>x.Tag=="GPCH"&&x.Offset==e.Offset);var decl=Directory.Single(x=>x.Tag=="GPVD"&&x.Parent==effectChunk.Offset);Need(Hex(decl.Offset,decl.Length)==BoxReferenceDecl,"Textured effect declaration");
            Need(m.Passes.Count==2&&m.Passes[0].Technique==TexturedTechniqueRemap.Default&&m.Passes[1].Technique==TexturedTechniqueRemap.Alternate&&m.Passes.All(p=>p.Effect==row.Effect),"Textured pass pair identity");
            var compiled=GuiCompiledBase.Compile(e);Need(compiled.Unresolved.Length==0&&compiled.SamplerRows.Length==8&&compiled.SamplerRows.All(s=>s.Register==0),"Textured compiled sampler evidence");
            byte[] Normalized(MaterialPass pass){var ch=Directory.Single(x=>x.Tag=="MARC"&&x.Offset==pass.Offset);var h=Directory.Single(x=>x.Tag=="MARH"&&x.Parent==ch.Offset);int rel=h.Offset-ch.Offset;Need(h.Length==40&&rel>=0&&rel<=ch.Length-40&&pass.Header[6]==pass.Technique,"Textured pass header identity");var raw=data.AsSpan(ch.Offset,ch.Length).ToArray();raw.AsSpan(rel,4).Clear();raw.AsSpan(rel+24,4).Clear();return raw;}
            var a=Normalized(m.Passes[0]);Need(a.AsSpan().SequenceEqual(Normalized(m.Passes[1])),"Textured pair differs beyond technique words");string normalized=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(a)).ToLowerInvariant();
            var passes=m.Passes.Select(p=>{var ch=Directory.Single(x=>x.Tag=="MARC"&&x.Offset==p.Offset);var candidate=GuiMaterialState.Inspect(p);var state=GuiCompiledBase.Inspect(m.Uid,p,compiled);Need(candidate.Unresolved.Length==0&&candidate.CandidateD3DStates!=null&&state.Unresolved.Length==0,"Textured candidate states");return new TexturedPassEvidence(p,ResourceSha(ch.Offset,ch.Length),candidate,state);}).ToArray();
            var tex=Textures.Single(x=>x.Uid==texture);int mip=checked((int)U(tex.Offset+28));Need(tex.FourCC=="DXT5"&&tex.Width==(box?4:32)&&tex.Height==4&&mip==(box?0:6)&&ResourceSha(tex.Offset,tex.Length)==textureSha,"Textured material DDS authentication");
            bool opaque=tex.Length>=144&&(tex.Length-128)%16==0&&Enumerable.Range(0,(tex.Length-128)/16).All(i=>Hex(tex.Offset+128+16*i,8)=="ffff000000000000");Need(opaque,"Textured DXT5 alpha blocks");
            var meshProfile=meshes.GetValueOrDefault(model);Need(meshProfile!=null&&meshProfile.Material==uid&&meshProfile.Stride==16&&!meshProfile.Supported&&meshProfile.VertexCount==(box?20:144)&&meshProfile.Count==(box?36:612),"Textured packed mesh profile");
            var vp=Directory.Single(x=>x.Tag=="VXDT"&&x.Offset==meshProfile!.VertexOffset);var vd=Directory.Single(x=>x.Tag=="VDCL"&&x.Parent==vp.Parent);Need(Hex(vd.Offset,vd.Length)==BoxReferenceDecl,"Textured mesh declaration");
            int va=checked(meshProfile!.VertexOffset+16*meshProfile.Base),ia=checked(meshProfile.IndexOffset+2*meshProfile.First);string vs=ResourceSha(va,checked(16*meshProfile.VertexCount)),isig=ResourceSha(ia,checked(2*meshProfile.Count));
            Need(vs==(box?"ccfcd358d215d0244a5b476a151baa16de35e07c26e6551ee8bc852cfb6cd852":MarkerVertexHash)&&isig==(box?"c7b69c5dd86fed747de55583995fd723b446e4338cddaede6916f04bf683680d":MarkerIndexHash),"Textured mesh authentication");
            ushort H(int x)=>BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(x,2));double F(int x)=>(double)BitConverter.UInt16BitsToHalf(H(x));
            var vertices=Enumerable.Range(0,meshProfile.VertexCount).Select(i=>{int q=va+16*i;return new CameraModelVertex(new[]{F(q),F(q+2),F(q+4),F(q+6)},U(q+8),new[]{F(q+12),F(q+14)});}).ToArray();var indices=Enumerable.Range(0,meshProfile.Count).Select(i=>(int)H(ia+2*i)).ToArray();
            Need(indices.All(i=>i<vertices.Length)&&vertices.All(v=>v.Position.All(double.IsFinite)&&v.Position[3]==1&&v.Uv.All(double.IsFinite)),"Textured mesh vertex validity");
            result.Add(new(box?"boxmap":"destination_marker",uid,materialSha,normalized,passes,e,compiled,texture,textureSha,tex.Width,tex.Height,mip,tex.FourCC,opaque,new(model,meshProfile.Stride,vs,isig,vertices,indices)));
        }
        return result;
    }
}
