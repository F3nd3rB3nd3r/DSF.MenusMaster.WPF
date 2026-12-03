using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class MaterialReproductionTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.59.0: "+tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string Locate(string resources,string name){string f=Path.Combine(resources,name);return File.Exists(f)?f:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.59.0-material-reproduction-reference.json")));var stock=doc.RootElement.GetProperty("stock");var online=Package.Open(Locate(resources,S(stock,"file")));Need(online.Sha256==S(stock,"sourceSha")&&online.ReadPreviewMeshMaterialAliases().Count==0,"original Online identity");
        foreach(var row in stock.GetProperty("models").EnumerateArray()){
            var mesh=online.ReadMesh(S(row,"uid"))!;Need(mesh.Material==S(row,"material")&&mesh.Vertices.Length==I(row,"vertexCount")&&mesh.Indices.Length==I(row,"indexCount")&&MeshPreviewColors.Eligible(mesh),"exact stock geometry");
            foreach(var bad in row.GetProperty("outOfRange").EnumerateArray())Need(mesh.Vertices[I(bad,"index")][2+I(bad,"channel")]==bad.GetProperty("value").GetDouble(),"raw alpha preserved");
            var changed=mesh.Vertices.Select(v=>(double[])v.Clone()).ToArray();changed[0][0]+=.25;Need(!MeshPreviewColors.Eligible(mesh with{Vertices=changed})&&!MeshPreviewColors.Eligible(mesh with{Uid="0000000000000000"})&&!MeshPreviewColors.Eligible(mesh with{Material="0000000000000000"}),"mutated geometry, UID or material protected");
            var indices=(int[])mesh.Indices.Clone();indices[0]=(indices[0]+1)%mesh.Vertices.Length;Need(!MeshPreviewColors.Eligible(mesh with{Indices=indices}),"mutated index protected");
        }
        var rows=stock.GetProperty("packets").EnumerateArray().ToArray();var page=online.Pages.Single(p=>p.Sdf==I(rows[0],"sdf")&&p.Offset==I(rows[0],"page"));var audit=online.PrepareStoredDrawAudit(page.Sdf,page.Offset);var selected=audit.Draws.Where(d=>rows.Any(r=>I(r,"object")==d.Object)).ToArray();Need(selected.Length==35&&selected.Sum(d=>d.Vertices.Length)==I(stock,"newVertices")&&selected.All(d=>d.MeshShader!=null&&d.MeshShader.Vertices.Any(v=>v.A>1)),"35 original shader packets preserve alpha overshoot");
        var source=Package.Open(Locate(resources,"GUI_FrontEnd(10).fchunk"));Need(source.ReadPreviewMeshMaterialAliases().Count==0,"stock FrontEnd alias inventory");var original=source.ReadMeshMaterialCandidates();
        foreach(var row in doc.RootElement.GetProperty("privateAliases").EnumerateArray()){
            var step=row.GetProperty("step");var op=step.EnumerateObject().Single().Value;var built=source.AppendManagedJournal(step.GetRawText());Need(built.Sha256==S(row,"sha"),"historical fork digest");var final=Package.Parse(built.Bytes);string material=S(row,"material");bool expected=row.GetProperty("eligible").GetBoolean();var aliases=final.ReadPreviewMeshMaterialAliases();Need(final.ReadMeshMaterialCandidates().SetEquals(original)&&!final.ReadMeshMaterialCandidates().Contains(material),"strict stock auth unchanged");Need(aliases.Count==(expected?1:0)&&aliases.Any(a=>a.Material==material&&a.Donor==S(row,"donor")&&a.ResourceName==S(row,"resourceName"))==expected,"exact private material equivalence");
            var p=final.Pages.Single(p=>p.Sdf==I(row,"newSdf")&&p.Offset==I(op,"page"));var draw=final.PrepareStoredDrawAudit(p.Sdf,p.Offset).Draws.Single(d=>d.Object==I(op,"object"));Need((draw.MeshShader?.Material==material)==expected,"private preview eligibility");Need(final.ReadMeshOrdinaryPasses(includePreviewAliases:true).ContainsKey(material)==expected,"private ordinary pass resolution");Console.WriteLine($"PASS {S(row,"case")} {S(row,"resourceName")}: original shader eligible={expected}");
        }
        Console.WriteLine("PASS 35 stock mesh descriptors, three exact geometry profiles and five private material cases; no GPU execution");
    }
}
