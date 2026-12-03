using System.Diagnostics;
using DSF.MenusMaster.Core;

namespace DSF.MenusMaster.Editor;

/// <summary>Editor-side wall-clock measurements only. Never used to authorize an edit.</summary>
internal sealed class WorkspaceEditProfile {
    readonly Stopwatch clock=Stopwatch.StartNew();
    public string? EditLabel {get;set;}
    public string? BeforeSha {get;set;}
    public string? AfterSha {get;private set;}
    public int PriorTransactions {get;set;}
    public int ResultTransactions {get;private set;}
    public ManagedJournalAppendTiming? JournalCompilation {get;set;}
    public ManagedHistoryRestoreTiming? HistoryRestore {get;set;}
    public string? Error {get;set;}
    public string? RefreshError {get;set;}
    public Dictionary<string,double> Milliseconds {get;}=new(StringComparer.Ordinal);
    public List<string> DeferredPanels {get;}=new();
    public double TotalMilliseconds {get;private set;}
    internal double ElapsedMilliseconds=>clock.Elapsed.TotalMilliseconds;
    public IDisposable Measure(string phase)=>new Phase(this,phase);
    public void Complete(string? sha,int transactions){clock.Stop();TotalMilliseconds=clock.Elapsed.TotalMilliseconds;AfterSha=sha;ResultTransactions=transactions;}
    public string Summary(){
        string name=EditLabel??"Revision operation";
        var phases=string.Join(" · ",Milliseconds.Select(p=>$"{p.Key}: {p.Value:F0} ms"));
        string journal=JournalCompilation is { } j?$"\nJournal: {(j.ReusedPredecessor?"incremental":"cold/replay")} · {j.ReplayedTransactions} prior transactions replayed · replay {j.ReplayMilliseconds:F0} ms · dependencies {j.DependencyMilliseconds:F0} ms · preparation {j.PreparationMilliseconds:F0} ms · compile {j.CompileMilliseconds:F0} ms · finalize {j.FinalizeMilliseconds:F0} ms":"";
        string history=HistoryRestore is { } h?$"\nHistory: {(h.CacheHit?"cache hit":"independent replay")} · {h.ReplayedTransactions} transactions replayed · replay {h.ReplayMilliseconds:F0} ms · dependencies {h.DependencyMilliseconds:F0} ms · {h.CachedRevisions} cached revisions · {h.CachedBytes/(1024.0*1024):F1} MiB":"";
        return $"{name} · {PriorTransactions} → {ResultTransactions} transactions · total {TotalMilliseconds:F0} ms\n{phases}\nPhase totals can overlap (e.g. reload includes read/bind). Wall time may include dialogs; do not sum all phase values."+journal+history+(DeferredPanels.Count==0?"":"\nDeferred until requested: "+string.Join(", ",DeferredPanels))+(Error==null?"":"\nError: "+Error)+(RefreshError==null?"":"\nRefresh error: "+RefreshError);
    }
    sealed class Phase(WorkspaceEditProfile owner,string name):IDisposable {
        readonly Stopwatch timer=Stopwatch.StartNew();bool disposed;
        public void Dispose(){if(disposed)return;disposed=true;timer.Stop();owner.Milliseconds[name]=owner.Milliseconds.GetValueOrDefault(name)+timer.Elapsed.TotalMilliseconds;}
    }
}
