using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class TextScalePreviewTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.61.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static double[] V(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(x=>x.GetDouble()).ToArray();
    static string Locate(string resources,string file){string p=Path.Combine(resources,file);return File.Exists(p)?p:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)",""));}
    static void Synthetic(){
        double[] stored={2,3};
        Need(TextScalePreview.TryResolve(stored,new Dictionary<int,double>{{107,.7}},out var x)&&x.SequenceEqual(new[]{(double)(float).7,3d})&&stored.SequenceEqual(new[]{2d,3d}),"single axis and original isolation");
        Need(TextScalePreview.TryResolve(stored,new Dictionary<int,double>{{108,.5},{107,1.25}},out var pair)&&pair.SequenceEqual(new[]{1.25,.5}),"paired axes");
        foreach(double bad in new[]{double.NaN,double.PositiveInfinity,-1d,0d,10.01,double.Epsilon})Need(!TextScalePreview.TryResolve(stored,new Dictionary<int,double>{{107,1},{108,bad}},out var unchanged)&&unchanged.SequenceEqual(stored),"reject invalid scale without partial application");
        Need(!TextScalePreview.TryResolve(new[]{20d,1d},new Dictionary<int,double>{{107,1}},out _),"preserve existing external scale fallback");
        Need(!TextScalePreview.TryResolve(stored,new Dictionary<int,double>{{2,1}},out _),"unmapped channel not treated as font scale");
        var a=new RenderTrack(1,2,107,null,1,1,new[]{new RenderKey(0,2,2,new double[4]),new RenderKey(10,1,2,new double[4])});
        Need(RenderEnvelope.ValueAt(a,5)==1.5,"linear midpoint");
        var s=new RenderScene(1,"synthetic",0,10,0,0,new[]{1},new[]{a,a with{Offset=3,Constant=3}},0);var sample=Package.SampleRenderScene(s,5);Need(sample.Conflicts==1&&!sample.Values[1].ContainsKey(107),"conflicting channel removed");
        Need(RenderGapAudit.Category("text-scale sample outside bounded positive font profile; stored scale retained")=="Animation channels","diagnostic category");
    }
    public static void Run(string resources,string root){
        Synthetic();
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.61.0-text-scale-reference.json")));
        var refRoot=oracle.RootElement;var deps=new[]{"Fonts.fchunk","loc(2).sp","global(2).fchunk"}.Select(f=>Package.Open(Locate(resources,f),true)).ToArray();int tracks=0,files=0,cases=0,samples=0;
        foreach(var file in refRoot.GetProperty("packages").EnumerateObject()){
            if(!file.Value.TryGetProperty("trackSha256",out var expected))continue;
            var package=Package.Open(Locate(resources,file.Name));var dependencies=new RenderDependencySet(package,deps);
            var rows=package.ReadAllRenderScenes(textScale:true).SelectMany(p=>p.Scenes.SelectMany(s=>s.Tracks.Where(t=>t.Channel is 107 or 108).Select(t=>(p.Sdf,p.Page,Scene:s.Offset,Track:t)))).OrderBy(x=>x.Sdf).ThenBy(x=>x.Page).ThenBy(x=>x.Scene).ThenBy(x=>x.Track.Offset).ToArray();
            using var stream=new MemoryStream();using(var w=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))foreach(var r in rows){var t=r.Track;w.Write(r.Sdf);w.Write(r.Page);w.Write(r.Scene);w.Write(t.Offset);w.Write(t.Object);w.Write(t.Channel);w.Write(t.Constant.HasValue?1:0);if(t.Constant is double value)w.Write(value);else{w.Write(t.Pre);w.Write(t.Post);w.Write(t.Keys.Count);foreach(var key in t.Keys){w.Write(key.Frame);w.Write(key.Value);w.Write(key.Shape);foreach(double p in key.Parameters)w.Write(p);}}}
            string hash=Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();Need(rows.Length==I(file.Value,"parsed")&&hash==expected.GetString(),"all raw track identities and values "+file.Name);tracks+=rows.Length;files++;
            foreach(var e in refRoot.GetProperty("layoutCases").EnumerateArray().Where(e=>S(e,"file")==file.Name)){
                int sdf=I(e,"sdf"),page=I(e,"page"),scene=I(e,"scene"),obj=I(e,"object");var strict=package.ReadRenderScenes(sdf,page).Single(s=>s.Offset==scene);var extended=package.ReadRenderScenes(sdf,page,textScale:true).Single(s=>s.Offset==scene);
                Need(strict.Tracks.All(t=>t.Channel is not (107 or 108))&&extended.Tracks.Count-strict.Tracks.Count==strict.Omitted-extended.Omitted,"opt-in leaves strict path unchanged");
                var baseline=package.ReadPreparedText(sdf,page,dependencies)[obj];Need(baseline.Layout.Scale.SequenceEqual(V(e,"baseScale"))&&new[]{baseline.Layout.Width,baseline.Layout.Height}.SequenceEqual(V(e,"baseExtent")),"frozen stored text metrics");
                foreach(var k in e.GetProperty("samples").EnumerateArray()){
                    double frame=k.GetProperty("frame").GetDouble();var sample=Package.SampleRenderScene(extended,frame);var scale=V(k,"scale");Need(sample.Values[obj][107]==scale[0]&&sample.Values[obj][108]==scale[1],"exact endpoint sample");
                    var text=package.ReadPreparedText(sdf,page,dependencies,textScaleSample:sample)[obj];Need(text.Layout.Scale.SequenceEqual(scale)&&new[]{text.Layout.Width,text.Layout.Height}.SequenceEqual(V(k,"extent"))&&text.Layout.Runs.Sum(r=>r.Glyphs.Count)==I(e,"glyphs")&&text.Font.Atlas.Texture.Uid==baseline.Font.Atlas.Texture.Uid&&text.ObjectScale==null,"independent layout extent / glyph identity");samples++;
                }
                if(cases==0){
                    double end=e.GetProperty("samples").EnumerateArray().Last().GetProperty("frame").GetDouble();
                    if(extended.Flags==0&&extended.Gate==0){var combined=package.SampleSceneSet(sdf,page,new[]{new SceneRequest(scene,end)},textScale:true);Need(combined.Sample.Values[obj][107]==V(e.GetProperty("samples").EnumerateArray().Last(),"scale")[0],"activation-set path carries font scale");}
                    var old=package.PrepareScheduledDrawAudit(sdf,page,dependencies:dependencies,scene:scene,frame:end).Draws.Where(d=>d.Object==obj).ToArray();var updated=package.PrepareScheduledDrawAudit(sdf,page,dependencies:dependencies,scene:scene,frame:end,textScale:true).Draws.Where(d=>d.Object==obj).ToArray();
                    Need(old.Length>0&&old.Length==updated.Length&&old.Zip(updated).All(p=>p.First.Texture==p.Second.Texture&&p.First.Vertices.Select(v=>(v.U,v.V,v.Color)).SequenceEqual(p.Second.Vertices.Select(v=>(v.U,v.V,v.Color))))&&old.Zip(updated).Any(p=>!p.First.Vertices.Select(v=>(v.X,v.Y)).SequenceEqual(p.Second.Vertices.Select(v=>(v.X,v.Y)))),"scheduled draw positions change, texture/UV/color retained");
                }
                cases++;
            }
        }
        Need(files==6&&tracks==2994&&cases==6&&samples==12,"reference totals");Console.WriteLine($"PASS {tracks} authenticated text-scale tracks across {files} packages, {samples} layout endpoint fixtures, scheduled draw and guard checks");
    }
}
