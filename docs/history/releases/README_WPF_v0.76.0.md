# v0.76.0 — AD fixed-footprint hierarchy authoring

Section G increment 1. Retail PC AD (SDF 173) is the primary target. AB/SplitScreen remains deferred. This is a source candidate, not a compiled release.

## Implementation

`Core/HierarchyReorderV760.cs` separates same-parent sibling order changes from the historical hierarchy move/delete compiler. The previous `moveHierarchy` and `deleteHierarchy` journal operations are unchanged. `reorderHierarchyV760` has both the existing structural address journal form and a named atomic operation. The WPF hierarchy context menu exposes **Reorder siblings (fixed-size)…**. The inspector reports the current sibling index, maximum permitted index and ordered sibling inventory.

Root reorder permutes the object pointers of existing private root nodes, after confirming all roots belong to one of the four common 2D classes, the node's class and relocation shape, its exact single incoming owner, uniform non-link words, and a private writable object-pointer slot. The original linked-list nodes and their terminal link do not move. Any root, including the terminal root, may be reordered in this profile.

Child reorder keeps the terminal child fixed. The parent must be Empty2D; all siblings must be among the four common 2D classes; there must be at least two nonterminal children with private hierarchy pairs. The compiler rewrites the already-relocated first-child and next-sibling pointers. It preserves parents, pair addresses, object IDs, class and relocation tables and package size. A complete hierarchy traversal rejects disconnected or cyclic graphs. Reparse and untouched-byte checks guard the result. No allocation, retirement, repacker or native renderer change is involved. This operation changes serialized hierarchy order, **not** independent render order, world transforms, or parent ownership.

## Independent evidence

The supplied offline Python script uses the existing authenticated-stock binary reader and does not run C#. Six AD menu packages were authenticated against their existing manifest SHA-256 values; all 12 AD blocks, 297 pages and 20,372 objects were inspected. The script was run twice with byte-identical output. Counts below are independent screening results, not managed execution or runtime compatibility percentages.

| Profile | Eligible | Observed denominator |
|---|---:|---:|
| Root lists | 88 | 256 with at least two objects |
| Child lists | 406 | 1,232 with at least three children |
| Root objects | 1,331 | in eligible root lists |
| Nonterminal children | 4,303 | in eligible child lists |
| Total candidates | 5,634 | 20,372 objects |
| Candidates on multi-scene pages | 5,163 | 5,634 candidates |

Twelve stock witnesses (one root and one child per package) were independently rewritten, reparsed and reversed to exactly the authenticated original bytes. The JSON includes before and after sibling sequences, changed pointer offsets, old/new values and full output SHA-256 hashes. The two `menusmaster.sp` witnesses preserve the streamed container byte length; structural growth in the streamed container remains unsupported.

The `AD fixed-footprint sibling reordering` managed group registers exact byte comparisons, root/child and streamed witnesses, stale-name, no-op, negative and out-of-range rejection, terminal-child protection, journal replay, reversal, and named atomic dispatch. These tests are written but not executed here: .NET SDK, PowerShell and Windows WPF/native runtime are unavailable. The AD catalog is expected to contain 143 groups (145 aggregate), based on one new registration added to v0.75.0; the actual runner has not been executed.

Run the targeted Windows gate:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('AD fixed-footprint sibling reordering')"
```

For independent verification, extract the separately distributed offline tools and run:

```text
python audit_v076.py --repo PATH_TO_REPOSITORY --resources PATH_TO_AUTHENTICATED_RESOURCES --output ad_reorder.json
```

## Scope and next work

This increment does **not** complete generalized object creation, deletion, or cross-parent reparenting. Those remain governed by their existing bounded planners; no external/control references or unknown animation ownership have been relaxed for those operations. Terminal child movement needing relocation changes is also protected. Further structural authoring should validate multi-scene reparenting and deletion separately before expanding their acceptance. Section G's next planned logic/control increment is v0.77.0, but the outstanding v0.76 structural work should remain tracked (or be addressed in a follow-up before moving on). AB remains outside primary completion.
