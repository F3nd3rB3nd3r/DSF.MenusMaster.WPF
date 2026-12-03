using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ConditionalBranchTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.47.2 branch: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected branch rejection");}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static Package Open(string dir,string name){string path=Path.Combine(dir,name);return Package.Open(File.Exists(path)?path:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)","")));}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.47.2-branch-reference.json")));
        foreach(var row in doc.RootElement.EnumerateArray()){
            var original=Open(resources,S(row,"file"));Need(original.Sha256==S(row,"sourceSha"),"original digest");var op=row.GetProperty("step").GetProperty("branchLocalAction");int sdf=I(op,"sdf"),page=I(op,"page"),donor=I(op,"donor"),action=I(row,"action"),value=I(op,"literal"),comparison=I(op,"comparison"),count=I(op,"trueCount");string name=S(op,"name");
            var revision=original.ReadWorkspaceLogic(sdf,page);var target=original.ReadLocalBranchTargets(sdf,page).Single(a=>a.Action==action);
            string Ui(WorkspaceLogicData d,bool auth)=>WorkspaceLogic.LocalBranchStep(original,d,name,donor,value,comparison,count,auth);
            Reject(()=>Ui(revision,false));Reject(()=>Ui(revision with{Sha="stale"},true));var step=Ui(revision,true);using var ui=JsonDocument.Parse(step);Need(JsonElement.DeepEquals(ui.RootElement,row.GetProperty("step")),"workspace operation mapping");
            var draft=new ManagedPendingEdits(original,null);var result=draft.StageAtomic(step);Need(result.Sha256==S(row,"outputSha")&&result.Bytes.Length==I(row,"outputBytes"),"independent reference output");
            var after=Package.Parse(result.Bytes);var entry=after.ReadManagedActions(sdf,page).Entries.Single(a=>a.Kind=="local"&&a.Offset==action);var commands=entry.Commands;int iff=I(row,"ifOffset"),jump=I(row,"gotoOffset");int[] trueItems=row.GetProperty("trueItems").EnumerateArray().Select(v=>v.GetInt32()).ToArray(),falseItems=row.GetProperty("falseItems").EnumerateArray().Select(v=>v.GetInt32()).ToArray();
            Need(commands.Select(c=>c.Offset).SequenceEqual(new[]{iff}.Concat(trueItems).Append(jump).Concat(falseItems))&&commands.Count==target.CommandCount+2&&commands[0].Class=="CExpressionItemIf"&&commands[0].Branch==falseItems[0]&&commands[count+1].Class=="CExpressionItemGoto"&&commands[count+1].Branch==null,"branch chain and targets");
            var atoms=commands[0].Atoms;Need(atoms.Count==3&&atoms[0].Reference==I(row,"reference")&&atoms[1].Raw==unchecked((uint)value)&&atoms[2].Operator==comparison,"condition operands");
            Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay");int block=original.Blocks.FindIndex(b=>b.Sdf==sdf);var named=JsonSerializer.Serialize(new{sequence=new[]{new{named=new{block,page=S(row,"pageName"),op="branchLocalAction",name,donor=S(row,"donorName"),literal=value,comparison,trueCount=count}}}});Need(original.AppendManagedJournal(named).Sha256==result.Sha256,"named journal reference");
            int n=draft.Steps.Count;Reject(()=>draft.StageAtomic(step));Need(ReferenceEquals(draft.Candidate,result)&&draft.Steps.Count==n,"repeat rejection preserves draft");
            foreach(int badCount in new[]{0,target.CommandCount}){var bad=JsonSerializer.Serialize(new{branchLocalAction=new{sdf,page,name,donor,literal=value,comparison,trueCount=badCount}});Reject(()=>new ManagedPendingEdits(original,null).StageAtomic(bad));}
        }
        Console.WriteLine("PASS terminal if/else reconstruction, reference hashes, journal replay and rollback (managed)");
    }
}
