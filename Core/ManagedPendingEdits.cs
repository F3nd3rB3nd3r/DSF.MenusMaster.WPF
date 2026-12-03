using System.Text.Json;
namespace DSF.MenusMaster.Core;

/// <summary>Isolated ordered draft. Every row is compiled by the authenticated journal compiler.
/// A failed stage or removal never changes the draft or committed journal.</summary>
public sealed class ManagedPendingEdits {
    readonly Package source;
    readonly string? baseline;
    readonly List<string> steps=new();
    public IReadOnlyList<string> Steps=>steps.AsReadOnly();
    public ManagedJournalBuildResult? Candidate {get;private set;}
    public bool IsAtomic {get;private set;}
    public ManagedPendingEdits(Package source,string? baseline){
        if(!source.IsAuthenticatedJournalSource)throw new InvalidDataException("Draft requires authenticated original");
        this.source=source;this.baseline=baseline;
    }
    public ManagedJournalBuildResult Stage(string step){
        if(IsAtomic)return StageAtomic(step);
        var next=source.AppendManagedJournal(step,Candidate?.Journal??baseline);
        steps.Add(step);Candidate=next;return next;
    }
    /// <summary>Stage a sequence as one authenticated transaction. The current
    /// candidate is untouched until the complete sequence compiles successfully.</summary>
    public ManagedJournalBuildResult StageAtomic(string step)=>StageAtomicRows([step]);
    public ManagedJournalBuildResult StageAtomicSequence(string step){
        using var doc=JsonDocument.Parse(step,new JsonDocumentOptions{MaxDepth=48});
        return StageAtomicRows(Package.AtomicRows(doc.RootElement).Select(row=>row.GetRawText()).ToArray());
    }
    ManagedJournalBuildResult StageAtomicRows(string[] additions){
        if(steps.Count!=0&&!IsAtomic)throw new InvalidDataException("Existing draft is a legacy multi-transaction draft");
        var staged=steps.Concat(additions).ToArray();var next=CompileAtomic(staged);
        steps.AddRange(additions);Candidate=next;IsAtomic=true;return next;
    }
    ManagedJournalBuildResult CompileAtomic(IEnumerable<string> operations){
        var rows=operations.Select(s=>{using var doc=JsonDocument.Parse(s,new JsonDocumentOptions{MaxDepth=48});return doc.RootElement.Clone();}).ToArray();
        return source.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=rows}),baseline);
    }
    /// <summary>Restore an exported draft only if it extends this exact committed journal.
    /// A valid but unrelated branch must never replace the committed baseline.</summary>
    public ManagedJournalBuildResult RestoreJournal(string journal){
        var replay=source.ReplayProjectJournal(journal);
        using var candidate=JsonDocument.Parse(journal,new JsonDocumentOptions{MaxDepth=48});
        var rows=candidate.RootElement.GetProperty("steps");int prefix=0;
        if(baseline!=null){
            _=source.ReplayProjectJournal(baseline);
            using var committed=JsonDocument.Parse(baseline,new JsonDocumentOptions{MaxDepth=48});
            var baseRows=committed.RootElement.GetProperty("steps");prefix=baseRows.GetArrayLength();
            if(rows.GetArrayLength()<=prefix||!JsonElement.DeepEquals(candidate.RootElement.GetProperty("format"),committed.RootElement.GetProperty("format")))throw new InvalidDataException("Draft must extend the committed journal");
            for(int i=0;i<prefix;i++)if(!JsonElement.DeepEquals(rows[i],baseRows[i]))throw new InvalidDataException("Draft does not share the committed journal prefix");
        }
        var restored=rows.EnumerateArray().Skip(prefix).Select(r=>r.GetProperty("step").GetRawText()).ToArray();
        if(restored.Length==0)throw new InvalidDataException("No uncommitted draft steps");
        var result=new ManagedJournalBuildResult(replay.Bytes,replay.Sha256,replay.Transactions,journal);
        // A single atomic draft row is unpacked for the editable draft UI. A
        // legacy multi-row journal (including proof journals) stays in legacy mode.
        bool atomic=false;if(restored.Length==1){using var row=JsonDocument.Parse(restored[0]);if(row.RootElement.TryGetProperty("sequence",out var seq)){restored=seq.EnumerateArray().Select(e=>e.GetRawText()).ToArray();atomic=true;}}
        steps.Clear();steps.AddRange(restored);Candidate=result;IsAtomic=atomic;return result;
    }
    // Never replay later offset-addressed operations across a removed relocating edit.
    // For other cases, the authenticated compiler revalidates every remaining operation.
    static bool FixedOnly(string step){using var doc=JsonDocument.Parse(step);return doc.RootElement.EnumerateObject().All(p=>p.Name=="structural"&&p.Value.ValueKind==JsonValueKind.Null||p.Name is "layout" or "logic" or "navigation" or "keyframes" or "transform2D" or "spriteUv" or "spriteRebind" or "retargetNavigation");}
    public void RemoveAt(int index){
        if(index<0||index>=steps.Count)throw new ArgumentOutOfRangeException(nameof(index));
        if(index<steps.Count-1&&!steps.Skip(index).All(FixedOnly))throw new InvalidDataException("Remove later edits first: a structural operation may relocate identities.");
        var remaining=steps.Where((_,i)=>i!=index).ToArray();ManagedJournalBuildResult? next=null;
        if(IsAtomic&&remaining.Length>0)next=CompileAtomic(remaining);else foreach(var step in remaining)next=source.AppendManagedJournal(step,next?.Journal??baseline);
        steps.Clear();steps.AddRange(remaining);Candidate=next;if(remaining.Length==0)IsAtomic=false;
    }
    public void Clear(){steps.Clear();Candidate=null;IsAtomic=false;}
}
