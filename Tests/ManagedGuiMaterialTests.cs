using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ManagedGuiMaterialTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed GUI material: "+tag);}
    static Dictionary<string,uint> Dict(JsonElement x)=>x.EnumerateObject().ToDictionary(p=>p.Name,p=>p.Value.GetUInt32(),StringComparer.Ordinal);
    static bool Equal(IReadOnlyDictionary<string,uint> a,IReadOnlyDictionary<string,uint> b)=>a.Count==b.Count&&a.All(x=>b.TryGetValue(x.Key,out uint value)&&value==x.Value);
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-gui-material-state.json")));var r=oracle.RootElement;
        var defaults=r.GetProperty("registrations").EnumerateArray().Where(x=>x.TryGetProperty("default",out _)).ToDictionary(x=>x.GetProperty("name").GetString()!,x=>x.GetProperty("default").GetUInt32(),StringComparer.Ordinal);
        Need(Equal(GuiMaterialState.Defaults(),defaults),"21 engine defaults");var profiles=GuiMaterialState.CapturedProfiles();Need(profiles.Length==8&&profiles.Sum(c=>c.Draws)==748,"eight capture state variants");foreach(var g in r.GetProperty("captureProfiles").EnumerateObject())foreach(var row in g.Value.EnumerateArray())Need(profiles.Count(c=>c.Role==g.Name&&c.Draws==row.GetProperty("draws").GetInt32()&&Equal(c.States,Dict(row.GetProperty("states"))))==1,"capture profile identity");int passCount=0,overrides=0,ordinary=0,ambiguous=0;
        foreach(var p in r.GetProperty("packages").EnumerateArray()){
            string n=p.GetProperty("file").GetString()!,f=Path.Combine(resources,n);if(!File.Exists(f))f=Path.Combine(resources,Regex.Replace(n,@"\(\d+\)",""));var pkg=Package.Open(f);var materials=pkg.ReadGuiMaterialPlans();var eligible=pkg.ReadMeshOrdinaryPasses();Need(eligible.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(pkg.ReadMeshMaterialCandidates()),n+" unchanged authenticated ordinary eligibility");ordinary+=eligible.Count;
            var expected=p.GetProperty("materials");Need(materials.Count==expected.GetArrayLength(),n+" material count");for(int i=0;i<materials.Count;i++){
                var m=materials[i];var e=expected[i];Need(m.Uid==e.GetProperty("uid").GetString()&&m.Passes.Length==e.GetProperty("passes").GetArrayLength(),n+" material identity");Need(m.AuthenticatedMesh==eligible.ContainsKey(m.Uid),n+" authentication");
                for(int j=0;j<m.Passes.Length;j++){
                    var a=m.Passes[j];var b=e.GetProperty("passes")[j];Need(a.Offset==b.GetProperty("offset").GetInt32()&&a.Technique==b.GetProperty("technique").GetUInt32()&&a.Role==b.GetProperty("role").GetString(),n+" technique");Need(a.Unresolved.Length==0&&Equal(a.Overrides,Dict(b.GetProperty("overrides")))&&Equal(a.CandidateDefaults,Dict(b.GetProperty("candidateDefaults"))),n+" candidate raw merge");Need(a.CandidateD3DStates!=null&&Equal(a.CandidateD3DStates,Dict(b.GetProperty("candidateD3DStates"))),n+" D3D translation snapshot");overrides+=a.Overrides.Count;passCount++;
                }
                if(m.WriteDispatchAmbiguous){Need(m.StencilWriteCandidates.Length==2&&Equal(m.Passes[1].Overrides,m.Passes[3].Overrides),n+" preserve two write options");ambiguous++;}
                if(eligible.TryGetValue(m.Uid,out var pass)){
                    Need(m.OrdinaryCandidates.SequenceEqual(new[]{pass.Offset}),n+" explicit default candidate");var differences=GuiMaterialState.CompareOrdinaryMesh(m,profiles);Need(differences.Length==2&&differences.All(c=>c.Differences.Any(x=>x.State=="ZWRITEENABLE"&&x.Candidate==1&&x.Captured==0)&&c.UnmodeledCaptureStates.Contains("ZENABLE")),n+" captured depth mismatch");
                    var valid=new MaterialParameter("rs_alphablendenable",11,new uint[]{0,1,0,0});
                    var bad=new[]{valid with{Type=10},valid with{Words=new uint[]{1,1,0,0}},valid with{Name="rs_unknown"},valid with{Words=new uint[]{0,2,0,0}}};
                    foreach(var b in bad)Need(!GuiMaterialState.IsOrdinaryMeshPass(pass with{Parameters=new[]{b}}),"reject malformed override");
                    Need(!GuiMaterialState.IsOrdinaryMeshPass(pass with{Parameters=new[]{valid,valid}}),"reject duplicate override");
                    Need(!GuiMaterialState.IsOrdinaryMeshPass(pass with{Technique=0x6814338e}),"reject wrong technique");
                }
            }
        }
        var d=GuiMaterialState.Defaults().ToDictionary(x=>x.Key,x=>x.Value);var normal=GuiMaterialState.TranslateCandidate(d)!;Need(normal["ALPHATESTENABLE"]==0&&!normal.ContainsKey("ALPHAREF")&&!normal.ContainsKey("ZENABLE"),"disabled alpha and no ZENABLE write");d["rs_alphafunc"]=6;d["rs_alpharef"]=32750;d["rs_ztestenable"]=0;var alpha=GuiMaterialState.TranslateCandidate(d)!;Need(alpha["ALPHAFUNC"]==7&&alpha["ALPHAREF"]==127&&alpha["ZFUNC"]==8,"native shift and depth comparison");d["rs_cullmode"]=3;Need(GuiMaterialState.TranslateCandidate(d)==null,"out-of-range enum rejected");
        Need(passCount==122&&overrides==686&&ordinary==27&&ambiguous==27,"totals");Console.WriteLine($"PASS {passCount} raw material state plans, {overrides} overrides, {ordinary} explicit ordinary mesh candidates and {ambiguous} ambiguous write choices");
    }
}
