using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class RegisteredNavigationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.34.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action a,string tag){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Accepted "+tag);}
    static string NavigationStep(JsonElement e)=>JsonSerializer.Serialize(new{navigationButton=new{sdf=I(e,"sdf"),page=I(e,"page"),donor=I(e,"donor"),visual=I(e,"visual"),visualName=S(e,"visualName"),name=S(e,"name"),destination=I(e,"destination")}});
    static void CheckChained(Package pkg,ManagedJournalBuildResult prior,JsonElement e){
        Need(prior.Sha256==S(e,"sourceSha"),"chained source hash");int sdf=I(e,"sdf"),page=I(e,"page"),button=I(e,"button");var input=Package.Parse(prior.Bytes);var plan=input.InspectNavigationButton(sdf,page,I(e,"donor"));Need(plan.AvailableVisuals.Contains(I(e,"visual")),"chained visual eligible");var result=pkg.AppendManagedJournal(NavigationStep(e),prior.Journal);Need(result.Sha256==S(e,"outputSha")&&result.Bytes.Length==I(e,"outputBytes")&&pkg.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"chained hash/replay");var after=Package.Parse(result.Bytes);Need(after.ReadDirectPageLinks(sdf,page).Any(x=>x.Button==button&&x.Name==S(e,"name")&&x.Destination==S(e,"destinationName"))&&after.ReadEmptyButtonEvents(sdf,page).Count(x=>x.Button==button)==14,"chained registration");
    }
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.34.0-navigation-reference.json")));
        using var sd=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.34.0-event-reference.json")));
        foreach(var e in doc.RootElement.EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(e,"file")));int sdf=I(e,"sdf"),page=I(e,"page"),donor=I(e,"donor"),visual=I(e,"visual"),button=I(e,"button"),destination=I(e,"destination");string name=S(e,"name"),visualName=S(e,"visualName");Need(pkg.Sha256==S(e,"sourceSha"),"source authentication");
            string Step(string n,int v,int d)=>JsonSerializer.Serialize(new{navigationButton=new{sdf,page,donor,visual=v,visualName,name=n,destination=d}});
            var plan=pkg.InspectNavigationButton(sdf,page,donor);Need(plan.DonorName==S(e,"donorName")&&plan.VisualClass==S(e,"visualClass")&&plan.AvailableVisuals.Contains(visual)&&plan.ButtonCount+1==I(e,"buttonCount")&&plan.CommandEvents==I(e,"eventCount")&&plan.Auxiliary==e.GetProperty("auxiliary").GetBoolean(),"registration plan");
            var built=pkg.AppendManagedJournal(Step(name,visual,destination));Need(built.Sha256==S(e,"outputSha")&&built.Bytes.Length==I(e,"outputBytes"),"navigation output hash "+name);Need(pkg.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"journal replay");
            var after=Package.Parse(built.Bytes);var links=after.ReadDirectPageLinks(sdf,page);var link=links.Single(r=>r.Button==button);Need(link.Name==name&&link.Destination==S(e,"destinationName")&&link.Writable&&link.Index==plan.ButtonCount&&links.Where(r=>r.Button!=button).SequenceEqual(pkg.ReadDirectPageLinks(sdf,page)),"link and original preservation");Need(after.ReadEmptyButtonEvents(sdf,page).Where(r=>r.Button==button).Select(r=>r.EventId).Order().SequenceEqual(Enumerable.Range(0,14)),"fresh events");
            Reject(()=>pkg.AppendManagedJournal(Step(name,visual,destination),built.Journal),"bound visual/duplicate name");Reject(()=>pkg.AppendManagedJournal(Step(plan.DonorName,visual,destination)),"duplicate donor name");Reject(()=>pkg.AppendManagedJournal(Step(name,visual,-1)),"unknown destination");Reject(()=>after.CompileNavigationButton(sdf,page,donor,visual,visualName,"Unauthenticated",destination),"unauthenticated modified input");
            if(name=="V034_Navigation_1"){
                using var second=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.34.0-second-generation-reference.json")));CheckChained(pkg,built,second.RootElement);
                var current=built;var input=after;
                foreach(var se in sd.RootElement.EnumerateArray()){
                    int eventId=I(se,"eventId"),ev=I(se,"event");string dr=S(se,"donor");bool append=se.GetProperty("append").GetBoolean();Need(current.Sha256==S(se,"sourceSha"),"event input hash");var previous=input.ReadLogicExpressions(sdf,page);var donorRow=previous.Single(r=>r.Id==dr);string step=append?JsonSerializer.Serialize(new{actionInsert=new{sdf,page,target=$"event:{ev}",donor=dr}}):JsonSerializer.Serialize(new{seedButtonEvent=new{sdf,page,button,eventId,donor=dr}});
                    if(!append)Need(input.ReadEmptyButtonEvents(sdf,page).Any(r=>r.Button==button&&r.EventId==eventId&&r.Event==ev),"event was empty");
                    current=pkg.AppendManagedJournal(step,current.Journal);Need(current.Sha256==S(se,"outputSha")&&current.Bytes.Length==I(se,"outputBytes"),"event output hash");input=Package.Parse(current.Bytes);var rows=input.ReadLogicExpressions(sdf,page);var row=rows.Single(r=>r.Id==S(se,"newRecord"));Need(row.Offset==I(se,"newExpression")&&row.Private&&row.Pristine&&!row.Condition&&row.Atoms.Last().Function==S(se,"function")&&row.Atoms.Count(a=>a.Operator==19)==I(se,"cacheCount")&&rows.Count==previous.Count+1,"independent expression");Need(rows.Single(r=>r.Id==dr).Atoms.SequenceEqual(donorRow.Atoms)&&!input.ReadEmptyButtonEvents(sdf,page).Any(r=>r.Button==button&&r.EventId==eventId),"donor unchanged and event occupied");Reject(()=>pkg.AppendManagedJournal(JsonSerializer.Serialize(new{seedButtonEvent=new{sdf,page,button,eventId,donor=dr}}),current.Journal),"occupied event");Need(pkg.ReplayProjectJournal(current.Journal).Bytes.AsSpan().SequenceEqual(current.Bytes),"event journal replay");
                }
            }
            Console.WriteLine("PASS v0.34.0 navigation "+S(e,"pageName")+" → "+S(e,"destinationName")+" "+built.Sha256);
        }
        using var combined=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.34.0-cloned-visual-reference.json")));
        foreach(var c in combined.RootElement.EnumerateArray()){
            var g=c.GetProperty("group");var e=c.GetProperty("button");var pkg=Package.Open(Locate(resources,S(g,"file")));Need(pkg.Sha256==S(g,"sourceSha"),"cloned visual source");string step=JsonSerializer.Serialize(new{structural=new{pid=new{sdf=I(g,"sdf"),page=I(g,"page")},@object=I(g,"root"),name=S(g,"name"),options=new{op="cloneGroup",name=S(g,"newName"),x=g.GetProperty("x").GetSingle(),y=g.GetProperty("y").GetSingle()}}});var prior=pkg.AppendManagedJournal(step);Need(prior.Sha256==S(g,"outputSha"),"cloned visual group hash");CheckChained(pkg,prior,e);
        }
    }
}
