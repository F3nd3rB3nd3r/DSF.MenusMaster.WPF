using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ActionSpriteProjectionTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.69.0: "+tag);}
    static int I(JsonElement r,string name)=>r.GetProperty(name).GetInt32();
    static string S(JsonElement r,string name)=>r.GetProperty(name).GetString()!;
    static string Locate(string root,string file){string p=Path.Combine(root,file);return File.Exists(p)?p:Path.Combine(root,System.Text.RegularExpressions.Regex.Replace(file,@"\(\d+\)",""));}
    static ManagedActionResult Trace(params ActionResourceWrite[] writes)=>new(true,null,0,Array.Empty<ActionCall>(),Array.Empty<int>(),Array.Empty<object>(),false,new(Array.Empty<ActionButtonState>(),Array.Empty<ActionVisibility>(),Array.Empty<ActionText>(),writes,Array.Empty<ActionChannelWrite>(),Array.Empty<ActionVariableWrite>()));
    static string Packet(IEnumerable<PreparedDraw> draws)=>JsonSerializer.Serialize(draws);
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.69.0-resource-reference.json")));
        var rows=oracle.RootElement.GetProperty("testCandidates").EnumerateArray().Where(x=>S(x,"file")=="GUI_FrontEnd(10).fchunk").ToArray();
        Need(rows.Length>0,"fixture inventory");var package=Package.Open(Locate(resources,"GUI_FrontEnd(10).fchunk"));
        Need(package.Sha256==oracle.RootElement.GetProperty("files").EnumerateArray().Where(x=>S(x,"file")=="GUI_FrontEnd(10).fchunk").Select(x=>S(x,"sha")).Single(),"source identity");
        var deps=new RenderDependencySet(package,new[]{"Fonts.fchunk","loc(2).sp","global(2).fchunk","menusmaster(6).sp"}.Select(f=>Package.Open(Locate(resources,f),true)).ToArray());
        int projected=0;
        foreach(var r in rows){
            int sdf=I(r,"sdf"),page=I(r,"page"),obj=I(r,"object"),destination=I(r,"destination");
            var p=package.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);var original=p.Objects.Single(x=>x.Offset==obj);var plan=package.ReadRenderSchedule(sdf,page);
            if(!plan.Supported||plan.Unmatched.Count!=0||!plan.Events.Any(e=>e.Offset==obj&&e.Kind=="draw"&&e.Drawing==0&&e.Applied==0))continue;
            var baseline=package.PrepareScheduledDrawAudit(sdf,page,dependencies:deps,captureObjectQuads:true);
            if(!baseline.Draws.Any(d=>d.Object==obj))continue;
            var trace=Trace(new ActionResourceWrite(obj,destination,S(r,"destinationName")));
            var disabled=package.PrepareScheduledDrawAudit(sdf,page,dependencies:deps,actionTrace:trace,captureObjectQuads:true);
            Need(Packet(disabled.Draws)==Packet(baseline.Draws),"default draw packets unchanged");
            var enabled=package.PrepareScheduledDrawAudit(sdf,page,dependencies:deps,actionTrace:trace,projectActionResources:true,captureObjectQuads:true);
            Need(enabled.Omissions.Any(x=>x==$"{obj}:action 2D sprite destination geometry projected"),"projection applied");
            Need(enabled.Draws.Any(d=>d.Object==obj&&d.Texture==S(r,"texture")),"destination texture packet");
            Need(Packet(enabled.Draws.Where(d=>d.Object!=obj))==Packet(baseline.Draws.Where(d=>d.Object!=obj)),"unrelated packet parity");
            Need(!JsonSerializer.Serialize(enabled.ObjectQuads.Single(q=>q.Object==obj)).Equals(JsonSerializer.Serialize(baseline.ObjectQuads.Single(q=>q.Object==obj)),StringComparison.Ordinal),"destination geometry changes quad");
            Need(ReferenceEquals(p.Objects.Single(x=>x.Offset==obj),original)&&original.TextureUid!=S(r,"texture"),"no package object mutation");
            Need(Packet(package.PrepareScheduledDrawAudit(sdf,page,dependencies:deps).Draws)==Packet(baseline.Draws),"no cache leakage");
            var cat=package.ReadManagedActions(sdf,page);
            // A destination lacking any positive 2D donor is rejected, with full baseline parity.
            var positive=package.ReadAllSpriteResources(sdf).Where(s=>s.Users.Any(u=>u.Class=="CObjectSprite"&&package.Pages.Single(pg=>pg.Sdf==sdf&&pg.Offset==u.Page).Objects.Single(o=>o.Offset==u.Object).NativeSize is {Length:2} n&&n.All(v=>float.IsFinite(v)&&v>0&&v<=16384))).Select(s=>s.Resource).ToHashSet();
            var unresolved=cat.Resources.FirstOrDefault(x=>x.Class=="CResSprite"&&!positive.Contains(x.Offset));
            if(unresolved!=null){var rejected=package.PrepareScheduledDrawAudit(sdf,page,dependencies:deps,actionTrace:Trace(new ActionResourceWrite(obj,unresolved.Offset,unresolved.Name)),projectActionResources:true);Need(Packet(rejected.Draws)==Packet(baseline.Draws)&&rejected.Omissions.Any(x=>x.StartsWith($"{obj}:action 2D sprite resource retained original")),"unresolved destination retains original");}
            bool wrong=false;try{package.PrepareScheduledDrawAudit(sdf,page,dependencies:deps,actionTrace:Trace(new ActionResourceWrite(obj,destination,"not an authored name")),projectActionResources:true);}catch(InvalidDataException){wrong=true;}Need(wrong,"resource identity protected");
            if(++projected>=2)break;
        }
        Need(projected>=1,"at least one authenticated source/destination pair prepared");
    }
}
