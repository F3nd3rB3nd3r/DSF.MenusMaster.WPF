using System.Text.Json;
using System.Text.Json.Nodes;
using DSF.MenusMaster.Core;

// Real game fixture tests. No synthetic source is added to the authentication set.
internal static class IncrementalJournalTests {
    static void Need(bool condition,string tag){if(!condition)throw new InvalidDataException("Incremental journal: "+tag);}
    static void Reject(Action action,string expected){try{action();}catch(InvalidDataException ex){Need(ex.Message.Contains(expected,StringComparison.Ordinal),"wrong rejection: "+ex.Message);return;}throw new InvalidDataException("Expected rejection: "+expected);}
    static string Step(JsonElement row)=>row.GetProperty("step").GetRawText();
    static void CheckReplay(Package source,ManagedJournalBuildResult result){var replay=source.ReplayProjectJournal(result.Journal);Need(replay.Sha256==result.Sha256&&replay.Transactions==result.Transactions&&replay.Bytes.AsSpan().SequenceEqual(result.Bytes),"independent replay equivalence");}
    static void Timing(ManagedJournalBuildResult result,bool hit,int replayed){var t=result.Timing??throw new InvalidDataException("Missing append timings");Need(t.ReusedPredecessor==hit&&t.ReplayedTransactions==replayed,"unexpected predecessor path");Need(!hit||t.ReplayMilliseconds==0,"warm path replayed prior transactions");Console.WriteLine($"Journal: hit={hit}, prior steps replayed={replayed}, replay={t.ReplayMilliseconds:F1} ms, dependencies={t.DependencyMilliseconds:F1} ms, prepare={t.PreparationMilliseconds:F1} ms, compile={t.CompileMilliseconds:F1} ms, finalize={t.FinalizeMilliseconds:F1} ms");}
    public static void Run(string file,string root){
        var source=Package.Open(file);using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Tests","fixtures","stage225-project.json")));var rows=doc.RootElement.GetProperty("steps");string firstStep=Step(rows[0]),secondStep=Step(rows[1]);
        var first=source.AppendManagedJournal(firstStep);Timing(first,false,0);Need(first.Sha256==rows[0].GetProperty("outputSha").GetString(),"first fixture digest");
        // A public output array is mutable; it must not alias the cached predecessor.
        first.Bytes[0]^=0xff;
        source.Pages.Clear();source.Blocks.Clear(); // mutable inspection metadata must not become compiler state
        Reject(()=>source.AppendManagedJournal("{}",first.Journal),"Empty transaction");
        var badChain=JsonNode.Parse(first.Journal)!;badChain["steps"]![0]!["outputSha"]=new string('0',64);
        Reject(()=>source.AppendManagedJournal(secondStep,badChain.ToJsonString()),"Replay output mismatch");
        var badSource=JsonNode.Parse(first.Journal)!;badSource["originalSha"]=new string('0',64);
        Reject(()=>source.AppendManagedJournal(secondStep,badSource.ToJsonString()),"Journal source mismatch");
        var second=source.AppendManagedJournal(secondStep,first.Journal);Timing(second,true,0);Need(second.Sha256==rows[1].GetProperty("outputSha").GetString(),"second fixture digest despite caller mutation and failures");CheckReplay(source,second);
        // History targets remain journal-only; the compiler owns the bounded binary cache.
        var history=new ManagedJournalHistory();history.Push(first.Journal);history.Push(second.Journal);var undo=history.Target(-1)!;
        var undone=source.RestoreManagedHistory(undo);Need(undone.Sha256==first.Sha256&&undone.HistoryTiming is {CacheHit:true,ReplayedTransactions:0,ReplayMilliseconds:0},"undo cache hit");Need(undone.Bytes[0]==(byte)'C',"cached bytes isolated from append result");undone.Bytes[0]^=0xff;history.Advance(-1);
        var redo=history.Target(1)!;var redone=source.RestoreManagedHistory(redo);Need(redone.HistoryTiming is {CacheHit:true,ReplayedTransactions:0}&&redone.Bytes.AsSpan().SequenceEqual(second.Bytes),"redo cache hit and bytes");history.Advance(1);
        var restored=source.RestoreManagedHistory(history.Target(-1)!);Need(restored.Sha256==first.Sha256&&restored.Bytes[0]==(byte)'C'&&restored.HistoryTiming is {CacheHit:true},"second undo isolated bytes");restored.Bytes[0]^=0xff;history.Advance(-1);
        Reject(()=>source.RestoreManagedHistory(badChain.ToJsonString()),"Replay output mismatch");
        var alternate=JsonNode.Parse(secondStep)!;alternate["layout"]![0]![1]!["position"]![0]=0.41f;
        var branch=source.AppendManagedJournal(alternate.ToJsonString(),history.Current);Timing(branch,true,0);Need(branch.Sha256!=second.Sha256,"branch differs from redo head");CheckReplay(source,branch);history.Push(branch.Journal);Need(!history.CanRedo&&history.Current==branch.Journal,"redo branch removed");
        // Exact string identity is intentional: equivalent JSON from a different
        // serializer goes through the legacy independent replay path.
        var cold=source.AppendManagedJournal(secondStep,JsonNode.Parse(first.Journal)!.ToJsonString());Timing(cold,false,1);Need(cold.Bytes.AsSpan().SequenceEqual(second.Bytes),"equivalent legacy journal cold path");
        // Atomic transaction, including a failed dependent operation, on a warm prefix.
        var prefix=source.AppendManagedJournal(firstStep);using var stepDoc=JsonDocument.Parse(secondStep);using var empty=JsonDocument.Parse("{}");
        string failedAtomic=JsonSerializer.Serialize(new{sequence=new[]{stepDoc.RootElement,empty.RootElement}});Reject(()=>source.AppendManagedJournal(failedAtomic,prefix.Journal),"Atomic operation 2/2 rejected");
        var atomic=source.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=new[]{stepDoc.RootElement}}),prefix.Journal);Timing(atomic,true,0);Need(atomic.Bytes.AsSpan().SequenceEqual(second.Bytes),"atomic versus ordinary output");CheckReplay(source,atomic);
        // Proof metadata must survive incremental publication and remain enforced.
        using var proofDoc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Tests","fixtures","registered-button-project.json")));var proofRows=proofDoc.RootElement.GetProperty("steps");var proof=source.AppendManagedJournal(Step(proofRows[0]));
        var proofPackage=Package.Parse(proof.Bytes);var page=proofPackage.Pages.Single(p=>p.Name=="Main Menu"&&p.Sdf==0x131A020);var obj=page.Objects.Single(o=>o.Name=="Text.button225");
        var delete=JsonSerializer.Serialize(new{structural=new{pid=new{sdf=page.Sdf,page=page.Offset},@object=obj.Offset,name=obj.Name,options=new{op="delete"}}});Reject(()=>source.AppendManagedJournal(delete,proof.Journal),"Cannot delete registered proof root");
        var proofNext=source.AppendManagedJournal(Step(proofRows[1]),proof.Journal);Timing(proofNext,true,0);Need(proofNext.Sha256==proofRows[1].GetProperty("outputSha").GetString(),"proof fixture digest");CheckReplay(source,proofNext);
        var proofRestored=source.RestoreManagedHistory(proof.Journal);Need(proofRestored.HistoryTiming is {CacheHit:true},"proof history hit");Reject(()=>source.AppendManagedJournal(delete,proof.Journal),"Cannot delete registered proof root");
        Console.WriteLine("PASS trusted incremental revisions, cached history, byte equivalence, history branching, defensive ownership, proof and atomic rejection");
    }

    public static void CheckDonor(string donorPath,string targetPath,JsonElement operation){
        string temp=Path.Combine(Path.GetTempPath(),"DSF-MM-incremental-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);string path=Path.Combine(temp,Path.GetFileName(donorPath));
        try{
            File.Copy(donorPath,path);var source=Package.Open(targetPath);var op=JsonNode.Parse(operation.GetRawText())!;op["crossPackageTransferV550"]!["donorPath"]=path;
            using var doc=JsonDocument.Parse(op.ToJsonString());var first=source.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=new[]{doc.RootElement}}));
            // Make a distinct, valid second transfer. The prior donor path is
            // also embedded in the atomic predecessor, not just the new step.
            op["crossPackageTransferV550"]!["donorPath"]=donorPath;op["crossPackageTransferV550"]!["newName"]="V550_Incremental_Second";string next=op.ToJsonString();
            File.Delete(path);Reject(()=>source.RestoreManagedHistory(first.Journal),"Donor package missing");Reject(()=>source.AppendManagedJournal(next,first.Journal),"Donor package missing");
            File.Copy(targetPath,path);Reject(()=>source.RestoreManagedHistory(first.Journal),"Donor package authentication mismatch");Reject(()=>source.AppendManagedJournal(next,first.Journal),"Donor package authentication mismatch");
            File.Delete(path);File.Copy(donorPath,path);Need(source.RestoreManagedHistory(first.Journal).HistoryTiming is {CacheHit:true},"restored donor history cache");var second=source.AppendManagedJournal(next,first.Journal);Timing(second,true,0);CheckReplay(source,second);
            Console.WriteLine("PASS missing/changed/restored donor on cached atomic prefix");
        }finally{Directory.Delete(temp,true);}
    }
}
