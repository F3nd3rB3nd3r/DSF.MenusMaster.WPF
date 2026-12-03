namespace DSF.MenusMaster.Core;

public sealed record GuiTechniqueChoice(uint Request,int Index,bool CacheHit,bool Exact);
// Bounded cache model of 6BBAD0. The ordered native table is supplied by the caller.
// A serialized MARC table is a candidate for that order, not a proven runtime pointer array.
public sealed class GuiTechniqueLookup {
    readonly uint[] hashes; uint? cachedHash;int cachedIndex;
    public GuiTechniqueLookup(IEnumerable<uint> hashes){this.hashes=hashes.ToArray();if(this.hashes.Length is <1 or >65535)throw new InvalidDataException("Invalid bounded technique count");}
    public GuiTechniqueChoice Select(uint request){bool hit=cachedHash==request;if(!hit){int index=Array.IndexOf(hashes,request);cachedIndex=Math.Max(0,index);cachedHash=request;}return new(request,cachedIndex,hit,hashes[cachedIndex]==request);}
}
public sealed record GuiParameterWords(uint Hash,uint Descriptor,uint[] Words);
public sealed record GuiParameterOverlayWrite(int Layer,int Row,int BaseIndex,uint Hash);
public sealed record GuiParameterOverlayMiss(int Layer,int Row,uint Hash);
public sealed record GuiParameterOverlayResult(GuiParameterWords[] Output,GuiParameterOverlayWrite[] Writes,GuiParameterOverlayMiss[] Ignored);
// BC6CD0 builds the hash buckets from the explicit base list. BC6EC0 overwrites
// matching entries only, copying the same payload and descriptor to two destinations.
// This models the logical entry, not native destination layout or pointer lifetimes.
public static class GuiParameterMerge {
    public static GuiParameterOverlayResult Overlay(IReadOnlyList<GuiParameterWords> baseRows,IReadOnlyList<GuiParameterWords[]> layers){
        if(baseRows.Count>4096||layers.Count>64||layers.Any(l=>l.Length>4096))throw new InvalidDataException("Parameter overlay budget");
        GuiParameterWords Copy(GuiParameterWords x){if(x.Words.Length!=4)throw new InvalidDataException("Expected four parameter words");return new(x.Hash,x.Descriptor,x.Words.ToArray());}
        var output=baseRows.Select(Copy).ToArray();var index=new Dictionary<uint,int>();for(int i=0;i<output.Length;i++)index[output[i].Hash]=i; // head insertion: last matching base row
        var writes=new List<GuiParameterOverlayWrite>();var ignored=new List<GuiParameterOverlayMiss>();
        for(int l=0;l<layers.Count;l++)for(int r=0;r<layers[l].Length;r++){var x=Copy(layers[l][r]);if(index.TryGetValue(x.Hash,out int at)){output[at]=x;writes.Add(new(l,r,at,x.Hash));}else ignored.Add(new(l,r,x.Hash));}
        return new(output,writes.ToArray(),ignored.ToArray());
    }
    public static GuiParameterOverlayResult Example()=>Overlay(new GuiParameterWords[]{new(0x413f391e,7,new uint[]{1,0,0,0}),new(0xeeeabe31,7,new uint[]{0,0,0,0})},new GuiParameterWords[][]{new GuiParameterWords[]{new(0x413f391e,7,new uint[]{0,0,0,0}),new(0xeeeabe31,7,new uint[]{1,0,0,0}),new(0x1b225efe,7,new uint[]{6,0,0,0})}});
    public sealed record StateUnion(string[] Overlap, IReadOnlyDictionary<string,uint> SerializedThenDynamic,IReadOnlyDictionary<string,uint> DynamicThenSerialized,bool Equal);
    // Deliberately unrestricted comparison, NOT native execution: no known base membership.
    public static StateUnion CompareStateUnion(GuiMaterialPassPlan pass,GuiNativeSpritePlan draw){
        if(pass.Technique!=draw.Technique||pass.Unresolved.Length!=0)throw new InvalidDataException("Incompatible selected pass");
        var dynamicValues=draw.DynamicLayers.SelectMany(l=>l.Updates).GroupBy(x=>x.Name,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Last().Value,StringComparer.Ordinal);
        var a=pass.Overrides.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);foreach(var x in dynamicValues)a[x.Key]=x.Value;
        var b=dynamicValues.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);foreach(var x in pass.Overrides)b[x.Key]=x.Value;
        return new(pass.Overrides.Keys.Intersect(dynamicValues.Keys,StringComparer.Ordinal).OrderBy(x=>x,StringComparer.Ordinal).ToArray(),a,b,a.Count==b.Count&&a.All(x=>b.TryGetValue(x.Key,out uint value)&&value==x.Value));
    }
}
public sealed record GuiSpriteObjectBinding(string Name,uint Hash,string Stage,int RegisterSet,int Register,int Count);
public sealed record GuiSpriteEffectPlan(string Uid,string Sha,bool ThreeD,uint DepthWrite,GuiSpriteObjectBinding Texture,GuiSpriteObjectBinding Transform,int MinimumMatrices,int MatrixCapacity);
public sealed partial class Package {
    public GuiSpriteEffectPlan[] ReadVerifiedSpriteObjectBindings(){
        var fingerprints=new (string Uid,string Sha,int Length)[]{
            ("f8a36b8864000000","7db71f8620379fd8aa356337a7e331e77ab4fbed077ba17e14c767e3b0e55964",4144),
            ("be184b1a64000000","cd514a536d4b59fe7b26ca6c0d5d523c8d3a89bd7421a07a460081fbd53de2e7",8400),
            ("be184b1a64000000","3b980bed8495c4f03f6f086e4fcab201cb3ea17a429c5104748f376721bdb56f",8400),
            ("f8a36b8864000000","854f6e1b4489166fcf1f085d93e91068f34d4c9d0cb9d0acac6eaa946bfabd4d",4144)};
        var result=new List<GuiSpriteEffectPlan>();foreach(var group in ReadShaderEffectCatalog().Where(e=>fingerprints.Any(f=>f.Uid==e.Uid)).GroupBy(e=>e.Uid)){
            if(group.Count()!=1)continue;var e=group.Single();if(!fingerprints.Any(f=>f.Uid==e.Uid&&f.Sha==e.Sha&&f.Length==e.Length))continue;
            bool threeD=e.Uid=="be184b1a64000000";string matrix=threeD?"g_3dSpriteTransforms":"g_2dSpritePageTransform";uint mh=threeD?0xc948e9fau:0x6bc524aeu;
            var p=e.Parameters.Single(x=>x.Name==matrix);var tex=e.Parameters.Single(x=>x.Name=="g_texSprite");var sampler=e.Parameters.Single(x=>x.Name=="samplerSprite");var depth=e.Parameters.Single(x=>x.Name=="rs_zwriteenable");
            Need(p.Words[8]==mh&&tex.Words[8]==0xa7bf28c0&&tex.Words[0]==sampler.Words[8]&&depth.Words[0]==1&&depth.Words[1]==(threeD?1u:0u),"Authenticated sprite parameter profile");
            var vs=e.Programs.Single(x=>x.Stage=="VS").Constants.Single(x=>x.Name==matrix);var ps=e.Programs.Single(x=>x.Stage=="PS").Constants.Single(x=>x.Name=="samplerSprite");
            Need(vs.RegisterSet==2&&vs.Register==0&&vs.Count==(threeD?128:4)&&ps.RegisterSet==3&&ps.Register==0&&ps.Count==1,"Authenticated sprite register profile");
            result.Add(new(e.Uid,e.Sha,threeD,depth.Words[1],new("g_texSprite",tex.Words[8],"PS",ps.RegisterSet,ps.Register,ps.Count),new(matrix,mh,"VS",vs.RegisterSet,vs.Register,vs.Count),threeD?2:1,vs.Count/4));
        }return result.ToArray();
    }
    public object[] InspectNativeSpriteMerge(){
        var verified=ReadVerifiedNativeSpriteMaterials();var catalogs=ReadMaterialCatalog();return verified.Select(m=>{var passes=catalogs.Single(x=>x.Uid==m.Uid).Passes;var lookup=new GuiTechniqueLookup(passes.Select(p=>p.Technique));var normal=GuiNativeDrawPlan.Sprite(m.Uid==GuiNativeDrawPlan.Sprite3D,0,0,0);var mask=GuiNativeDrawPlan.Sprite(m.Uid==GuiNativeDrawPlan.Sprite3D,1,0,0);return (object)new{m.Uid,SerializedOrder=passes.Select(p=>p.Technique).ToArray(),TechniqueExamples=new[]{lookup.Select(normal.Technique),lookup.Select(mask.Technique),lookup.Select(mask.Technique),lookup.Select(0xdeadbeef)},NormalUnion=GuiParameterMerge.CompareStateUnion(m.SelectedPasses.Single(p=>p.Technique==normal.Technique),normal),MaskUnion=GuiParameterMerge.CompareStateUnion(m.SelectedPasses.Single(p=>p.Technique==mask.Technique),mask)};}).ToArray();
    }
}
