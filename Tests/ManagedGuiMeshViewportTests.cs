using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ManagedGuiMeshViewportTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Mesh viewport material: "+tag);}
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","rc2-mesh-viewport-oracle.json")));
        var r=oracle.RootElement;var expected=r.GetProperty("states").EnumerateArray().Select(v=>v.GetUInt32()).ToArray();
        var captures=GuiMaterialState.CapturedProfiles();Need(GuiViewportMeshMaterial.Consensus(captures).SequenceEqual(expected),"capture consensus");
        Need(GuiViewportMeshMaterial.Consensus(captures.Take(0)).Length==0,"missing captures rejected");
        var ordinary=captures.Where(x=>x.Role=="mesh-ordinary").ToArray();
        Need(GuiViewportMeshMaterial.Consensus(ordinary.Take(1)).Length==0,"single capture rejected");
        foreach(string name in GuiViewportMeshMaterial.StateOrder){var altered=new Dictionary<string,uint>(ordinary[1].States);altered[name]^=1;Need(GuiViewportMeshMaterial.Consensus(new[]{ordinary[0],ordinary[1] with{States=altered}}).Length==0,"conflicting "+name);altered.Remove(name);Need(GuiViewportMeshMaterial.Consensus(new[]{ordinary[0],ordinary[1] with{States=altered}}).Length==0,"missing "+name);}
        int total=0;
        foreach(var p in r.GetProperty("packages").EnumerateArray()){
            string n=p.GetProperty("file").GetString()!,f=Path.Combine(resources,n);if(!File.Exists(f))f=Path.Combine(resources,Regex.Replace(n,@"\(\d+\)",""));var pkg=Package.Open(f,true);
            Need(pkg.Sha256==p.GetProperty("sha256").GetString(),n+" original package hash");
            var profile=GuiViewportMeshMaterial.Read(pkg,Array.Empty<PreparedDraw>());var refs=p.GetProperty("passes").EnumerateArray().ToArray();
            if(refs.Length==0){Need(profile==null,n+" no authenticated passes");continue;}
            Need(profile!=null&&profile.States.SequenceEqual(expected)&&profile.CapturedDraws==303&&profile.Eligible.Length==0&&profile.Passes.Length==refs.Length,n+" profile identity");
            foreach(var row in refs){var pass=profile!.Passes.Single(x=>x.MaterialUid==row.GetProperty("uid").GetString());Need(pass.PassOffset==row.GetProperty("offset").GetInt32()&&pass.Effect==row.GetProperty("effect").GetString()&&pass.Technique==0x4e7019c2,n+" pass identity");var differences=row.GetProperty("differences").EnumerateArray().Select(d=>new GuiStateDifference(d.GetProperty("state").GetString()!,d.GetProperty("candidate").GetUInt32(),d.GetProperty("captured").GetUInt32())).ToArray();Need(pass.Differences.SequenceEqual(differences),n+" retained state differences");total++;}
            var page=pkg.Pages.GroupBy(x=>x.Offset).Where(x=>x.Count()==1).Select(x=>x.Single()).FirstOrDefault(x=>x.Version==173&&x.Objects.Any(o=>o.Class=="CObjectMesh2D"));if(page==null)continue;var obj=page.Objects.First(x=>x.Class=="CObjectMesh2D");
            var verts=new[]{new PreparedVertex(0,0,0,0,0xffffffff),new PreparedVertex(1,0,0,0,0xffffffff),new PreparedVertex(0,1,0,0,0xffffffff)};
            var mesh=new PreparedMeshShader(Package.MeshEffect,profile!.Passes[0].MaterialUid,3,new[]{1d,1d,1d,1d},verts.Select(v=>new PreparedMeshVertex(v.X,v.Y,1,1,1,1)).ToArray());
            var d=new PreparedDraw(obj.Offset,page.Offset,null,2,0,0,verts,false,MeshShader:mesh);var ids=profile.Passes.Select(x=>x.MaterialUid).ToHashSet();
            Need(GuiViewportMeshMaterial.Eligible(d,173,"CObjectMesh2D",ids),"ordinary packet");
            foreach(var bad in new[]{d with{Texture="x"},d with{Flags=1},d with{Drawing=1},d with{Applied=2},d with{Mode=3},d with{MeshShader=null},d with{MeshShader=mesh with{Material="unknown"}},d with{MeshShader=mesh with{Effect="unknown"}},d with{MeshShader=mesh with{Mode=6}},d with{Vertices=Array.Empty<PreparedVertex>()}})Need(!GuiViewportMeshMaterial.Eligible(bad,173,"CObjectMesh2D",ids),"reject unsupported packet");
            Need(!GuiViewportMeshMaterial.Eligible(d,171,"CObjectMesh2D",ids)&&!GuiViewportMeshMaterial.Eligible(d,173,"CObjectSprite",ids),"version and class guard");
            var indexed=GuiViewportMeshMaterial.Read(pkg,new[]{d,d with{Page=-1},d with{Object=-1},d with{Applied=1},d});Need(indexed!.Eligible.SequenceEqual(new[]{0,4}),"packet-index isolation");
        }
        Need(total==27,"authenticated pass total");Console.WriteLine($"PASS {total} ordinary mesh pass identities and capture differences, 303-draw state consensus, invalid-state and packet guards");
    }
}
