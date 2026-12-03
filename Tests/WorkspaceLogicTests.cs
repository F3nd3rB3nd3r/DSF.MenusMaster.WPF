using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class WorkspaceLogicTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.43.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected logic rejection");}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static Package Open(string dir,string name){string p=Path.Combine(dir,name);return Package.Open(File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)","")));}
    public static void Run(string resources,string root){
        using var nav=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.35.0-retarget-reference.json")));
        foreach(var r in nav.RootElement.GetProperty("cases").EnumerateArray()){
            var pkg=Open(resources,S(r,"file"));int sdf=I(r,"sdf"),page=I(r,"page"),button=I(r,"button"),dst=I(r,"destination");var data=pkg.ReadWorkspaceLogic(sdf,page);
            Need(data.Buttons.Any(b=>b.Offset==button&&b.Name==S(r,"name")),"registered button join");var edge=data.Edges.Single(e=>e.Source==page&&e.Button==button);Need(edge.Writable&&data.Destinations.Any(d=>d.Offset==dst),"edge identity");
            Reject(()=>WorkspaceLogic.Retarget(pkg,data,button,dst,false));Reject(()=>WorkspaceLogic.Retarget(pkg,data with{Sha="stale"},button,dst,true));Reject(()=>WorkspaceLogic.Retarget(pkg,data,button,-1,true));
            var step=WorkspaceLogic.Retarget(pkg,data,button,dst,true)!;var built=pkg.AppendManagedJournal(step);Need(built.Sha256==S(r,"correctedSha")&&pkg.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"retarget hash and replay");var after=Package.Parse(built.Bytes);var next=after.ReadWorkspaceLogic(sdf,page);Need(next.Edges.Single(e=>e.Source==page&&e.Button==button).Destination==dst,"outgoing refreshed");Need(after.ReadWorkspaceLogic(sdf,dst).Edges.Any(e=>e.Source==page&&e.Button==button&&e.Destination==dst),"incoming refreshed");Need(WorkspaceLogic.Retarget(after,next,button,dst,true)==null,"no-op");Reject(()=>WorkspaceLogic.Retarget(after,data,button,dst,true));
        }
        using var n=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.34.0-navigation-reference.json")));var first=n.RootElement[0];var original=Open(resources,S(first,"file"));int s=I(first,"sdf"),p=I(first,"page"),b=I(first,"button");var current=original.AppendManagedJournal(JsonSerializer.Serialize(new{navigationButton=new{sdf=s,page=p,donor=I(first,"donor"),visual=I(first,"visual"),visualName=S(first,"visualName"),name=S(first,"name"),destination=I(first,"destination")}}));Need(current.Sha256==S(first,"outputSha"),"button setup");
        using var events=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.34.0-event-reference.json")));foreach(var r in events.RootElement.EnumerateArray()){
            var working=Package.Parse(current.Bytes);var data=working.ReadWorkspaceLogic(s,p);var row=data.Buttons.Single(x=>x.Offset==b);int ev=I(r,"event");var selected=row.Events.Single(x=>x.Offset==ev);Need(row.Visual==I(first,"visual")&&row.Events.Count==14&&selected.EmptyWritable!=r.GetProperty("append").GetBoolean(),"event projection");string donor=S(r,"donor");Reject(()=>WorkspaceLogic.EventStep(working,data,b,ev,"missing",true));Reject(()=>WorkspaceLogic.EventStep(working,data,b,ev,donor,false));var step=WorkspaceLogic.EventStep(working,data,b,ev,donor,true);current=original.AppendManagedJournal(step,current.Journal);Need(current.Sha256==S(r,"outputSha"),"event output hash");var next=Package.Parse(current.Bytes).ReadWorkspaceLogic(s,p);Need(next.Buttons.Single(x=>x.Offset==b).Events.Single(x=>x.Offset==ev).Expressions.Any(x=>x.Id==S(r,"newRecord")),"event reload");Need(next.Callbacks.Any(c=>c.Name==S(r,"function")),"observed callback");
        }
        Need(original.ReplayProjectJournal(current.Journal).Bytes.AsSpan().SequenceEqual(current.Bytes),"event replay");Console.WriteLine("PASS logic projection and 5 retarget / 3 event reference outputs");
    }
}
