using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ManagedGuiStencilViewportTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Stencil viewport: "+tag);}
    static Package Open(string resources,string file){string path=Path.Combine(resources,file);if(!File.Exists(path))path=Path.Combine(resources,Regex.Replace(file,@"\(\d+\)",""));return Package.Open(path,true);}
    static void Reject(Action a,string tag){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected rejection: "+tag);}
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","rc3-stencil-viewport-oracle.json")));
        var r=oracle.RootElement;var modes=r.GetProperty("modes").EnumerateArray().Select(e=>e.EnumerateArray().Select(x=>x.GetUInt32()).ToArray()).ToArray();int profiles=0;
        foreach(string file in new[]{"SfxSprite(5).fchunk","SfxMisc(5).fchunk"}){
            var pkg=Open(resources,file);
            foreach(int bit in new[]{1,2,4,8,16,32,64,128}){
                var actual=GuiViewportMaterial.Read(pkg,bit);Need(actual.Length==6,file+" bit "+bit);
                foreach(var p in actual){Need(p.Mode==profiles%6&&p.MaterialUid==GuiNativeDrawPlan.Sprite2D&&p.EffectUid=="f8a36b8864000000"&&p.States.SequenceEqual(modes[p.Mode]),file+" bit/mode "+bit+"/"+p.Mode);profiles++;}
            }
            foreach(int invalid in new[]{-1,3,7,129,255,256})Need(GuiViewportMaterial.Read(pkg,invalid).Length==0,"invalid bit rejected");
        }
        var verts=new[]{new PreparedVertex(0,0,0,0,0xffffffff),new PreparedVertex(1,0,1,0,0xffffffff),new PreparedVertex(0,1,0,1,0xffffffff)};
        var d=new PreparedDraw(123,10,"test-texture",2,0,1,verts,false);
        for(int i=0;i<8;i++)for(int mode=0;mode<6;mode++)Need(GuiViewportStencil.Eligible(d with{Applied=1<<i,Mode=mode},173,"CObjectSprite"),"eligible bit and blend");
        Need(GuiViewportStencil.Eligible(d,173,"CObjectText"),"text eligible");
        foreach(var bad in new[]{d with{Drawing=1},d with{Applied=0},d with{Applied=3},d with{Flags=1},d with{Mode=6},d with{Mode=-1},d with{Texture=null},d with{Vertices=Array.Empty<PreparedVertex>()},d with{Vertices=verts.Take(2).ToArray()}})Need(!GuiViewportStencil.Eligible(bad,173,"CObjectSprite"),"reject invalid candidate");
        Need(!GuiViewportStencil.Eligible(d,171,"CObjectSprite")&&!GuiViewportStencil.Eligible(d,173,"CObjectSprite3D"),"version/class guard");
        var producer=d with{Applied=0,Drawing=1};var noMask=d with{Applied=0};
        // Repeated same page identity is intentionally represented as distinct layer instances.
        var draws=new[]{producer,d,d with{Page=20},producer with{Page=20},d with{Page=20},noMask with{Page=30},d};
        var layers=new GuiLayerSpan[]{new(10,0,2),new(20,2,3),new(30,5,1),new(10,6,1)};
        var plan=GuiViewportStencil.Plan(draws,layers);Need(plan.ResetBefore.SequenceEqual(new[]{2,5}),"dirty layer resets");Need(plan.MissingProducerIndices.SequenceEqual(new[]{2,6}),"missing producer in layer, including repeated page");Need(plan.Layers[1].CrossLayerReuseBits==1&&plan.Layers[3].CrossLayerReuseBits==1,"historical bit reuse diagnostic");
        Need(GuiViewportStencil.Plan(Array.Empty<PreparedDraw>(),Array.Empty<GuiLayerSpan>()).ResetBefore.Length==0,"empty audit");
        Need(GuiViewportStencil.Plan(new[]{noMask,d with{Page=20}},new GuiLayerSpan[]{new(10,0,1),new(20,1,1)}).ResetBefore.Length==0,"no writes, no reset");
        Reject(()=>GuiViewportStencil.Plan(draws,new GuiLayerSpan[]{new(10,1,2)}),"gap");Reject(()=>GuiViewportStencil.Plan(draws,new GuiLayerSpan[]{new(10,0,8)}),"out of bounds");Reject(()=>GuiViewportStencil.Plan(draws,new GuiLayerSpan[]{new(20,0,2)}),"wrong page identity");Reject(()=>GuiViewportStencil.Plan(draws,new GuiLayerSpan[]{new(10,0,2)}),"incomplete");Reject(()=>GuiViewportStencil.Plan(new[]{d with{Applied=3}},new GuiLayerSpan[]{new(10,0,1)}),"composite bit");
        var deps=new[]{"Fonts.fchunk","loc(2).sp","global(2).fchunk"}.Select(f=>Open(resources,f)).ToArray();
        int cases=0,missing=0,masked=0;
        foreach(var group in r.GetProperty("cases").EnumerateArray().GroupBy(c=>c.GetProperty("file").GetString()!)){
            var pkg=Open(resources,group.Key);var dep=new RenderDependencySet(pkg,deps);
            foreach(var c in group){Need(pkg.Sha256==c.GetProperty("sha").GetString(),"source hash");var audit=pkg.PrepareScheduledDrawAudit(c.GetProperty("sdf").GetInt32(),c.GetProperty("page").GetInt32(),1280,720,dep,layers:true);
                var report=GuiViewportStencil.Plan(audit.Draws,audit.LayerSpans);
                var actualMissing=report.MissingProducerIndices.Select(i=>audit.Draws[i]).Select(x=>(x.Page,x.Object)).ToArray();
                var expectedMissing=c.GetProperty("missing").EnumerateArray().Select(x=>(x.GetProperty("page").GetInt32(),x.GetProperty("object").GetInt32())).ToArray();
                Need(actualMissing.SequenceEqual(expectedMissing),"missing prepared producers "+c.GetProperty("name").GetString());
                int candidates=GuiViewportStencil.EligibleIndices(pkg,audit.Draws).Length;Need(candidates==c.GetProperty("eligible").GetInt32(),"eligible masked packet count "+c.GetProperty("name").GetString());
                missing+=actualMissing.Length;masked+=candidates;cases++;
            }
        }
        Need(profiles==96&&cases==13&&missing==3&&masked==17340,"reference totals");Console.WriteLine($"PASS {profiles} authenticated bit/blend profiles, synthetic layer isolation, {cases} reference pages, {masked} eligible masked packets, {missing} missing-producer packets");
    }
}
