using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class LocalActionTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.47.1: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected manual action rejection");}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static Package Open(string dir,string name){string p=Path.Combine(dir,name);return Package.Open(File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)","")));}
    static void Hash(ManagedJournalBuildResult b,JsonElement row)=>Need(b.Sha256==S(row,"outputSha")&&b.Bytes.Length==I(row,"outputBytes"),"independent reference output");
    static void Check(ManagedJournalBuildResult b,Package before,JsonElement row){
        Hash(b,row);var op=row.GetProperty("step").EnumerateObject().Single();var e=op.Value;int sdf=I(e,"sdf"),page=I(e,"page");var after=Package.Parse(b.Bytes);var logic=after.ReadLogicExpressions(sdf,page);var cmd=logic.Single(x=>x.Id==S(row,"newRecord"));var args=cmd.Atoms.Take(cmd.Atoms.Count-1).Where(x=>x.Operator!=19).ToArray();var values=e.GetProperty("arguments").EnumerateArray().ToArray();
        Need(cmd.Private&&cmd.Pristine&&!cmd.Condition&&cmd.Atoms[^1].Function==S(row,"function")&&args.Length==values.Length&&args.Select((a,i)=>a.Type==7?a.Text==values[i].GetString():a.Type==1&&unchecked((int)a.Raw)==values[i].GetInt32()).All(x=>x),"independent literal command");
        Need(logic.Count(x=>x.Scope==cmd.Scope&&!x.Condition)==I(row,"commandCount"),"command chain count");
        var by=logic.ToDictionary(x=>x.Id);foreach(var old in before.ReadLogicExpressions(sdf,page)){Need(by.TryGetValue(old.Id,out var kept)&&kept.Offset==old.Offset&&kept.Atoms.SequenceEqual(old.Atoms),"previous expression preserved");}
        var templates=after.ReadManualActionTemplates(sdf,page);var registered=templates.Single(x=>x.Name==S(row,"name"));
        if(row.TryGetProperty("action",out var action))Need(registered.Offset==action.GetInt32(),"action offset");var condition=logic.Single(x=>x.Scope==$"local:{registered.Offset}"&&x.Condition);Need(condition.Private&&condition.Pristine&&condition.Atoms.Count==1&&condition.Atoms[0].Type==1&&condition.Atoms[0].Raw==1,"private literal-true condition");
        if(op.Name=="createLocalAction")Need(templates.Count==before.ReadManualActionTemplates(sdf,page).Count+1,"append action registration");
    }
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.47.1-local-action-reference.json")));
        foreach(var w in doc.RootElement.EnumerateArray()){
            var original=Open(resources,S(w,"file"));var draft=new ManagedPendingEdits(original,null);
            if(w.TryGetProperty("prefix",out var prefix))foreach(var r in prefix.EnumerateArray())Hash(draft.StageAtomic(r.GetProperty("step").GetRawText()),r);
            var rows=w.GetProperty("rows").EnumerateArray().ToArray();foreach(var r in rows){var work=draft.Candidate==null?original:Package.Parse(draft.Candidate.Bytes);var op=r.GetProperty("step").EnumerateObject().Single();var e=op.Value;int sdf=I(e,"sdf"),page=I(e,"page");string step=r.GetProperty("step").GetRawText();
                if(op.Name is "createLocalAction" or "appendTypedLocalAction"){
                    var data=work.ReadWorkspaceLogic(sdf,page);bool create=op.Name=="createLocalAction";int? tp=create?I(e,"templatePage"):null;int? t=create?I(e,"template"):null;
                    string Ui(WorkspaceLogicData d,bool auth)=>WorkspaceLogic.LocalActionStep(work,d,S(e,"name"),tp,t,I(e,"donorPage"),S(e,"donor"),e.GetProperty("arguments"),auth);
                    Reject(()=>Ui(data,false));Reject(()=>Ui(data with{Sha="stale"},true));step=Ui(data,true);using var ui=JsonDocument.Parse(step);Need(JsonElement.DeepEquals(ui.RootElement,r.GetProperty("step")),"workspace operation mapping");
                }
                Check(draft.StageAtomic(step),work,r);
            }
            var completed=draft.Candidate!;Need(completed.Transactions==1&&original.ReplayProjectJournal(completed.Journal).Bytes.AsSpan().SequenceEqual(completed.Bytes),"atomic replay");
            // Reusing a name must fail without modifying the current draft.
            var first=rows[0].GetProperty("step");var firstFields=first.GetProperty("createLocalAction");int count=draft.Steps.Count;
            if(S(w,"workflow")=="original populated page"){
                string named=File.ReadAllText(Path.Combine(root,"Tests","fixtures","v0.47.1-named-local-action.json"));
                var result=original.AppendManagedJournal(named);Hash(result,rows[0]);Need(result.Transactions==1,"named action transaction");
            }
            Reject(()=>draft.StageAtomic(first.GetRawText()));Need(ReferenceEquals(completed,draft.Candidate)&&draft.Steps.Count==count,"duplicate action preserves draft");
            if(rows.Any(r=>r.GetProperty("step").TryGetProperty("typedButtonEvent",out _))){
                var link=rows.First(r=>r.GetProperty("step").TryGetProperty("typedButtonEvent",out _)).GetProperty("step").GetProperty("typedButtonEvent");var recursive=JsonSerializer.Serialize(new{appendTypedLocalAction=new{sdf=I(link,"sdf"),page=I(link,"page"),name=S(firstFields,"name"),donorPage=I(link,"donorPage"),donor=S(link,"donor"),arguments=new object[]{1,S(firstFields,"name")}}});
                Reject(()=>draft.StageAtomic(recursive));Need(ReferenceEquals(completed,draft.Candidate)&&draft.Steps.Count==count,"direct recursion preserves draft");
            }
        }
        Console.WriteLine("PASS manual action reference creation, append, DoAction linkage, draft rollback and replay (managed)");
    }
}
