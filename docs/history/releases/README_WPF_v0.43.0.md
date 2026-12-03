# v0.43.0 — Integrated navigation and logic

## Implementation

- Persistent Logic inspector and quick toolbar entry. Explicit loading uses the current SDF 173 revision and existing registered button traversal.
- Same-SDF direct-navigation adjacency: incoming/outgoing records, exact-name unique target resolution, open linked page, and guarded destination retargeting. Unresolved outgoing links remain visible; no guessed destinations. This is a local adjacency browser, not a full node-layout graph or an emulator.
- Registered button list with name/class filtering and selected-visual filtering. Button selection selects its bound object; object selection prefers its associated button when available.
- Serialized command event IDs and decoded expressions, including local/global expressions via Show all page expressions. Inspect atom type, operator, arity, raw value or resolved name. The event IDs do not assert physical input meanings.
- Observed callback inventory with static native catalog address/arity when known. No native callback execution or arbitrary callback generation.
- Supported same-page literal donor commands can initialize an eligible empty button event or append to a nonempty event. Donor selection is preliminary; the existing compiler checks ownership, expression context, target and linear chain constraints. Cross-page sound and first-button creation remain available through advanced authoring tools.
- Navigation and event proposals go through the existing queued/committed authenticated journal, not direct byte writes. Revision hash checks reject stale proposals. Loaded logic is restored on surviving page revisions after edit/undo/redo; page changes invalidate it. No binary compiler or native renderer files were modified.

## Independent evidence

Re-audited the six original SDF 173 sources with an external independent binary parser, 12 blocks and 297 pages. Counted 1,338 registered buttons, 1,017 with visual references; 18,732 command events, of which 3,409 have a command header (9,732 command items). 146 direct navigation records, of which 88 resolve to a unique exact-name page in the same SDF. Remaining 58 are unresolved under that policy, not necessarily broken game links. Counts are binary audit results, not measured execution of the new C# reader.

Reconstructed five corrected retargeting outputs from original binary inputs; all five matched v0.35.0 expected SHA-256 and retained relocation/class metadata. Independently repeated the three v0.34.0 event operations from the verified first-button reference input and each preceding output; all three matched their historical hashes. See `evidence/v0.43.0-logic-audit.json`.

New managed group checks graph joins, retarget hashes, incoming/outgoing refresh, stale and unauthenticated proposal rejection, no-op, first-button reference setup, event seed/append hashes and replay. It was added to the full acceptance program but was not run. No .NET SDK or Windows/WPF/D3D runtime here. No managed compilation, GPU or in-game validation. The native ABI remains 0x0002000C.

## Build and verification

Extract to a clean directory. Build on Windows with .NET 10 SDK and the existing Visual Studio/Windows SDK requirements:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --workspace-logic-only
```

The full acceptance suite has 92 groups. All 632 baseline files are retained. The standalone application remains C#/WPF/C++ with no JS, Node, HTML or Python runtime.

## Limits and next step

Direct adjacency is deliberately same-SDF only and excludes conditional or dynamic ChangePage calls. Button list creation and complex logic editing still use advanced dialogs. Non-command button parameters are not exposed by the new event browser. Shared or unsupported expressions are not made writable. A same-target retarget is a no-op in the new pane; use the existing advanced retarget operation for repairing an old incorrect packed length. The new UI is unlaunched and may have integration issues. Next: v0.44.0, extended visual transformations (resize/rotation/anchor, proposal and preview), then revisit structural authoring coverage and native/runtime acceptance.
