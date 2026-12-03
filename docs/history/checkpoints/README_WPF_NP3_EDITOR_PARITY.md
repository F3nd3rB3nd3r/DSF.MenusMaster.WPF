# NP3 — Native editor functional parity, first integration checkpoint

Baseline: `DSF_MenusMaster_WPF_NP2_Core_Compiler_Parity_Update.zip`. This update restores missing WPF workflow surfaces identified in NP1 and exposes NP2 batch editing. No JavaScript, Node, Python, or additional runtime dependency is introduced. Native rendering algorithms, shader preparation, resource parsers, and existing evidence are not changed. The `ManagedPreview.Show` changes are controls around the existing GPU implementation, not rendering fixes.

## New editor controls

- **Queue edits (draft preview)**: enable in the workspace; author an edit using the ordinary controls. Each accepted operation is compiled into an isolated working revision using the original authenticated source and a verified journal. Reopen Inspect page for the new working revision. Ordinary Preview page and Trace action now inspect the staged package, not the committed package. The status shows staged count and working SHA-256. Disabling queue mode while a draft exists does not silently commit it.
- **Pending edits**: view ordered draft rows and remove a selected step. Remaining steps are recompiled; a failed recompilation leaves the draft unchanged. Removing an earlier row is deliberately refused if it or a later row includes relocation-capable structural work. Remove later rows first. This is an ordered queue of journal transactions, not a fully general cross-object atomic edit-map merger. Existing 12-transaction journal and size limits apply. Structural relocation can invalidate the selected page identity; the UI then requires reselection rather than guessing a destination.
- **Commit draft**: independently replay the candidate journal and compare exact bytes, then commit a single undo-history revision covering all staged steps. **Discard draft** restores the last committed revision or the original. Save, export, replay and undo/redo require committing or discarding the draft first. Opening a new package or closing asks about unsaved committed or staged edits.
- **Inspect page / Logic expressions**: string, named-variable and native-function reference choices enumerated from observed atoms through the same compatibility validator used by the compiler. This exposes existing bounded reference authoring, not arbitrary new references. Stage numeric and reference atoms for one expression in a single batch; the compiler applies all NP2 ownership/cache checks. Batch entries are local to the selected expression; navigating to another expression discards the local unsubmitted batch.
- **Inspect page / Editable curves**: frame, value and TCB can be submitted together; stage multiple keys for one curve and compile as a single transaction, using NP2 final combined key ordering. Batch entries are local to the selected curve. Existing structural key insertion/removal remains separate.
- **Follow navigation**: select an observed direct or conditional destination that resolves uniquely within the same SDF; select the destination page and open its preview options. This is navigation exploration, not native callback execution.
- **Native callbacks**: searchable embedded full 215-row frozen registry catalog, including duplicate registrations. No game code execution. `NativeLogicCatalog` remains the unchanged 213-unique-name lookup map.
- **Export journal / Export package**: separate export actions with authenticated journal replay verification. Original/dependency paths are rejected; independent exports do not mark the combined project saved. Save project still exports both together.
- **Sprite resources / Export referenced DDS**: exact bytes; reject conflicts even if the primary package has a local UID. Identical duplicate copies are allowed. New-file export only (matching the old export behavior).
- **Preview / Export GPU PNG, Recreate GPU device, Probe prepared shaders**: call existing D3DViewport methods. The shader probe covers the shader set prepared for the selected preview, not every shader in all loaded packages. PNG is actual GPU readback, not a WPF screenshot. GPU execution not verified here.
- **Inspect page / Object hierarchy**: read-only parent tree with malformed/orphan/cyclic parent chains shown at root; the persistent integrated hierarchy and viewport still need workspace work.

## Tests

`Tests/ManagedPendingEditsTests.cs` is part of the full suite and checks the frozen two-step legacy journal against staged output hashes, failure isolation, removal and clear, committed baseline isolation, replay, structural removal rejection, a known string-reference oracle and byte-exact DDS export/duplicate-conflict rejection. Run from extracted repository root with original resources:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD" --managed-pending-only
```

The NP2 tests remain available via `--legacy-batch-only`. No Node.js is required. The existing journal maximum of 12 transactions is not increased. Multi-key and multi-atom batches can combine multiple edits in one transaction.

## Remaining NP3 scope

The integrated persistent hierarchy/viewport and full legacy diagnostic export are not restored in this increment. The preview shader probe is narrower than the former whole-asset probe. The sequential draft model preserves the native journal limits and does not reproduce every possible legacy pending-edit-map behavior. UI batches are currently per expression/per curve; no generalized arbitrary mixed transaction form is supplied. The reference-choice and draft tests, managed compilation, WPF controls, and GPU operations require Windows/.NET execution before acceptance. NP4 (SDF 171 browsing and legacy bounded preview) remains deferred; the 33 split-screen pages are still filtered by the workspace.

## Verification actually performed

The six NP2 frozen reference cases and two intermediate journal output SHA-256 hashes were reconstructed directly from the authenticated retail FrontEnd and known binary words. This is independent reference-data validation, not execution of C#. The native renderer directory and all baseline evidence remain byte-identical; no files removed and no script dependencies introduced. Source delimiter checks are lexical only. The container has no .NET SDK or Windows/WPF runtime; none of the new C# tests, UI or GPU behavior is certified as passing. In-game correctness is deferred.
