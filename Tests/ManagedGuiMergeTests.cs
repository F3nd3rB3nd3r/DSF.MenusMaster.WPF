using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;
public static class ManagedGuiMergeTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed GUI merge: "+tag);}
    static string S(JsonElement e,string n)=>e.GetProperty(n).GetString()!;
    static uint U(JsonElement e,string n)=>e.GetProperty(n).GetUInt32();
    static int I(JsonElement e,string n)=>e.GetProperty(n).GetInt32();
    static GuiParameterWords[] Rows(JsonElement e)=>e.EnumerateArray().Select(x=>new GuiParameterWords(U(x,"hash"),U(x,"descriptor"),x.GetProperty("words").EnumerateArray().Select(w=>w.GetUInt32()).ToArray())).ToArray();
    static bool Equal(GuiParameterWords a,GuiParameterWords b)=>a.Hash==b.Hash&&a.Descriptor==b.Descriptor&&a.Words.SequenceEqual(b.Words);
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-gui-merge.json")));var r=oracle.RootElement;
        int cases=0,steps=0;foreach(var e in r.GetProperty("overlayCases").EnumerateArray()){
            var bs=Rows(e.GetProperty("baseRows"));var ls=e.GetProperty("layers").EnumerateArray().Select(Rows).ToArray();var a=GuiParameterMerge.Overlay(bs,ls);var expected=Rows(e.GetProperty("output"));Need(a.Output.Length==expected.Length&&a.Output.Zip(expected,Equal).All(x=>x),"overlay values");
            Need(a.Writes.SequenceEqual(e.GetProperty("writes").EnumerateArray().Select(x=>new GuiParameterOverlayWrite(I(x,"layer"),I(x,"row"),I(x,"baseIndex"),U(x,"hash"))))&&a.Ignored.SequenceEqual(e.GetProperty("ignored").EnumerateArray().Select(x=>new GuiParameterOverlayMiss(I(x,"layer"),I(x,"row"),U(x,"hash")))),"overlay provenance");Need(bs.Zip(Rows(e.GetProperty("baseRows")),Equal).All(x=>x),"input mutation");cases++;
        }foreach(var e in r.GetProperty("techniqueCases").EnumerateArray()){var a=new GuiTechniqueLookup(e.GetProperty("hashes").EnumerateArray().Select(x=>x.GetUInt32()));foreach(var q in e.GetProperty("steps").EnumerateArray()){Need(a.Select(U(q,"request"))==new GuiTechniqueChoice(U(q,"request"),I(q,"index"),q.GetProperty("cacheHit").GetBoolean(),q.GetProperty("exact").GetBoolean()),"technique");steps++;}}
        int effects=0,unions=0;foreach(var group in r.GetProperty("effects").EnumerateArray().GroupBy(x=>S(x,"file"))){string path=Path.Combine(resources,group.Key);if(!File.Exists(path))path=Path.Combine(resources,Regex.Replace(group.Key,@"\(\d+\)",""));var p=Package.Open(path,true);var actual=p.ReadVerifiedSpriteObjectBindings();Need(actual.Length==2,"effect count");foreach(var e in group){var a=actual.Single(x=>x.Uid==S(e,"uid"));Need(a.Sha==S(e,"sha")&&a.DepthWrite==U(e,"depthWrite")&&a.ThreeD==e.GetProperty("threeD").GetBoolean(),"effect identity");foreach(var q in e.GetProperty("registers").EnumerateArray()){var b=S(q,"stage")=="PS"?a.Texture:a.Transform;Need(b.Stage==S(q,"stage")&&b.Register==I(q,"register")&&b.RegisterSet==I(q,"registerSet")&&b.Count==I(q,"count"),"binding");}effects++;}
            foreach(var m in p.ReadVerifiedNativeSpriteMaterials()){var original=r.GetProperty("materials").EnumerateArray().Single(x=>S(x,"file")==group.Key&&S(x,"uid")==m.Uid);var table=p.ReadMaterialCatalog().Single(x=>x.Uid==m.Uid).Passes.Select(x=>x.Technique).ToArray();Need(table.SequenceEqual(original.GetProperty("techniques").EnumerateArray().Select(x=>x.GetUInt32())),"serialized order");}
            foreach(var m in p.ReadVerifiedNativeSpriteMaterials())for(int w=0;w<9;w++)for(int t=0;t<9;t++)for(int b=0;b<6;b++)for(int s=0;s<2;s++){var draw=GuiNativeDrawPlan.Sprite(m.Uid==GuiNativeDrawPlan.Sprite3D,w,t,b,s==0?null:GuiNativeDrawPlan.ScissorReset());var a=GuiParameterMerge.CompareStateUnion(m.SelectedPasses.Single(x=>x.Technique==draw.Technique),draw);Need(a.Equal&&a.Overlap.Length==0,"disjoint material/template states");unions++;}
        }Need(cases==96&&steps==20&&effects==4&&unions==3888,"totals");Console.WriteLine($"PASS {cases} overlay fixtures, {steps} technique requests, {effects} authenticated effects, {unions} state-union comparisons");
    }
}
