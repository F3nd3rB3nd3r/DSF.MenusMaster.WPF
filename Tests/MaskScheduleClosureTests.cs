using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class MaskScheduleClosureTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.68.0: "+tag);}
    static int I(JsonElement r,string name)=>r.GetProperty(name).GetInt32();
    static string S(JsonElement r,string name)=>r.GetProperty(name).GetString()!;
    static string Locate(string root,string file){string p=Path.Combine(root,file);return File.Exists(p)?p:Path.Combine(root,Regex.Replace(file,@"\(\d+\)",""));}
    public static void Run(string resources,string root,bool adOnly=false){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.68.0-mask-closure-reference.json")));
        var all=oracle.RootElement.GetProperty("pages").EnumerateArray().ToArray();var cases=oracle.RootElement.GetProperty("cases").EnumerateArray().ToArray();
        Need(all.Length==330&&cases.Length==11,"inventory");int ad=0,ab=0,extended=0;
        foreach(var group in all.Where(r=>!adOnly||I(r,"version")==173).GroupBy(r=>S(r,"file"))){
            var p=Package.Open(Locate(resources,group.Key));Need(p.Sha256==S(group.First(),"sha"),"package identity");
            foreach(var r in group){int version=I(r,"version"),sdf=I(r,"sdf"),page=I(r,"page");bool expected=r.GetProperty("historicalStrict").GetBoolean();
                var old=version==173?p.ReadRenderSchedule(sdf,page):p.ReadLegacySplitScreenSchedule(sdf,page);
                Need((old.Supported&&old.Unmatched.Count==0)==expected&&old.Events.Count==I(r,"historicalEvents")&&Package.PartialScheduleEventHash(old)==S(r,"historicalEventHash"),"historical event parity "+group.Key+"/"+S(r,"name"));
                if(version==173){ad+=expected?1:0;var plan=p.ReadOccurrenceAwareRenderSchedule(sdf,page);if(!expected&&plan.Supported&&plan.Unmatched.Count==0){
                    var fixture=cases.Single(x=>S(x,"file")==group.Key&&I(x,"sdf")==sdf&&I(x,"page")==page);
                    Need(group.Key.StartsWith("GUI_Online",StringComparison.Ordinal)&&S(r,"name")=="Online"&&plan.Events.Count==2154&&plan.Unsupported.Count==0&&Package.PartialScheduleEventHash(plan)==S(fixture,"expandedEventHash"),"lossless occurrence identity");
                    Need(plan.Events.Where(e=>e.Drawing!=0).GroupBy(e=>e.Offset).Count(g=>g.Count()==2&&g.Select(e=>e.Drawing).Distinct().Count()==2&&g.Select(e=>e.Zone).Distinct().Count()==2)==5,"five distinct producer pairs");
                    var audit=p.PrepareScheduledDrawAudit(sdf,page,recoverExactOccurrences:true,captureObjectQuads:true);
                    Need(audit.Omissions.Any(x=>x.Contains("exact authored mask occurrences retained"))&&!audit.Omissions.Any(x=>x.Contains("using bounded stored draw order")),"strict occurrence preparation");
                    Need(GuiViewportStencil.Plan(audit.Draws,audit.LayerSpans).MissingProducerIndices.Length==0&&audit.ObjectQuads.Select(q=>q.Object).Distinct().Count()==audit.ObjectQuads.Count,"guard and unique interaction geometry");
                    var changed=File.ReadAllBytes(Locate(resources,group.Key));var texture=p.Textures.First(x=>x.Length>128);changed[texture.Offset+128]^=1;var modified=Package.Parse(changed);
                    Need(!modified.ReadOccurrenceAwareRenderSchedule(sdf,page).Supported,"modified package remains protected");extended++;
                }else Need(Package.PartialScheduleEventHash(plan)==Package.PartialScheduleEventHash(old)&&plan.Supported==old.Supported&&plan.Unmatched.SequenceEqual(old.Unmatched),"unchanged unrelated AD page");}
                else{ab+=expected?1:0;var recovery=p.ReadLegacyPartialRenderSchedule(sdf,page);if(S(r,"name")=="Online"&&sdf==6836256){
                    Need(recovery!=null&&old.Unmatched.Count==55,"stock AB recovery");var fixture=cases.Single(x=>I(x,"version")==171&&S(x,"name")=="Online");var recovered=recovery!;
                    Need(recovered.Schedule.Supported&&recovered.Schedule.Unmatched.Count==0&&recovered.Schedule.Events.Count==2387&&recovered.Suppressed.Length==56&&Package.PartialScheduleEventHash(recovered.Schedule)==S(fixture,"nonemptyPartialEventHash"),"AB corrected schedule hash");
                    Need(recovered.Suppressed.Select(e=>(e.Offset,e.Applied)).SequenceEqual(fixture.GetProperty("nonemptyUnmatched").EnumerateArray().Select(e=>(I(e,"offset"),I(e,"applied")))),"empty zone never authorizes a read");
                    var deps=new RenderDependencySet(p,new[]{"Fonts.fchunk","loc(2).sp","global(2).fchunk"}.Select(f=>Package.Open(Locate(resources,f),true)).ToArray());
                    foreach(bool layers in new[]{false,true}){var audit=p.PrepareLegacySplitScreenAudit(sdf,page,dependencies:deps,layers:layers,recoverPartialSchedules:true);
                        Need(audit.Omissions.Any(x=>x.Contains("AB partial authored schedule retained"))&&audit.Draws.All(d=>d.Page!=page||!recovered.Suppressed.Any(e=>e.Offset==d.Object)),"AB preparation retains only resolved reads");
                        Need(GuiViewportStencil.Plan(audit.Draws,audit.LayerSpans).MissingProducerIndices.Length==0,"AB prepared page-local guard");
                    }
                    var bytes=File.ReadAllBytes(Locate(resources,group.Key));var texture=p.Textures.First(x=>x.Length>128);bytes[texture.Offset+128]^=1;var modified=Package.Parse(bytes);
                    Need(!modified.SupportsLegacyPartialSchedules&&modified.ReadLegacyPartialRenderSchedule(sdf,page)==null,"AB modified package protected");
                    bool rejected=false;try{_=modified.PrepareLegacySplitScreenAudit(sdf,page,recoverPartialSchedules:true);}catch(InvalidDataException){rejected=true;}Need(rejected,"AB opt-in on edited package rejected");
                }else Need(recovery==null,"unlisted AB page or Master gate remains protected");}
            }
        }
        Need(ad==288&&ab==(adOnly?0:31)&&extended==1,"strict baseline and extended totals");Console.WriteLine(adOnly?"PASS 297 AD historical schedules; one lossless AD occurrence extension; no GPU execution":"PASS 330 historical schedules; one lossless AD occurrence extension; AB Online 56 suppressed reads; no GPU execution");
    }
}
