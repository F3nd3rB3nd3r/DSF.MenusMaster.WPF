using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ManagedStencilTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Managed stencil: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string? S(JsonElement e,string k)=>e.GetProperty(k).GetString();
    static string Locate(string resources,string name){string path=Path.Combine(resources,name);return File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
    public static void Run(string resources,string root){
        using var evidence=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-stencil-independent.json")));var r=evidence.RootElement;
        using var cases=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-stencil-oracle.json")));var deps=new[]{"Fonts.fchunk","loc(2).sp","global(2).fchunk"}.Select(x=>Package.Open(Locate(resources,x),true)).ToArray();int passes=0,packets=0,vertices=0,caseCount=0;
        foreach(var p in r.GetProperty("packages").EnumerateArray()){
            string name=S(p,"file")!;var pkg=Package.Open(Locate(resources,name));var found=pkg.ReadMeshStencilPasses();var expected=p.GetProperty("passes");Need(found.Count==expected.GetArrayLength(),name+" pass count");foreach(var e in expected.EnumerateArray()){var x=found[S(e,"material")!];Need(x.Offset==I(e,"offset")&&x.Technique==e.GetProperty("technique").GetUInt32()&&x.Effect==S(e,"effect"),name+" material pass");foreach(int bit in new[]{1,2,4,8,16,32,64,128})Need(StencilShaderPolicy.Mesh(x,bit)?.Bit==bit,"mesh bit");Need(StencilShaderPolicy.Mesh(x,3)==null,"multiple bits rejected");passes++;}
            foreach(var c in cases.RootElement.GetProperty("cases").EnumerateArray().Where(x=>S(x,"file")==name)){
                Need(pkg.Sha256==S(c,"sha"),"source authentication");var dep=new RenderDependencySet(pkg,deps);var audit=pkg.PrepareScheduledDrawAudit(I(c,"sdf"),I(c,"page"),1280,720,dep,layers:true);var draws=audit.Draws.Where(d=>d.Flags==0&&(d.Drawing!=0||d.Applied!=0)).ToArray();var rows=c.GetProperty("rows");string tag=name+"/"+S(c,"name");Need(draws.Length==rows.GetArrayLength(),tag+" draw count expected "+rows.GetArrayLength()+" got "+draws.Length);int i=0;
                foreach(var e in rows.EnumerateArray()){
                    var d=draws[i++];Need(d.Object==I(e,"object")&&d.Page==I(e,"page")&&d.Texture==S(e,"texture")&&d.Mode==I(e,"mode")&&d.Drawing==I(e,"drawing")&&d.Applied==I(e,"applied")&&d.Vertices.Length==I(e,"vertices"),tag+" draw identity "+i);string? role=S(e,"role");Need(d.StencilShader?.Role==role,tag+" role "+i);if(role!=null)Need(d.StencilShader!.Bit==(d.Drawing!=0?d.Drawing:d.Applied),tag+" mask bit");if(role=="mesh-test")Need(d.MeshShader?.Material==S(e,"material")&&d.StencilShader!.Technique==0x6814338eu&&d.StencilShader.Effect==found[S(e,"material")!].Effect,tag+" authenticated mesh technique");else Need(d.MeshShader==null,tag+" no unexpected mesh shader");packets++;vertices+=d.Vertices.Length;
                }caseCount++;Console.WriteLine("PASS managed stencil candidate "+tag);
            }
        }
        using var stream=new MemoryStream();foreach(int previous in Enumerable.Range(0,256))foreach(int i in Enumerable.Range(0,8))foreach(bool alpha in new[]{false,true}){byte result=StencilShaderPolicy.Write((byte)previous,1<<i,alpha);stream.WriteByte(result);for(int j=0;j<8;j++)stream.WriteByte(StencilShaderPolicy.Test(result,1<<j)?(byte)1:(byte)0);}Need(Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant()==S(r,"softwareSha"),"exhaustive bit policy truth table");
        Need(StencilShaderPolicy.Sprite(1,2,2,true)==null&&StencilShaderPolicy.Sprite(3,0,2,true)==null&&StencilShaderPolicy.Sprite(1,0,4,true)==null&&StencilShaderPolicy.Sprite(0,1,2,false)==null,"invalid sprite roles rejected");
        using var composition=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-captured-composition-v0542.json")));var hdr=CapturedCompositionGraph.Read(Package.Open(Locate(resources,"SfxMisc(5).fchunk"),true));var actual=JsonSerializer.SerializeToElement(hdr,new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase});Need(JsonElement.DeepEquals(actual,composition.RootElement.GetProperty("report")),"captured HDR descriptor and exact shader program identities");Need(hdr.Steps.Length==31&&hdr.Copies.Length==29&&hdr.BloomAccumulations.Length==13&&hdr.Steps.All(s=>s.MatchingEffects.Length>0),"HDR evidence count");
        Console.WriteLine($"PASS {passes} authenticated stencil passes, {caseCount} poses, {packets} packets, {vertices} vertices, 4096 write and 32768 test truth-table values");
    }
}
