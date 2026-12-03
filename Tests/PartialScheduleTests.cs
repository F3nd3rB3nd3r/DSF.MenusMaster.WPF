using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class PartialScheduleTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.60.0: "+tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string Locate(string resources,string file){string p=Path.Combine(resources,file);return File.Exists(p)?p:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)",""));}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("v0.60.0: expected invalid mask role/layer rejection");}
    static void Synthetic(){
        PreparedVertex[] vertices={new(0,0,0,0,0xffffffff),new(1,0,1,0,0xffffffff),new(0,1,0,1,0xffffffff)};
        PreparedDraw Draw(int id,int drawing,int applied,int mode=2)=>new(id,10,"test",mode,drawing,applied,vertices,false);
        var producer=Draw(1,128,0);var repeat=producer with{Drawing=64};
        var read=Draw(2,0,128,4);var early=Draw(3,0,64,5);var late=Draw(4,0,64,1);var ordinary=Draw(5,0,0,3);
        var empty=Draw(6,1,0) with{Vertices=Array.Empty<PreparedVertex>()};var missing=Draw(7,0,1);
        var input=new[]{early,producer,read,empty,missing,repeat,late,ordinary};
        var kept=PartialStencilPreparation.KeepWithPreparedProducers(input,10,out var skipped);
        Need(skipped.SequenceEqual(new[]{3,7})&&kept.SequenceEqual(new[]{producer,read,empty,repeat,late,ordinary}),"per-occurrence producer, empty producer, and blend preservation");
        var next=PartialStencilPreparation.KeepWithPreparedProducers(new[]{late with{Page=20},ordinary with{Page=20}},20,out var cross);
        Need(next.Length==1&&cross.SequenceEqual(new[]{4}),"never inherit producer from another layer");
        var all=kept.Concat(next).ToArray();var layerPlan=GuiViewportStencil.Plan(all,new GuiLayerSpan[]{new(10,0,kept.Length),new(20,kept.Length,next.Length)});
        Need(layerPlan.MissingProducerIndices.Length==0&&layerPlan.ResetBefore.SequenceEqual(new[]{kept.Length})&&layerPlan.Layers[0].WrittenBits==192,"prepared isolation and distinct write bits");
        foreach(var bad in new[]{producer with{Applied=1},producer with{Drawing=3},read with{Applied=256},read with{Page=20}})Reject(()=>PartialStencilPreparation.KeepWithPreparedProducers(new[]{bad},10,out _));
        Need(PartialStencilPreparation.KeepWithPreparedProducers(Array.Empty<PreparedDraw>(),10,out var none).Length==0&&none.Length==0,"empty layer");
    }
    public static void Run(string resources,string root){
        Synthetic();
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.60.0-layer-recovery-reference.json")));
        var deps=new[]{"Fonts.fchunk","loc(2).sp","global(2).fchunk"}.Select(f=>Package.Open(Locate(resources,f),true)).ToArray();
        int pages=0,suppressed=0,repeated=0,writes=0,reads=0,actualRepeat=0;
        foreach(var group in oracle.RootElement.GetProperty("cases").EnumerateArray().GroupBy(r=>S(r,"file"))){
            var package=Package.Open(Locate(resources,group.Key));var dependencies=new RenderDependencySet(package,deps);
            foreach(var row in group){
                int sdf=I(row,"sdf"),page=I(row,"page");Need(package.Sha256==S(row,"sha"),"stock package identity");
                var strict=package.ReadRenderSchedule(sdf,page);Need(strict.Events.Count==I(row,"strictEvents")&&strict.Unsupported.SequenceEqual(row.GetProperty("strictRejected").EnumerateArray().Select(e=>e.GetInt32())),"strict historical path unchanged");
                var recovery=package.ReadPartialRenderSchedule(sdf,page)??throw new InvalidDataException("Missing authenticated recovery");
                var plan=recovery.Schedule;var omitted=row.GetProperty("suppressed").EnumerateArray().Select(x=>(I(x,"offset"),I(x,"applied"))).ToArray();
                Need(plan.Supported&&plan.Unmatched.Count==0&&plan.Unsupported.Count==0&&plan.Events.Count==I(row,"retainedEvents")&&Package.PartialScheduleEventHash(plan)==S(row,"eventHash"),"exact event sequence hash");
                Need(recovery.Suppressed.Select(e=>(e.Offset,e.Applied)).SequenceEqual(omitted)&&plan.Events.All(e=>!omitted.Any(x=>x.Item1==e.Offset)),"unresolved reads removed, not unmasked");
                var repeatRows=row.GetProperty("repeated").EnumerateArray().ToArray();Need(recovery.RepeatedProducerOccurrences==repeatRows.Length,"repeat count");
                foreach(var e in repeatRows){var actual=plan.Events.Where(x=>x.Offset==I(e,"object")).ToArray();Need(actual.Length==2&&actual[0].Drawing==I(e,"firstBit")&&actual[1].Drawing==I(e,"nextBit")&&actual[0].Zone==I(e,"firstZone")&&actual[1].Zone==I(e,"nextZone")&&actual.All(x=>x.Applied==0),"producer has two distinct roles");}
                var prepared=package.PrepareScheduledDrawAudit(sdf,page,dependencies:dependencies,recoverPartialSchedules:true,captureObjectQuads:true);
                Need(prepared.Omissions.Any(x=>x.Contains("partial authored schedule retained"))&&!prepared.Omissions.Any(x=>x.Contains("using bounded stored draw order")),"opt-in integration");
                Need(prepared.Draws.All(d=>!omitted.Any(x=>x.Item1==d.Object))&&prepared.ObjectQuads.Select(q=>q.Object).Distinct().Count()==prepared.ObjectQuads.Count,"no suppressed draw or repeated interaction quad");
                Need(GuiViewportStencil.Plan(prepared.Draws,prepared.LayerSpans).MissingProducerIndices.Length==0,"prepared mask isolation");
                foreach(var e in repeatRows){var packets=prepared.Draws.Where(d=>d.Object==I(e,"object")).ToArray();Need(packets.Length==2&&packets[0].Drawing==I(e,"firstBit")&&packets[1].Drawing==I(e,"nextBit")&&packets.All(d=>d.Applied==0&&d.Mode==I(e,"framebufferMode")&&d.Texture==S(e,"textureUid"))&&packets[0].Vertices.SequenceEqual(packets[1].Vertices),"per-occurrence packets preserve geometry, texture and blend");var uv=e.GetProperty("uv").EnumerateArray().Select(x=>x.GetDouble()).ToArray();Need(packets[0].Vertices.SelectMany(v=>new[]{v.U,v.V}).SequenceEqual(new[]{0,1,2,1,3,2}.SelectMany(i=>new[]{uv[2*i],uv[2*i+1]})),"original atlas UVs preserved");actualRepeat++;}
                if(group.Key.StartsWith("GUI_FilmDirector",StringComparison.Ordinal)&&S(row,"name")=="Master"){
                    var composed=package.PrepareScheduledDrawAudit(sdf,page,dependencies:dependencies,layers:true,recoverPartialSchedules:true);
                    var layers=GuiViewportStencil.Plan(composed.Draws,composed.LayerSpans);
                    Need(composed.Omissions.Count(x=>x.Contains("partial authored schedule retained"))==2&&layers.MissingProducerIndices.Length==0,"Master/Overlays/PIP/grain layer composition");
                }
                writes+=plan.Events.Count(e=>e.Drawing!=0);reads+=plan.Events.Count(e=>e.Applied!=0);pages++;suppressed+=omitted.Length;repeated+=repeatRows.Length;
                Console.WriteLine($"PASS {group.Key}/{S(row,"name")}: {plan.Events.Count} retained events, {omitted.Length} unresolved reads, {repeatRows.Length} shared producers, {prepared.Draws.Count} prepared packets");
            }
            var normal=package.Pages.FirstOrDefault(p=>p.Version==173&&!group.Any(r=>I(r,"sdf")==p.Sdf&&I(r,"page")==p.Offset));if(normal!=null)Need(package.ReadPartialRenderSchedule(normal.Sdf,normal.Offset)==null,"unlisted page not recovered");
            if(group.Key.StartsWith("GUI_Online",StringComparison.Ordinal)){var changed=File.ReadAllBytes(Locate(resources,group.Key));var t=package.Textures.First(x=>x.Length>128);changed[t.Offset+128]^=1;var modified=Package.Parse(changed);var row=group.First();Need(modified.Sha256!=package.Sha256&&modified.ReadPartialRenderSchedule(I(row,"sdf"),I(row,"page"))==null,"edited package not authenticated");}
        }
        Need(pages==9&&suppressed==14&&repeated==5&&actualRepeat==5&&writes==316&&reads==458,"reference totals");Console.WriteLine("PASS 9 exact stock partial schedules, 14 unresolved consumers, 5 repeated mask producer occurrences, 316 write and 458 read events; no GPU execution");
    }
}
