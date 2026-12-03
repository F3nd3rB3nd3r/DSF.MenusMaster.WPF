# v0.50.1 — Native controlled subtree transfer and bounded populated-page duplication

## Scope

Section C of the A–D roadmap. Reuse the cross-page visual compiler and native registration compiler. No executable modification, Lua runtime or historical add-on workaround. This is a conservative first transfer profile, not a general original-page cloner.

## Implementation

- `nativeSubtreeTransferV501`: copy a supported static Main root and its descendants to another page in the same ordinary SDF 173. The private visual compiler admits only the primary visual reference of a verified registered control. It does not expose a caller-supplied ownership override. All other unknown inbound references remain protected. Visual hierarchy is traversed by the existing bounded group planner.
- `duplicatePageV501`: create a new page from a compatible verified empty shell, then transfer roots in source registration order. Preserve object and control names within the new page. Self-links point to the duplicate; other direct native destinations remain unchanged. Named atomic journals support both operations; the duplicate operation may append exactly one page.
- Source native controls use the exact source record as the donor, not a guessed equivalent. The first list is initialized from its source profile. Subsequent buttons append using the compatible destination list, with the original class and scalar profile, a fresh name buffer, independent input state and fourteen private command events. Source control identity, list membership and navigation remain unchanged. The stored index is recomputed.
- Empty events and a single private, uncached `PlaySoundEvent(1, string)` in activation event 2 are supported; the sound is independently copied with the existing cross-page literal-sound compiler. No other commands or animation event types are silently discarded.
- Page duplication requires matching page header, layer names, shell scalar profiles, Main timing, render subgroup layout, one supported input list, no local actions, no secondary scenes and static tracks. Root-by-root transfer must preserve the relative order of registrations. The final compiler compares source and duplicate root, scene, saved-state, text and M/D subgroup ordering. Existing registered text, image, font and mesh resources remain shared, by design; later isolated edits should fork the resource.
- WPF Authoring commands: **Copy root with controls** and **Duplicate populated page**. The latter chooses a compatible shell automatically and selects the resulting page. The window title derives the numeric version from its assembly rather than a stale literal.

## Independent verification

Reconstruct original FrontEnd `PC_Reset` into the v0.49.1 fixture, matching all fifteen historical stage hashes. Add a third native control (`CbuttonPage`) with a self-link and `Menu_select` sound. Duplicate the four-root page (three native controls, one heading) using fresh visual/private control registrations. Verify resource pointers, source visual bytes, button scalars, command event ownership, stored indices 0/1/2, and self-link remapping. Transfer the source link independently into the populated duplicate: index 3, original destination retained, private sound command copied again.

Reference: `evidence/v0.50.1-native-transfer-reference.json`. The separate Python oracle independently rebuilds the binary; it does not execute C#. The end-to-end references use four text roots, not a nested controlled subtree or an arbitrary populated retail page. The nested hierarchy construction path is implemented using the existing planner but remains unverified in this new combined profile.

## Limits and safety

- Same SDF 173, ordinary CHNK only; compatible static source, up to 64 objects for full-page duplication, bounded root subtree, one supported input list, matching registration modes.
- Source content with local actions, secondary scenes, unsupported control types, secondary visual bindings, nonlinear/other authored commands or additional inbound references is rejected in the relevant transfer profile. For standalone root transfer, unrelated source page behavior is not copied. The full source page must have matching shell configuration for whole-page duplication.
- Existing resources are intentionally shared; copy-on-write appearance/text authoring is a separate operation. No automatic deep copy of resources or external assets. No cross-SDF transfer or SDF 171 structural changes.
- Historical operations retain their original code path and serialized allocation order. Fifteen historical hashes independently reproduced.
- No .NET SDK, Windows runtime, or native game available here. Managed compilation, acceptance, WPF interaction and game loading are unexecuted. Independent results are not runtime certification.

## Focused Windows test

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --native-subtree-transfer-only
```

The regression suite checks exact reference outputs, self-link vs external-link semantics, literal sound preservation, rollback on duplicate name, and negative animation fixtures. These tests are written, not executed here.

## Next

Extend transfer to independently registered secondary animation scenes and their native bindings, then support verified local-action dependencies. Add a nested control hierarchy reference and broaden real original-page eligibility before attempting cross-SDF transfer or SplitScreen structural authoring. Keep section D rendering comparisons on the roadmap.
