using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

// Frozen reference-side results; no JS runtime or game process needed.
public static class LegacySplitScreenParityTests {
    static void Need(bool condition,string context){if(!condition)throw new InvalidDataException("NP4 SplitScreen parity: "+context);}
    static int I(JsonElement x,string name)=>x.GetProperty(name).GetInt32();
    static string? S(JsonElement x,string name)=>x.GetProperty(name).GetString();
    static int? N(JsonElement x,string name)=>x.GetProperty(name).ValueKind==JsonValueKind.Null?null:I(x,name);
    static string Locate(string root,string name){string p=Path.Combine(root,name);return File.Exists(p)?p:Path.Combine(root,Regex.Replace(name,@"\(\d+\)",""));}
    static string Hash(Action<BinaryWriter> write){using var stream=new MemoryStream();using(var w=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))write(w);return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();}
    static bool Compare(StoredDrawAudit a,JsonElement e,string tag){
        string identity=Hash(w=>{foreach(var d in a.Draws){w.Write(d.Page);w.Write(d.Object);w.Write(d.Mode);w.Write(d.Drawing);w.Write(d.Applied);w.Write(d.Vertices.Length);w.Write(d.Texture==null?0:1);if(d.Texture!=null)w.Write(Convert.FromHexString(d.Texture));}});
        string geometry=Hash(w=>{foreach(var d in a.Draws)foreach(var v in d.Vertices){w.Write((float)v.X);w.Write((float)v.Y);w.Write((float)v.U);w.Write((float)v.V);w.Write(v.Color);}});
        long vertices=a.Draws.Sum(d=>(long)d.Vertices.Length);bool count=a.Draws.Count==I(e,"draws")&&vertices==I(e,"vertices");bool ids=identity==S(e,"identitySha"),geo=geometry==S(e,"geometrySha");
        var textures=a.Draws.Select(d=>d.Texture).OfType<string>().Distinct().OrderBy(x=>x,StringComparer.Ordinal);bool tex=textures.SequenceEqual(e.GetProperty("textures").EnumerateArray().Select(x=>x.GetString()!));
        Need(vertices<=400000&&a.Draws.All(d=>d.Vertices.Length>0&&d.Vertices.Length%3==0&&d.Vertices.All(v=>double.IsFinite(v.X)&&double.IsFinite(v.Y)&&double.IsFinite(v.U)&&double.IsFinite(v.V))),tag+" bounded finite vertices");
        Console.WriteLine($"{(count&&ids&&geo&&tex?"PASS":"GAP")} {tag}: draws {a.Draws.Count}/{I(e,"draws")}, vertices {vertices}/{I(e,"vertices")}, identity={ids}, geometry={geo}, textures={tex}");
        if(!ids){var rows=e.GetProperty("rows");for(int i=0;i<Math.Min(a.Draws.Count,rows.GetArrayLength());i++){var d=a.Draws[i];var r=rows[i];if(d.Page!=r[0].GetInt32()||d.Object!=r[1].GetInt32()||d.Texture!=r[2].GetString()||d.Mode!=r[3].GetInt32()||d.Drawing!=r[4].GetInt32()||d.Applied!=r[5].GetInt32()||d.Vertices.Length!=r[6].GetInt32()){Console.WriteLine($"  First packet difference index {i}: managed page/object 0x{d.Page:X}/0x{d.Object:X}, expected {r.GetRawText()}");break;}}}
        return count&&ids&&geo&&tex;
    }
    public static void Run(string resources,string root,bool strict=true){
        using var doc=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","np4-splitscreen-reference.json")));var e=doc.RootElement;
        Need(S(e,"format")=="DSF-MM-NP4-AB-REFERENCE-1","fixture schema");var p=Package.Open(Locate(resources,S(e,"file")!));Need(p.Sha256==S(e,"sha"),"package identity");
        var dependencies=e.GetProperty("dependencies").EnumerateArray().Select(x=>{var dep=Package.Open(Locate(resources,S(x,"file")!),true);Need(dep.Sha256==S(x,"sha"),"dependency identity "+S(x,"file"));return dep;}).ToArray();var deps=new RenderDependencySet(p,dependencies);
        Need(p.Pages.Count==33&&p.Pages.All(pg=>pg.Version==171)&&p.Pages.Sum(pg=>pg.Objects.Count)==5620&&p.Pages.SelectMany(pg=>pg.Objects).All(o=>!o.PrivatePosition&&!o.PrivateScale)&&!p.IsAuthenticatedOriginal,"page count / read-only ownership");
        int schedules=0,fallbacks=0,scenes=0,matches=0,cases=0;foreach(var row in e.GetProperty("pages").EnumerateArray()){
            int sdf=I(row,"sdf"),page=I(row,"page");var pg=p.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);string tag=pg.Name;Need(pg.Name==S(row,"name")&&pg.Objects.Count==I(row,"objects"),tag+" identity");
            var schedule=p.ReadLegacySplitScreenSchedule(sdf,page);var expected=row.GetProperty("schedule");var events=expected.GetProperty("events");Need(schedule.Supported==expected.GetProperty("supported").GetBoolean()&&schedule.Unmatched.Count==I(expected,"unmatched")&&schedule.Events.Count==events.GetArrayLength(),tag+" schedule shape");
            for(int i=0;i<schedule.Events.Count;i++){var a=schedule.Events[i];var b=events[i];Need(a.Offset==I(b,"offset")&&a.Kind==S(b,"kind")&&a.Drawing==I(b,"drawing")&&a.Applied==I(b,"applied")&&a.Zone==N(b,"zone"),tag+" event "+i);}
            if(schedule.Supported&&schedule.Unmatched.Count==0)schedules++;else fallbacks++;
            var actual=p.ReadLegacySplitScreenScenes(sdf,page);var es=row.GetProperty("scenes");Need(actual.Count==es.GetArrayLength(),tag+" scene count");for(int i=0;i<actual.Count;i++){var a=actual[i];var b=es[i];Need(a.Offset==I(b,"offset")&&a.Name==S(b,"name")&&a.First==b.GetProperty("first").GetDouble()&&a.Last==b.GetProperty("last").GetDouble(),tag+" scene identity "+i);scenes++;}
            var audit=p.PrepareLegacySplitScreenAudit(sdf,page,dependencies:deps);if(Compare(audit,row.GetProperty("stored"),tag+" stored"))matches++;cases++;
        }
        foreach(var row in e.GetProperty("samples").EnumerateArray()){var a=p.PrepareLegacySplitScreenAudit(I(row,"sdf"),I(row,"page"),dependencies:deps,scene:I(row,"scene"),frame:row.GetProperty("frame").GetDouble());if(Compare(a,row.GetProperty("packet"),S(row,"name")+" / "+S(row,"sceneName")))matches++;cases++;}
        var first=p.Pages[0];bool blocked=false;try{_=p.PrepareScheduledDrawAudit(first.Sdf,first.Offset);}catch(InvalidOperationException){blocked=true;}Need(blocked,"AD-only preparation still rejects AB");
        Need(schedules==31&&fallbacks==2&&scenes==277,"schedule and scene totals");Console.WriteLine($"NP4: {schedules} schedules, {fallbacks} fallbacks, {scenes} scene identities; {matches}/{cases} exact packet cases.");
        if(strict)Need(matches==cases,"exact packet parity outstanding; see GAP rows above");
    }
}
