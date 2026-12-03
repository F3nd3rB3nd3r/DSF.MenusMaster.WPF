using System.Text.Json;
using DSF.MenusMaster.Core;

public static class ManagedPendingEditsTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static void Reject(Action action){try{action();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected rejection");}
    public static void Run(string resources,string root){
        var path=Path.Combine(resources,"GUI_FrontEnd(10).fchunk");if(!File.Exists(path))path=Path.Combine(resources,"GUI_FrontEnd.fchunk");var p=Package.Open(path);
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","native-parity-batch-gaps.json")));var d=doc.RootElement;
        var legacy=d.GetProperty("referenceJournal").GetProperty("steps").EnumerateArray().ToArray();var first=legacy[0].GetProperty("step").GetRawText();var second=legacy[1].GetProperty("step").GetRawText();
        var draft=new ManagedPendingEdits(p,null);Need(draft.Candidate==null&&draft.Steps.Count==0,"Empty draft");var a=draft.Stage(first);var b=draft.Stage(second);
        Need(a.Sha256==legacy[0].GetProperty("outputSha").GetString()&&b.Sha256==legacy[1].GetProperty("outputSha").GetString(),"Draft reference hashes");
        Reject(()=>draft.Stage("{}"));Need(draft.Candidate==b&&draft.Steps.Count==2,"Failed stage changed draft");
        draft.RemoveAt(1);Need(draft.Candidate!.Sha256==a.Sha256&&draft.Steps.Count==1,"Remove last draft step");draft.Stage(second);
        Need(p.ReplayProjectJournal(draft.Candidate!.Journal).Sha256==b.Sha256,"Draft replay");
        var secondOnly=p.AppendManagedJournal(second);draft.RemoveAt(0);Need(draft.Candidate!.Sha256==secondOnly.Sha256&&draft.Steps.Count==1,"Remove earlier fixed step");draft.Clear();Need(draft.Candidate==null&&draft.Steps.Count==0,"Clear draft");
        var withBaseline=new ManagedPendingEdits(p,a.Journal);Need(withBaseline.Stage(second).Sha256==b.Sha256,"Draft from committed journal");withBaseline.Clear();Need(p.ReplayProjectJournal(a.Journal).Sha256==a.Sha256,"Baseline changed");
        var restored=new ManagedPendingEdits(p,null);Need(restored.RestoreJournal(b.Journal).Sha256==b.Sha256&&restored.Steps.Count==2,"Restore exported full draft");
        var resumed=new ManagedPendingEdits(p,a.Journal);Need(resumed.RestoreJournal(b.Journal).Sha256==b.Sha256&&resumed.Steps.Count==1,"Restore exact committed prefix");
        var beforeRestore=resumed.Candidate;Reject(()=>resumed.RestoreJournal(a.Journal));Reject(()=>resumed.RestoreJournal(secondOnly.Journal));
        Need(resumed.Candidate==beforeRestore&&resumed.Steps.Count==1,"Rejected restore preserves candidate");
        resumed.RemoveAt(0);Need(resumed.Candidate==null&&resumed.Steps.Count==0&&p.ReplayProjectJournal(a.Journal).Sha256==a.Sha256,"Restored draft discard preserves committed prefix");
        using(var proofDoc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Tests","fixtures","registered-button-project.json")))){var proof=proofDoc.RootElement.GetProperty("steps").EnumerateArray().ToArray();var structural=new ManagedPendingEdits(p,null);foreach(var row2 in proof)structural.Stage(row2.GetProperty("step").GetRawText());var before=structural.Candidate;Reject(()=>structural.RemoveAt(0));Need(structural.Candidate==before&&structural.Steps.Count==2,"Unsafe removal changed structural draft");structural.RemoveAt(1);Need(structural.Candidate!.Sha256==proof[0].GetProperty("outputSha").GetString(),"Structural last row removal");}
        var c=d.GetProperty("cases").EnumerateArray().Single(x=>x.GetProperty("kind").GetString()=="numeric-and-string-reference");var row=c.GetProperty("step").GetProperty("logic")[0][1];int sdf=row.GetProperty("sdf").GetInt32(),page=row.GetProperty("page").GetInt32();string id=row.GetProperty("record").GetString()!;var expression=p.ReadLogicExpressions(sdf,page).Single(x=>x.Id==id);
        foreach(var v in row.GetProperty("values").EnumerateObject()){int i=int.Parse(v.Name);if(expression.Atoms[i].Reference.HasValue)Need(p.ReadCompatibleLogicReferences(sdf,page,id,i).Any(x=>x.Reference==v.Value.GetInt32()),"Reference oracle missing from choices");}
        var texture=p.Textures.First(t=>t.Length>128&&p.Textures.Count(q=>q.Uid==t.Uid)==1);var bytes=p.ReadTexture(texture);Need(p.ReadReferencedDds(texture.Uid,new[]{p}).AsSpan().SequenceEqual(bytes),"Exact DDS export / identical duplicate");var modified=File.ReadAllBytes(path);modified[texture.Offset+texture.Length-1]^=1;var conflict=Package.Parse(modified);Reject(()=>p.ReadReferencedDds(texture.Uid,new[]{conflict}));Reject(()=>p.ReadReferencedDds("not-a-uid",Array.Empty<Package>()));
        Console.WriteLine("PASS draft isolation, replay, remove/clear, reference choice and DDS conflict checks");
    }
}
