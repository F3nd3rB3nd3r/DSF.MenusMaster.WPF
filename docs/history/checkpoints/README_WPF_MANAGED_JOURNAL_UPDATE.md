# WPF checkpoint — bounded managed project-journal replay

Baseline: DSF_MenusMaster_WPF_Managed_Logic_Update.zip. Scope remains retail PC. The previous source archive and all six authenticated AD PC packages were recovered from the earlier conversation's Library files. All six SHA-256 values match `Core/BasePositionCompiler.cs` exactly. Original game packages are not redistributed in this archive.

## Implementation

`Core/ProjectJournalCompiler.cs` adds independent C# replay of a bounded subset of the existing `DSF-MM-PC-225` journal format. Original input must match the existing hardcoded retail allowlist. Every step has an input hash, output hash and output byte count; the entire declared chain is preflighted, and each actual output is reparsed and compared before the next step can start. Only an internal replay-created Package instance is eligible for subsequent compilation. Public `Package.Open` and `Package.Parse` do not trust modified packages. The prior per-compiler ownership/extent/semantic checks remain active. No raw-patch input, external trust flag, global dynamic hash allowlist or production backend change is introduced.

Supported source paths: standalone interior key insertion/removal; action append; shared resource UV; individual sprite reassignment; standalone stored text growth; base-only position (non-sprite) and scale; direct and conditional navigation; individual numeric/comparison/reference/whole-call logic rows; one keyframe edit per curve per transaction (frame/value/TCB). Compatible independent fixed edits can be merged against the same snapshot with changed-word overlap rejection. These are source implementation claims, not managed parity results. Journal replay uses a deliberately conservative subset; unsupported or mismatching input fails closed.

Still excluded: full structural sprite clone/delete, registered button proof and complete duplication, scene-track and saved/reset position propagation, multi-atom logic rows and multiple edits on one curve per transaction, mixed structural/fixed operations. The existing Stage 225 two-step combined sprite-clone journal still requires the reference backend. Rendering preparation remains Node-based. The editor continues to use the reference backend for production exports.

## Evidence and testing

- Six original hashes authenticated against the compiler's existing allowlist.
- One actual JavaScript reference replay of key insertion/removal reproduced the historical expected SHA-256 (`4bb1765de296fc18457c7b7e09bc3e24351f9e999642d0bb540b11df3a020cf2`). The broader reference sweep timed out after this first successful case. No further reference passes or rejection counts are claimed.
- Five original single-edit reference output hashes independently reconstructed from recorded binary words in Python.
- Two additional fixed-word multi-step journal fixtures independently reconstructed with Python, checking all original word values and duplicate slots. These were not executed as reference journals or as C# code.
- Total new managed journal parity fixture coverage: three journals, seven transactions. `Tests/ProjectJournalTests.cs` includes hash/size/transaction assertions and 20 planned rejection checks (not executed here). Existing parity tests remain unchanged except for inclusion of the new suite.
- XAML source contract passed: 73 controls and 61 handlers. JavaScript syntax and Python syntax checks passed. No .NET SDK, Windows WPF, or GPU validation was available; C# compilation and execution remain outstanding. No progress estimate increased merely because source exists.

## Commands

Normal build:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Run only managed journal parity (no Node reference worker or GPU required for this suite):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --journal-only
```

Full existing parity (requires original fixtures and Node):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources "E:\Path\To\Original\Fixtures"
```

Optional independent fixed-word fixture regeneration: `python Tests/verify-project-journal.py <fixtures>`. The script copies the key structure hashes from historical evidence and independently reconstructs only fixed edits. Optional reference sweep: `node Tests/project-journal-oracle.js <fixtures> [output.json]`; select a single case with `DSF_JOURNAL_CASE=1..5` and enable repeated negative tests with `DSF_JOURNAL_NEGATIVE=1`. This sweep can be slow and is not required for journal-only parity. The previous project-journal and compiler evidence are retained.

## Next

Port the exact Stage 215 sprite structure transaction (root/name index, saved reset list, scene membership, render lists/indices, ownership, append and retirement metadata) and static scene-transform/reset propagation. Then exercise the original Stage 225 combined journal byte-for-byte before migrating the registered button proof. Keep Node production output until managed parity is actually executed.
