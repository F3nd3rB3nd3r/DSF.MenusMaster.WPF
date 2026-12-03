# v0.57.0 — Bounded SplitScreen SDF 171 authoring

Based on v0.56.0. The earlier SDF 171 managed preview had 36/36 historical packet-parity cases on the user's Windows machine, but deliberately excluded binary authoring. This update adds two fixed-size authoring operations for the authenticated retail PC GUI_SplitScreen package. It does not enable the SDF 173 allocator for AB, and does not claim complete SplitScreen structural authoring.

## Binary findings

The original package is 14,266,368 bytes, SHA-256 `8f7c133493e8e4cadd53fdd063a70a5ef42d090816114f34d6b7db9e1fa07cb7`.

| SDF offset | Pages | Root nodes | Private child/sibling pairs | Private position matrices |
|---|---:|---:|---:|---:|
| `0x685020` | 3 | 1,726 | 2,783 | 4,681 |
| `0xBDB020` | 30 | 364 | 553 | 867 |
| Total | 33 | 2,090 | 3,336 | 5,548 |

The raw audit verifies root membership, root-node allocation ownership and serialized child/sibling topology for all 5,620 objects. The 5,548 position matrices have exclusive typed storage; this is **not** a count of fully editable positions, because scene/reset/flag restrictions are separate. Each block contains one out-of-payload relocation value, at `0x17445C` and `0x9DEA8` respectively. These existing records are retained byte-for-byte, not dereferenced or interpreted. This is one reason the implementation deliberately avoids moving or allocating AB data.

## Implementation

- `Core/LegacySplitScreenAuthoring.cs` provides independent AB authentication, strict incoming ownership, serialized preorder, adjacent root/sibling swaps and private static position edits. The existing AD graph has a new explicit AB ownership opt-in; its default and read-only preview behavior remain unchanged. No general AB class-table/relocation-table mutation is enabled.
- `splitScreenOrderV570`: exact object identity and direction +/-1. Rewires three existing relocation words, preserving the root node/object association and child/parent topology. The final member stays in place. Reparse verifies the requested order and unchanged independent draw list. This does **not** change visual draw order or button navigation order.
- `splitScreenPositionV570`: exact object identity, finite X/Y in [-32,32]. Supports compatible private identity-basis 2D matrices (sprite, text, mesh, empty container); excludes relative/unknown transform flags. Edits the matrix translation/zero-translation flag and both matching private saved reset values. All matching position channels in every scene must be private static float constants identical to the stored position; their values are edited too. Keyed, divergent, aliased or unsupported storage is rejected. Other channels, including rotation and scale, remain unchanged.
- `IsAuthenticatedOriginal` retains its existing AD meaning. `IsAuthenticatedJournalSource` also admits the exact original SplitScreen digest. A separate AB journal dispatch permits only the new operations and atomic sequences of them; replay-verified AB bytes are not admitted to the AD compiler or cross-package donor allowlist. Arbitrary modified bytes cannot be used as trusted source.
- Editor Authoring commands: **SplitScreen position** and **SplitScreen hierarchy order**. Open the authenticated original and select a hierarchy object. The hierarchy displays serialized preorder on AB as well as AD (falls back to class-table order on invalid/unsupported data). Existing Save, Export, Undo and draft replay use the journal. Ordinary AD inspector, visual drag, timeline editing, resource operations and logic authoring remain unavailable for AB. No change to native renderer.

## Independent evidence

`evidence/v0.57.0-splitscreen-authoring-reference.json` records seven sequential binary edits across both blocks, exact authorized word addresses, before/after hashes and hierarchy/position evidence. Two independent executions of `verify_splitscreen_authoring.py` reproduced byte-identical reference JSON and final digest `73a80885e6855b68424f787da4610b631d1b39ce8afa4cfe0ab1ac5bf7c0267b`.

Three position edits and four adjacent swaps (both directions, root and child cases) changed 26 32-bit words across the stages. Every operation retains the original package size, SDF offsets, class tables and relocation tables; reconstructing the input by undoing only those authorized words proves no unlisted bytes changed. Independent render-list chains were preserved for all reorder cases. The final hierarchy is audited on all 33 pages. Original resources are not distributed. These are independent Python raw-byte reconstructions, not execution of the C# implementation.

`Tests/LegacySplitScreenAuthoringTests.cs` adds one seven-operation atomic journal fixture, exact final hash, replay verification, all-page serialized hierarchy checks and ten rejection guards. Acceptance group: `SplitScreen SDF 171 bounded authoring`. Historical reference files and original AB packet acceptance remain unchanged.

## Validation and limits

Windows testing remains deferred at the user's request. No .NET SDK, WPF or D3D9 execution environment is available here, so C# compilation, managed fixture execution, edited rendering and native game loading are unverified. Only the exact original SplitScreen package (or verified journal replay) is eligible for authoring. No new object allocation, deletion, reparenting, final-node movement, keyed position editing, independent render-list ordering, new resource creation, native logic editing or cross-SDF transfer for SDF 171. The existing two legacy schedule fallbacks and 3D/camera limitations remain.

When returning to validation, the new group can be run alone:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'SplitScreen SDF 171 bounded authoring'
```

127 managed acceptance groups exist now, with 117 historical passes and ten new groups pending since v0.54.2. This is cumulative historical coverage, not a new suite run. The next suggested phase is section D: measured visual reproduction and composition, with broader AB allocation and unresolved cross-package dependencies explicitly retained as backlog.
