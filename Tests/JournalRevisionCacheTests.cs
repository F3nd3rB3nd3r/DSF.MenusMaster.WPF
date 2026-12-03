using System.Text.Json;
using System.Text.Json.Nodes;
using DSF.MenusMaster.Core;

// Authenticated AD fixture. Exercise the expanded limit and real LRU eviction
// without retaining public output arrays for all intermediate revisions.
internal static class JournalRevisionCacheTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Revision cache: "+tag);}
    static void Reject(Action action,string expected){try{action();}catch(InvalidDataException ex){Need(ex.Message.Contains(expected,StringComparison.Ordinal),"wrong rejection: "+ex.Message);return;}throw new InvalidDataException("Expected rejection: "+expected);}
    public static void Run(string file,string root){
        var source=Package.Open(file);using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Tests","fixtures","stage225-project.json")));var steps=doc.RootElement.GetProperty("steps");
        var first=source.AppendManagedJournal(steps[0].GetProperty("step").GetRawText());string firstJournal=first.Journal;string firstHash=first.Sha256;
        var step=JsonNode.Parse(steps[1].GetProperty("step").GetRawText())!;
        var last=first;string previousJournal=firstJournal;
        for(int i=2;i<=13;i++){
            previousJournal=last.Journal;step["layout"]![0]![1]!["position"]![0]=0.40f+i*0.01f;
            last=source.AppendManagedJournal(step.ToJsonString(),previousJournal);Need(last.Transactions==i&&last.Timing is {ReusedPredecessor:true,ReplayedTransactions:0},"expanded append "+i);
        }
        var previous=source.RestoreManagedHistory(previousJournal);var t=previous.HistoryTiming!;Need(t.CacheHit&&t.ReplayedTransactions==0&&t.CachedRevisions<=8&&t.CachedBytes<=192L*1024*1024,"recent history and cache budget");
        var head=source.RestoreManagedHistory(last.Journal);Need(head.HistoryTiming is {CacheHit:true}&&head.Bytes.AsSpan().SequenceEqual(last.Bytes),"recent redo equivalence");
        var replay=source.ReplayProjectJournal(last.Journal);Need(replay.Transactions==13&&replay.Sha256==last.Sha256&&replay.Bytes.AsSpan().SequenceEqual(last.Bytes),"expanded independent replay equivalence");
        var cold=source.RestoreManagedHistory(firstJournal);Need(cold.HistoryTiming is {CacheHit:false,ReplayedTransactions:1}&&cold.Sha256==firstHash,"eviction requires replay");
        Need(source.RestoreManagedHistory(firstJournal).HistoryTiming is {CacheHit:true},"cold restore reseeds cache");
        var alternate=source.AppendManagedJournal(step.ToJsonString(),firstJournal);Need(alternate.Timing is {ReusedPredecessor:true,ReplayedTransactions:0}&&alternate.Transactions==2,"append after evicted history restore");
        // Preflight rejects an over-limit journal before running its operations.
        var oversized=JsonNode.Parse(last.Journal)!;var rows=oversized["steps"]!.AsArray();while(rows.Count<=64)rows.Add(rows[rows.Count-1]!.DeepClone());Reject(()=>source.ReplayProjectJournal(oversized.ToJsonString()),"Journal transaction limit");
        Console.WriteLine($"PASS 13 AD transactions, bounded LRU ({t.CachedRevisions} revisions, {t.CachedBytes/1048576.0:F1} MiB), cold fallback and branch replay");
    }
}
