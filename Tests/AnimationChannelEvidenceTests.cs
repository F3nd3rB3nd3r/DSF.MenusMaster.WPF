using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class AnimationChannelEvidenceTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.67.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static string Locate(string root,string name){string path=Path.Combine(root,name);return File.Exists(path)?path:Path.Combine(root,Regex.Replace(name,@"\(\d+\)",""));}
    static void Text(BinaryWriter w,string text){var b=Encoding.ASCII.GetBytes(text);w.Write(b.Length);w.Write(b);}
    public static void Run(string resources,string root,bool adOnly=false){
        double[] stored={.5,.25};
        Need(SpriteDimensionPreview.TryResolve(stored,new Dictionary<int,double>{{2,.125}},out var x)&&x.SequenceEqual(new[]{.125,.25})&&stored.SequenceEqual(new[]{.5,.25}),"single axis and isolation");
        Need(SpriteDimensionPreview.TryResolve(stored,new Dictionary<int,double>{{3,0}},out var zero)&&zero.SequenceEqual(new[]{.5,0d}),"zero extent");
        foreach(double bad in new[]{double.NaN,double.PositiveInfinity,-1d,8.01})Need(!SpriteDimensionPreview.TryResolve(stored,new Dictionary<int,double>{{2,.125},{3,bad}},out var unchanged)&&unchanged.SequenceEqual(stored),"reject invalid pair");
        Need(!SpriteDimensionPreview.TryResolve(stored,new Dictionary<int,double>{{2,.125},{34,1}},out _),"scale overlap");
        Need(!SpriteDimensionPreview.TryResolve(new[]{0d,.25},new Dictionary<int,double>{{2,.125}},out _),"positive stored constraint");
        Need(RenderGapAudit.Category("sprite-dimension sample outside bounded geometry/scale profile; stored size retained")=="Animation channels","diagnostic category");
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.67.0-animation-reference.json")));
        var reference=oracle.RootElement;int total=0,files=0;
        foreach(var f in reference.GetProperty("packages").EnumerateArray()){
            if(adOnly&&S(f,"file")=="GUI_SplitScreen(4).fchunk")continue;
            var p=Package.Open(Locate(resources,S(f,"file")));Need(p.Sha256.Equals(S(f,"sha"),StringComparison.OrdinalIgnoreCase),"package identity");
            var rows=p.ReadAllAnimationChannelEvidence().OrderBy(r=>r.Sdf).ThenBy(r=>r.Page).ThenBy(r=>r.Scene).ThenBy(r=>r.Offset).ToArray();
            Need(rows.All(r=>r.Kind!=AnimationPayloadKind.Unsupported),"unsupported payload in stock inventory");
            using var stream=new MemoryStream();using(var w=new BinaryWriter(stream,Encoding.UTF8,true))foreach(var r in rows){
                w.Write(r.Sdf);w.Write(r.Page);w.Write(r.Scene);w.Write(r.Offset);w.Write(r.Object);w.Write(r.Channel);w.Write(r.Type);w.Write((int)r.Kind);
                switch(r.Kind){
                    case AnimationPayloadKind.FloatConstant:case AnimationPayloadKind.IntConstant:w.Write(r.Numeric!.Constant!.Value);break;
                    case AnimationPayloadKind.FloatKeys:case AnimationPayloadKind.IntKeys:var t=r.Numeric!;w.Write(t.Pre);w.Write(t.Post);w.Write(t.Keys.Count);foreach(var k in t.Keys){w.Write(k.Frame);w.Write(k.Value);w.Write(k.Shape);foreach(double v in k.Parameters)w.Write(v);}break;
                    case AnimationPayloadKind.StringConstant:Text(w,r.Text!);break;
                    case AnimationPayloadKind.StringKeys:w.Write(r.Pre);w.Write(r.Post);w.Write(r.StringKeys.Count);foreach(var k in r.StringKeys){w.Write(k.Frame);w.Write(k.Shape);Text(w,k.Value);}break;
                }
            }
            Need(Convert.ToHexString(SHA256.HashData(stream.ToArray())).Equals(S(f,"trackSha256"),StringComparison.OrdinalIgnoreCase),"typed track hash "+S(f,"file"));
            foreach(var c in f.GetProperty("counts").EnumerateObject())Need(rows.Count(r=>r.Kind.ToString().Equals(c.Name,StringComparison.OrdinalIgnoreCase))==c.Value.GetInt32(),"typed count "+c.Name);
            total+=rows.Length;files++;
            var d=reference.GetProperty("examples").GetProperty("dimension");if(S(f,"file")==S(d,"file")){
                int sdf=I(d,"sdf"),page=I(d,"page"),scene=I(d,"scene"),offset=I(d,"track");
                Need(!p.ReadRenderScenes(sdf,page).Single(s=>s.Offset==scene).Tracks.Any(t=>t.Offset==offset),"default excludes dimension");
                var t=p.ReadRenderScenes(sdf,page,spriteDimensions:true).Single(s=>s.Offset==scene).Tracks.Single(t=>t.Offset==offset);
                Need(t.Channel==I(d,"channel")&&t.Keys.Count==d.GetProperty("keys").GetArrayLength(),"bounded dimension fixture");
                Need(RenderEnvelope.ValueAt(t,t.Keys[0].Frame)==t.Keys[0].Value&&RenderEnvelope.ValueAt(t,t.Keys[^1].Frame)==t.Keys[^1].Value,"authored endpoint sample");
            }
        }
        Need(total==7580&&files==(adOnly?6:7),"complete independent inventory");
    }
}
