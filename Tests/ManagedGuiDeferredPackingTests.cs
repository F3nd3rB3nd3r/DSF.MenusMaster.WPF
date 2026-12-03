using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

// Expected output comes from the independent byte-record/low-byte-bucket model.
static class ManagedGuiDeferredPackingTests {
    static readonly JsonSerializerOptions Opt=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
    static void Need(bool b,string text){if(!b)throw new InvalidDataException("Deferred state packing: "+text);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static uint U(JsonElement e,string k)=>e.GetProperty(k).GetUInt32();
    static bool B(JsonElement e,string k)=>e.GetProperty(k).GetBoolean();
    static void Equal<T>(T actual,JsonElement expected,string label)=>Need(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(actual,Opt),JsonNode.Parse(expected.GetRawText())),label);
    public static void Run(string resources,string project){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(project,"evidence","managed-gui-deferred-packing.json")));var r=oracle.RootElement;
        Need(U(r,"capturedMaskDraws")==29,"capture scope");Equal(new{GuiDeferredStatePacking.Group,GuiDeferredStatePacking.Capacity,GuiDeferredStatePacking.RecordBytes,GuiDeferredStatePacking.CachedOffset,GuiDeferredStatePacking.DesiredOffset},r.GetProperty("layout"),"group-1 layout");Equal(new uint[]{GuiDeferredStatePacking.DescriptorMask,GuiDeferredStatePacking.DescriptorMask,0,0},r.GetProperty("mask"),"descriptor mask");
        int plans=0,visits=0,emitted=0,suppressed=0,duplicates=0,invalidations=0,changes=0,mask2d=0;
        foreach(var group in r.GetProperty("sequences").EnumerateArray().GroupBy(e=>S(e,"file"))){
            string path=Path.Combine(resources,group.Key);if(!File.Exists(path))path=Path.Combine(resources,Regex.Replace(group.Key,@"\(\d+\)",""));var p=Package.Open(path,true);
            var eb=p.ReadGuiCompiledEffectBases().ToDictionary(x=>x.Uid);var pb=p.ReadGuiCompiledPassStates();var worker=new GuiDeferredStatePacking();
            var engine=GuiStateReplay.ExtendedSeed();IReadOnlyDictionary<string,uint> device=new Dictionary<string,uint>();
            foreach(var q in group){
                int wi=I(q,"writeIndex");bool threeD=S(q,"materialUid")==GuiNativeDrawPlan.Sprite3D;
                var draw=GuiNativeDrawPlan.Sprite(threeD,wi,I(q,"testIndex"),GuiNativeDrawPlan.BlendIndex(I(q,"mode")),B(q,"scissor")?GuiNativeDrawPlan.ScissorReset():null);
                var pass=pb.Single(x=>x.MaterialUid==draw.MaterialUid&&x.Technique==draw.Technique);Need(pass.Technique==U(q,"technique"),"technique");
                var layers=new[]{pass.Retained}.Concat(draw.DynamicLayers.Select(x=>x.Updates)).ToArray();var packed=worker.Prepare(eb[pass.Effect],layers);
                var logical=GuiCompiledBase.Overlay(eb[pass.Effect],layers);Need(packed.PackedRows.Length==logical.EffectiveValues.Count&&packed.PackedRows.All(x=>logical.EffectiveValues[GuiStateReplay.Slots().Single(s=>s.Slot==x.Slot).Name]==x.Value),"packed versus logical values");
                Equal(packed.Emitted,q.GetProperty("emitted"),group.Key+" emitted "+plans);Need(packed.DuplicateVisits==I(q,"duplicateVisits")&&packed.Suppressed==I(q,"suppressed")&&packed.Invalidated==B(q,"invalidated")&&packed.EffectChanged==B(q,"effectChanged")&&packed.InvalidationMask==U(q,"invalidationMask")&&packed.OverlayMisses==0,"cache diagnostics");
                var replay=GuiStateReplay.ReplayExtended(engine,device,packed.Emitted,new(0,0,1280,720));engine=replay.Replay.EngineValues;device=replay.Replay.DeviceValues;
                foreach(var prop in q.GetProperty("selectedDeviceValues").EnumerateObject())Need(device[prop.Name]==prop.Value.GetUInt32(),"selected device state "+prop.Name);
                if(wi>0&&!threeD){Need(device["ZWRITEENABLE"]==0&&device["ALPHATESTENABLE"]==1&&device["STENCILREF"]==(1u<<(wi-1)),"captured mask discrepancy persists");mask2d++;}
                plans++;visits+=packed.Emitted.Length+packed.Suppressed;emitted+=packed.Emitted.Length;suppressed+=packed.Suppressed;duplicates+=packed.DuplicateVisits;if(packed.Invalidated)invalidations++;if(packed.EffectChanged)changes++;
            }
        }
        var c=r.GetProperty("counts");Need(plans==I(c,"plans")&&visits==I(c,"visits")&&emitted==I(c,"emitted")&&suppressed==I(c,"suppressed")&&duplicates==I(c,"duplicateVisits")&&invalidations==I(c,"invalidations")&&changes==I(c,"effectChanges")&&mask2d==I(c,"mask2dDiscrepancies"),"aggregate totals");
        var fixtureRows=JsonSerializer.Deserialize<GuiBaseStateRow[]>(r.GetProperty("fixtureBase"),Opt)!;
        GuiCompiledEffectBase Fixture(string identity)=>new(identity,"fixture",fixtureRows,Array.Empty<GuiBaseSamplerRow>(),Array.Empty<GuiEffectRowRoute>(),Array.Empty<string>());
        var w=new GuiDeferredStatePacking();int focused=0;
        foreach(var q in r.GetProperty("fixtures").EnumerateArray()){
            var updates=JsonSerializer.Deserialize<GuiStateWrite[]>(q.GetProperty("updates"),Opt)!;Equal(w.Prepare(Fixture("test"),new[]{updates},B(q,"force")),q.GetProperty("expected"),S(q,"label"));focused++;
        }
        w=new GuiDeferredStatePacking();foreach(var q in r.GetProperty("batchFixtures").EnumerateArray()){
            if(B(q,"begin"))w.BeginBatch();Equal(w.Prepare(Fixture(S(q,"identity")),Array.Empty<GuiStateWrite[]>()),q.GetProperty("expected"),S(q,"label"));focused++;
        }
        Need(focused==13,"fixture count");
        void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected packing rejection");}
        var fx=Fixture("test");Reject(()=>w.Prepare(fx with{StateRows=Array.Empty<GuiBaseStateRow>()},Array.Empty<GuiStateWrite[]>()));Reject(()=>w.Prepare(fx with{StateRows=new[]{fx.StateRows[0] with{Descriptor=6}}},Array.Empty<GuiStateWrite[]>()));Reject(()=>w.Prepare(fx,new[]{new[]{new GuiStateWrite("unknown",0)}}));
        Console.WriteLine($"PASS {plans} cache plans, {emitted} emitted, {suppressed} suppressed, {focused} focused fixtures, 3 guards; {mask2d} captured-mask discrepancy candidates");
    }
}
