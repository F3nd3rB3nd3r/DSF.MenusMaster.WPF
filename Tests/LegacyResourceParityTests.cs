using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

// Exact frozen catalogs from the retired resource reader. No reference execution required.
public static class LegacyResourceParityTests {
    static void Need(bool condition,string tag){if(!condition)throw new InvalidDataException("Legacy sprite resource parity: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string? S(JsonElement x,string k)=>x.GetProperty(k).GetString();
    static string Locate(string root,string name){var path=Path.Combine(root,name);return File.Exists(path)?path:Path.Combine(root,Regex.Replace(name,@"\(\d+\)",""));}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","np5-resource-catalog.json")));
        Need(S(doc.RootElement,"format")=="DSF-MM-RESOURCE-CATALOG-1","fixture schema");
        int files=0,rows=0,consumers=0;
        foreach(var file in doc.RootElement.GetProperty("packages").EnumerateArray()){
            string name=S(file,"file")!;var p=Package.Open(Locate(resources,name));Need(p.Sha256==S(file,"sha"),name+" SHA");
            var all=new List<SpriteResource>();var blocks=file.GetProperty("blocks");Need(blocks.GetArrayLength()==p.Pages.Where(q=>q.Version==173).Select(q=>q.Sdf).Distinct().Count(),name+" AD block coverage");
            foreach(var block in blocks.EnumerateArray()){
                int sdf=I(block,"sdf");var actual=p.ReadAllSpriteResources(sdf);var expected=block.GetProperty("rows");Need(actual.Count==expected.GetArrayLength(),name+" block resource count");
                var map=actual.ToDictionary(r=>r.Resource);all.AddRange(actual);
                foreach(var e in expected.EnumerateArray()){
                    int id=I(e,"resource");string tag=$"{name}/0x{sdf:X}:0x{id:X}";
                    Need(map.TryGetValue(id,out var a),tag+" identity");
                    Need(a!.Texture==S(e,"texture")&&a.Writable==e.GetProperty("writable").GetBoolean(),tag+" texture/writability");
                    Need(a.Names.Order(StringComparer.Ordinal).SequenceEqual(e.GetProperty("names").EnumerateArray().Select(v=>v.GetString()!).Order(StringComparer.Ordinal)),tag+" aliases");
                    var uv=e.GetProperty("uv");Need(a.UV.Length==uv.GetArrayLength(),tag+" UV length");
                    for(int i=0;i<a.UV.Length;i++)Need(uv[i].ValueKind==JsonValueKind.Null?!float.IsFinite(a.UV[i]):a.UV[i]==uv[i].GetSingle(),tag+" UV "+i);
                    var users=e.GetProperty("users").EnumerateArray().Select(u=>new SpriteConsumer(I(u,"page"),S(u,"pageName")!,I(u,"object"),S(u,"name")!,S(u,"class")!));
                    Need(a.Users.OrderBy(u=>u.Page).ThenBy(u=>u.Object).SequenceEqual(users.OrderBy(u=>u.Page).ThenBy(u=>u.Object)),tag+" exact shared consumers");
                }
                // The old page-scoped UI exposes only rows with a consumer on that page.
                // Exercise representative pages (first, last and maximum resource count) per block.
                var pages=p.Pages.Where(q=>q.Sdf==sdf).ToArray();
                var sample=new[]{pages.First(),pages.Last(),pages.MaxBy(q=>actual.Count(r=>r.Users.Any(u=>u.Page==q.Offset)))!}.DistinctBy(q=>q.Offset);
                foreach(var q in sample){var local=p.ReadSpriteResources(sdf,q.Offset);Need(local.Select(r=>r.Resource).SequenceEqual(actual.Where(r=>r.Users.Any(u=>u.Page==q.Offset)).Select(r=>r.Resource)),name+" page-scoped catalog "+q.Name);}
            }
            var c=file.GetProperty("counts");Need(p.Pages.Count==I(c,"pages")&&all.Count==I(c,"resources")&&all.Count(r=>r.Texture!=null)==I(c,"textured")&&all.Count(r=>r.Writable)==I(c,"eligible")&&all.Count(r=>r.Users.Length>1)==I(c,"shared")&&all.Sum(r=>r.Users.Length)==I(c,"consumers")&&all.Sum(r=>r.Users.Count(u=>u.Class=="CObjectSprite3D"))==I(c,"consumers3d"),name+" legacy totals");
            files++;rows+=all.Count;consumers+=all.Sum(r=>r.Users.Length);Console.WriteLine($"PASS {name}: {all.Count} resources, {all.Sum(r=>r.Users.Length)} consumers");
        }
        Need(files==6&&rows==622&&consumers==7373,"complete fixture totals");
        Console.WriteLine($"PASS full sprite resource inventory: {files} packages, {rows} rows, {consumers} consumers");
    }
}
