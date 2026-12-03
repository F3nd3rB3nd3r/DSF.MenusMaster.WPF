# DSF MenusMaster WPF v0.38.0 — Cross-page keyed float animation transfer

Baseline: v0.37.0. Native ABI unchanged (`0x0002000C`). All historical repository files retained. This is a source implementation with independent offline binary reconstruction evidence, not a compiled or in-game validated release.

## Implementation

`copyToPage` now supports the established float animator profile (`CChannelAnimatorSingleValue`) in the single Main scene. Each selected animator, holder, envelope and key allocation is copied privately, with typed class records and relocations rebuilt. Shared source holders are split per copied track. The destination page animator chain and menu-wide holder chain are extended at their tails; existing members and order are retained. The holder count is updated. Existing object, render, UID, name, text, saved-state and scene-membership reconstruction remains active. Registered visual resources remain shared, as in v0.37.0.

The original scene reader's first/last frame fields at +0x4C/+0x50 are preserved. Empty destinations adopt source bounds when necessary; populated destinations must have matching bounds. The compiler checks the compatible raw scene scalar fields (+0x08, +0x1C, +0x20, +0x24, +0x54). Nonfinite or reversed bounds and unsupported metadata are rejected. No retiming is inferred. An empty destination should receive its animated content before incompatible static content is added.

The destination inspector now reports float track counts and frame ranges. The WPF copy dialog includes a selected-copy preflight. Existing keyed destinations are accepted only when the page registry, menu manager ownership and exact scene animator membership match the supported profile.

`AnimationKeyframeCompiler` extends the editable-curve profile to the registry-head animator, first menu holder and single-key float envelope where the full ownership proof succeeds. This retains the existing shared-holder guard. The legacy parameterless curve inventory remains unchanged; supported editable channels remain the established position/scale/sprite-alpha profiles. No general endpoint insertion or deletion support is implied.

## Independent evidence

All 297 original pages across 12 supported SDF blocks were inspected independently. 40 destinations passed the bounded planner: 11 empty, 22 populated without float animators, 7 populated with float animators. All 33 previously eligible pages remain eligible. The 7 new destinations are FrontEnd PopupBackground and UniqueKey_PleaseWait, Online popupBackground, Permanent PopupBackground in both blocks, SinglePlayer popupBackground, and menusmaster.sp popupBG. Eligibility of a particular copy still depends on source ownership and timing compatibility.

The source-root discovery scan sampled 61 candidates in four packages, not an exhaustive coverage count. A separate targeted scan found 12 candidates for populated keyed destinations; the sets may overlap.

| Independent workflow | Operations | Copies | Objects | Float tracks | Keys | Frame range |
|---|---:|---:|---:|---:|---:|---|
| Animated new page and recopy | 6 | 4 | 4 | 12 | 24 | 0–40 |
| Animated challenges | 3 | 3 | 3 | 9 | 30 | 0–80 |
| Large animated mixed hierarchy | 2 | 2 | 136 | 94 | 188 | 0–30 |
| Animated error message | 2 | 2 | 2 | 8 | 18 | 0–70 |
| Animated preset | 2 | 2 | 2 | 4 | 13 | 0–15.5 |
| Original keyed destination | 2 | 2 | 2 | 2 | 4 | 0–51.5 |
| Total | 17 | 15 | 149 | 129 | 277 | |

Two pages were created, 41 constant tracks copied, 3,556 private object/reset allocations (excluding animation) duplicated, and 149 scene and 298 render registrations created. Seven copies adopted scene bounds; eight targeted already keyed destinations. Three copies used generated roots as sources. The largest single copied hierarchy contains 68 objects, 47 float tracks and 94 keys. The original UniqueKey_PleaseWait destination grew from 7 to 9 objects and 11 to 13 animators, preserving its original animator prefix.

The independent implementation reconstructed and reparsed each of the 17 operation prefixes. A second run with stricter manager/registry guards reproduced all 17 exact SHA-256 hashes. The 21 previous v0.37.0 operation hashes also matched exactly. Each of the 277 copied keys was checked using an isolated mutation proof. Unaffected CHNK bodies and original registry members were preserved; only explicitly permitted list/header links changed.

A separate independent edit of the first-generation logo X curve at frame 10 changed -1.3339719772338867 to 0.25, leaving the original and second-generation key bytes unchanged. The independent rejection of an 80-frame source into a populated 40-frame destination also passed. These checks are independent binary evidence, not C# test results.

## Managed acceptance and building

New `Tests/CrossPageAnimationTests.cs` is wired into the 87-group suite. It checks exact prefix hashes, plans, preserved identities and sampled track prefixes, journal replay, rollback, timing rejection, and the isolated key edit. It has not been executed because the environment lacks .NET and Windows/WPF/GPU runtimes. Native source and ABI remain unchanged. No scripting runtime is required or included.

On Windows from the extracted repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
# Focused managed acceptance:
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-cross-page-animation-only
# Full acceptance with originals:
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'
```

The reusable sequence is [v0.38.0-animated-page-recopy-edit.json](../examples/v0.38.0-animated-page-recopy-edit.json). Evidence files under `evidence/v0.38.0-*` record the original audit, sample, exact reference hashes and isolated edit. Original GUI resources are separate inputs, not included in this source archive.

## Remaining limitations and next milestone

No cross-SDF transfer, keyed integer/string transfer, non-Main/multiple-scene transfer, automatic retiming, or transfer of button/input logic is introduced. Destination and source profiles remain guarded. The original audit is not proof of game behavior or exhaustive source compatibility. Managed compilation, managed acceptance, Windows/GPU rendering and in-game testing are pending.

Next: v0.39.0, independent input/button creation on generated pages (currently blocked by the same-page donor restriction), then generalized reparenting, removal/movement and unified visual authoring. Prefer verified profiles rather than copying opaque input state.
