using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ConditionalActionTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.47.2: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected condition rejection");}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static Package Open(string dir,string name){string path=Path.Combine(dir,name);return Package.Open(File.Exists(path)?path:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)","")));}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.47.2-condition-reference.json")));
        foreach(var row in doc.RootElement.EnumerateArray()){
            var original=Open(resources,S(row,"file"));Need(original.Sha256==S(row,"sourceSha"),"original digest");var op=row.GetProperty("step").GetProperty("setLocalCondition");int sdf=I(op,"sdf"),page=I(op,"page"),donor=I(op,"donor"),action=I(row,"action"),value=I(op,"literal"),comparison=I(op,"comparison");string name=S(op,"name");
            var revision=original.ReadWorkspaceLogic(sdf,page);var oldDonor=original.ReadLocalConditionTemplates(sdf,page).Single(a=>a.Action==donor);
            string Ui(WorkspaceLogicData d,bool auth)=>WorkspaceLogic.LocalConditionStep(original,d,name,donor,value,comparison,auth);
            Reject(()=>Ui(revision,false));Reject(()=>Ui(revision with{Sha="stale"},true));var step=Ui(revision,true);using var ui=JsonDocument.Parse(step);Need(JsonElement.DeepEquals(ui.RootElement,row.GetProperty("step")),"workspace operation mapping");
            var draft=new ManagedPendingEdits(original,null);var result=draft.StageAtomic(step);Need(result.Sha256==S(row,"outputSha")&&result.Bytes.Length==I(row,"outputBytes"),"independent reference output");
            var after=Package.Parse(result.Bytes);var got=after.ReadLocalConditionTemplates(sdf,page).Single(a=>a.Action==action);Need(got.Name==name&&got.Reference==I(row,"reference")&&got.Literal==value&&got.Operator==comparison&&after.ReadLocalConditionTemplates(sdf,page).Single(a=>a.Action==donor)==oldDonor,"condition and donor identity");
            var old=original.ReadLogicExpressions(sdf,page);var newer=after.ReadLogicExpressions(sdf,page).ToDictionary(a=>a.Id);string id=$"local:{action}:condition";Need(newer.Count==old.Count&&newer[id].Private&&newer[id].Pristine&&newer[id].Atoms.Count==3,"private reconstructed expression");
            foreach(var r in old.Where(r=>r.Id!=id))Need(newer[r.Id].Offset==r.Offset&&newer[r.Id].Atoms.SequenceEqual(r.Atoms),"unrelated expressions preserved");
            Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay");
            int block=original.Blocks.FindIndex(b=>b.Sdf==sdf);var named=JsonSerializer.Serialize(new{sequence=new[]{new{named=new{block,page=S(row,"pageName"),op="setLocalCondition",name,donor=S(row,"donorName"),literal=value,comparison}}}});Need(original.AppendManagedJournal(named).Sha256==result.Sha256,"named journal reference");
            int n=draft.Steps.Count;Reject(()=>draft.StageAtomic(step));Need(ReferenceEquals(draft.Candidate,result)&&draft.Steps.Count==n,"repeat rejection preserves draft");
            var bad=JsonSerializer.Serialize(new{setLocalCondition=new{sdf,page,name,donor,literal=value,comparison=15}});Reject(()=>new ManagedPendingEdits(original,null).StageAtomic(bad));
            var wrong=JsonSerializer.Serialize(new{setLocalCondition=new{sdf,page,name,donor=action,literal=value,comparison}});Reject(()=>new ManagedPendingEdits(original,null).StageAtomic(wrong));
        }
        // New action followed by a condition, in the same authenticated transaction.
        // Callback and Manual template identities come from the v0.47.1 FilmDirector reference.
        var film=Open(resources,"GUI_FilmDirector(2).fchunk");var pending=new ManagedPendingEdits(film,null);const int sd=11935776,pg=870328;const string fresh="V472_ConditionalSound";
        pending.StageAtomic(JsonSerializer.Serialize(new{createLocalAction=new{sdf=sd,page=pg,name=fresh,templatePage=pg,template=3236,donorPage=870644,donor="event:990300:0x55860",arguments=new object[]{1,"Menu_select"}}}));
        var conditioned=pending.StageAtomic(JsonSerializer.Serialize(new{setLocalCondition=new{sdf=sd,page=pg,name=fresh,donor=3364,literal=7,comparison=13}}));var final=Package.Parse(conditioned.Bytes);var entry=final.ReadLocalConditionTemplates(sd,pg).Single(a=>a.Name==fresh);Need(entry.Operator==13&&entry.Literal==7&&conditioned.Transactions==1&&film.ReplayProjectJournal(conditioned.Journal).Bytes.AsSpan().SequenceEqual(conditioned.Bytes),"new action condition atomic replay");
        Need(final.ReadLogicExpressions(sd,pg).Any(a=>a.Scope==$"local:{entry.Action}"&&!a.Condition&&a.Atoms.Last().Function=="PlaySoundEvent"),"generated action retains callback");
        Console.WriteLine("PASS conditional action reconstruction, reference hashes, new action workflow, journal replay and rollback (managed)");
    }
}
