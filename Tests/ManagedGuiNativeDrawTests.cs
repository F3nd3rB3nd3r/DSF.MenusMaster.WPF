using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ManagedGuiNativeDrawTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed native GUI draw: "+tag);}
    static Dictionary<string,uint> Dict(JsonElement x)=>x.EnumerateObject().ToDictionary(p=>p.Name,p=>p.Value.GetUInt32(),StringComparer.Ordinal);
    static GuiStateWrite[] Updates(JsonElement x)=>x.EnumerateArray().Select(p=>new GuiStateWrite(p.GetProperty("name").GetString()!,p.GetProperty("value").GetUInt32())).ToArray();
    static bool Equal(IReadOnlyDictionary<string,uint> a,IReadOnlyDictionary<string,uint> b)=>a.Count==b.Count&&a.All(x=>b.TryGetValue(x.Key,out uint value)&&value==x.Value);
    static int I(JsonElement x,string n)=>x.GetProperty(n).GetInt32();
    static string S(JsonElement x,string n)=>x.GetProperty(n).GetString()!;
    static bool B(JsonElement x,string n)=>x.GetProperty(n).GetBoolean();
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-gui-native-draw.json")));var r=oracle.RootElement;
        var templates=GuiNativeDrawPlan.Templates();var expected=r.GetProperty("templates").EnumerateArray().ToArray();Need(templates.Length==25&&expected.Length==25,"template count");
        for(int i=0;i<templates.Length;i++){var a=templates[i];var e=expected[i];Need(a.Name==S(e,"name")&&a.ObjectOffset==I(e,"objectOffset")&&a.Updates.SequenceEqual(Updates(e.GetProperty("updates"))),"template "+i);}
        Need(Enumerable.Range(0,6).Select(GuiNativeDrawPlan.BlendIndex).SequenceEqual(r.GetProperty("modeMap").EnumerateArray().Select(x=>x.GetInt32())),"blend mapping");
        foreach(var e in r.GetProperty("maskIndices").EnumerateArray())Need(GuiNativeDrawPlan.TestIndex(e.GetProperty("bits").GetUInt32())==I(e,"index"),"test index");
        foreach(var e in r.GetProperty("writeIndices").EnumerateArray())Need(GuiNativeDrawPlan.WriteIndex(I(e,"ordinal"))==I(e,"index"),"write index");
        int plans=0;foreach(var e in r.GetProperty("plans").EnumerateArray()){
            var a=GuiNativeDrawPlan.Sprite(B(e,"threeD"),I(e,"writeIndex"),I(e,"testIndex"),GuiNativeDrawPlan.BlendIndex(I(e,"mode")),B(e,"scissor")?GuiNativeDrawPlan.ScissorReset():null);
            Need(a.MaterialUid==S(e,"materialUid")&&a.Technique==e.GetProperty("technique").GetUInt32()&&a.BlendIndex==I(e,"blendIndex")&&a.DynamicLayers.Select(x=>x.ObjectOffset).SequenceEqual(e.GetProperty("layerOffsets").EnumerateArray().Select(x=>x.GetInt32())),"selection "+plans);plans++;
        }Need(plans==1944,"selection count");
        int materials=0,passes=0;foreach(var group in r.GetProperty("materials").EnumerateArray().GroupBy(e=>S(e,"file"))){
            string path=Path.Combine(resources,group.Key);if(!File.Exists(path))path=Path.Combine(resources,Regex.Replace(group.Key,@"\(\d+\)",""));var p=Package.Open(path,true);var ms=p.ReadVerifiedNativeSpriteMaterials();Need(ms.Length==2,"authenticated material count "+group.Key);
            foreach(var e in group){var m=ms.Single(x=>x.Uid==S(e,"uid"));Need(m.Name==S(e,"name")&&m.PackageSha==S(e,"packageSha")&&m.Offset==I(e,"offset"),"material identity");Need(m.SelectedPasses.Length==2,"selected pass count");foreach(var a in m.SelectedPasses){var q=e.GetProperty("passes").EnumerateArray().Single(x=>x.GetProperty("technique").GetUInt32()==a.Technique);Need(a.Offset==I(q,"offset")&&a.Effect==S(q,"effect")&&Equal(a.Overrides,Updates(q.GetProperty("updates")).ToDictionary(x=>x.Name,x=>x.Value)),"selected pass");passes++;}materials++;}
        }Need(materials==4&&passes==8,"material totals");
        int cases=0,rectangles=0,writes=0;foreach(var e in r.GetProperty("cases").EnumerateArray()){
            var v=e.GetProperty("viewport");var seed=Dict(e.GetProperty("seed"));var device=Dict(e.GetProperty("device"));var a=GuiStateReplay.ReplayExtended(seed,device,Updates(e.GetProperty("updates")),new(I(v,"x"),I(v,"y"),I(v,"width"),I(v,"height")));
            var w=e.GetProperty("writes").EnumerateArray().Select(x=>new GuiD3DWrite(I(x,"slot"),S(x,"state"),x.GetProperty("value").GetUInt32()));var rect=e.GetProperty("rectangles").EnumerateArray().Select(x=>new GuiScissorWrite(I(x,"slot"),I(x,"afterStateWrite"),I(x,"left"),I(x,"top"),I(x,"right"),I(x,"bottom")));
            Need(a.Replay.Writes.SequenceEqual(w)&&a.Rectangles.SequenceEqual(rect)&&Equal(a.Replay.EngineValues,Dict(e.GetProperty("engineValues")))&&Equal(a.Replay.DeviceValues,Dict(e.GetProperty("deviceValues"))),S(e,"name"));Need(Equal(seed,Dict(e.GetProperty("seed")))&&Equal(device,Dict(e.GetProperty("device"))),"no input mutation");cases++;rectangles+=a.Rectangles.Length;writes+=a.Replay.Writes.Length;
        }Need(cases==34&&rectangles==20&&writes==45,"extended fixture totals");
        void Reject(Action action){try{action();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected bounded native GUI rejection");}
        var s=GuiStateReplay.ExtendedSeed();var d=new Dictionary<string,uint>();var vp=new GuiScissorViewport(0,0,1280,720);
        Reject(()=>GuiNativeDrawPlan.BlendIndex(6));Reject(()=>GuiNativeDrawPlan.WriteIndex(-1));Reject(()=>GuiNativeDrawPlan.TestIndex(256));Reject(()=>GuiNativeDrawPlan.Sprite(false,9,0,0));Reject(()=>GuiNativeDrawPlan.Sprite(false,0,0,0,new("invalid",0,Array.Empty<GuiStateWrite>())));
        Reject(()=>GuiStateReplay.ReplayExtended(s,d,Array.Empty<GuiStateWrite>(),new(0,0,0,720)));Reject(()=>GuiStateReplay.ReplayExtended(s,d,new[]{new GuiStateWrite("rs_zbias",0x7f800000)},vp));Reject(()=>GuiStateReplay.ReplayExtended(d,d,new[]{new GuiStateWrite("rs_scissor_x",0)},vp));
        Reject(()=>GuiStateReplay.ReplayExtended(s,d,new GuiStateWrite[]{new("rs_scissor_x",0x3f800000),new("rs_scissor_y",0),new("rs_scissor_width",0x3f800000),new("rs_scissor_height",0)},vp));
        Console.WriteLine($"PASS {plans} sprite plans, {materials} authenticated materials, {passes} selected passes, {cases} extended state cases, {writes} ordered writes, {rectangles} rectangles, 9 invalid guards");
    }
}
