# v0.56.0 — Animated individual subtree transfer

Section C: generalized structural and resource authoring. Baseline v0.55.2; the last Windows managed compilation and targeted validation was v0.54.2 (117 historical groups covered across two runs). Later managed groups remain deferred at the user's request.

## Implementation

`animatedSubtreeV560` is an explicit new operation with named and offset-based journal dispatch. Existing operations retain their original semantics. The existing Copy root with controls dialog has an opt-in animation-aware profile.

The operation copies the compatible selected root and its descendants within the same retail AD/SDF 173 block, preserving independent object allocation, Main constants, the existing bounded native controls and shared resources. It uses the original static copy compiler internally with secondary memberships deferred. For each secondary scene that touches the selected hierarchy, it creates a destination-owned playback wrapper and scene with the same name and frame bounds. Each source track, value allocation, animator, holder, envelope and key allocation is reconstructed privately with remapped destination object identity. It rebinds eligible simple native animation events to the new destination scene name. The source navigation destinations remain unchanged (including links back to the source page); this is a subtree copy, not whole-page duplication.

`AnimatedPageTransferCompiler.cs` has an optional explicit source-to-destination object map for secondary membership transfer; the existing whole-page path still uses name/class lookup when no map is supplied. Destination existing scene, member and registry order is preserved and new registrations append in source scene order. The transaction returns only the final package, never its incomplete static intermediate.

## Admission and protected cases

- Same SDF 173 address space, different pages, verified existing static-copy destination profile, at most 64 new secondary scenes and 4096 secondary tracks.
- Static Main tracks only in this operation. Existing Main-only keyed copy remains available through the older operation.
- A secondary scene must contain only members of the selected subtree. Scenes spanning other roots and native bindings pointing outside the selected scenes are rejected rather than truncated.
- Source playback wrappers and scene scalar layouts must match the established factory profile. Shared animation holders and conflicting destination scene or wrapper names are rejected. The compiler does not merge or rename existing scenes.
- Native controls are restricted to the existing one-list profile and the supported event modes; only literal activation sound commands are admitted by the pre-existing control transfer logic. Local action graphs are not copied by this operation.
- Cross-SDF/cross-package animated transfer, nested animated hierarchy positive fixtures, keyed Main + secondary combinations, and native game loading remain outstanding.

## Independent binary fixture

Reconstruct three historical v0.49.2 placements on `V492_AnimatedPage`: Open, an unrelated title, Return. All 27 historical stage hashes match the frozen reference. Create `V560_Destination` from PC_Reset, copy Open with new name `V560_Open` into the empty destination, then Return with new name `V560_Return` into the populated destination. The source title is not transferred. Each selected control contributes two secondary scenes, two float tracks, four keys and two select/deselect event bindings. The independent reparser checks private track and key allocations and values, event scalar parity, source scene data, original source object and button membership and earlier destination scene storage. Existing chain tails are allowed to acquire their required next link.

| Fixture | New objects | Scenes | Tracks | Keys | Native bindings |
|---|---:|---:|---:|---:|---:|
| Empty destination: Open | 1 | 2 | 2 | 4 | 2 |
| Populated destination: Return | 1 | 2 | 2 | 4 | 2 |
| Total | 2 | 4 | 4 | 8 | 4 |

New reference includes 16 transfer-stage digests and the destination shell digest. Final SHA-256: `a2c577af8a1e74ed539eb31eedaca2f5ea005097ae09db5e3ad32363d0661cc6`.

## Managed acceptance (deferred)

`Animated individual subtree transfer` builds the two pages, three authored placements and two transfers in one seven-operation atomic journal, then checks the exact final independent digest, renamed objects, scene memberships, private key data, native event target identity and collision/static-root rejection. No Windows testing is requested now. The independent Python fixture is not a managed execution or runtime proof.

Total managed groups: 126. Cumulative historical coverage: 117/126 (nine added groups pending, not a fresh run of the current build). WPF/GPU and in-game validation are separate. No native renderer or script runtime changes.

Next: SplitScreen SDF 171 structural authoring. Audit 171 class/layout differences and implement a tightly bounded first edit profile; do not assume AD 173 relocation or authoring rules apply to 171.
