using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedTimingTests {
    static void Need(bool condition,string tag){if(!condition)throw new InvalidDataException(tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static double D(JsonElement e,string k)=>e.GetProperty(k).GetDouble();
    static string? S(JsonElement e,string k)=>e.GetProperty(k).GetString();
    static void Summary(ActivationSummary a,JsonElement b,string tag)=>Need(a.Objects==I(b,"objects")&&a.ActiveScenes==I(b,"activeScenes")&&a.Referenced==I(b,"referenced")&&a.Shared==I(b,"shared")&&a.Eligible==I(b,"eligible")&&a.BlockedOther==I(b,"blockedOther"),tag+" activation summary");
    static string Locate(string directory,string name){string path=Path.Combine(directory,name);return File.Exists(path)?path:Path.Combine(directory,System.Text.RegularExpressions.Regex.Replace(name,@"\(\d+\)",""));}
    public static void Run(string resources,string root){using var doc=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"evidence","managed-timing-oracle.json")));int pages=0,nodes=0,events=0,cases=0,values=0;
        foreach(var pkg in doc.RootElement.GetProperty("packages").EnumerateArray()){string file=S(pkg,"file")!;var p=Package.Open(Locate(resources,file));Need(p.Sha256==S(pkg,"sha"),file+" SHA");var expected=pkg.GetProperty("pages").EnumerateArray().ToDictionary(x=>(I(x,"sdf"),I(x,"page")));int seen=0;
            foreach(var (sdf,page,plan) in p.ReadAllAuthoredTiming()){var e=expected[(sdf,page)];string tag=file+"/"+S(e,"name");Need(plan.MainError==null,tag+" Main rejection: "+plan.MainError);Need(plan.ButtonError==null,tag+" button catalog rejection: "+plan.ButtonError);var main=e.GetProperty("main").GetProperty("nodes");Need(plan.Main.Count==main.GetArrayLength(),tag+" node count");for(int i=0;i<plan.Main.Count;i++){var a=plan.Main[i];var r=main[i];Need(a.Wrapper==I(r,"wrapper")&&a.WrapperName==S(r,"wrapperName")&&a.Node==I(r,"node")&&a.Scene==I(r,"scene")&&a.SceneName==S(r,"sceneName")&&a.First==D(r,"first")&&a.Last==D(r,"last")&&a.Rate==D(r,"rate"),tag+" timing node "+i);nodes++;}
                var selections=e.GetProperty("buttons").EnumerateArray().SelectMany(b=>b.GetProperty("choices").EnumerateArray().Select(c=>(Button:b,Choice:c))).ToArray();Need(plan.Selections.Count==selections.Length,tag+" selection count");for(int i=0;i<selections.Length;i++){var (b,c)=selections[i];var a=plan.Selections[i];Need(a.Button==I(b,"button")&&a.ButtonName==S(b,"name")&&a.List==I(b,"list")&&a.Index==I(b,"index")&&a.Action==I(c,"action")&&a.Event==I(c,"event")&&a.Wrapper==I(c,"wrapper")&&a.Scene==I(c,"scene")&&a.First==D(c,"first")&&a.Last==D(c,"last")&&a.Speed==D(c,"speed")&&a.End==I(c,"end"),tag+" selection event "+i);events++;}
                if(file=="GUI_FrontEnd(10).fchunk"&&(S(e,"name") is "Main Menu" or "PC_Settings_Audio")){
                    foreach(var (mode,phase) in new[]{(WorkspacePageState.MainStart,0d),(WorkspacePageState.MainEnd,1d)}){
                        var expectedCase=e.GetProperty("cases").EnumerateArray().Single(c=>D(c,"mainPhase")==phase&&c.GetProperty("button").ValueKind==JsonValueKind.Null);
                        var state=WorkspacePageStatePlan.Resolve(mode,173,plan);Need(state.Timing!=null&&state.Timing.SequenceEqual(plan.Requests(phase)),tag+" workspace page state requests");
                        Summary(p.SampleSceneSet(sdf,page,state.Timing!).Summary,expectedCase.GetProperty("summary"),tag+" workspace page state visibility");
                        var membership=p.SampleSceneSet(sdf,page,state.Timing!);
                        var packets=p.PrepareScheduledDrawAudit(sdf,page,activeScenes:state.Timing,guardSceneMasks:true);
                        Need(packets.Draws.All(d=>d.Page==page&&membership.Objects.TryGetValue(d.Object,out var o)&&o.Eligible),tag+" no packets from excluded objects");
                        int bits=0;foreach(var draw in packets.Draws.Where(d=>d.Vertices.Length>0)){Need(draw.Applied==0||(bits&draw.Applied)!=0,tag+" mask consumer has a prepared producer");bits|=draw.Drawing;}
                    }
                    if(S(e,"name")=="Main Menu"){
                        var mainState=WorkspacePageStatePlan.Resolve(WorkspacePageState.MainEnd,173,plan);var neutral=p.SampleSceneSet(sdf,page,mainState.Timing!);
                        foreach(var sel in plan.Selections.Where(s=>s.Action==0)){
                            var selected=p.SampleSceneSet(sdf,page,plan.Requests(1,sel,1));
                            Need(selected.Summary.Eligible==neutral.Summary.Eligible+1,tag+" explicit select event adds one eligible object");
                        }
                    }
                }
                foreach(var c in e.GetProperty("cases").EnumerateArray()){AuthoredSelection? sel=null;double bp=0;var b=c.GetProperty("button");if(b.ValueKind!=JsonValueKind.Null){sel=plan.Selections.Single(s=>s.Button==b.GetInt32()&&s.Action==0);bp=D(c,"buttonPhase");}var requests=plan.Requests(D(c,"mainPhase"),sel,bp);var r=c.GetProperty("requests");Need(requests.Count==r.GetArrayLength(),tag+" request count");for(int i=0;i<requests.Count;i++)Need(requests[i].Scene==I(r[i],"scene")&&requests[i].Frame==D(r[i],"frame"),tag+" request identity");
                    bool camera=c.GetProperty("values3d").GetArrayLength()>0;var audit=p.SampleSceneSet(sdf,page,requests,camera);Summary(audit.Summary,c.GetProperty("summary"),tag);var samples=audit.Sample.Values.SelectMany(o=>o.Value.Select(v=>(Id:(o.Key,v.Key),Value:v.Value))).ToDictionary(x=>x.Id,x=>x.Value);var expectedValues=c.GetProperty("values").EnumerateArray().Concat(c.GetProperty("values3d").EnumerateArray()).ToArray();Need(samples.Count==expectedValues.Length&&audit.Sample.Conflicts==I(c,"conflicts")+I(c,"conflicts3d")&&audit.Sample.Unresolved==I(c,"unresolved")+I(c,"unresolved3d"),tag+" sample count");foreach(var x in expectedValues){double wanted=x[2].GetDouble();Need(samples.TryGetValue((x[0].GetInt32(),x[1].GetInt32()),out double value)&&Math.Abs(value-wanted)<=1e-7*Math.Max(1,Math.Abs(wanted)),tag+" sampled channel");values++;}cases++;}
                foreach(double invalid in new[]{double.NaN,double.PositiveInfinity,-.01,1.01}){bool rejected=false;try{plan.Requests(invalid);}catch(InvalidDataException){rejected=true;}Need(rejected,tag+" rejected phase");}pages++;seen++;
            }Need(seen==expected.Count,file+" page count");Console.WriteLine("PASS authored timing "+file+" "+seen+" pages");
        }Console.WriteLine($"PASS {pages} pages, {nodes} timing nodes, {events} animation events, {cases} combined poses, {values} sampled values");
    }
}
