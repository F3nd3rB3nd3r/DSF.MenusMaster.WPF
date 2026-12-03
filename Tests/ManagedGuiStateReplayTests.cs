using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ManagedGuiStateReplayTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed GUI state replay: "+tag);}
    static Dictionary<string,uint> Dict(JsonElement x)=>x.EnumerateObject().ToDictionary(p=>p.Name,p=>p.Value.GetUInt32(),StringComparer.Ordinal);
    static GuiStateWrite[] Updates(JsonElement x)=>x.EnumerateArray().Select(p=>new GuiStateWrite(p.GetProperty("name").GetString()!,p.GetProperty("value").GetUInt32())).ToArray();
    static bool Equal(IReadOnlyDictionary<string,uint> a,IReadOnlyDictionary<string,uint> b)=>a.Count==b.Count&&a.All(x=>b.TryGetValue(x.Key,out uint value)&&value==x.Value);
    static void Match(GuiStateReplayResult actual,JsonElement expected,string tag){
        var writes=expected.GetProperty("writes").EnumerateArray().Select(w=>new GuiD3DWrite(w.GetProperty("slot").GetInt32(),w.GetProperty("state").GetString()!,w.GetProperty("value").GetUInt32()));
        Need(actual.Writes.SequenceEqual(writes),tag+" exact ordered writes");Need(Equal(actual.EngineValues,Dict(expected.GetProperty("engineValues"))),tag+" engine state");Need(Equal(actual.DeviceValues,Dict(expected.GetProperty("deviceValues"))),tag+" device state");
    }
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-gui-state-replay.json")));var r=oracle.RootElement;var slots=r.GetProperty("slots").EnumerateArray().Select(x=>new GuiStateSlot(x.GetProperty("name").GetString()!,x.GetProperty("slot").GetInt32(),x.GetProperty("hash").GetUInt32()));Need(GuiStateReplay.Slots().SequenceEqual(slots),"30 exact named slots");Need(GuiStateReplay.ResetWrites().SequenceEqual(Updates(r.GetProperty("reset"))),"15 forced reset writes");
        int count=0,writes=0;foreach(var g in r.GetProperty("passes").EnumerateArray().GroupBy(x=>x.GetProperty("file").GetString()!)){
            string f=Path.Combine(resources,g.Key);if(!File.Exists(f))f=Path.Combine(resources,Regex.Replace(g.Key,@"\(\d+\)",""));var pkg=Package.Open(f);var materials=pkg.ReadGuiMaterialPlans();
            foreach(var m in materials){var plans=GuiStateReplay.Inspect(m);foreach(var p in plans){var q=g.Single(x=>x.GetProperty("uid").GetString()==m.Uid&&x.GetProperty("offset").GetInt32()==p.PassOffset);Match(p.Replay,q.GetProperty("replay"),g.Key+" "+p.PassOffset);count++;writes+=p.Replay.Writes.Length;}}
        }
        Need(count==122&&writes==808,"material replay totals");int cases=0;foreach(var c in r.GetProperty("cases").EnumerateArray()){var seed=Dict(c.GetProperty("seed"));var device=Dict(c.GetProperty("device"));var actual=GuiStateReplay.Replay(seed,device,Updates(c.GetProperty("updates")));Match(actual,c.GetProperty("replay"),c.GetProperty("name").GetString()!);Need(Equal(seed,Dict(c.GetProperty("seed")))&&Equal(device,Dict(c.GetProperty("device"))),"no input mutation");cases++;}Need(cases==13,"fixture count");
        var baseValues=GuiMaterialState.Defaults();var empty=new Dictionary<string,uint>();
        void Reject(IReadOnlyDictionary<string,uint> seed,params GuiStateWrite[] changes){try{GuiStateReplay.Replay(seed,empty,changes);}catch(InvalidDataException){return;}throw new InvalidDataException("Expected invalid replay rejection");}
        Reject(baseValues,new GuiStateWrite("rs_cullmode",3));Reject(baseValues,new GuiStateWrite("rs_zbias",0));Reject(baseValues,new GuiStateWrite("rs_scissor_x",0));Reject(baseValues,new GuiStateWrite("rs_unknown",0));Reject(empty,new GuiStateWrite("rs_alpharef",0));Reject(baseValues,new GuiStateWrite("rs_zwriteenable",2));Reject(baseValues,new GuiStateWrite("rs_fillmode",3));Reject(baseValues,new GuiStateWrite("rs_colorwriteenable",16));
        Console.WriteLine($"PASS {count} material replays, {writes} ordered writes, {cases} state fixtures and 8 invalid update guards");
    }
}
