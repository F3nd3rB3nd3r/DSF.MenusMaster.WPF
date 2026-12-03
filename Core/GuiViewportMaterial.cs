namespace DSF.MenusMaster.Core;

// RC1/RC3: translate the recovered Normal 2D sprite blend state, including
// a bounded dynamic stencil-test index. The editor depth, stencil write,
// sampler and vertex policies are deliberately retained.
public sealed record GuiViewportBlendProfile(int Mode,string MaterialUid,string EffectUid,uint[] States);
public static class GuiViewportMaterial {
    static readonly string[] StateOrder={"ALPHABLENDENABLE","SRCBLEND","DESTBLEND","BLENDOP","SEPARATEALPHABLENDENABLE","SRCBLENDALPHA","DESTBLENDALPHA","BLENDOPALPHA"};
    public static GuiViewportBlendProfile[] Read(Package source,int testBit=0){
        if(testBit!=0&&!StencilShaderPolicy.IsBit(testBit))return Array.Empty<GuiViewportBlendProfile>();
        if(source.Sha256 is not ("1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651" or "aec519cfabde5d625d4dfe4fe859021b7bbf6e1bcec427d21cc8a11a41621111"))return Array.Empty<GuiViewportBlendProfile>();
        var material=source.ReadVerifiedNativeSpriteMaterials().SingleOrDefault(m=>m.Uid==GuiNativeDrawPlan.Sprite2D);
        if(material==null)return Array.Empty<GuiViewportBlendProfile>();
        var normal=material.SelectedPasses.Single(p=>p.Technique==GuiNativeDrawPlan.Normal);
        if(normal.Effect!="f8a36b8864000000")return Array.Empty<GuiViewportBlendProfile>();
        var effect=source.ReadGuiCompiledEffectBases().SingleOrDefault(e=>e.Uid==normal.Effect);
        var pass=source.ReadGuiCompiledPassStates().SingleOrDefault(p=>p.MaterialUid==material.Uid&&p.Technique==GuiNativeDrawPlan.Normal);
        if(effect==null||pass==null||effect.Unresolved.Length!=0||pass.Unresolved.Length!=0)return Array.Empty<GuiViewportBlendProfile>();
        var profiles=new List<GuiViewportBlendProfile>();
        for(int mode=0;mode<6;mode++){
            var draw=GuiNativeDrawPlan.Sprite(false,0,GuiNativeDrawPlan.TestIndex((uint)testBit),GuiNativeDrawPlan.BlendIndex(mode),GuiNativeDrawPlan.ScissorReset());
            var overlay=GuiCompiledBase.Overlay(effect,new[]{pass.Retained}.Concat(draw.DynamicLayers.Select(x=>x.Updates)).ToArray());
            if(overlay.Ignored.Length!=0)return Array.Empty<GuiViewportBlendProfile>();
            var replay=GuiStateReplay.ReplayExtended(GuiStateReplay.ExtendedSeed(),new Dictionary<string,uint>(),overlay.Rows.Select(x=>new GuiStateWrite(x.Name,x.Value)),new(0,0,1280,720)).Replay.DeviceValues;
            if(testBit!=0&&(!replay.TryGetValue("STENCILENABLE",out uint enabled)||enabled!=1||!replay.TryGetValue("STENCILREF",out uint reference)||reference!=(uint)testBit||!replay.TryGetValue("STENCILMASK",out uint mask)||mask!=(uint)testBit||!replay.TryGetValue("STENCILFUNC",out uint compare)||compare!=3||!replay.TryGetValue("STENCILFAIL",out uint fail)||fail!=1||!replay.TryGetValue("STENCILZFAIL",out uint zfail)||zfail!=1||!replay.TryGetValue("STENCILPASS",out uint passOp)||passOp!=1))return Array.Empty<GuiViewportBlendProfile>();
            // D3D replay suppresses separate alpha op when blending is disabled;
            // explicit normal-profile alpha defaults are harmless in that mode.
            var values=StateOrder.Select(k=>replay.TryGetValue(k,out uint v)?v:k=="BLENDOPALPHA"?1u:throw new InvalidDataException("Missing viewport blend state "+k)).ToArray();
            profiles.Add(new(mode,material.Uid,effect.Uid,values));
        }return profiles.ToArray();
    }
    public static bool Eligible(PreparedDraw draw,int version,string? objectClass)=>version==173&&objectClass is ("CObjectSprite" or "CObjectText")&&draw.Texture!=null&&draw.Mode is >=0 and <=5&&draw.Flags==0&&draw.Drawing==0&&draw.Applied==0&&draw.SpriteShader==null&&draw.MeshShader==null&&draw.Vertices.Length>0;
    public static int[] EligibleIndices(Package package,IReadOnlyList<PreparedDraw> draws){
        // Prepared packets identify page offset only. Refuse ambiguous page or object identities.
        var pages=package.Pages.GroupBy(p=>p.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
        var objects=pages.ToDictionary(x=>x.Key,x=>x.Value.Objects.GroupBy(o=>o.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single().Class));
        return draws.Select((d,i)=>(d,i)).Where(x=>pages.TryGetValue(x.d.Page,out var p)&&objects[x.d.Page].TryGetValue(x.d.Object,out var c)&&Eligible(x.d,p.Version,c)).Select(x=>x.i).ToArray();
    }
}
