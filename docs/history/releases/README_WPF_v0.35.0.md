# Driver: San Francisco MenusMaster WPF — v0.35.0

## Atomic structural transactions and safe direct navigation

This version extends the authenticated project journal rather than replacing the existing structural compiler. The previous v0.34.0 repository is the baseline. The target remains retail PC SDF 173. Native renderer ABI `0x0002000C` is unchanged. No JavaScript, Node.js, HTML, Python or ASI runtime was introduced.

## What changed

- `Core/AtomicJournalCompiler.cs`: a `sequence` journal step compiles 1–16 ordered substeps, each against the internally generated, reparsed result of the previous substep. Each substep must produce a change. The final result must differ from the input. The public authoring API authenticates only the original package, never a caller-provided intermediate. Every internal revision is checked for stable SDF block order, versions and relative page identity. Errors identify the rejected operation index. The entire result is discarded on any failure.
- `Core/ProjectJournalCompiler.cs` and `Core/ManagedJournalAuthoring.cs`: integrate sequence steps with the existing input/output SHA-256 chain and author/replay limits. A sequence consumes one outer journal transaction. The 12 outer-transaction limit is preserved; a sequence allows up to 16 child steps and the complete journal allows 64 total top-level/sequence step units. A fixed substep may itself contain a previously supported coordinated fixed-edit batch. Nested sequences and original-only `buttonProof` substeps are rejected.
- `Core/ManagedPendingEdits.cs`: `StageAtomic` compiles the entire candidate from the committed baseline; a rejected edit leaves previous candidate and step list unchanged. Draft export/restore, last-step removal, and fixed-only earlier removal retain their safety behavior. Removing an earlier relocating operation remains prohibited. Existing `Stage` and old multi-row journals remain compatible.
- `Editor/ManagedWorkspace.cs`: new ordinary queue-mode drafts use atomic staging by default. Commit applies one journal row and one undo revision; inspect the current draft before adding the next edit. A proof-first draft uses the existing legacy workflow. Added explicit **Compile atomic sequence JSON**, which compiles and independently replays the imported step before committing it as one undo revision. This import requires an authenticated original and no outstanding draft; it does not save the game package automatically.
- `Core/ManagedWorkspaceSelection.cs`: workspace selection is remapped between verified revisions using block ordinal and exact relative page identity after checking the whole page inventory. This addresses absolute SDF relocation when an earlier SDF grows. The renderer is not modified.
- `Core/DirectNavigationCompiler.cs` and `Editor/ManagedAuthoringDialog.cs`: new direct retargeting updates both the destination pointer at `button + 0xC4` and packed string length at `button + 0xC8`. The corrected public direct-link API and new `retargetNavigation` journal operation use the guarded profile. Legacy `navigation` rows deliberately retain historical pointer-only byte behavior for exact replay of previous projects. Existing old projects can be repaired by applying a new corrected retargeting operation, even when the displayed destination is unchanged, if the length metadata differs.

## Named resolution and sequence format

All existing bounded journal steps can be used as raw substeps (except `buttonProof` and nested sequences). Raw absolute addresses must refer to the current intermediate snapshot. For the supported named operations, the compiler resolves exact names against the current internal revision, not the original. `block` is the zero-based index in `Package.Blocks`, `page` is the unique exact page name within that block. Names must be unique even ignoring case, and the requested spelling must match exactly. Duplicate, absent or unsupported identities are rejected; there is no fuzzy search or arbitrary binary write facility.

Supported named operation fields (besides `block`, `page`, `op`):

| op | fields |
|---|---|
| `cloneGroup`, `cloneChild`, `clone` | `object`, `name`, `x`, `y` (named `clone` uses existing resource; optional explicit raw donor remains a raw-step feature) |
| `delete` | `object` |
| `forkResource` | `object`, `name` |
| `text` | `object`, `text` |
| `layout` | `object`, `position` and/or `scale`, optional `scene185` |
| `transform2D` | `object`, `rotation` and/or `anchor`, optional `propagate` |
| `spriteUv` | `object`, `uv` (bound sprite resource is resolved; fork first for isolation) |
| `navigationButton` | `donor`, `visual`, `name`, `destination` |
| `retargetNavigation` | `button`, `destination` |
| `seedButtonEvent`, `appendButtonEvent` | `button`, `eventId`, `donor` (existing literal callback record ID) |

Example using the actual retail Main Menu profile (the checked example also creates and appends event commands):

```json
{
  "sequence": [
    {"named":{"block":0,"page":"Main Menu","op":"navigationButton","donor":"button5","visual":"<eligible visual name>","name":"NewButton","destination":"ChapterSelect"}},
    {"named":{"block":0,"page":"Main Menu","op":"retargetNavigation","button":"NewButton","destination":"PC_Settings"}}
  ]
}
```

The placeholder visual above must be replaced with a verified eligible unbound visual. The ready-to-use independently reconstructed example is [v0.35.0-mainmenu-atomic-sequence.json](../examples/v0.35.0-mainmenu-atomic-sequence.json); use it against an authenticated original FrontEnd package (not one already modified with the same names). It is an offline reference, not a confirmed in-game mod.

Named identity resolution does not generalize every possible logic record or resource type. Callback donor record IDs still use the existing bounded literal callback profile. The original structural safety checks (ownership, registrations, relocation/class metadata, animation and resource profiles) remain in effect. Sequence execution is sequential bounded repacking, not a new one-pass allocator. Large batches may take longer than individual edits, especially when previewing every prefix. The sequence currently preserves page count and identity: page creation and transfer need a subsequent compiler extension.

## Independent verification (executed in this environment)

The original binary reconstructions use an independent Python implementation and existing original-package evidence, not the unexecuted C# sequence compiler. All five sequences reconstructed and reparsed; their 28 operation outputs are recorded in `evidence/v0.35.0-atomic-reference.json` with per-operation hashes and sizes.

| Reference sequence | Operations | Result |
|---|---:|---|
| FrontEnd navigation creation, two event initializations, append, retarget | 5 | Pass |
| SinglePlayer mixed subtree clone, private text fork, text edit, button registration, retarget, root layout | 6 | Pass |
| FilmDirector earlier SDF subtree growth, later SDF navigation registration | 2 | Pass |
| FrontEnd repeated retargeting beyond the former 12-row limit | 13 | Pass |
| Historical raw logic and keyframe fixed-edit sequence | 2 | Pass |

The cross-block reconstruction moved the later FilmDirector SDF from 11,935,776 to 12,050,464 (+114,688 bytes); its FootageEditor relative page address remained unchanged. The later navigation reference was rebuilt at the new absolute SDF. In the mixed sequence the original text node, buffer and base matrix remained unchanged; the cloned text and root position were edited independently. The navigation/events sequence reproduces the existing v0.34.0 navigation and all three event reference output hashes before the new corrected retargeting. The historical raw sequence reproduces both original fixed-edit hashes.

Separate packed-length audit: all 146 original `CbuttonPage` records match the expected `((ASCII name length + 1) << 16) | 1` field profile, with no protected relocation/class/inbound metadata at the length slot. All five historical pointer-only retargeting reference hashes were independently reproduced; four of five require a changed packed length for the new destination. All five corrected outputs were independently generated and reparsed, preserving relocation and class table contents. See `evidence/v0.35.0-retarget-reference.json`.

## Acceptance coverage

`Tests/AtomicTransactionTests.cs` is registered in the complete managed suite (84 acceptance groups). It asserts reference hashes, deterministic replay, one transaction per sequence, packed length fields, source authentication, cloned text and layout independence, cross-block workspace selection remapping, named and raw parity, prefix staging, restore, remove/discard, rejection and rollback, invalid/nested/oversized steps, tampered hashes, and legacy retarget repair.

**Important:** these are implemented acceptance cases, not executed managed results. The current environment lacks the .NET SDK, Windows WPF and Direct3D. Neither C# compilation, the managed acceptance suite, WPF interaction nor any new in-game package behavior was executed. Independent binary reconstruction verifies reference data and expected outputs, not the managed implementation or game correctness. No claim is made that the rollback behavior or WPF UI has passed live testing.

Build in a clean extracted directory on Windows:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Focused acceptance:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-atomic-transaction-only
```

Full acceptance (with original resource files):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'
```

## Next: v0.36.0

Page creation and cross-page object transfer. Investigate the menu page array, page-name indexing, per-page hierarchy/scene/input/registry ownership, external references, page identity and resource ownership before allowing any page or cross-page allocation. The new sequence scope intentionally rejects changes to page inventory until those structures are understood. Preserve ASI-free game output and the existing renderer. Do not treat previously estimated visual fidelity as a measured runtime result.
