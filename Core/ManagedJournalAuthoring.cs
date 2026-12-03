using System.Diagnostics;
using System.Text.Json;

namespace DSF.MenusMaster.Core;

// Diagnostics only: these values never participate in compiler trust.
public sealed record ManagedJournalAppendTiming(bool ReusedPredecessor,int ReplayedTransactions,double ReplayMilliseconds,double DependencyMilliseconds,double PreparationMilliseconds,double CompileMilliseconds,double FinalizeMilliseconds);
public sealed record ManagedJournalBuildResult(byte[] Bytes,string Sha256,int Transactions,string Journal) {
    public ManagedJournalAppendTiming? Timing {get;init;}
}

public sealed partial class Package {
    public bool IsAuthenticatedOriginal=>OriginalHashes.Contains(Sha256);

    // Private, bounded revision history per authenticated source instance. The exact
    // immutable journal string is the identity of the complete verified prefix.
    // Bytes are owned by the compiler, never returned or supplied by a caller.
    // No parsed Package is cached: its public inspection lists are mutable.
    private sealed record JournalWorkingRevision(string Journal,byte[] Bytes,string Sha256,int Transactions,string? ProofName);
    private readonly object journalAppendLock=new();
    private JournalWorkingRevision? journalWorkingRevision;
    private const int JournalRevisionCacheLimit=8;
    private const long JournalRevisionCacheByteLimit=192L*1024*1024;
    private readonly LinkedList<JournalWorkingRevision> journalRevisionCache=new();
    private long journalRevisionCacheBytes;
    // Account for binary data and UTF-16 journal storage (excluding small object overhead).
    private static long RevisionCost(JournalWorkingRevision revision)=>revision.Bytes.LongLength+2L*revision.Journal.Length;
    private void PublishJournalRevision(JournalWorkingRevision revision){
        var node=journalRevisionCache.First;
        while(node!=null){var next=node.Next;if(string.Equals(node.Value.Journal,revision.Journal,StringComparison.Ordinal)){journalRevisionCacheBytes-=RevisionCost(node.Value);journalRevisionCache.Remove(node);break;}node=next;}
        journalRevisionCache.AddFirst(revision);journalRevisionCacheBytes+=RevisionCost(revision);
        while(journalRevisionCache.Count>JournalRevisionCacheLimit||journalRevisionCacheBytes>JournalRevisionCacheByteLimit){var last=journalRevisionCache.Last!;journalRevisionCacheBytes-=RevisionCost(last.Value);journalRevisionCache.RemoveLast();}
        journalWorkingRevision=revision;
    }
    private JournalWorkingRevision? FindJournalRevision(string journal){
        foreach(var revision in journalRevisionCache)if(string.Equals(revision.Journal,journal,StringComparison.Ordinal))return revision;
        return null;
    }
    // Original identity, not mutable inspection metadata, selects the AD-only expansion.
    private int JournalTransactionLimit=>JournalTransactionLimitFor(Sha256);
    private static int JournalTransactionLimitFor(string sourceSha)=>sourceSha==SplitScreenOriginalSha?12:64;

    /// <summary>Restore an editor history target using compiler-owned verified bytes
    /// on an exact-string hit. A miss always performs independent replay. The
    /// import and export paths deliberately do not use this API.</summary>
    public JournalReplayResult RestoreManagedHistory(string journal){
        lock(journalAppendLock){
            Need(IsAuthenticatedJournalSource,"History requires exact authenticated original");Need(journal.Length<=4*1024*1024,"Journal size limit");
            var phase=Stopwatch.StartNew();var cached=FindJournalRevision(journal);
            if(cached==null){var result=ReplayProjectJournalCore(journal,out var verified);PublishJournalRevision(new(journal,verified.data,verified.Sha256,result.Transactions,verified.journalButtonProofName));return result with {HistoryTiming=new(false,result.Transactions,phase.Elapsed.TotalMilliseconds,0,journalRevisionCache.Count,journalRevisionCacheBytes)};}
            using var doc=JsonDocument.Parse(journal,new JsonDocumentOptions{MaxDepth=48});
            foreach(var row in doc.RootElement.GetProperty("steps").EnumerateArray())VerifyJournalStepDependencies(row.GetProperty("step"));
            double dependencyMs=phase.Elapsed.TotalMilliseconds;
            // Return a copy, never the trusted cached array. Do not change the
            // active revision or LRU ordering until authentication succeeds.
            var bytes=(byte[])cached.Bytes.Clone();PublishJournalRevision(cached);
            return new JournalReplayResult(bytes,cached.Sha256,cached.Transactions){HistoryTiming=new(true,0,0,dependencyMs,journalRevisionCache.Count,journalRevisionCacheBytes)};
        }
    }

    /// <summary>Author one bounded managed transaction from an exact original,
    /// a compiler-owned verified prefix, or an independently replayed journal.
    /// Caller-provided intermediate bytes and trust flags are never accepted.</summary>
    public ManagedJournalBuildResult AppendManagedJournal(string stepJson,string? priorJournal=null){
        lock(journalAppendLock){return AppendManagedJournalCore(stepJson,priorJournal);}
    }

    /// <summary>Independently replay an imported journal, then seed
    /// a compiler-owned revision for the next edit. No caller-supplied
    /// intermediate bytes are accepted. Ordinary ReplayProjectJournal stays pure.</summary>
    public JournalReplayResult RestoreManagedJournal(string journal){
        lock(journalAppendLock){
            var result=ReplayProjectJournalCore(journal,out var verified);
            PublishJournalRevision(new JournalWorkingRevision(journal,verified.data,verified.Sha256,result.Transactions,verified.journalButtonProofName));
            return result;
        }
    }

    private ManagedJournalBuildResult AppendManagedJournalCore(string stepJson,string? priorJournal){
        Need(IsAuthenticatedJournalSource,"Managed journal authoring requires the original authenticated package");Need(stepJson.Length<=1024*1024,"Transaction size limit");
        var phase=Stopwatch.StartNew();double replayMs=0,dependencyMs=0,preparationMs=0;int replayed=0;bool reused=false;
        using var stepDoc=JsonDocument.Parse(stepJson,new JsonDocumentOptions{MaxDepth=48});var step=stepDoc.RootElement;Need(step.ValueKind==JsonValueKind.Object,"Expected transaction object");bool proof=step.TryGetProperty("buttonProof",out _);string format=proof?"DSF-MM-PC-WPF-PROOF-1":"DSF-MM-PC-225";Package current;var rows=new List<object>();
        if(priorJournal!=null){
            Need(!proof,"Button proof must be the first transaction");Need(priorJournal.Length<=4*1024*1024,"Journal size limit");
            using var priorDoc=JsonDocument.Parse(priorJournal,new JsonDocumentOptions{MaxDepth=48});var j=priorDoc.RootElement;
            var cached=journalWorkingRevision;
            reused=cached!=null&&string.Equals(cached.Journal,priorJournal,StringComparison.Ordinal);
            preparationMs+=phase.Elapsed.TotalMilliseconds;phase.Restart();
            if(reused){
                // The exact journal prefix was generated and verified in this source
                // instance. Reauthenticate external donors on every reuse, just as
                // independent replay does; do not silently trust old disk contents.
                var trusted=cached!;Need(trusted.Transactions<JournalTransactionLimit,"Journal transaction limit");
                foreach(var row in j.GetProperty("steps").EnumerateArray())VerifyJournalStepDependencies(row.GetProperty("step"));
                dependencyMs=phase.Elapsed.TotalMilliseconds;phase.Restart();
                current=Parse(trusted.Bytes);Need(current.Sha256==trusted.Sha256,"Working revision integrity mismatch");current.journalVerified=true;current.journalButtonProofName=trusted.ProofName;
            }else{
                var previous=ReplayProjectJournalCore(priorJournal,out current);replayed=previous.Transactions;replayMs=phase.Elapsed.TotalMilliseconds;phase.Restart();
                Need(previous.Transactions<JournalTransactionLimit,"Journal transaction limit");
            }
            format=Str(j,"format");var steps=j.GetProperty("steps");rows.AddRange(steps.EnumerateArray().Select(e=>(object)e.Clone()));
        }else{
            // Reparse private source bytes rather than compiling from externally
            // mutable inspection metadata on the original Package instance.
            current=Parse(data);
        }
        int operations=JournalOperationCount(step);foreach(var row in rows){if(row is JsonElement previousRow)operations+=JournalOperationCount(previousRow.GetProperty("step"));}Need(operations<=AtomicJournalOperationLimit,"Journal operation limit");
        preparationMs+=phase.Elapsed.TotalMilliseconds;phase.Restart();
        byte[] bytes=current.CompileJournalStep(step,this);double compileMs=phase.Elapsed.TotalMilliseconds;phase.Restart();
        var after=Parse(bytes);Need(after.Sha256!=current.Sha256,"Transaction made no change");rows.Add(new{step=step.Clone(),inputSha=current.Sha256,outputSha=after.Sha256,outputBytes=after.Bytes});
        var journal=JsonSerializer.Serialize(new{format,originalSha=Sha256,originalBytes=Bytes,steps=rows},new JsonSerializerOptions{WriteIndented=true});Need(journal.Length<=4*1024*1024,"Journal size limit");
        string? proofName=current.journalButtonProofName;if(proof){var opts=step.GetProperty("buttonProof");proofName=opts.TryGetProperty("name",out var n)?n.GetString():"button225";}
        // after.data is a private defensive clone from Parse(bytes). Never cache
        // the public result.Bytes. All checks precede the single publication.
        var revision=new JournalWorkingRevision(journal,after.data,after.Sha256,rows.Count,proofName);
        var result=new ManagedJournalBuildResult(bytes,after.Sha256,rows.Count,journal){Timing=new(reused,replayed,replayMs,dependencyMs,preparationMs,compileMs,phase.Elapsed.TotalMilliseconds)};
        PublishJournalRevision(revision);return result;
    }

    // Both direct and named cross-package operations require the original donor.
    // Private texture imports contain inline DDS bytes.
    private static void VerifyJournalStepDependencies(JsonElement step){
        if(step.TryGetProperty("sequence",out _)){foreach(var row in AtomicRows(step))VerifyJournalStepDependencies(row);return;}
        if(TryGetCrossPackageDonorStep(step,out var op))
            _=OpenCrossPackageDonor(Str(op,"donorPath"),Str(op,"donorSha"));
    }
}
