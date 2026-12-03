using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class TypedEventTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.47.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected typed event rejection");}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static Package Open(string dir,string name){string p=Path.Combine(dir,name);return Package.Open(File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)","")));}
    static string Step(Package working,JsonElement r){var data=working.ReadWorkspaceLogic(I(r,"sdf"),I(r,"page"));return WorkspaceLogic.TypedEventStep(working,data,I(r,"button"),I(r,"event"),I(r,"donorPage"),S(r,"donor"),r.GetProperty("arguments"),true);}
    static void Check(ManagedJournalBuildResult built,JsonElement r){
        Need(built.Sha256==S(r,"outputSha")&&built.Bytes.Length==I(r,"outputBytes"),"typed binary reference hash");var pkg=Package.Parse(built.Bytes);var data=pkg.ReadWorkspaceLogic(I(r,"sdf"),I(r,"page"));var row=data.Expressions.Single(x=>x.Id==S(r,"newRecord"));Need(row.Private&&row.Pristine&&row.Atoms[^1].Function==S(r,"function"),"private typed expression");var args=row.Atoms.Take(row.Atoms.Count-1).Where(a=>a.Operator!=19).ToArray();var expected=r.GetProperty("arguments").EnumerateArray().ToArray();Need(args.Length==expected.Length&&args.Select((a,i)=>a.Type==7?a.Text==expected[i].GetString():unchecked((int)a.Raw)==expected[i].GetInt32()).All(x=>x),"typed arguments reparse");
    }
    public static void Run(string resources,string root){
        using var singles=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.47.0-typed-event-reference.json")));
        foreach(var r in singles.RootElement.EnumerateArray()){
            var pkg=Open(resources,S(r,"file"));var data=pkg.ReadWorkspaceLogic(I(r,"sdf"),I(r,"page"));int button=I(r,"button"),ev=I(r,"event"),dp=I(r,"donorPage");string donor=S(r,"donor");var args=r.GetProperty("arguments");
            Reject(()=>WorkspaceLogic.TypedEventStep(pkg,data,button,ev,dp,donor,args,false));Reject(()=>WorkspaceLogic.TypedEventStep(pkg,data with{Sha="stale"},button,ev,dp,donor,args,true));Reject(()=>WorkspaceLogic.TypedEventStep(pkg,data,button,ev,dp,"missing",args,true));
            foreach(var bad in new[]{JsonSerializer.SerializeToElement(new object[]{0,"missing"}),JsonSerializer.SerializeToElement(new object[]{1,"__MissingTarget__"}),JsonSerializer.SerializeToElement(new object[]{"1","missing"})})Reject(()=>pkg.AppendManagedJournal(WorkspaceLogic.TypedEventStep(pkg,data,button,ev,dp,donor,bad,true)));
            var built=pkg.AppendManagedJournal(Step(pkg,r));Check(built,r);Need(pkg.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"typed journal replay");
        }
        using var seq=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.47.0-typed-event-sequence.json")));var rows=seq.RootElement.EnumerateArray().ToArray();var original=Open(resources,S(rows[0],"file"));ManagedJournalBuildResult? current=null;var steps=new List<JsonElement>();foreach(var r in rows){var work=current==null?original:Package.Parse(current.Bytes);var step=Step(work,r);using var doc=JsonDocument.Parse(step);steps.Add(doc.RootElement.Clone());current=original.AppendManagedJournal(step,current?.Journal);Check(current,r);}
        var atomic=original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=steps}));Need(atomic.Transactions==1&&atomic.Sha256==current!.Sha256&&atomic.Bytes.AsSpan().SequenceEqual(current.Bytes),"atomic typed sequence");Need(original.ReplayProjectJournal(atomic.Journal).Bytes.AsSpan().SequenceEqual(atomic.Bytes),"atomic replay");
        using var generated=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.47.0-typed-event-generated.json")));var gen=generated.RootElement;var source=Open(resources,S(gen,"file"));var draft=new ManagedPendingEdits(source,null);
        foreach(var row in gen.GetProperty("prefix").EnumerateArray()){var built=draft.StageAtomic(row.GetProperty("step").GetRawText());Need(built.Sha256==S(row,"outputSha")&&built.Bytes.Length==I(row,"outputBytes"),"generated page prefix");}
        foreach(var row in gen.GetProperty("typed").EnumerateArray()){var working=Package.Parse(draft.Candidate!.Bytes);var step=Step(working,row);Check(draft.StageAtomic(step),row);}
        Need(draft.Steps.Count==9&&source.ReplayProjectJournal(draft.Candidate!.Journal).Bytes.AsSpan().SequenceEqual(draft.Candidate.Bytes),"generated-page atomic replay");
        var before=draft.Candidate;var count=draft.Steps.Count;var last=gen.GetProperty("typed").EnumerateArray().Last();var wrong=JsonSerializer.Serialize(new{typedButtonEvent=new{sdf=I(last,"sdf"),page=I(last,"page"),button=I(last,"button"),eventId=I(last,"eventId"),donorPage=I(last,"donorPage"),donor=S(last,"donor"),arguments=new object[]{1,"__MissingObject__",1}}});Reject(()=>draft.StageAtomic(wrong));Need(ReferenceEquals(before,draft.Candidate)&&draft.Steps.Count==count,"failed typed edit preserves draft");
        Console.WriteLine("PASS 6 typed seed, 4 append, and 3 generated-page typed reference outputs (managed)");
    }
}
