using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

// Frozen outputs of the retired JS worker, not a second executable backend.
// Restores the per-page/object/texture checks removed from Program.cs.
public static class LegacyInventoryParityTests {
    static void Need(bool condition,string context){if(!condition)throw new InvalidDataException("Legacy inventory parity: "+context);}
    static bool Vector(float[]? actual,JsonElement expected)=>expected.ValueKind==JsonValueKind.Null?actual==null:actual!=null&&actual.SequenceEqual(expected.EnumerateArray().Select(v=>v.GetSingle()));
    public static void Run(string resources,string root,bool adOnly=false){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","native-parity-inventory.json")));
        Need(doc.RootElement.GetProperty("format").GetString()=="DSF-MM-LEGACY-INVENTORY-1","fixture format");
        int files=0,pages=0,objects=0,textures=0;
        foreach(var row in doc.RootElement.GetProperty("packages").EnumerateArray()){
            string name=row.GetProperty("file").GetString()!;
            if(adOnly&&name=="GUI_SplitScreen(4).fchunk")continue;
            string file=Path.Combine(resources,name);
            if(!File.Exists(file))file=Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));
            var package=Package.Open(file);var d=row.GetProperty("inventory");
            Need(package.Sha256==row.GetProperty("sha").GetString(),name+" authenticated source hash");
            Need(package.Bytes==d.GetProperty("bytes").GetInt32(),name+" bytes");
            var expectedBlocks=d.GetProperty("blocks");Need(package.Blocks.Count==expectedBlocks.GetArrayLength(),name+" block count");
            foreach(var b in expectedBlocks.EnumerateArray()){
                var cb=package.Blocks.Single(v=>v.Sdf==b.GetProperty("sdf").GetInt32());
                Need(cb.Version==b.GetProperty("version").GetInt32()&&cb.Pages==b.GetProperty("pages").GetInt32()&&cb.Classes==b.GetProperty("classes").GetInt32()&&cb.Relocations==b.GetProperty("relocations").GetInt32()&&cb.Objects==b.GetProperty("objects").GetInt32(),name+" SDF block metadata");
            }
            var expectedPages=d.GetProperty("pages");Need(package.Pages.Count==expectedPages.GetArrayLength(),name+" page count");
            var pageMap=package.Pages.ToDictionary(p=>(p.Sdf,p.Offset));
            foreach(var q in expectedPages.EnumerateArray()){
                int sdf=q.GetProperty("sdf").GetInt32(),offset=q.GetProperty("offset").GetInt32();
                string context=$"{name}/0x{sdf:X}:0x{offset:X}";
                Need(pageMap.TryGetValue((sdf,offset),out var cp),context+" page identity");
                Need(cp!.Name==q.GetProperty("name").GetString(),context+" page name");
                Need(cp.Version==q.GetProperty("version").GetInt32()&&cp.Background==q.GetProperty("background").GetString()&&cp.Foreground==q.GetProperty("foreground").GetString()&&cp.Cursor==q.GetProperty("cursor").GetString(),context+" version/layer references");
                var expectedObjects=q.GetProperty("objects");Need(cp.Objects.Count==expectedObjects.GetArrayLength(),context+" object count");
                var objectMap=cp.Objects.ToDictionary(o=>o.Offset);
                foreach(var o in expectedObjects.EnumerateArray()){
                    int id=o.GetProperty("offset").GetInt32();string tag=$"{context}/0x{id:X}";
                    Need(objectMap.TryGetValue(id,out var co),tag+" object identity");
                    Need(co!.Name==o.GetProperty("name").GetString()&&co.Class==o.GetProperty("class").GetString(),tag+" object name/class");
                    var parent=o.GetProperty("parent");Need(co.Parent==(parent.ValueKind==JsonValueKind.Null?(int?)null:parent.GetInt32()),tag+" parent");
                    Need(co.PrivatePosition==o.GetProperty("privatePosition").GetBoolean(),tag+" position ownership");
                    Need(co.PrivateScale==o.GetProperty("privateScale").GetBoolean(),tag+" scale ownership");
                    if(co.PrivatePosition)Need(co.Pivot!=null&&co.Pivot.SequenceEqual(o.GetProperty("pivot").EnumerateArray().Select(v=>v.GetSingle())),tag+" private matrix");
                    if(co.PrivateScale)Need(co.Scale!=null&&co.Scale.SequenceEqual(o.GetProperty("scale").EnumerateArray().Select(v=>v.GetSingle())),tag+" private scale");
                    Need(co.Flags==o.GetProperty("flags").GetUInt32()&&co.Uid==o.GetProperty("uid").GetUInt32()&&co.MaskBits==o.GetProperty("maskBits").GetInt32(),tag+" flags/UID/mask");
                    Need(Vector(co.Pivot,o.GetProperty("pivot"))&&Vector(co.Scale,o.GetProperty("scale"))&&Vector(co.NativeSize,o.GetProperty("nativeSize")),tag+" stored matrix/scale/native size");
                    Need(co.StoredText==o.GetProperty("storedText").GetString()&&co.TextureUid==o.GetProperty("textureUid").GetString()&&co.ResourceClass==o.GetProperty("resourceClass").GetString(),tag+" text/texture/resource class");
                    objects++;
                }
                pages++;
            }
            var expectedTextures=d.GetProperty("textures");Need(package.Textures.Count==expectedTextures.GetArrayLength(),name+" texture count");
            foreach(var t in expectedTextures.EnumerateArray()){
                int offset=t.GetProperty("offset").GetInt32();string? uid=t.GetProperty("uid").GetString();
                var ct=package.Textures.Single(x=>x.Offset==offset&&x.Uid==uid);
                Need(ct.Length==t.GetProperty("length").GetInt32()&&ct.Width==t.GetProperty("width").GetInt32()&&ct.Height==t.GetProperty("height").GetInt32()&&ct.FourCC==t.GetProperty("fourCC").GetString(),$"{name}/0x{offset:X} DDS identity");textures++;
            }
            files++;Console.WriteLine("PASS frozen legacy detailed inventory parity "+name);
        }
        Need(files==(adOnly?6:7)&&pages==(adOnly?297:330)&&objects==(adOnly?20372:25992)&&textures==(adOnly?332:365),"fixture coverage totals");
        Console.WriteLine($"PASS detailed inventory: {files} packages, {pages} pages, {objects} objects, {textures} textures");
    }
}
