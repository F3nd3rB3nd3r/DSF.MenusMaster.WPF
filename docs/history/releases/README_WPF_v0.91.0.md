# v0.91.0 — Trusted incremental journal compilation

**Status: implementation candidate; managed execution, Windows build and in-game validation pending.**

## Baseline and scope

Continues the exact v0.90.0 unified archive (SHA-256 `bff2abe4795607723abb8104bb830a81085cd2c5aeafa99fa819681de17adb32`). The original UI branch is integrated; no new UI redesign, renderer rewrite or game-file modifications are included. AD/SDF 173 is the primary target. AB/SDF 171 retains its existing operation restrictions, but its compatibility with this change has not been executed. Assembly versions now consistently identify v0.91.0 rather than the older v0.76.4 core metadata. Journal format identifiers are unchanged.

## 1. Root cause and implementation

Before this release, `AppendManagedJournal(step, prior)` called `ReplayProjectJournal(prior)` on every noninitial append, recompiling every earlier transaction, parsing the output again, and then compiling the new step. Editor profiling previously measured 4,207–4,271 ms for the fourth keyframe append (including replay) and 6,215 ms for the third text creation append. These are historical user measurements, not new performance measurements. The 47,982 ms total for that text operation included the dialog and uninstrumented work.

The new private `JournalWorkingRevision` retains exactly one verified binary image per authenticated source `Package` instance, bound to the exact immutable serialized journal prefix. The source instance owns its original input bytes and its cache. A caller cannot provide a working binary image or set `journalVerified`. `AppendManagedJournal` and `RestoreManagedJournal` serialize cache publication with a private lock.

- First edit: parse the private original bytes into a compiler-owned package, compile, validate and serialize the journal, retain an independent copy of the output.
- Matching prefix: reauthenticate historical external donors, parse the cached binary image into a fresh private package, compare its digest, restore proof state, run the existing new-step compiler and post-validation, then publish the new cached revision.
- Nonmatching prefix: independently replay the supplied journal with the original strict preflight and per-transaction output hash and length checks. Use the resulting private final package for the new step (no additional parse of the replay output is required).
- History/import: `RestoreManagedJournal` runs the same independent replay core and seeds the verified target revision. History still only stores journal strings. The next edit after successful undo/redo/import can use the warm path. Undo/redo themselves still replay all preceding transactions; there is no multi-revision binary cache.
- Rejection: cache assignment is last, after successful compilation, no-op detection, output parsing and journal limits. Failed operations do not replace the previous memo. A compiled but rejected preview candidate may replace the memo, not the editor's journal or history; exact-prefix mismatch forces replay of the actual committed journal on the next append.
- Save/export/verification: `ReplayProjectJournal` never reads or writes the incremental memo. `VerifiedProjectPublication` remains unchanged and independently compares reconstructed bytes before publishing.

Public output arrays are distinct from the private retained binary bytes because `Parse` defensively clones its input. Public `Package.Pages`, `Blocks` and other mutable inspection lists are not reused as trusted compiler metadata. Both cold replay and initial authoring reconstruct private metadata from the original private byte array. The compiler's existing operation dispatch, graph ownership, relocation and repacking rules are unchanged.

## 2. External dependency and operation audit

The existing three file-dependent journal operations are `crossPackageTransferV550`, `crossPackageImportV551` and `crossPackageMergeV552`. Each uses `OpenCrossPackageDonor` to validate absolute paths, existence, recognized SHA-256 and exact package identity. The incremental path reuses that function for each occurrence in the predecessor, including inside atomic sequences. Named atomic operations currently do not resolve external cross-package operations. Texture imports contain inline DDS data. Other supported journal operations use the current package or embedded reference data. Any future external-file operation must be included in the dependency revalidation policy before its prefix is reused.

The new transaction, including all of its atomic operations, always invokes the existing compiler and checks. No change was made to the body of `CompileJournalStep` or to the atomic compiler, proof compiler, resource ownership checks or binary repackers. The offline proof root name remains attached to the trusted revision and its deletion protection is retained. The existing journal format, source/chain fields and limits remain the same: 12 transactions, 64 journal operations, 16 per atomic sequence, 1 MiB transaction JSON, 4 MiB journal JSON, existing 128 MiB package bound. These are implementation bounds, not a measured memory maximum; working copies, parsing and compiler allocations remain in addition to the one retained image.

## 3. Diagnostics

`ManagedJournalAppendTiming` exposes the following successful-append fields in the existing editor operation profile and JSON workspace diagnostics:

| Field | Meaning |
|---|---|
| ReusedPredecessor | Whether the exact cached prefix was used |
| ReplayedTransactions | Number of preceding transactions independently replayed during append |
| ReplayMilliseconds | Full predecessor replay wall time (zero on a warm append) |
| DependencyMilliseconds | Historical external-donor validation on a warm append |
| PreparationMilliseconds | Step/journal parsing, predecessor preparation and operation-limit checks |
| CompileMilliseconds | Existing new transaction compiler (including its internal verification and atomic operations) |
| FinalizeMilliseconds | Output parse, hash/no-op check, serialization and revision creation |

Editor wall-clock phases contain these timings, so do not sum overlapping outer and inner phases. Dialog time is still part of the outer operation total and is not isolated here; further workspace timing/refactoring is planned. Failed appends do not return a timing record. No actual latency reduction is claimed until measured on Windows. The warm-path structural improvement is zero recompilations of prior transactions rather than N-1; it does not remove current-step compilation or workspace parsing.

## 4. Regression tests

`Tests/IncrementalJournalTests.cs` is called by two existing acceptance groups, so no additional required resources or group count changes. The authoring group includes the four existing journal fixtures (7 transactions total across the fixture files), plus real-fixture checks for exact-output parity, tampered source and chain, public output and inspection-metadata mutation, empty and failed atomic edits, restored-revision byte ownership, undo/redo and branching, differently formatted legacy journals, proof protection and timing path assertions. The cross-package group adds an isolated temporary donor-copy test with an atomic predecessor; checks missing, substituted authenticated and restored donor data, then compares warm output with independent replay. The real donor/target files are never modified.

The four highest-priority game input packages were recovered from the library and their exact sizes and SHA-256 digests matched `evidence/np5-required-resources.json`: FrontEnd, Online, SinglePlayer and Permanent. The complete managed AD suite was **not run**: no .NET SDK, C# compiler or PowerShell is installed in the current environment and the SDK download host failed DNS resolution. No Windows UI/GPU or stock-game validation was performed. The source audit and archive checks are documented separately. All assertions described here are test implementations, not observed passes.

## 5. Windows focused validation

Use a clean extracted full archive, or apply the patch over an unmodified v0.90.0 directory. Keep a backup of local edits. No migration of journals is required. Do not copy game resources from the archive; no game package is included.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('ManagedJournalAuthoringTests.Run','Cross-package static visual and resource remapping')"
```

The targeted runner still resolves the existing AD resource manifest. For direct focused managed test invocation (run from repository root with exact game resources available):

```powershell
dotnet run --project .\Tests\DSF.MenusMaster.Parity.csproj -c Release -- 'E:\Games\Driver San Francisco Hook Test' (Get-Location).Path --managed-authoring-only
dotnet run --project .\Tests\DSF.MenusMaster.Parity.csproj -c Release -- 'E:\Games\Driver San Francisco Hook Test' (Get-Location).Path --cross-package-transfer-only
```

The second direct command also needs other donor/target packages used by the existing cross-package fixture set; use the complete resource directory. Direct commands bypass the aggregate manifest validation, but fixture authentication still applies. Use the two-group validation command as the preferred gate.

In the editor:

1. Open authenticated `GUI_FrontEnd.fchunk` / `GUI_FrontEnd(10).fchunk` and select a known editable page/curve.
2. Change four different keyframe values successively; each must genuinely change the value. Confirm the preview and history entries are correct.
3. Export workspace diagnostics from Tools. The first edit should show no prior steps; on ordinary subsequent edits `ReusedPredecessor=true`, `ReplayedTransactions=0`, `ReplayMilliseconds=0`. Record compile/finalize, preparation, parse and total timings separately.
4. Undo, redo, undo, then author a new value. The redo branch must disappear and the new edit should use the restored trusted prefix. Verify rejected edits leave the current revision unchanged.
5. Create one text object and save rebuilt package plus journal. Reopen original, replay saved journal and confirm the same SHA-256. Save/export continues to independently recompile all steps by design.
6. If focused tests and editing pass, proceed to the full AD gate: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test'`.

Report the managed build output, two selected group results and workspace diagnostics JSON. Do not test the 12-transaction ceiling expansion yet; it is deliberately not changed.

## 6. Next milestone

v0.92.0: bounded revision caching and history acceleration, with safe transaction-limit expansion after the v0.91.0 focused correctness and timing checkpoint. v0.93.0: parsing, hierarchy and timeline refresh optimization, dialog timing separation. Native timebase, remaining rendering/authoring and final stock-game validation remain later milestones. No ASI, JavaScript, or new Python runtime/build dependencies were introduced.
