namespace DSF.MenusMaster.Core;

public sealed record GuiNativeLayer(string Name,int ObjectOffset,GuiStateWrite[] Updates);
public sealed record GuiNativeSpritePlan(string MaterialUid,uint Technique,int WriteIndex,int TestIndex,int BlendIndex,GuiNativeLayer[] DynamicLayers);
// Bounded reconstruction of the sprite submission branches at 7159C0 and 715B20.
// This records the actual dynamic parameter-list order. It does NOT assert
// precedence between the native default/material/effect layers or the draw-time merge.
public static class GuiNativeDrawPlan {
    public const string Sprite2D="00122c4d4ae89025",Sprite3D="001220c484b5aa26";
    public const uint Normal=0x6814338e,Mask=0x01e64ced;
    public static int BlendIndex(int mode)=>mode switch{0=>2,1=>3,2=>0,3=>1,4=>4,5=>5,_=>throw new InvalidDataException("Unsupported native blend selector")};
    // Native 718900 increments and clamps to eight; reject negative inputs in this bounded model.
    public static int WriteIndex(int ordinal)=>ordinal<0?throw new InvalidDataException("Negative mask ordinal"):ordinal>=7?8:ordinal+1;
    // Native 718970 counts right shifts to zero (highest set bit + 1).
    public static int TestIndex(uint bits){if(bits>255)throw new InvalidDataException("Outside eight authored stencil bits");int index=0;while(bits!=0){index++;bits>>=1;}return index;}
    static uint Bit(int index)=>index is >=1 and <=8?1u<<(index-1):throw new InvalidDataException("Invalid stencil index");
    public static GuiNativeLayer Blend(int index){
        var rows=new (uint Op,uint Enable,uint Src,uint Dst)[]{(0,1,4,5),(0,1,5,4),(0,1,1,1),(1,1,1,1),(0,0,4,5),(0,1,6,0)};
        if(index<0||index>=rows.Length)throw new InvalidDataException("Invalid blend template index");var r=rows[index];return new("blend",0x819c+4*index,new GuiStateWrite[]{new("rs_blendfunction",r.Op),new("rs_alphablendenable",r.Enable),new("rs_srcblend",r.Src),new("rs_destblend",r.Dst)});
    }
    public static GuiNativeLayer Test(int index){uint bit=index==0?0:Bit(index);return new("stencil-test",0x80f8+4*index,new GuiStateWrite[]{new("rs_stencilenable",index==0?0u:1u),new("rs_stencilref",bit),new("rs_stencilmask",index==0?255u:bit)});}
    public static GuiNativeLayer Write(int index){uint bit=index==0?0:Bit(index);return new("stencil-write",0x8120+4*index,new GuiStateWrite[]{new("rs_stencilref",bit),new("rs_alphafunc",6),new("rs_zwriteenable",0)});}
    public static GuiNativeLayer ScissorReset()=>new("scissor",0x8194,new GuiStateWrite[]{new("rs_scissor_x",0xff7fffff),new("rs_scissor_y",0xff7fffff),new("rs_scissor_width",0x7f7fffff),new("rs_scissor_height",0x7f7fffff)});
    public static GuiNativeSpritePlan Sprite(bool threeD,int writeIndex,int testIndex,int blendIndex,GuiNativeLayer? scissor=null){
        if(writeIndex<0||writeIndex>8||testIndex<0||testIndex>8||blendIndex<0||blendIndex>5)throw new InvalidDataException("Invalid GUI template selection");
        var layers=new List<GuiNativeLayer>();if(writeIndex>0)layers.Add(Write(writeIndex));else{if(scissor!=null){if(scissor.Name!="scissor"||scissor.ObjectOffset!=0x8194||scissor.Updates.Length!=4||!scissor.Updates.Select(x=>x.Name).SequenceEqual(ScissorReset().Updates.Select(x=>x.Name)))throw new InvalidDataException("Invalid explicit scissor layer");layers.Add(scissor);}layers.Add(Blend(blendIndex));layers.Add(Test(testIndex));}
        return new(threeD?Sprite3D:Sprite2D,writeIndex>0?Mask:Normal,writeIndex,testIndex,blendIndex,layers.ToArray());
    }
    public static GuiNativeLayer[] Templates()=>Enumerable.Range(0,6).Select(Blend).Concat(Enumerable.Range(0,9).Select(Test)).Concat(Enumerable.Range(0,9).Select(Write)).Append(ScissorReset()).ToArray();
}

public sealed record GuiNativeSpriteMaterial(string PackageSha,string Uid,string Name,int Offset,GuiMaterialPassPlan[] SelectedPasses);
public sealed partial class Package {
    // These are the exact MenusMaster materials referenced by the two native draw paths.
    // Authenticate the serialized chunks; selection is restricted to their unique Normal/Mask passes.
    public GuiNativeSpriteMaterial[] ReadVerifiedNativeSpriteMaterials(){
        var profiles=new (string Uid,int Length,string Sha)[]{
            (GuiNativeDrawPlan.Sprite2D,4384,"de0c9333a88831c5515b6fd1353e1494f1cdff8bae6a6ec9dbfe47068e7a436d"),
            (GuiNativeDrawPlan.Sprite3D,3232,"e564d0d4ef6578e8bb84c244074167688f027f6511860a5c8905d49eb692e0c6"),
            (GuiNativeDrawPlan.Sprite2D,4384,"96460e2f55fd91f8dfebd7e03036a02cc9d8165681a26e83e8b60fb466db0786"),
            (GuiNativeDrawPlan.Sprite3D,3232,"73404960e21a8f650f2cae73194200c19ae03c91e4fa8e342ae3edabf87842ff")};
        var chunks=Directory.Where(x=>x.Tag=="MACO").ToDictionary(x=>x.Offset);var result=new List<GuiNativeSpriteMaterial>();
        foreach(var group in ReadMaterialCatalog().Where(m=>m.Uid is GuiNativeDrawPlan.Sprite2D or GuiNativeDrawPlan.Sprite3D).GroupBy(m=>m.Uid)){
            if(group.Count()!=1)continue;var m=group.Single();var chunk=chunks[m.Offset];if(!profiles.Any(x=>x.Uid==m.Uid&&x.Length==chunk.Length&&x.Sha==ResourceSha(chunk.Offset,chunk.Length)))continue;
            var normal=m.Passes.Where(p=>p.Technique==GuiNativeDrawPlan.Normal).ToArray();var mask=m.Passes.Where(p=>p.Technique==GuiNativeDrawPlan.Mask).ToArray();if(normal.Length!=1||mask.Length!=1)continue;
            var plans=new[]{GuiMaterialState.Inspect(normal[0]),GuiMaterialState.Inspect(mask[0])};if(plans.Any(p=>p.Unresolved.Length!=0||p.CandidateD3DStates==null))continue;result.Add(new(Sha256,m.Uid,m.Name,m.Offset,plans));
        }return result.ToArray();
    }
}
