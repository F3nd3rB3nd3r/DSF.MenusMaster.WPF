# v0.51.0 — Local action and command dependency page transfer

Section C resumes from v0.50.9, retaining the maintenance fixes and existing versioned journal operations. The new `duplicatePageV510` operation extends whole-page duplication to supported local action and command dependencies in the same retail PC AD SDF. The existing Duplicate populated page command now uses this profile and automatically searches for a compatible empty page shell. Source authentication and transaction rollback are unchanged.

## Supported profile

- Up to 64 visual objects and 64 Manual local actions; one compatible native input list and existing animation/scene ownership restrictions. At most 256 items per command chain; private spans and literal strings have bounded sizes.
- Private action names, conditions, cache records, command headers, typed command items, expression/atom arrays, and literal strings are independently allocated. Registration order and exact relocation/scalar data are validated after reparse. Unknown action descriptors, dynamic targets, ambiguous names, cycles, and unsupported command graphs are rejected.
- Observed typed literal callbacks: PlaySoundEvent, DoAction (page-local only), SetObjectVisible, SceneStart/SceneStop, and ChangePage in the existing supported signatures. Same-page navigation literals are redirected to the duplicate; other exact same-SDF page destinations remain unchanged. Supported explicit same-page SceneStop arguments are likewise remapped. Native descriptor references, resources, and named menu integer values deliberately remain shared; this is NOT per-page state isolation.
- Literal true or named integer comparison (equal/not equal) for Manual action conditions, direct named integer assignments, and a single terminal if/else shape with a true arm, Goto(end), and false arm. Recursive action invocation, arbitrary branches, dynamic expressions, global action calls and cross-SDF dependencies remain protected.
- Static and animated page transfer are integrated at source level, but the new independent fixture covers a static Main page with command dependencies, not a combined animated+logic page or arbitrary stock menu.

## Independent binary proof

The Python research-only oracle (not part of the application) reproduced all 15 historical v0.49.1 canvas stage hashes. It reconstructed 10 new setup stages and 7 duplicate stages. The fixture has 3 visual roots, 2 controls, 2 Manual actions, 2 nonempty button command events, one terminal conditional branch, 47 private allocated spans and 6 private command literals. It checks source spans byte-for-byte, verifies relocation targets and command records, preserves 9 visual registration sequences, and keeps one named integer shared. The self-navigation literal points to `V510_LogicDuplicate` rather than `V491_CanvasPage`.

Final independent SHA-256: `87461bb0b838a5f94ab54b4250b2c4116db9a11b0f42a93fc0db4c915e0973a9`.

## Windows validation

This environment cannot compile .NET/WPF or execute the game. The new managed test is provided, not executed. The baseline v0.50.5 application was confirmed built/running by the user; the subsequent partial acceptance log validated numerous earlier groups, but v0.50.2 animated duplication and v0.50.9 material correction remain awaiting a reported focused result. Do not equate independent binary reconstruction with managed or runtime validation.

Build using `Build.ps1` or first run `dotnet build .\DSF.MenusMaster.sln -c Release`. Run just the new acceptance group, using the previously authenticated installation:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Local action and command dependency page transfer'
```

The fixture builds 15 operations in one atomic sequence, checks the final independent hash, registration identities, two branch outcomes on both pages using the managed interpreter (not native game execution), and legacy rejection. It does not repeatedly rebuild growing prefixes. Optional direct parity CLI `--page-logic-transfer-replay-only` also runs full journal replay, for a more expensive test. The complete aggregate has 118 groups. No changes were made to native rendering or external runtime dependencies. The full suite remains a major-milestone activity rather than a per-release prerequisite.

Next: broaden the supported structural/resource profiles, including cross-SDF transfer. Whole-page transfer cannot yet be used as an unrestricted local-action editor or arbitrary cross-package importer.
