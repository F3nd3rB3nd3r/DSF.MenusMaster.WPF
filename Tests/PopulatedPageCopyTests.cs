using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class PopulatedPageCopyTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.37.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static string Sequence(IEnumerable<JsonElement> steps)=>JsonSerializer.Serialize(new{sequence=steps.ToArray()});
    static void Reject(Action f,string tag){try{f();}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException){return;}throw new InvalidDataException("Unexpected acceptance: "+tag);}
    public static void Run(string resources,string root){
        using var audit=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.37.0-destination-eligibility.json")));
        foreach(var group in audit.RootElement.GetProperty("targets").EnumerateArray().GroupBy(r=>(File:S(r,"file"),Sdf:I(r,"sdf")))){
            var p=Package.Open(Locate(resources,group.Key.File));var available=p.InspectCrossPageDestinations(group.Key.Sdf,-1);foreach(var row in group){var v=available.Single(a=>a.Page==I(row,"page"));Need(v.Eligible&&v.Name==S(row,"pageName")&&v.Objects==I(row,"objects")&&v.TextObjects==I(row,"textObjects"),"destination audit "+v.Name+": "+v.Rejection);}
            if(group.Key.File.StartsWith("GUI_FrontEnd",StringComparison.Ordinal)){var main=available.FirstOrDefault(x=>x.Name=="Main Menu");if(main!=null)Need(!main.Eligible&&!string.IsNullOrEmpty(main.Rejection),"unsupported Main Menu destination");}
        }
        using var fixtures=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.37.0-populated-page-sequence-reference.json")));
        foreach(var c in fixtures.RootElement.EnumerateArray()){
            var original=Package.Open(Locate(resources,S(c,"file")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(c,"sourceSha"),"source authentication");int block=I(c,"block");var rows=c.GetProperty("rows").EnumerateArray().ToArray();var steps=rows.Select(r=>r.GetProperty("step")).ToArray();var draft=new ManagedPendingEdits(original,null);var current=original;
            for(int i=0;i<rows.Length;i++){
                var row=rows[i];int sdf=current.Blocks[block].Sdf;var named=steps[i].GetProperty("named");bool copies=row.TryGetProperty("members",out _);var source=current.Pages.Single(p=>p.Sdf==sdf&&p.Name==S(named,"page"));
                if(copies){var dest=current.Pages.Single(p=>p.Sdf==sdf&&p.Name==S(named,"destination"));var obj=source.Objects.Single(o=>o.Name==S(named,"object"));var plan=current.InspectCrossPageCopy(sdf,source.Offset,obj.Offset,obj.Name,dest.Offset);Need(plan.DestinationObjects==I(row,"previousObjects")&&plan.Members==I(row,"members")&&plan.TextObjects==I(row,"textObjects")&&plan.ConstantTracks==I(row,"constantTracks")&&plan.SceneMemberships==I(row,"sceneMemberships")&&plan.RenderMemberships==I(row,"renderMemberships"),"copy plan inventory");}
                else Need(current.InspectBlankPageCreation(sdf,source.Offset).Allocations==41,"reusable shell ownership");
                var built=draft.StageAtomic(steps[i].GetRawText());Need(built.Transactions==1&&built.Sha256==S(row,"outputSha")&&built.Bytes.Length==I(row,"outputBytes"),"exact prefix "+S(c,"name")+" / "+(i+1));var next=Package.Parse(built.Bytes);int nextSdf=next.Blocks[block].Sdf;
                if(copies){var old=current.Pages.Single(p=>p.Sdf==sdf&&p.Name==S(named,"destination"));var dest=next.Pages.Single(p=>p.Sdf==nextSdf&&p.Offset==old.Offset);Need(dest.Objects.Count==old.Objects.Count+I(row,"members")&&dest.Objects.Count(o=>o.Class=="CObjectText")==old.Objects.Count(o=>o.Class=="CObjectText")+I(row,"textObjects"),"destination counts");Need(dest.Objects.Take(old.Objects.Count).Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.StoredText)).SequenceEqual(old.Objects.Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.StoredText))),"existing destination identities");Need(dest.Objects.Single(o=>o.Offset==I(row,"newObject")).Name==S(row,"name"),"new root identity");var unchanged=next.Pages.Single(p=>p.Sdf==nextSdf&&p.Offset==source.Offset);Need(unchanged.Objects.Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.StoredText)).SequenceEqual(source.Objects.Select(o=>(o.Offset,o.Name,o.Class,o.Uid,o.Parent,o.StoredText))),"source preservation");}
                else Need(next.Pages.Single(p=>p.Sdf==nextSdf&&p.Name==S(row,"name")).Offset==I(row,"newPage"),"new shell identity");
                current=next;
            }
            var candidate=draft.Candidate!;var replay=original.ReplayProjectJournal(candidate.Journal);Need(replay.Bytes.AsSpan().SequenceEqual(candidate.Bytes),"journal replay");var oneShot=original.AppendManagedJournal(Sequence(steps));Need(oneShot.Transactions==1&&oneShot.Bytes.AsSpan().SequenceEqual(candidate.Bytes),"one-shot sequence replay");
            // Repeating the final copy has a name/hash conflict in its now
            // populated destination. The existing candidate must not change.
            Reject(()=>draft.StageAtomic(steps[^1].GetRawText()),"duplicate copy name rollback");Need(ReferenceEquals(candidate,draft.Candidate)&&draft.Steps.Count==steps.Length,"failed suffix changed draft");
            Console.WriteLine("PASS v0.37.0 "+S(c,"name")+": "+candidate.Sha256);
        }
    }
}
