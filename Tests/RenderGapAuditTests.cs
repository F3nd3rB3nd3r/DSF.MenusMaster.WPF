using DSF.MenusMaster.Core;
using System.Text.Json;

public static class RenderGapAuditTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static MenuObject Obj(int id,string cls)=>new(id,cls,"object"+id,null,0,0,0,null,null,false,false,null,null,null,null,null);
    public static void Run(){
        var selected=new Page(100,20,173,"Selected","","","",new(){Obj(4,"CObjectText"),Obj(5,"CObjectSprite"),Obj(6,"CObjectEmpty2D")});
        var layer=new Page(100,30,173,"Layer","","","",new(){Obj(4,"CObjectSprite")});
        var unrelated=new Page(200,20,173,"Other SDF","","","",new(){Obj(4,"CObjectMesh2D")});
        PreparedVertex[] vertices={new(0,0,0,0,0xffffffff),new(1,0,1,0,0xffffffff),new(0,1,0,1,0xffffffff)};
        PreparedDraw Draw(int id,int page,bool original=true)=>new(id,page,"test",2,0,0,vertices,original);
        var draws=new[]{Draw(4,20),Draw(4,20),Draw(4,30,false),Draw(99,30,false),new PreparedDraw(5,20,null,2,0,0,Array.Empty<PreparedVertex>(),false)};
        var audit=new StoredDrawAudit(100,20,"Selected",draws,new[]{"4:missing geometry","4:missing geometry","20:scene has 3 tracks outside managed numeric profile","20:offline action projection: 1 hidden object","30:missing or empty text metrics","message without prefix"});
        var packet=JsonSerializer.SerializeToElement(new{draws},new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase});
        var plan=ViewportExecutionPlan.Read(packet,new[]{"f8a36b8864000000"});
        var report=RenderGapAudit.Build(selected,new[]{selected,layer,unrelated},audit,plan);
        Need(report.PreparedPackets==5&&report.NonemptyPackets==4&&report.Vertices==12&&report.EmptyPackets==1,"packet/vertex accounting");
        Need(report.PlannedShaderPackets==2&&report.PlannedFixedFunctionPackets==2&&report.Sprite2DDescriptors==2,"exclusive intended dispatch");
        Need(report.Layers.Length==2&&report.Layers[0].Name=="Selected"&&report.Layers[1].Name=="Layer"&&report.UnresolvedPacketIdentities==1,"SDF-scoped identities");
        Need(report.SelectedClasses.Single(c=>c.Class=="CObjectText") is {Objects:1,ObjectsWithPackets:1,Packets:2,Vertices:6}&&report.SelectedClasses.Single(c=>c.Class=="CObjectSprite").ObjectsWithPackets==0,"glyph packet grouping and empty packet exclusion");
        Need(report.Reasons.Sum(r=>r.Count)==6&&report.Reasons[0].Count==2&&report.Reasons[0].Details.Length==2&&report.Reasons.Any(r=>r.Category=="Animation channels")&&report.Reasons.Any(r=>r.Category=="Projection information")&&report.Reasons.Any(r=>r.Category=="Other / unclassified"),"lossless diagnostic categorization");
        Need(report.BlendRoles is [{Mode:2,Role:"ordinary",Packets:4,Vertices:12}],"blend role grouping");
        var off=RenderGapAudit.Build(selected,new[]{selected,layer},audit,ViewportExecutionPlan.Read(packet,Array.Empty<string>()));Need(off.PlannedShaderPackets==0&&off.PlannedFixedFunctionPackets==4&&off.Vertices==report.Vertices,"disabled shader path does not change geometry");
        try{RenderGapAudit.Build(unrelated,new[]{unrelated},audit,plan);throw new Exception("wrong SDF accepted");}catch(InvalidDataException){}
        try{RenderGapAudit.Build(selected,new[]{selected,layer},audit,plan with{Draws=3});throw new Exception("wrong count accepted");}catch(InvalidDataException){}
        Console.WriteLine("PASS render gap reporting: exclusive dispatch, scope, glyph groups, empty packets, unknown identities, diagnostic preservation and rejection guards (no GPU execution)");
    }
}
